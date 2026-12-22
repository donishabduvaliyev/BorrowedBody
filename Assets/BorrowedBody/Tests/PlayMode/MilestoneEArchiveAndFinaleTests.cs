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
    public sealed class MilestoneEArchiveAndFinaleTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            MagneticRegistry.Clear();
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "BorrowedBody_E_" + Guid.NewGuid().ToString("N"));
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
                if (n == "Bootstrap" || n == "R00_GrandLobby" || n == "L04_Conservatory" ||
                    n.StartsWith("A0") || n.StartsWith("O03"))
                {
                    needsCleanup = true;
                    break;
                }
            }

            if (needsCleanup)
            {
                Scene blank = SceneManager.CreateScene("ECleanup_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(blank);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    if (s.IsValid() && s.isLoaded && s != blank)
                    {
                        AsyncOperation op = SceneManager.UnloadSceneAsync(s);
                        if (op != null) yield return op;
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
        public IEnumerator A01_CatalogHall_UVReadersAndStepCartBridge_UnlockVaultPortal()
        {
            yield return BootAndLoad("A01_CatalogHall", "FromL04");
            var r1 = GameObject.Find("A01_Reader_1")?.GetComponent<UVLightSensor>();
            var r2 = GameObject.Find("A01_Reader_2")?.GetComponent<UVLightSensor>();
            var gate = GameObject.Find("A01_StepCartGate")?.GetComponent<PuzzleDoor>();
            var cart = GameObject.Find("A01_StepCart");
            var plate = GameObject.Find("A01_CatwalkBridgePlate")?.GetComponent<PressurePlate>();
            var portal = GameObject.Find("Portal_ToA02")?.GetComponent<ScenePortalTrigger>();
            Assert.IsNotNull(r1); Assert.IsNotNull(r2); Assert.IsNotNull(gate); Assert.IsNotNull(cart); Assert.IsNotNull(plate); Assert.IsNotNull(portal);
            Assert.IsFalse(portal.IsUnlocked);

            for (int i = 0; i < 45; i++)
            {
                r1.OnLightExposureTick(Time.fixedDeltaTime, 1f, Vector3.zero);
                r2.OnLightExposureTick(Time.fixedDeltaTime, 1f, Vector3.zero);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(gate.IsOpen);

            cart.transform.position = plate.transform.position;
            cart.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            for (int i = 0; i < 30; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(plate.IsPressed);
            Assert.IsTrue(portal.IsUnlocked);
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A01CatwalkBridged));
        }

        [UnityTest]
        public IEnumerator A02_RestrictedVault_PneumaticSlugAndBallast_UnfoldAtticStairs()
        {
            yield return BootAndLoad("A02_RestrictedVault", "FromA01");
            var slug = GameObject.Find("A02_PneumaticSlug");
            var intake = GameObject.Find("A02_PneumaticIntake");
            var plate = GameObject.Find("A02_BallastPlate")?.GetComponent<PressurePlate>();
            var launcher = GameObject.Find("A02_PneumaticLauncher")?.GetComponent<PneumaticTubeLauncher>();
            var portal = GameObject.Find("Portal_ToA03")?.GetComponent<ScenePortalTrigger>();
            Assert.IsNotNull(slug); Assert.IsNotNull(intake); Assert.IsNotNull(plate); Assert.IsNotNull(launcher); Assert.IsNotNull(portal);
            Assert.IsFalse(portal.IsUnlocked);

            slug.transform.position = intake.transform.position;
            for (int i = 0; i < 2; i++)
            {
                GameObject bw = GameObject.Find($"A02_Ballast_{i}");
                bw.transform.position = plate.transform.position + new Vector3((i - 0.5f) * 0.6f, 0f, 0f);
                bw.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            }

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!launcher.IsStairsUnfolded && Time.realtimeSinceStartup < deadline)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(launcher.IsStairsUnfolded);
            Assert.IsTrue(portal.IsUnlocked);
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A02AtticStairsUnfolded));
        }

        [UnityTest]
        public IEnumerator A03_AtticOffice_Echo4_FalseWall_TetherBreak_AndR00StreetExitEnding()
        {
            yield return BootAndLoad("A03_AtticOffice", "FromA02");
            var echo = GameObject.Find("A03_Echo4_Watch")?.GetComponent<MemoryEchoTrigger>();
            var uv = GameObject.Find("A03_FloorDragSensor")?.GetComponent<UVLightSensor>();
            var seq = GameObject.Find("A03_FalseWallSequence")?.GetComponent<AtticFalseWallSequence>();
            var ring = GameObject.Find("A03_LatchRing");
            var sock = GameObject.Find("A03_LatchSocket");
            var dive = GameObject.Find("A03_EndingDiveDirector")?.GetComponent<EndingDiveDirector>();
            var skylight = GameObject.Find("A03_SkylightGlass");
            var spiritCol = UnityEngine.Object.FindAnyObjectByType<SpiritController>().GetComponent<Collider>();

            Assert.IsTrue(echo.TryTrigger(spiritCol));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasEcho(WorldProgressFlags.Echo4Attic));
            Assert.AreEqual(PhysicsLayers.Walkable, skylight.layer);

            // Step 1: UV reveals drag marks
            for (int i = 0; i < 45; i++)
            {
                uv.OnLightExposureTick(Time.fixedDeltaTime, 1f, Vector3.zero);
                yield return new WaitForFixedUpdate();
            }

            // Step 2: Magnet pulls 3 framing pins
            var pinRails = new MagneticRailBody[3];
            for (int p = 1; p <= 3; p++)
            {
                var pinGo = GameObject.Find($"A03_Pin_{p}");
                Assert.IsNotNull(pinGo, $"Missing GameObject A03_Pin_{p} in scene '{SceneManager.GetActiveScene().name}'");
                pinRails[p - 1] = pinGo.GetComponent<MagneticRailBody>();
                Assert.IsNotNull(pinRails[p - 1], $"Missing MagneticRailBody on A03_Pin_{p}");
            }
            for (int i = 0; i < 90; i++)
            {
                for (int p = 0; p < 3; p++)
                    pinRails[p].ApplyMagneticForce(Vector3.back * 260f, true);
                yield return new WaitForFixedUpdate();
            }

            // Step 3: Vacuum delivers latch ring
            ring.transform.position = sock.transform.position;
            ring.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(seq.IsWallOpened, "UV + 3 Magnet pins + Vacuum latch ring must open A03 false wall.");
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A03FalseWallOpened));

            // Quiet realization -> Tether breaks -> Skylight becomes ThinBarrier
            dive.CompleteTetherBreakImmediate();
            Assert.IsTrue(dive.IsTetherBroken);
            Assert.AreEqual(PhysicsLayers.ThinBarrier, skylight.layer);

            // Dive straight into R00_GrandLobby -> front doors passable -> complete game!
            Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "FromAtticDive"));
            yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
            yield return null;

            var presenter = UnityEngine.Object.FindAnyObjectByType<LobbyProgressPresenter>();
            Assert.IsTrue(presenter.IsFrontEntrancePassable);
            var endExit = UnityEngine.Object.FindAnyObjectByType<EndingStreetExitTrigger>();
            var r00SpiritCol = UnityEngine.Object.FindAnyObjectByType<SpiritController>().GetComponent<Collider>();
            Assert.IsTrue(endExit.TryCompleteEnding(r00SpiritCol));
            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.GameCompleted));
        }

        [UnityTest]
        public IEnumerator O03_FreightSortingLoft_FragileUrnRespawnsOnBreak_AndPersistsOnDelivery()
        {
            yield return BootAndLoad("O03_FreightSortingLoft", "FromA01");
            var urn = GameObject.Find("O03_FragileUrn")?.GetComponent<FragileUrnProp>();
            var goal = GameObject.Find("O03_UrnGoalSocket");
            Assert.IsNotNull(urn); Assert.IsNotNull(goal);

            urn.ShatterAndRespawn();
            Assert.AreEqual(1, urn.ShatterCount);

            urn.transform.position = goal.transform.position;
            urn.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.O03UrnDelivered));
        }

        [UnityTest]
        public IEnumerator FullArchiveSpine_L04ToA01ToA02ToA03ToR00_MaintainsSingleActiveScene()
        {
            yield return BootAndLoad("L04_Conservatory", "FromL01Stairs");
            string[] hops = { "A01_CatalogHall", "A02_RestrictedVault", "A03_AtticOffice", "R00_GrandLobby" };
            string[] spawns = { "FromL04", "FromA01", "FromA02", "FromAtticDive" };
            for (int i = 0; i < hops.Length; i++)
            {
                Assert.IsTrue(GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene(hops[i], spawns[i]));
                yield return WaitForIdle(GameBootstrapper.Instance.SceneFlow);
                Assert.AreEqual(2, SceneManager.sceneCount);
                Assert.AreEqual(hops[i], SceneManager.GetActiveScene().name);
            }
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
