using System;
using System.IO;
using BorrowedBody.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class MilestoneASaveSystemTests
    {
        private string _tempDir;
        private SaveSystem _saveSystem;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "BorrowedBody_SaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            _saveSystem = new SaveSystem(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Test]
        public void Load_MissingFile_ReturnsDefaultStateWithoutError()
        {
            SaveLoadResult result = _saveSystem.Load("missing_slot");
            Assert.AreEqual(SaveLoadStatus.MissingCreatedDefault, result.Status);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, result.Data.schemaVersion);
            Assert.AreEqual("R00_GrandLobby", result.Data.lastSceneName);
            Assert.AreEqual("Lobby_Awakening", result.Data.lastSpawnId);
            Assert.AreEqual(0, result.Data.completedFlags.Count);
        }

        [Test]
        public void SaveAndLoad_RoundTrip_PreservesFlagsLocationsShortcutsEchoesAndRevisits()
        {
            WorldProgressState state = WorldProgressState.CreateDefault();
            state.SetLastLocation("MaintenanceWing_VerticalSlice", "FromLobby");
            state.MarkSceneVisited("R00_GrandLobby");
            state.MarkSceneVisited("MaintenanceWing_VerticalSlice");
            state.SetFlag(WorldProgressFlags.R00BasementDoorBreached);
            state.SetFlag(WorldProgressFlags.M01MainPowerRestored);
            state.UnlockShortcut(WorldProgressFlags.ShortcutR00M01);
            state.CollectEcho("echo_1_sump");
            state.IncrementHubRevisit();
            state.IncrementHubRevisit();

            Assert.IsTrue(_saveSystem.TrySave(state, "roundtrip", out string error), error);

            SaveLoadResult result = _saveSystem.Load("roundtrip");
            Assert.AreEqual(SaveLoadStatus.Success, result.Status);
            Assert.AreEqual("MaintenanceWing_VerticalSlice", result.Data.lastSceneName);
            Assert.AreEqual("FromLobby", result.Data.lastSpawnId);
            Assert.AreEqual(2, result.Data.hubRevisitCount);
            CollectionAssert.Contains(result.Data.completedFlags, WorldProgressFlags.R00BasementDoorBreached);
            CollectionAssert.Contains(result.Data.completedFlags, WorldProgressFlags.M01MainPowerRestored);
            CollectionAssert.Contains(result.Data.unlockedShortcuts, WorldProgressFlags.ShortcutR00M01);
            CollectionAssert.Contains(result.Data.collectedEchoIds, "echo_1_sump");
            CollectionAssert.Contains(result.Data.visitedScenes, "R00_GrandLobby");
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Data.savedTimestampUtc));
        }

        [Test]
        public void Load_OlderSchemaV0_MigratesCleanlyToCurrentVersion()
        {
            string legacyJson = @"{
                ""lastSceneName"": ""MaintenanceWing_VerticalSlice"",
                ""completedFlags"": [""r00_basement_door_breached""]
            }";
            File.WriteAllText(_saveSystem.GetSlotPath("legacy"), legacyJson);

            SaveLoadResult result = _saveSystem.Load("legacy");
            Assert.AreEqual(SaveLoadStatus.Migrated, result.Status);
            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, result.Data.schemaVersion);
            Assert.AreEqual("MaintenanceWing_VerticalSlice", result.Data.lastSceneName);
            Assert.AreEqual("Lobby_Awakening", result.Data.lastSpawnId);
            CollectionAssert.Contains(result.Data.completedFlags, WorldProgressFlags.R00BasementDoorBreached);
        }

        [Test]
        public void Load_CorruptedPrimary_RecoversValidBackup()
        {
            WorldProgressState state = WorldProgressState.CreateDefault();
            state.SetFlag(WorldProgressFlags.R00BasementDoorBreached);
            Assert.IsTrue(_saveSystem.TrySave(state, "backup_test", out _));

            // Second save creates .bak from first valid save
            state.SetFlag(WorldProgressFlags.M01MainPowerRestored);
            Assert.IsTrue(_saveSystem.TrySave(state, "backup_test", out _));

            // Corrupt primary file
            File.WriteAllText(_saveSystem.GetSlotPath("backup_test"), "{ BROKEN JSON !!!");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Primary save invalid"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Recovered save from backup"));

            SaveLoadResult result = _saveSystem.Load("backup_test");
            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, result.Status);
            CollectionAssert.Contains(result.Data.completedFlags, WorldProgressFlags.R00BasementDoorBreached);
        }

        [Test]
        public void Load_CorruptedPrimaryAndBackup_FallsBackToCleanDefault()
        {
            File.WriteAllText(_saveSystem.GetSlotPath("corrupt_both"), "not even json");
            File.WriteAllText(_saveSystem.GetBackupPath("corrupt_both"), "{\"unrelatedKey\": 42}");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Primary save invalid"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Backup save invalid"));

            SaveLoadResult result = _saveSystem.Load("corrupt_both");
            Assert.AreEqual(SaveLoadStatus.CorruptedFallbackToDefault, result.Status);
            Assert.AreEqual("R00_GrandLobby", result.Data.lastSceneName);
            Assert.AreEqual(0, result.Data.completedFlags.Count);
        }

        [Test]
        public void Load_UnsupportedFutureSchemaVersion_FallsBackSafely()
        {
            string futureJson = @"{
                ""schemaVersion"": 999,
                ""lastSceneName"": ""A03_Attic""
            }";
            File.WriteAllText(_saveSystem.GetSlotPath("future"), futureJson);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Primary save invalid"));

            SaveLoadResult result = _saveSystem.Load("future");
            Assert.AreEqual(SaveLoadStatus.CorruptedFallbackToDefault, result.Status);
            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, result.Data.schemaVersion);
            Assert.AreEqual("R00_GrandLobby", result.Data.lastSceneName);
        }
    }
}
