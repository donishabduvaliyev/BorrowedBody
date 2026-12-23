using System;
using System.Collections;
using System.IO;
using BorrowedBody.Core;
using BorrowedBody.Puzzles;
using BorrowedBody.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase3M01ElectricalChainTests
    {
        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            PuzzleFeedbackBus.ClearLast();
            UIManager.ResetIntroHistoryForTests();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameBootstrapper.Instance != null)
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);

            Scene blank = SceneManager.CreateScene("P3Cleanup_" + Guid.NewGuid().ToString("N"));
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

        [UnityTest]
        public IEnumerator M01_ElectricalChain_EndToEnd_DebrisCouplerRelaysFuseAndDirectBulkhead()
        {
            yield return SceneManager.LoadSceneAsync("MaintenanceWing_VerticalSlice", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var power = UnityEngine.Object.FindAnyObjectByType<MaintenancePowerController>();
            var debris = GameObject.Find("JunctionDebrisSocket")?.GetComponent<ClogSocket>();
            var cableSocket = GameObject.Find("CableJunctionSocket")?.GetComponent<KeySocket>();
            var coupler = GameObject.Find("PowerCableCoupler")?.GetComponent<CableCouplerProp>();
            var relayA = GameObject.Find("CircuitRelay_A")?.GetComponent<CircuitRelaySwitch>();
            var relayB = GameObject.Find("CircuitRelay_B")?.GetComponent<CircuitRelaySwitch>();
            var relayC = GameObject.Find("CircuitRelay_C")?.GetComponent<CircuitRelaySwitch>();
            var boilerGate = GameObject.Find("BoilerBayGate")?.GetComponent<PuzzleDoor>();
            var breaker = GameObject.Find("KeySocket_MainBreaker")?.GetComponent<KeySocket>();
            var fuse = GameObject.Find("MainFuseCartridge");
            var bulkhead = GameObject.Find("NorthBulkheadDoor")?.GetComponent<PuzzleDoor>();
            var objSource = UnityEngine.Object.FindAnyObjectByType<M01RoomObjectiveSource>();

            Assert.IsNotNull(power);
            Assert.IsNotNull(debris);
            Assert.IsNotNull(cableSocket);
            Assert.IsNotNull(coupler);
            Assert.AreEqual(8, coupler.PointCount, "CableCouplerProp must render an 8-point catenary LineRenderer.");
            Assert.IsNotNull(relayA);
            Assert.IsNotNull(relayB);
            Assert.IsNotNull(relayC);
            Assert.IsNotNull(boilerGate);
            Assert.IsNotNull(breaker);
            Assert.IsNotNull(fuse);
            Assert.IsNotNull(bulkhead);
            Assert.IsNull(GameObject.Find("HydraulicServiceScale"), "Arbitrary floor pressure plate must be removed from M01.");

            // Initial dead workshop state
            Assert.IsFalse(power.IsDebrisCleared);
            Assert.IsFalse(power.IsSupplyRestored);
            Assert.IsFalse(power.IsBoilerBayPowered);
            Assert.IsFalse(power.IsMainPowerRestored);
            Assert.IsFalse(boilerGate.IsOpen);
            Assert.IsFalse(bulkhead.IsOpen);
            StringAssert.Contains("debris", objSource.EvaluateObjective().CurrentStep.ToLowerInvariant());

            // Unpowered relay rejects activation before supply is restored
            var dummyActor = new GameObject("ChairActor");
            dummyActor.layer = PhysicsLayers.Possessable;
            try
            {
                Assert.IsFalse(relayB.TryActivate(dummyActor));
                Assert.AreEqual(PuzzleFeedbackKind.Blocked, PuzzleFeedbackBus.LastEvent.Kind);

                // Cable coupler cannot seat while debris blocks the junction
                Vector3 couplerStart = coupler.transform.position;
                coupler.transform.position = cableSocket.transform.position;
                yield return WaitFixed(10);
                Assert.IsFalse(cableSocket.IsUnlocked, "CableJunctionSocket must reject coupler while debris remains.");
                Assert.IsFalse(power.IsSupplyRestored);
                coupler.transform.position = couplerStart;
                coupler.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                yield return WaitFixed(2);

                // Stage 1: Clear all 4 debris chunks
                for (int i = 0; i < 4; i++)
                    GameObject.Find($"JunctionDebris_{i}").transform.position = new Vector3(-6.0f, 0.25f, 3.0f + i * 0.5f);
                yield return WaitFixed(15);
                Assert.IsTrue(debris.IsCleared);
                Assert.IsTrue(power.IsDebrisCleared);
                StringAssert.Contains("cable", objSource.EvaluateObjective().CurrentStep.ToLowerInvariant());

                // Stage 2: Seat physical Cable Coupler -> supply & workshop lights come ON
                coupler.transform.position = cableSocket.transform.position;
                coupler.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                yield return WaitFixed(15);
                Assert.IsTrue(cableSocket.IsUnlocked);
                Assert.IsTrue(coupler.IsConnected);
                Assert.IsTrue(power.IsSupplyRestored);
                Assert.IsTrue(relayB.IsPowered);
                Assert.IsTrue(breaker.IsPowered);

                // Stage 3: Wrong relays (A/C) give info feedback and do NOT open Boiler Gate
                Assert.IsFalse(relayA.TryActivate(dummyActor));
                Assert.IsFalse(boilerGate.IsOpen);
                StringAssert.Contains("Exhaust Vent", PuzzleFeedbackBus.LastEvent.Message);
                Assert.IsFalse(relayC.TryActivate(dummyActor));
                Assert.IsFalse(boilerGate.IsOpen);

                // Engaging Circuit B (identified by UV wiring diagram) unlocks Boiler Bay Gate
                Assert.IsTrue(relayB.TryActivate(dummyActor));
                yield return WaitFixed(10);
                Assert.IsTrue(power.IsBoilerBayPowered);
                Assert.IsTrue(boilerGate.IsOpen);

                // Stage 4: Insert MainFuseCartridge into powered Main Breaker -> unlocks North Bulkhead directly!
                fuse.transform.position = breaker.transform.position;
                fuse.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                yield return WaitFixed(15);
                Assert.IsTrue(breaker.IsUnlocked);
                Assert.IsTrue(power.IsMainPowerRestored);
                Assert.IsTrue(bulkhead.IsOpen, "NorthBulkheadDoor must unlock directly from restored Main Breaker.");
            }
            finally
            {
                UnityEngine.Object.Destroy(dummyActor);
            }
        }

        [UnityTest]
        public IEnumerator M01_CableCouplerAndPower_ResetCleanlyOnFullReset()
        {
            yield return SceneManager.LoadSceneAsync("MaintenanceWing_VerticalSlice", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var power = UnityEngine.Object.FindAnyObjectByType<MaintenancePowerController>();
            var coupler = GameObject.Find("PowerCableCoupler")?.GetComponent<CableCouplerProp>();
            var cableSocket = GameObject.Find("CableJunctionSocket")?.GetComponent<KeySocket>();
            var resetCtrl = UnityEngine.Object.FindAnyObjectByType<RoomResetController>();
            Assert.IsNotNull(power);
            Assert.IsNotNull(coupler);
            Assert.IsNotNull(cableSocket);
            Assert.IsNotNull(resetCtrl);

            Vector3 initialCouplerPos = coupler.transform.position;
            for (int i = 0; i < 4; i++)
                GameObject.Find($"JunctionDebris_{i}").transform.position = new Vector3(-6.0f, 0.25f, 3.0f + i * 0.5f);
            yield return WaitFixed(12);

            coupler.transform.position = cableSocket.transform.position;
            coupler.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            yield return WaitFixed(12);
            Assert.IsTrue(power.IsSupplyRestored);
            Assert.IsTrue(coupler.IsConnected);

            resetCtrl.ResetRoom(forceResetSolved: true);
            yield return WaitFixed(5);

            Assert.IsFalse(power.IsSupplyRestored, "Full reset must return workshop power to disconnected state.");
            Assert.IsFalse(coupler.IsConnected, "Full reset must detach cable coupler.");
            Assert.Less(Vector3.Distance(coupler.transform.position, initialCouplerPos), 0.35f,
                "Full reset must return PowerCableCoupler to its original disconnected position.");
        }

        private static IEnumerator WaitFixed(int count)
        {
            for (int i = 0; i < count; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
