using System.Collections;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using BorrowedBody.Possession;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase3ObjectDiversityPlayModeTests
    {
        private GameObject _root;
        private FanConfig _fanConfig;
        private LampConfig _lampConfig;
        private VacuumConfig _vacuumConfig;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("Phase3TestRoot");

            _fanConfig = ScriptableObject.CreateInstance<FanConfig>();
            _lampConfig = ScriptableObject.CreateInstance<LampConfig>();
            _vacuumConfig = ScriptableObject.CreateInstance<VacuumConfig>();

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), PhysicsLayers.Walkable);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_fanConfig != null) Object.Destroy(_fanConfig);
            if (_lampConfig != null) Object.Destroy(_lampConfig);
            if (_vacuumConfig != null) Object.Destroy(_vacuumConfig);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            return go;
        }

        private FanController CreateFan(Vector3 pos, bool braked)
        {
            var go = new GameObject("TestFan");
            go.layer = PhysicsLayers.Possessable;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.75f, 0.9f, 0.75f);

            var rb = go.AddComponent<Rigidbody>();
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(go.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.6f, 0.45f);

            var ctrl = go.AddComponent<FanController>();
            ctrl.Configure(_fanConfig, nozzle, null, nozzle);
            ctrl.SetBraked(braked);
            return ctrl;
        }

        [UnityTest]
        public IEnumerator Fan_PushesLightweightProp_AndWallBlocksWind()
        {
            var fan = CreateFan(new Vector3(0f, 0.05f, 0f), braked: true);
            var openBox = CreateBox("OpenFoamBox", new Vector3(-0.6f, 0.4f, 3.0f), Vector3.one * 0.6f, PhysicsLayers.Default);
            var openRb = openBox.AddComponent<Rigidbody>();
            openRb.mass = 1.0f;

            CreateBox("WindWall", new Vector3(0.7f, 1.0f, 2.0f), new Vector3(1.1f, 2.2f, 0.3f), PhysicsLayers.Walkable);
            var blockedBox = CreateBox("BlockedFoamBox", new Vector3(0.7f, 0.4f, 3.4f), Vector3.one * 0.6f, PhysicsLayers.Default);
            var blockedRb = blockedBox.AddComponent<Rigidbody>();
            blockedRb.mass = 1.0f;

            float openStartZ = openBox.transform.position.z;
            float blockedStartZ = blockedBox.transform.position.z;

            fan.OnPossessed();
            fan.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);
            yield return WaitFixedSteps(75);

            Assert.Greater(openBox.transform.position.z, openStartZ + 1.0f,
                $"Unoccluded foam box must be blown forward (rpm={fan.CurrentRpm:F2}, affected={fan.LastAffectedBodyCount}, pos={openBox.transform.position}).");
            Assert.That(blockedBox.transform.position.z, Is.EqualTo(blockedStartZ).Within(0.08f), "Wall must occlude wind force.");
        }

        [UnityTest]
        public IEnumerator Fan_UnbrakedRecoil_PropelsFanBackwardsWithBoundedSpeed()
        {
            var fan = CreateFan(new Vector3(0f, 0.05f, 0f), braked: false);
            float startZ = fan.transform.position.z;

            fan.OnPossessed();
            fan.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);
            yield return WaitFixedSteps(80);

            Assert.Less(fan.transform.position.z, startZ - 1.0f,
                $"Unbraked fan must recoil backwards (rpm={fan.CurrentRpm:F2}, braked={fan.IsBraked}, vel={fan.Body.linearVelocity}, damp={fan.Body.linearDamping}, up={fan.transform.up}).");
            float backwardSpeed = -fan.Body.linearVelocity.z;
            Assert.LessOrEqual(backwardSpeed, _fanConfig.maxRecoilSpeed + 0.5f, "Recoil speed must stay bounded.");
        }

        [UnityTest]
        public IEnumerator Lamp_IlluminatesUVSensor_AndWallBlocksActivation()
        {
            var lampGo = new GameObject("TestLamp");
            lampGo.layer = PhysicsLayers.Possessable;
            lampGo.transform.SetParent(_root.transform, false);
            lampGo.transform.position = new Vector3(0f, 0.05f, 0f);
            var lCol = lampGo.AddComponent<BoxCollider>();
            lCol.center = new Vector3(0f, 0.5f, 0f);
            lCol.size = new Vector3(0.5f, 1.0f, 0.5f);
            lampGo.AddComponent<Rigidbody>();

            var emitter = new GameObject("Emitter").transform;
            emitter.SetParent(lampGo.transform, false);
            emitter.localPosition = new Vector3(0f, 1.0f, 0.3f);

            var lamp = lampGo.AddComponent<LampController>();
            lamp.Configure(_lampConfig, emitter, emitter, null, beamOn: true);

            // Unoccluded sensor directly in front
            var openSensorGo = CreateBox("OpenSensor", new Vector3(0f, 1.0f, 4.5f), Vector3.one * 0.6f, PhysicsLayers.Default);
            var openSensor = openSensorGo.AddComponent<UVLightSensor>();

            // Occluded sensor behind a wall
            CreateBox("LightBlockerWall", new Vector3(0f, 1.2f, 6.2f), new Vector3(4f, 3f, 0.3f), PhysicsLayers.Walkable);
            var blockedSensorGo = CreateBox("BlockedSensor", new Vector3(0f, 1.0f, 7.6f), Vector3.one * 0.6f, PhysicsLayers.Default);
            var blockedSensor = blockedSensorGo.AddComponent<UVLightSensor>();

            yield return WaitFixedSteps(60);

            Assert.IsTrue(openSensor.IsActivated, "Unoccluded UVLightSensor must activate after sustained beam exposure.");
            Assert.IsFalse(blockedSensor.IsActivated, "Wall must block UVLightSensor activation.");
            Assert.AreEqual(0f, blockedSensor.ChargeProgress);
        }

        [UnityTest]
        public IEnumerator Vacuum_SuctionsCapturesAndLaunchesProp_WithoutOrbitBlowup()
        {
            var vacGo = new GameObject("TestVacuum");
            vacGo.layer = PhysicsLayers.Possessable;
            vacGo.transform.SetParent(_root.transform, false);
            vacGo.transform.position = new Vector3(0f, 0.05f, 0f);
            var vCol = vacGo.AddComponent<BoxCollider>();
            vCol.center = new Vector3(0f, 0.36f, 0f);
            vCol.size = new Vector3(0.7f, 0.72f, 0.9f);
            vacGo.AddComponent<Rigidbody>();

            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(vacGo.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.36f, 0.68f);
            var socket = new GameObject("HoldSocket").transform;
            socket.SetParent(nozzle, false);
            socket.localPosition = new Vector3(0f, 0f, 0.3f);

            var vac = vacGo.AddComponent<VacuumController>();
            vac.Configure(_vacuumConfig, nozzle, socket);

            var key = CreateBox("KeyCube", new Vector3(0.45f, 0.35f, 3.6f), Vector3.one * 0.4f, PhysicsLayers.Default);
            var keyRb = key.AddComponent<Rigidbody>();
            keyRb.mass = 1.0f;
            keyRb.linearVelocity = new Vector3(2.0f, 0f, 0f); // Give tangential velocity to verify damping prevents orbiting.

            vac.OnPossessed();
            vac.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);

            yield return WaitFixedSteps(120);
            Assert.IsTrue(vac.HasHeldItem,
                $"Vacuum must capture light key into HoldSocket (keyPos={key.transform.position}, nozzlePos={nozzle.position}, dist={Vector3.Distance(key.transform.position, nozzle.position):F2}, suction={vac.IsSuctionActive}).");
            Assert.AreEqual(keyRb, vac.HeldBody);

            // Launch item forward
            vac.HandleActionHoldState(primaryHeld: false, secondaryHeld: false);
            Assert.IsTrue(vac.LaunchHeldItem());
            Assert.IsFalse(vac.HasHeldItem);

            yield return WaitFixedSteps(30);
            Assert.Greater(key.transform.position.z, 3.0f, "Launched item must fly forward out of nozzle.");
        }

        [UnityTest]
        public IEnumerator Vacuum_HeldObjectDestroyedOrReset_ClearsCleanlyWithoutErrors()
        {
            var vacGo = new GameObject("TestVacuum_Cleanup");
            vacGo.layer = PhysicsLayers.Possessable;
            vacGo.transform.SetParent(_root.transform, false);
            vacGo.transform.position = new Vector3(0f, 0.05f, 0f);
            var vCol = vacGo.AddComponent<BoxCollider>();
            vCol.center = new Vector3(0f, 0.36f, 0f);
            vCol.size = new Vector3(0.7f, 0.72f, 0.9f);
            vacGo.AddComponent<Rigidbody>();

            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(vacGo.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.36f, 0.68f);
            var socket = new GameObject("HoldSocket").transform;
            socket.SetParent(nozzle, false);
            socket.localPosition = new Vector3(0f, 0f, 0.3f);

            var vac = vacGo.AddComponent<VacuumController>();
            vac.Configure(_vacuumConfig, nozzle, socket);

            var item = CreateBox("FragileItem", new Vector3(0f, 0.36f, 1.0f), Vector3.one * 0.35f, PhysicsLayers.Default);
            item.AddComponent<Rigidbody>().mass = 0.8f;

            vac.OnPossessed();
            vac.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);
            yield return WaitFixedSteps(30);
            Assert.IsTrue(vac.HasHeldItem);

            Object.Destroy(item);
            yield return WaitFixedSteps(5);
            Assert.IsFalse(vac.HasHeldItem, "Vacuum must clear held reference cleanly when held item is destroyed.");
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
