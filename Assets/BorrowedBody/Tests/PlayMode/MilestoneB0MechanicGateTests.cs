using System.Collections;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneB0MechanicGateTests
    {
        private GameObject _root;
        private FanConfig _fanConfig;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("B0TestRoot");

            _fanConfig = ScriptableObject.CreateInstance<FanConfig>();
            _fanConfig.baseWindForce = 85f;
            _fanConfig.maxWindForce = 110f;
            _fanConfig.windRange = 9f;
            _fanConfig.windHalfWidth = 1.5f;
            _fanConfig.windHalfHeight = 1.35f;
            _fanConfig.rpmRampUpRate = 10f;
            _fanConfig.rpmRampDownRate = 2f;

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 30f), PhysicsLayers.Walkable);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_fanConfig != null) Object.Destroy(_fanConfig);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, int layer, bool isTrigger = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (isTrigger)
                go.GetComponent<Collider>().isTrigger = true;
            return go;
        }

        private FanController CreateFan(Vector3 pos, bool braked)
        {
            var go = new GameObject("TestFan");
            go.layer = PhysicsLayers.Possessable;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.8f, 0.6f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var head = new GameObject("Head").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 0.72f, 0f);
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(head, false);
            nozzle.localPosition = new Vector3(0f, 0f, 0.32f);
            var fan = go.AddComponent<FanController>();
            fan.Configure(_fanConfig, head, null, nozzle);
            fan.SetBraked(braked);
            return fan;
        }

        [UnityTest]
        public IEnumerator ProtoP1_WindTurbine_ChargesFromBrakedFan_BlockedByWall_AndStaysRaisedWhenLatched()
        {
            var fan = CreateFan(new Vector3(0f, 0.05f, -2.0f), braked: true);

            var bridge = CreateBox("Bridge", new Vector3(-2f, -0.58f, 1.5f), new Vector3(2.4f, 0.16f, 4.0f), PhysicsLayers.Walkable);
            var turbineGo = CreateBox("Turbine", new Vector3(0f, 1.0f, 2.5f), new Vector3(1.8f, 1.8f, 0.5f), PhysicsLayers.Default);
            var turbine = turbineGo.AddComponent<WindTurbineSwitch>();
            turbine.Configure(0.6f, 12.0f, null, null, bridge.transform, new Vector3(0f, 0.58f, 0f), moveSpeed: 4.0f);

            // Solid wall between fan and turbine blocks wind completely.
            var wall = CreateBox("WindBlocker", new Vector3(0f, 1.0f, 0.5f), new Vector3(3.0f, 3.0f, 0.3f), PhysicsLayers.Walkable);
            fan.OnPossessed();
            fan.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);
            yield return WaitFixedSteps(35);

            Assert.AreEqual(0f, turbine.Charge, 0.01f, "Solid wall must block wind from charging turbine.");
            Assert.IsFalse(turbine.IsActivated);

            // Remove wall -> Fan charges turbine cleanly to activation.
            Object.Destroy(wall);
            yield return WaitFixedSteps(120);

            Assert.IsTrue(turbine.IsActivated, $"Turbine must activate under unoccluded braked Fan (charge={turbine.Charge:F2}).");
            Assert.Greater(bridge.transform.localPosition.y, -0.05f, "Linked bridge must rise when turbine activates.");

            // Release braked Fan at full RPM -> latches ON and keeps bridge raised continuously!
            fan.OnReleased();
            Assert.IsTrue(fan.IsWindLatched, "Braked Fan released at high RPM must latch wind ON.");
            yield return WaitFixedSteps(120);

            Assert.IsTrue(turbine.IsActivated, "Latched braked Fan must keep turbine activated indefinitely.");
            Assert.Greater(turbine.Charge, 0.9f);
        }

        [UnityTest]
        public IEnumerator ProtoP1_WindTurbine_RatchetDecayAndReset_RepeatsCleanlyAcrossThreeCycles()
        {
            // Bridge top surface: lowered at -0.58m, raised +0.58m => exactly flush with y = 0.00m deck!
            var bridge = CreateBox("Bridge", new Vector3(0f, -0.66f, 1.5f), new Vector3(2.4f, 0.16f, 4.0f), PhysicsLayers.Walkable);
            var turbineGo = CreateBox("Turbine", new Vector3(3f, 1.0f, 2.5f), new Vector3(1.8f, 1.8f, 0.5f), PhysicsLayers.Default);
            var turbine = turbineGo.AddComponent<WindTurbineSwitch>();
            turbine.Configure(0.4f, 12.0f, null, null, bridge.transform, new Vector3(0f, 0.58f, 0f), moveSpeed: 6.0f);

            for (int cycle = 0; cycle < 3; cycle++)
            {
                // Charge via direct wind tick
                for (int i = 0; i < 30; i++)
                {
                    turbine.OnWindExposureTick(Time.fixedDeltaTime, 1.0f, Vector3.forward, Vector3.zero);
                    yield return new WaitForFixedUpdate();
                }

                Assert.IsTrue(turbine.IsActivated, $"Cycle {cycle}: turbine should activate.");
                Assert.AreEqual(-0.08f, bridge.transform.localPosition.y, 0.02f, $"Cycle {cycle}: bridge should rise flush with y=0.");

                // Simulate Chair crossing during ratchet window (airflow stopped -> stays active!)
                var roller = CreateBox($"ChairProxy_{cycle}", new Vector3(0f, 0.35f, -0.2f), new Vector3(0.6f, 0.6f, 0.6f), PhysicsLayers.DynamicProp);
                roller.GetComponent<Collider>().sharedMaterial = new PhysicsMaterial("TestLowFriction")
                {
                    dynamicFriction = 0.05f,
                    staticFriction = 0.05f,
                    bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum
                };
                var rb = roller.AddComponent<Rigidbody>();
                rb.mass = 14f;
                rb.linearVelocity = new Vector3(0f, 0f, 6.5f);
                yield return WaitFixedSteps(55);

                Assert.IsTrue(turbine.IsActivated, $"Cycle {cycle}: ratchet must stay active during crossing.");
                Assert.Greater(roller.transform.position.z, 3.0f, $"Cycle {cycle}: chair proxy must cross raised bridge.");
                Object.Destroy(roller);

                // Reset cleanly for next cycle
                turbine.ResetToInitialState(forceResetSolved: true);
                Assert.IsFalse(turbine.IsActivated);
                Assert.AreEqual(0f, turbine.Charge, 0.001f);
                Assert.AreEqual(-0.66f, bridge.transform.localPosition.y, 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator ClogSocket_ClearsOnlyAfterAllThreeDebrisRemoved_AndPreservesSolvedOnUnsolvedReset()
        {
            var socketGo = CreateBox("IntakeGrate", new Vector3(0f, 0.5f, 0f), Vector3.one * 0.4f, PhysicsLayers.Default, isTrigger: true);
            var clogs = new ResettableProp[3];
            for (int i = 0; i < 3; i++)
            {
                var c = CreateBox($"Clog_{i}", new Vector3((i - 1) * 0.35f, 0.5f, 0f), Vector3.one * 0.25f, PhysicsLayers.DynamicProp);
                clogs[i] = c.AddComponent<ResettableProp>();
                clogs[i].Configure($"clog_{i}", keyItem: false);
            }

            var socket = socketGo.AddComponent<ClogSocket>();
            socket.Configure(clogs, radius: 1.25f);
            yield return WaitFixedSteps(5);
            Assert.IsFalse(socket.IsCleared);
            Assert.AreEqual(3, socket.RemainingClogCount);

            // Pull out 2 clogs -> still blocked
            clogs[0].transform.position = new Vector3(3f, 0.5f, 0f);
            clogs[1].transform.position = new Vector3(-3f, 0.5f, 0f);
            yield return WaitFixedSteps(5);
            Assert.IsFalse(socket.IsCleared);
            Assert.AreEqual(1, socket.RemainingClogCount);

            // Pull out 3rd clog -> cleared!
            clogs[2].transform.position = new Vector3(0f, 0.5f, 3f);
            yield return WaitFixedSteps(5);
            Assert.IsTrue(socket.IsCleared);
            Assert.AreEqual(0, socket.RemainingClogCount);

            socket.ResetToInitialState(forceResetSolved: false);
            Assert.IsTrue(socket.IsCleared, "Unsolved-only reset must preserve cleared intake.");
        }

        [UnityTest]
        public IEnumerator PipeTroughSwitch_AndDrainableWaterController_DrainsWaterAndDisablesHazard()
        {
            var clogSocketGo = CreateBox("ClogSocket", new Vector3(-4f, 0.5f, 0f), Vector3.one * 0.4f, PhysicsLayers.Default, isTrigger: true);
            var clog = CreateBox("Clog", new Vector3(-4f, 0.5f, 0f), Vector3.one * 0.2f, PhysicsLayers.DynamicProp).AddComponent<ResettableProp>();
            clog.Configure("clog_0", false);
            var clogSocket = clogSocketGo.AddComponent<ClogSocket>();
            clogSocket.Configure(new[] { clog }, 1.0f);

            var troughGo = CreateBox("TroughSwitch", new Vector3(0f, 0.5f, 0f), Vector3.one * 1.2f, PhysicsLayers.Default, isTrigger: true);
            var trough = troughGo.AddComponent<PipeTroughSwitch>();
            trough.Configure("brass_float", null, Vector3.zero);

            var treadleGo = CreateBox("PrimeTreadle", new Vector3(4f, 0.5f, 0f), Vector3.one * 2.0f, PhysicsLayers.Default, isTrigger: true);
            var treadle = treadleGo.AddComponent<PressurePlate>();
            treadle.Configure(10f, 0.1f, null, null, latch: false, powerGated: false);

            var waterSurface = CreateBox("WaterPlane", new Vector3(0f, 0f, 5f), new Vector3(6f, 0.1f, 6f), PhysicsLayers.Default, isTrigger: true);
            var waterHazard = waterSurface.GetComponent<Collider>();

            var drainGo = new GameObject("DrainController");
            drainGo.transform.SetParent(_root.transform, false);
            var drain = drainGo.AddComponent<DrainableWaterController>();
            drain.Configure(clogSocket, trough, treadle, waterSurface.transform, waterHazard, depth: 1.8f, duration: 0.3f, progressFlag: "");

            // Satisfy 1: pull clog
            clog.transform.position = new Vector3(-8f, 0.5f, 0f);
            // Satisfy 2: brass float enters trough switch
            var floatProp = CreateBox("BrassFloat", new Vector3(0f, 0.5f, 0f), Vector3.one * 0.3f, PhysicsLayers.DynamicProp);
            floatProp.AddComponent<Rigidbody>().useGravity = false;
            floatProp.AddComponent<ResettableProp>().Configure("brass_float", false);
            yield return WaitFixedSteps(15);
            Assert.IsFalse(drain.IsDraining, "Must wait until all 3 pipes are satisfied.");

            // Satisfy 3: heavy weight on treadle
            var weight = CreateBox("Weight", new Vector3(4f, 0.5f, 0f), Vector3.one * 0.5f, PhysicsLayers.DynamicProp);
            weight.AddComponent<Rigidbody>().mass = 12f;
            yield return WaitFixedSteps(45);

            Assert.IsTrue(drain.IsDrained, "Water must fully drain once all 3 pipes are satisfied.");
            Assert.AreEqual(-1.8f, waterSurface.transform.localPosition.y, 0.05f);
            Assert.IsFalse(waterHazard.enabled, "Water hazard collider must disable after draining.");

            // Unsolved-only reset must NOT re-flood drained pit
            drain.ResetToInitialState(forceResetSolved: false);
            Assert.IsTrue(drain.IsDrained);
            Assert.IsFalse(waterHazard.enabled);
        }

        [UnityTest]
        public IEnumerator MemoryEchoTrigger_RequiresDrainedGate_PlaysNonBlocking_AndFiresEvent()
        {
            var drainGo = new GameObject("DrainGate");
            drainGo.transform.SetParent(_root.transform, false);
            var waterSurface = CreateBox("Water", new Vector3(0f, 0f, 0f), Vector3.one, PhysicsLayers.Default, isTrigger: true);
            var clogGo = CreateBox("ClogS", new Vector3(5f, 0f, 0f), Vector3.one * 0.5f, PhysicsLayers.Default, isTrigger: true);
            var clog = CreateBox("ClogItem", new Vector3(5f, 0f, 0f), Vector3.one * 0.2f, PhysicsLayers.DynamicProp).AddComponent<ResettableProp>();
            clog.Configure("c", false);
            var cs = clogGo.AddComponent<ClogSocket>();
            cs.Configure(new[] { clog }, 1.0f);
            var drain = drainGo.AddComponent<DrainableWaterController>();
            drain.Configure(cs, null, null, waterSurface.transform, waterSurface.GetComponent<Collider>(), 1.0f, 0.1f, "");

            var echoGo = CreateBox("EchoAnchor", new Vector3(0f, 1f, 0f), Vector3.one * 2f, PhysicsLayers.Default, isTrigger: true);
            var echo = echoGo.AddComponent<MemoryEchoTrigger>();
            echo.Configure("echo_test", "Echo #1", duration: 0.25f, replay: false, drainedGate: drain);

            var spiritGo = new GameObject("FakeSpirit");
            spiritGo.transform.SetParent(_root.transform, false);
            var spiritCol = spiritGo.AddComponent<CapsuleCollider>();
            spiritGo.AddComponent<Rigidbody>().isKinematic = true;
            spiritGo.AddComponent<SpiritBreadcrumbTracker>();
            spiritGo.AddComponent<SpiritController>();

            string firedId = null;
            bool completed = false;
            echo.EchoTriggered += id => firedId = id;
            echo.EchoCompleted += _ => completed = true;

            // Blocked until water drains
            Assert.IsFalse(echo.TryTrigger(spiritCol));
            Assert.IsNull(firedId);

            // Drain water
            clog.transform.position = new Vector3(12f, 0f, 0f);
            yield return WaitFixedSteps(25);
            Assert.IsTrue(drain.IsDrained);

            // Now Echo triggers cleanly, plays, completes, and blocks replay when allowReplay=false
            Assert.IsTrue(echo.TryTrigger(spiritCol));
            Assert.AreEqual("echo_test", firedId);
            Assert.IsTrue(echo.IsPlaying);

            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(completed);
            Assert.IsFalse(echo.IsPlaying);
            Assert.IsFalse(echo.TryTrigger(spiritCol));
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
