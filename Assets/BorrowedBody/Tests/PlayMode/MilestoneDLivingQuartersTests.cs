using System;
using System.Collections;
using System.IO;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneDLivingQuartersTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            MagneticRegistry.Clear();
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "BorrowedBody_D_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            MagneticRegistry.Clear();
            if (GameBootstrapper.Instance != null)
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);

            bool needsCleanup = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string n = SceneManager.GetSceneAt(i).name;
                if (n == "Bootstrap" || n == "R00_GrandLobby" || n.StartsWith("L0") || n.StartsWith("M0"))
                {
                    needsCleanup = true;
                    break;
                }
            }

            if (needsCleanup)
            {
                Scene blank = SceneManager.CreateScene("DCleanup_" + Guid.NewGuid().ToString("N"));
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
        public IEnumerator R00_ElevatorPortal_BlockedUntilM03PowersFloor1_ThenTransitionsToL01()
        {
            yield return BootAndLoad("R00_GrandLobby", "Lobby_Awakening");
            var portal = GameObject.Find("Portal_ToLivingQuarters")?.GetComponent<ScenePortalTrigger>();
            Assert.IsNotNull(portal);
            Assert.IsFalse(portal.IsUnlocked, "Floor 1 Elevator portal must stay locked until M03 completes.");

            GameBootstrapper.Instance.Progress.SetFlag(WorldProgressFlags.ElevatorFloor1Powered);
            Assert.IsTrue(portal.IsUnlocked);

            Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("L01_ResidentialHallway", "FromLobby"));
            yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
            Assert.AreEqual("L01_ResidentialHallway", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator L02_Apartment204_MagnetOpensBoltAndCabinet_UnbarsStudy_AndUnlocksEcho2()
        {
            yield return BootAndLoad("L02_Apartment204", "FromL01");
            var bolt = GameObject.Find("L02_DeadboltRail")?.GetComponent<MagneticRailBody>();
            var cab = GameObject.Find("L02_FilingCabinetRail")?.GetComponent<MagneticRailBody>();
            var door = GameObject.Find("L02_StudyDoorController")?.GetComponent<DualRailDoorController>();
            var echo = GameObject.Find("L02_Echo2_Apt204")?.GetComponent<MemoryEchoTrigger>();
            Assert.IsNotNull(bolt); Assert.IsNotNull(cab); Assert.IsNotNull(door); Assert.IsNotNull(echo);
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(echo.IsUnlocked);

            for (int i = 0; i < 120; i++)
            {
                bolt.ApplyMagneticForce(Vector3.forward * 300f, true);
                cab.ApplyMagneticForce(Vector3.forward * 400f, true);
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(bolt.IsAtTargetEnd, "Deadbolt rail must reach unlocked end.");
            Assert.IsTrue(cab.IsAtTargetEnd, "Filing cabinet rail must roll clear of door arc.");
            Assert.IsTrue(door.IsOpen, "Study door must open once both rails clear.");
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.L02StudyUnbarred));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.Floor2StairsUnlocked));

            var spiritCol = UnityEngine.Object.FindAnyObjectByType<SpiritController>().GetComponent<Collider>();
            Assert.IsTrue(echo.TryTrigger(spiritCol));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasEcho(WorldProgressFlags.Echo2Apt204));
        }

        [UnityTest]
        public IEnumerator L03_HousekeepingSuite_45KgDumbwaiterLoad_ActivatesShortcutFlags()
        {
            yield return BootAndLoad("L03_HousekeepingSuite", "FromL01");
            var plate = GameObject.Find("L03_DumbwaiterScale")?.GetComponent<PressurePlate>();
            var portal = GameObject.Find("Portal_ToL04_Dumbwaiter")?.GetComponent<ScenePortalTrigger>();
            Assert.IsNotNull(plate); Assert.IsNotNull(portal);
            Assert.IsFalse(portal.IsUnlocked);

            for (int i = 0; i < 3; i++)
            {
                GameObject w = GameObject.Find($"L03_IronWeight_{i}");
                Assert.IsNotNull(w);
                w.transform.position = plate.transform.position + new Vector3((i - 1) * 0.45f, -0.1f, 0f);
                var rb = w.GetComponent<Rigidbody>();
                if (rb != null) rb.linearVelocity = Vector3.zero;
            }

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(plate.IsPressed, "54 kg across 3 iron weights must latch 45 kg dumbwaiter scale.");
            Assert.IsTrue(portal.IsUnlocked);
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.L03DumbwaiterActivated));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasShortcut(WorldProgressFlags.ShortcutL03L04));
        }

        [UnityTest]
        public IEnumerator L03_HousekeepingSuite_RealTrolleyDriveUpRamp_LatchesDumbwaiterScale()
        {
            yield return BootAndLoad("L03_HousekeepingSuite", "FromM02Chute");
            var trolley = GameObject.Find("UtilityTrolley_L03")?.GetComponent<TrolleyController>();
            var plate = GameObject.Find("L03_DumbwaiterScale")?.GetComponent<PressurePlate>();
            var portal = GameObject.Find("Portal_ToL04_Dumbwaiter")?.GetComponent<ScenePortalTrigger>();
            Assert.IsNotNull(trolley);
            Assert.IsNotNull(plate);
            Assert.IsNotNull(portal);
            Assert.IsFalse(portal.IsUnlocked);

            // Allow pre-loaded 18 kg weights to settle onto UtilityTrolley_L03's tray.
            for (int i = 0; i < 25; i++)
                yield return new WaitForFixedUpdate();

            trolley.OnPossessed();
            int maxSteps = 220;
            for (int i = 0; i < maxSteps && !plate.IsPressed; i++)
            {
                trolley.HandleMove(Vector2.up, Vector3.forward, Vector3.right);
                yield return new WaitForFixedUpdate();
            }
            trolley.HandleMove(Vector2.zero, Vector3.forward, Vector3.right);

            Assert.IsTrue(plate.IsPressed,
                $"UtilityTrolley_L03 must climb L03_LoadingRamp and latch 45 kg dumbwaiter scale (pos={trolley.transform.position}, cargoMass={trolley.TotalCargoMass}, plateMass={plate.TotalMass}).");
            Assert.IsTrue(portal.IsUnlocked, "Portal_ToL04_Dumbwaiter must unlock after driving trolley onto scale.");
        }

        [UnityTest]
        public IEnumerator L04_Conservatory_LouversAndMirrorAlignSunlight_UnlocksEcho3AndShortcuts()
        {
            yield return BootAndLoad("L04_Conservatory", "FromL01Stairs");
            var lr1 = GameObject.Find("L04_Louver_1")?.GetComponent<MagneticRailBody>();
            var lr2 = GameObject.Find("L04_Louver_2")?.GetComponent<MagneticRailBody>();
            var mirror = GameObject.Find("L04_MirrorPedestal")?.GetComponent<MirrorPedestal>();
            var receptor = GameObject.Find("L04_ThermalReceptor")?.transform;
            var sky = GameObject.Find("L04_SkylightOrigin")?.transform;
            var reflector = GameObject.Find("L04_SunlightReflector")?.GetComponent<SunlightBeamReflector>();
            var echo = GameObject.Find("L04_Echo3_Conservatory")?.GetComponent<MemoryEchoTrigger>();
            Assert.IsNotNull(lr1); Assert.IsNotNull(lr2); Assert.IsNotNull(mirror); Assert.IsNotNull(reflector); Assert.IsNotNull(echo);

            // Aim mirror face along exact bisector of incoming skylight ray & receptor vector
            Vector3 toSky = (sky.position - mirror.MirrorCenter).normalized;
            Vector3 toRec = (receptor.position - mirror.MirrorCenter).normalized;
            mirror.transform.Find("MirrorFace").forward = (toSky + toRec).normalized;

            for (int i = 0; i < 120; i++)
            {
                lr1.ApplyMagneticForce(Vector3.down * 350f, true);
                lr2.ApplyMagneticForce(Vector3.down * 350f, true);
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(lr1.IsAtTargetEnd && lr2.IsAtTargetEnd);
            Assert.IsTrue(reflector.IsAligned, "Reflected daylight must lock conservatory thermal receptor.");
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.L04ConservatoryAligned));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.ArchiveFloor3Unlocked));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasShortcut(WorldProgressFlags.ShortcutL04R00));

            var spiritCol = UnityEngine.Object.FindAnyObjectByType<SpiritController>().GetComponent<Collider>();
            Assert.IsTrue(echo.TryTrigger(spiritCol));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasEcho(WorldProgressFlags.Echo3Conservatory));
        }

        [UnityTest]
        public IEnumerator LivingQuarters_M02ToL03ToL04_BypassLoop_MaintainsSingleActiveScene()
        {
            yield return BootAndLoad("M02_ServicePassage", "FromM01");
            Assert.AreEqual(2, SceneManager.sceneCount);

            Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("L03_HousekeepingSuite", "FromM02Chute"));
            yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.AreEqual("L03_HousekeepingSuite", SceneManager.GetActiveScene().name);

            Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("L04_Conservatory", "FromL03Dumbwaiter"));
            yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.AreEqual("L04_Conservatory", SceneManager.GetActiveScene().name);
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
