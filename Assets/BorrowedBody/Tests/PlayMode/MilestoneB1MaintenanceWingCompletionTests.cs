using System;
using System.Collections;
using System.IO;
using BorrowedBody.Core;
using BorrowedBody.Player;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneB1MaintenanceWingCompletionTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "BorrowedBody_B1_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            if (GameBootstrapper.Instance != null)
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);

            bool needsCleanup = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string n = SceneManager.GetSceneAt(i).name;
                if (n == "Bootstrap" || n == "R00_GrandLobby" || n == "MaintenanceWing_VerticalSlice" ||
                    n == "M02_ServicePassage" || n == "M03_SumpPumpRoom" || n == "O01_TestingBay" || n == "O02_LostAndFoundVault")
                {
                    needsCleanup = true;
                    break;
                }
            }

            if (needsCleanup)
            {
                Scene blank = SceneManager.CreateScene("B1Cleanup_" + Guid.NewGuid().ToString("N"));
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

            if (Directory.Exists(_tempSaveDir))
                Directory.Delete(_tempSaveDir, recursive: true);
        }

        private IEnumerator BootAndLoad(string sceneName, string spawnId)
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;

            GameBootstrapper boot = GameBootstrapper.Instance;
            Assert.IsNotNull(boot);
            boot.ConfigureForTests(_tempSaveDir, persistToDisk: true, autoLoad: false);
            yield return WaitForIdle(boot.SceneFlow);

            Assert.IsTrue(boot.SceneFlow.TryLoadWorldScene(sceneName, spawnId));
            yield return WaitForIdle(boot.SceneFlow);
            yield return null;
        }

        [UnityTest]
        public IEnumerator M02_ServicePassage_TurbineAndChuteStopper_PersistShortcut()
        {
            yield return BootAndLoad("M02_ServicePassage", "FromM01");
            Assert.AreEqual("M02_ServicePassage", SceneManager.GetActiveScene().name);

            var turbine = UnityEngine.Object.FindAnyObjectByType<WindTurbineSwitch>();
            var stopper = GameObject.Find("M02_ChuteStopper")?.GetComponent<SimpleBreakableStopper>();
            Assert.IsNotNull(turbine);
            Assert.IsNotNull(stopper);

            stopper.MarkCleared();
            yield return null;

            var progress = GameBootstrapper.Instance.Progress;
            Assert.IsTrue(progress.HasFlag(WorldProgressFlags.M02LaundryChuteOpened));
            Assert.IsTrue(progress.HasShortcut(WorldProgressFlags.ShortcutM02L03));
        }

        [UnityTest]
        public IEnumerator M03_SumpPumpRoom_ThreePipesDrainPit_UnlockEcho1_AndLightLobbyFloor1()
        {
            yield return BootAndLoad("M03_SumpPumpRoom", "FromM01");
            Assert.AreEqual("M03_SumpPumpRoom", SceneManager.GetActiveScene().name);

            var drain = GameObject.Find("M03_DrainController")?.GetComponent<DrainableWaterController>();
            var echo = GameObject.Find("M03_Echo1_Sump")?.GetComponent<MemoryEchoTrigger>();
            var waterHazard = GameObject.Find("M03_SumpWaterPlane")?.GetComponent<Collider>();
            Assert.IsNotNull(drain);
            Assert.IsNotNull(echo);
            Assert.IsNotNull(waterHazard);
            Assert.IsTrue(waterHazard.enabled);

            // Pipe 1: remove all 3 clogs
            for (int i = 0; i < 3; i++)
                GameObject.Find($"M03_Clog_{i}").transform.position = new Vector3(8.5f, 0.25f, i * 0.6f);

            // Pipe 2: slide brass float into PipeTroughSwitch
            GameObject.Find("M03_BrassFloat").transform.position = new Vector3(2.9f, 1.05f, 5.6f);

            // Pipe 3: roll OfficeChair onto prime treadle
            GameObject.Find("OfficeChair_M03").transform.position = new Vector3(-7.0f, 0.55f, 1.4f);

            // Wait for 3.0s drain
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!drain.IsDrained && Time.realtimeSinceStartup < deadline)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(drain.IsDrained, "Sump pit must finish draining after all 3 pipes complete.");
            Assert.IsFalse(waterHazard.enabled);
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.M03SumpDrained));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.ElevatorFloor1Powered));

            // Trigger Echo #1
            var spiritCol = UnityEngine.Object.FindAnyObjectByType<SpiritController>().GetComponent<Collider>();
            Assert.IsTrue(echo.TryTrigger(spiritCol));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasEcho(WorldProgressFlags.Echo1Sump));

            // Transition to R00_GrandLobby and confirm Floor 1 Elevator LED lights up!
            Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "FromMaintenance"));
            yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
            yield return null;

            var presenter = UnityEngine.Object.FindAnyObjectByType<LobbyProgressPresenter>();
            Assert.IsNotNull(presenter);
            Assert.IsTrue(presenter.IsFloor1PowerLit, "Lobby Elevator Floor 1 LED must illuminate once M03 drains.");
        }

        [UnityTest]
        public IEnumerator O01_TestingBay_BellRingsAndPersistsFlag()
        {
            yield return BootAndLoad("O01_TestingBay", "FromM01");
            Assert.AreEqual("O01_TestingBay", SceneManager.GetActiveScene().name);

            var bell = UnityEngine.Object.FindAnyObjectByType<PhysicsImpactBell>();
            Assert.IsNotNull(bell);
            bell.TriggerRing();
            yield return null;

            Assert.IsTrue(bell.IsRung);
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.O01BellRung));
        }

        [UnityTest]
        public IEnumerator O02_LostAndFoundVault_ThreeKeepsakesCompleteAndPersistFlag()
        {
            yield return BootAndLoad("O02_LostAndFoundVault", "FromLobby");
            Assert.AreEqual("O02_LostAndFoundVault", SceneManager.GetActiveScene().name);

            string[] nums = { "102", "204", "308" };
            foreach (string num in nums)
            {
                GameObject prop = GameObject.Find($"O02_Keepsake_{num}");
                GameObject cubby = GameObject.Find($"Cubby_{num}");
                Assert.IsNotNull(prop);
                Assert.IsNotNull(cubby);
                prop.transform.position = cubby.transform.position;
                var rb = prop.GetComponent<Rigidbody>();
                if (rb != null) rb.linearVelocity = Vector3.zero;
            }

            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.O02KeepsakesSorted));
        }

        private static IEnumerator WaitForIdle(SceneFlowManager flow)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (flow.IsLoading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(flow.IsLoading, "Scene load timed out.");
        }
    }
}
