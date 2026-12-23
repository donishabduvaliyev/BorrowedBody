using System;
using System.IO;
using BorrowedBody.Core;
using BorrowedBody.Input;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class Phase2SettingsAndInputTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bb_p2_settings_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            GameSettingsService.ConfigureDirectoryForTests(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            GameSettingsService.ConfigureDirectoryForTests(null);
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Test]
        public void GameSettingsService_SaveLoadAndCorruptFallback_RoundTripsAllCategories()
        {
            var d = GameSettingsService.Current;
            d.masterVolume = 0.62f;
            d.musicVolume = 0.44f;
            d.sfxVolume = 0.81f;
            d.ambientVolume = 0.35f;
            d.fullscreen = false;
            d.vSyncCount = 0;
            d.mouseSensitivity = 0.55f;
            d.invertY = true;
            d.cameraDistanceScale = 1.15f;
            d.cameraSmoothing = 0.80f;
            d.subtitlesEnabled = false;
            d.uiScale = 1.18f;
            Assert.IsTrue(GameSettingsService.Save());

            GameSettingsService.ConfigureDirectoryForTests(_tempDir);
            var loaded = GameSettingsService.Load();
            Assert.AreEqual(0.62f, loaded.masterVolume, 0.001f);
            Assert.AreEqual(0.44f, loaded.musicVolume, 0.001f);
            Assert.AreEqual(0.81f, loaded.sfxVolume, 0.001f);
            Assert.AreEqual(0.35f, loaded.ambientVolume, 0.001f);
            Assert.IsFalse(loaded.fullscreen);
            Assert.AreEqual(0, loaded.vSyncCount);
            Assert.AreEqual(0.55f, loaded.mouseSensitivity, 0.001f);
            Assert.IsTrue(loaded.invertY);
            Assert.AreEqual(1.15f, loaded.cameraDistanceScale, 0.001f);
            Assert.AreEqual(0.80f, loaded.cameraSmoothing, 0.001f);
            Assert.IsFalse(loaded.subtitlesEnabled);
            Assert.AreEqual(1.18f, loaded.uiScale, 0.001f);

            // Corrupt file falls back cleanly to defaults.
            File.WriteAllText(GameSettingsService.SettingsPath, "{INVALID_JSON");
            var fallback = GameSettingsService.Load();
            Assert.AreEqual(1.0f, fallback.masterVolume, 0.001f);
            Assert.IsTrue(fallback.subtitlesEnabled);
        }

        [Test]
        public void AudioChannelRouter_MaintainsIndependentChannelMultipliers()
        {
            AudioChannelRouter.SetChannelVolumes(master: 0.7f, music: 0.25f, sfx: 0.8f, ambient: 0.5f);
            Assert.AreEqual(0.7f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0.25f, AudioChannelRouter.GetChannelMultiplier(AudioChannel.Music), 0.001f);
            Assert.AreEqual(0.8f, AudioChannelRouter.GetChannelMultiplier(AudioChannel.SFX), 0.001f);
            Assert.AreEqual(0.5f, AudioChannelRouter.GetChannelMultiplier(AudioChannel.Ambient), 0.001f);
            AudioChannelRouter.SetChannelVolumes(1f, 0.75f, 0.9f, 0.85f);
        }

        [Test]
        public void InputRouter_ReturnsDynamicBindingLabelsWithoutEmptyStrings()
        {
            var go = new GameObject("InputRouterTest");
            var router = go.AddComponent<InputRouter>();
            router.InitializeForTests();
            try
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(router.GetBindingLabel("Possess", InputMode.Spirit)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(router.GetBindingLabel("Release", InputMode.Possessed)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(router.GetBindingLabel("Pause", InputMode.Spirit)));
                var all = router.GetAllControlBindings();
                Assert.GreaterOrEqual(all.Count, 10);
                foreach (var entry in all)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.BindingText), $"Empty binding for {entry.ActionMap}/{entry.ActionName}");
            }
            finally
            {
                router.DisposeForTests();
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RoomMetadataCatalog_ContainsAll14AlderHouseScenes()
        {
            string[] expected =
            {
                "R00_GrandLobby", "MaintenanceWing_VerticalSlice", "M02_ServicePassage", "M03_SumpPumpRoom",
                "O01_TestingBay", "O02_LostAndFoundVault", "L01_ResidentialHallway", "L02_Apartment204",
                "L03_HousekeepingSuite", "L04_Conservatory", "A01_CatalogHall", "A02_RestrictedVault",
                "A03_AtticOffice", "O03_FreightSortingLoft"
            };
            foreach (string s in expected)
            {
                Assert.IsTrue(RoomMetadataCatalog.TryGet(s, out RoomInfo info), $"Missing metadata for {s}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.RoomName));
                Assert.IsFalse(string.IsNullOrWhiteSpace(info.RegionName));
            }
        }
    }
}
