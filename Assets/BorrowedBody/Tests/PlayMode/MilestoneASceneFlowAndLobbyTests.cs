using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using BorrowedBody.Core;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneASceneFlowAndLobbyTests
    {
        private GameObject _root;
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            _root = new GameObject("MilestoneATestRoot");
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "BorrowedBody_PM_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
        }

        private void CleanupIfBootstrapperLoaded()
        {
            if (GameBootstrapper.Instance != null)
            {
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);
            }
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            CleanupIfBootstrapperLoaded();

            // If RoundTrip loaded Bootstrap/R00/M01, restore a clean empty scene so subsequent
            // PlayMode test fixtures (Phase1–4, MaintenanceWing) run completely isolated.
            bool needsCleanup = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.name == "Bootstrap" || s.name == "R00_GrandLobby" || s.name == "MaintenanceWing_VerticalSlice")
                {
                    needsCleanup = true;
                    break;
                }
            }

            if (needsCleanup)
            {
                Scene blank = SceneManager.CreateScene("MilestoneACleanup_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(blank);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    if (s.IsValid() && s.isLoaded && s != blank)
                    {
                        AsyncOperation op = SceneManager.UnloadSceneAsync(s);
                        if (op != null)
                            yield return op;
                    }
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            CleanupIfBootstrapperLoaded();

            if (_root != null)
                UnityEngine.Object.Destroy(_root);

            if (Directory.Exists(_tempSaveDir))
                Directory.Delete(_tempSaveDir, recursive: true);
        }

        [UnityTest]
        public IEnumerator R00_Stopper_BlocksPortalUntilPhysicalBodyClearsIt_AndResetsOnlyWhenUnsolved()
        {
            var doorPivot = new GameObject("DoorPivot").transform;
            doorPivot.SetParent(_root.transform, false);
            var doorLeaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorLeaf.transform.SetParent(doorPivot, false);
            var doorCol = doorLeaf.GetComponent<Collider>();

            var stopperGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stopperGo.layer = PhysicsLayers.DynamicProp;
            stopperGo.transform.SetParent(_root.transform, false);
            stopperGo.transform.position = new Vector3(0f, 0.25f, 0f);
            var rb = stopperGo.AddComponent<Rigidbody>();
            rb.useGravity = false;
            var stopper = stopperGo.AddComponent<SimpleBreakableStopper>();
            stopper.Configure("test_stopper", doorPivot, new Vector3(0f, 90f, 0f), distanceThreshold: 0.65f, impulseThreshold: 8f, blockingCollider: doorCol);

            var portalGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            portalGo.transform.SetParent(_root.transform, false);
            portalGo.GetComponent<Collider>().isTrigger = true;
            var portal = portalGo.AddComponent<ScenePortalTrigger>();
            portal.Configure("MaintenanceWing_VerticalSlice", "FromLobby", null, stopper, graceSeconds: 0f);

            Assert.IsFalse(stopper.IsCleared);
            Assert.IsFalse(portal.IsUnlocked);
            Assert.IsTrue(doorCol.enabled);

            // Displacement >= 0.65m clears stopper and opens door.
            stopperGo.transform.position = new Vector3(0f, 0.25f, -0.95f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(stopper.IsCleared);
            Assert.IsTrue(portal.IsUnlocked);
            Assert.IsFalse(doorCol.enabled);

            // Unsolved-only reset must preserve cleared stopper.
            stopper.ResetToInitialState(forceResetSolved: false);
            Assert.IsTrue(stopper.IsCleared);
            Assert.IsFalse(doorCol.enabled);

            // Force reset restores initial position & locks portal again.
            stopper.ResetToInitialState(forceResetSolved: true);
            Assert.IsFalse(stopper.IsCleared);
            Assert.IsFalse(portal.IsUnlocked);
            Assert.IsTrue(doorCol.enabled);
        }

        [UnityTest]
        public IEnumerator SceneFlow_InvalidTargetScene_KeepsCurrentSceneActive_AndResetsLoadingFlag()
        {
            var flowGo = new GameObject("SceneFlowTest");
            flowGo.transform.SetParent(_root.transform, false);
            var flow = flowGo.AddComponent<SceneFlowManager>();

            string blockedReason = null;
            flow.WorldSceneTransitionBlocked += (_, reason) => blockedReason = reason;

            Scene activeBefore = SceneManager.GetActiveScene();
            LogAssert.Expect(LogType.Warning, new Regex("cannot be loaded"));

            bool accepted = flow.TryLoadWorldScene("NonExistent_Scene_XYZ", "Spawn_A");
            yield return null;

            Assert.IsFalse(accepted);
            Assert.IsFalse(flow.IsLoading);
            Assert.IsNotNull(blockedReason);
            Assert.AreEqual(activeBefore.name, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ScenePortalTrigger_IgnoresDuplicateTrigger_AndRespectsSpawnGraceCooldown()
        {
            var spiritGo = new GameObject("FakeSpirit");
            spiritGo.transform.SetParent(_root.transform, false);
            var spiritCol = spiritGo.AddComponent<CapsuleCollider>();
            spiritGo.AddComponent<Rigidbody>().isKinematic = true;
            spiritGo.AddComponent<SpiritBreadcrumbTracker>();
            spiritGo.AddComponent<SpiritController>();

            var portalGo = new GameObject("TestPortal");
            portalGo.transform.SetParent(_root.transform, false);
            portalGo.AddComponent<BoxCollider>().isTrigger = true;
            var portal = portalGo.AddComponent<ScenePortalTrigger>();
            portal.Configure("MaintenanceWing_VerticalSlice", "FromLobby", null, null, graceSeconds: 0.25f, saveOnTransition: false);

            // During grace window, activation must be rejected.
            Assert.IsFalse(portal.IsArmed);
            Assert.IsFalse(portal.TryActivate(spiritCol));

            yield return new WaitForSecondsRealtime(0.32f);
            Assert.IsTrue(portal.IsArmed);

            // Without a SceneFlowManager available, activation returns false without locking portal.
            if (GameBootstrapper.Instance == null)
                Assert.IsFalse(portal.TryActivate(spiritCol));
        }

        [UnityTest]
        public IEnumerator RoundTrip_Bootstrap_R00ToM01ToR00_PreservesSingleActiveScene_AndProgressPersistence()
        {
            // Load Bootstrap cleanly.
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;

            GameBootstrapper boot = GameBootstrapper.Instance;
            Assert.IsNotNull(boot, "Bootstrap scene must provide GameBootstrapper.");
            boot.ConfigureForTests(_tempSaveDir, persistToDisk: true, autoLoad: false);

            // Wait for any auto-loaded world scene OR load R00_GrandLobby explicitly.
            float waitEnd = Time.realtimeSinceStartup + 5f;
            while (boot.SceneFlow.IsLoading && Time.realtimeSinceStartup < waitEnd)
                yield return null;

            if (boot.SceneFlow.ActiveWorldSceneName != "R00_GrandLobby")
            {
                Assert.IsTrue(boot.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "Lobby_Awakening"));
                yield return WaitForSceneLoad(boot.SceneFlow);
            }

            Assert.AreEqual(2, SceneManager.sceneCount, "Must maintain Bootstrap + exactly 1 world scene.");
            Assert.AreEqual("R00_GrandLobby", SceneManager.GetActiveScene().name);

            // Wait 1 frame for SceneEntrySpawnApplier.
            yield return null;

            SpiritController spirit = UnityEngine.Object.FindAnyObjectByType<SpiritController>();
            SceneSpawnPoint awakeSpawn = FindSpawn("Lobby_Awakening");
            Assert.IsNotNull(spirit);
            Assert.IsNotNull(awakeSpawn);
            Assert.Less(Vector3.Distance(spirit.transform.position, awakeSpawn.SpawnPosition), 0.75f);

            // Clear basement stopper & verify flag persists to disk.
            SimpleBreakableStopper stopper = UnityEngine.Object.FindAnyObjectByType<SimpleBreakableStopper>();
            Assert.IsNotNull(stopper);
            stopper.MarkCleared();
            Assert.IsTrue(boot.Progress.HasFlag(WorldProgressFlags.R00BasementDoorBreached));

            // Possess OfficeChair_Lobby RIGHT BEFORE scene transition to test safe unload teardown!
            PossessionManager pm = UnityEngine.Object.FindAnyObjectByType<PossessionManager>();
            PossessableObject chair = GameObject.Find("OfficeChair_Lobby")?.GetComponent<PossessableObject>();
            Assert.IsNotNull(pm);
            Assert.IsNotNull(chair);
            Assert.IsTrue(pm.TryPossess(chair));
            yield return new WaitForSeconds(0.10f); // Transition mid-flight!

            // Transition R00 -> M01 mid-possession transition!
            Assert.IsTrue(boot.SceneFlow.TryLoadWorldScene("MaintenanceWing_VerticalSlice", "FromLobby"));
            yield return WaitForSceneLoad(boot.SceneFlow);
            yield return null;

            Assert.AreEqual(2, SceneManager.sceneCount, "Must remain Bootstrap + 1 world scene after transition.");
            Assert.AreEqual("MaintenanceWing_VerticalSlice", SceneManager.GetActiveScene().name);
            Assert.IsTrue(boot.Progress.HasVisitedScene("MaintenanceWing_VerticalSlice"));

            SpiritController m01Spirit = UnityEngine.Object.FindAnyObjectByType<SpiritController>();
            SceneSpawnPoint fromLobby = FindSpawn("FromLobby");
            Assert.IsNotNull(m01Spirit);
            Assert.IsNotNull(fromLobby);
            Assert.Less(Vector3.Distance(m01Spirit.transform.position, fromLobby.SpawnPosition), 0.75f);

            // Simulate M01 power restoration + save.
            boot.Progress.SetFlag(WorldProgressFlags.M01MainPowerRestored);
            boot.Progress.SetFlag(WorldProgressFlags.M01Completed);
            Assert.IsTrue(boot.SaveProgress());

            // Verify disk reload recovers all state accurately.
            SaveLoadResult diskLoad = boot.SaveService.Load(boot.SaveSlotName);
            Assert.AreEqual(SaveLoadStatus.Success, diskLoad.Status);
            CollectionAssert.Contains(diskLoad.Data.completedFlags, WorldProgressFlags.R00BasementDoorBreached);
            CollectionAssert.Contains(diskLoad.Data.completedFlags, WorldProgressFlags.M01MainPowerRestored);

            // Return M01 -> R00 (FromMaintenance) and confirm Hub state reflects progress.
            Assert.IsTrue(boot.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "FromMaintenance"));
            yield return WaitForSceneLoad(boot.SceneFlow);
            yield return null;

            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.AreEqual("R00_GrandLobby", SceneManager.GetActiveScene().name);

            SpiritController returnSpirit = UnityEngine.Object.FindAnyObjectByType<SpiritController>();
            SceneSpawnPoint fromMaint = FindSpawn("FromMaintenance");
            Assert.Less(Vector3.Distance(returnSpirit.transform.position, fromMaint.SpawnPosition), 0.75f);

            SimpleBreakableStopper restoredStopper = UnityEngine.Object.FindAnyObjectByType<SimpleBreakableStopper>();
            LobbyProgressPresenter presenter = UnityEngine.Object.FindAnyObjectByType<LobbyProgressPresenter>();
            Assert.IsTrue(restoredStopper.IsCleared, "Breached basement door must persist across revisit.");
            Assert.IsTrue(presenter.IsBasementPowerLit, "Elevator Floor B LED must reflect restored M01 power.");
        }

        private static IEnumerator WaitForSceneLoad(SceneFlowManager flow)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (flow.IsLoading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(flow.IsLoading, "Scene load timed out.");
        }

        private static SceneSpawnPoint FindSpawn(string id)
        {
            SceneSpawnPoint[] points = UnityEngine.Object.FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Exclude);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].SpawnId == id)
                    return points[i];
            }
            return null;
        }
    }
}
