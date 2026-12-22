using System.Collections;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MaintenanceWingPlayModeTests
    {
        private GameObject _root;
        private FanConfig _fanConfig;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("MaintTestRoot");
            _fanConfig = ScriptableObject.CreateInstance<FanConfig>();
            _fanConfig.baseWindForce = 85f;
            _fanConfig.maxWindForce = 110f;
            _fanConfig.windRange = 9f;
            _fanConfig.windHalfWidth = 1.5f;
            _fanConfig.windHalfHeight = 1.35f;
            _fanConfig.rpmRampUpRate = 10f;

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), PhysicsLayers.Walkable);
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

        [UnityTest]
        public IEnumerator Stage1_OpticalRelay_UnlocksBoilerGate_AndPowersBoilerLights()
        {
            var sensorGo = CreateBox("OpticalRelay", new Vector3(0f, 1.5f, 0f), Vector3.one * 0.6f, PhysicsLayers.Default);
            var sensor = sensorGo.AddComponent<UVLightSensor>();

            var gateRoot = new GameObject("BoilerGate");
            gateRoot.transform.SetParent(_root.transform, false);
            var leaf = CreateBox("Leaf", new Vector3(3f, 1.5f, 0f), new Vector3(0.3f, 3f, 3f), PhysicsLayers.Walkable);
            leaf.transform.SetParent(gateRoot.transform, true);
            var gate = gateRoot.AddComponent<PuzzleDoor>();
            gate.Configure(null, null, new[] { sensor }, leaf.transform, null, new Vector3(0f, 3.2f, 0f));

            var boilerLightGo = new GameObject("BoilerLight");
            boilerLightGo.transform.SetParent(_root.transform, false);
            var boilerLight = boilerLightGo.AddComponent<Light>();

            var powerGo = new GameObject("PowerCtrl");
            powerGo.transform.SetParent(_root.transform, false);
            var powerCtrl = powerGo.AddComponent<MaintenancePowerController>();
            powerCtrl.Configure(sensor, null, null, null, new[] { boilerLight }, null, null, null);

            Assert.IsFalse(gate.IsOpen);
            Assert.IsFalse(boilerLight.enabled);

            // Simulate continuous UV illumination past default 0.6s dwell time
            for (int i = 0; i < 50; i++)
            {
                sensor.OnLightExposureTick(Time.fixedDeltaTime, 1.0f, new Vector3(-2f, 1.5f, 0f));
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(sensor.IsActivated);
            Assert.IsTrue(gate.IsOpen, "Optical relay must unlock Boiler Bay Gate.");
            Assert.IsTrue(powerCtrl.IsBoilerBayPowered, "Stage 1 must power Boiler Bay lights.");
            Assert.IsTrue(boilerLight.enabled);
        }

        [UnityTest]
        public IEnumerator Stage2_FanWindThroughTransferDuct_DislodgesMainFuseOffLedge()
        {
            // Shared wall with open HVAC Transfer Duct (sill height 0.65m).
            CreateBox("HvacSill", new Vector3(0f, 0.325f, 2.0f), new Vector3(3.6f, 0.65f, 0.4f), PhysicsLayers.Walkable);
            CreateBox("HvacLintel", new Vector3(0f, 3.9f, 2.0f), new Vector3(3.6f, 2.1f, 0.4f), PhysicsLayers.Walkable);
            // Duct ledge inside crib (top at y = 0.80m, aligned with DeskFan nozzle height).
            CreateBox("DuctLedge", new Vector3(0f, 0.40f, 2.7f), new Vector3(3.4f, 0.80f, 1.0f), PhysicsLayers.Walkable);

            var fuse = CreateBox("MainFuse", new Vector3(0f, 0.99f, 2.7f), new Vector3(0.46f, 0.36f, 0.62f), PhysicsLayers.DynamicProp);
            var fuseRb = fuse.AddComponent<Rigidbody>();
            fuseRb.mass = 0.85f;
            fuseRb.linearDamping = 0.15f;
            fuseRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var fanGo = new GameObject("DeskFan");
            fanGo.layer = PhysicsLayers.Possessable;
            fanGo.transform.SetParent(_root.transform, false);
            fanGo.transform.position = new Vector3(0f, 0.05f, -0.8f);
            fanGo.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.8f, 0.6f);
            fanGo.AddComponent<Rigidbody>().isKinematic = true;
            var head = new GameObject("Head").transform;
            head.SetParent(fanGo.transform, false);
            head.localPosition = new Vector3(0f, 0.72f, 0f);
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(head, false);
            nozzle.localPosition = new Vector3(0f, 0f, 0.32f);
            var fan = fanGo.AddComponent<FanController>();
            fan.Configure(_fanConfig, head, null, nozzle);

            fan.OnPossessed();
            fan.HandleActionHoldState(primaryHeld: true, secondaryHeld: false);
            yield return WaitFixedSteps(90);

            Assert.Greater(fuse.transform.position.z, 3.4f,
                $"Fan wind through HVAC duct must blow Main Fuse off the ledge (actual z={fuse.transform.position.z:F2}, y={fuse.transform.position.y:F2}).");
        }

        [UnityTest]
        public IEnumerator Stage3_UnpoweredHydraulicScale_IgnoresWeight_UntilBreakerRestoresPower()
        {
            var scaleGo = CreateBox("Scale", new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1.2f, 2.4f), PhysicsLayers.Default, isTrigger: true);
            var scale = scaleGo.AddComponent<PressurePlate>();
            scale.Configure(10f, 0.20f, null, null, latch: false, powerGated: true);

            var heavy = CreateBox("HeavyToolbox", new Vector3(0f, 0.6f, 0f), Vector3.one * 0.6f, PhysicsLayers.DynamicProp);
            heavy.AddComponent<Rigidbody>().mass = 12f;

            yield return WaitFixedSteps(30);
            Assert.IsFalse(scale.IsPowered);
            Assert.IsFalse(scale.IsPressed, "Unpowered hydraulic scale must NOT trigger even with 12 kg on it.");

            scale.SetPowered(true);
            yield return WaitFixedSteps(25);
            Assert.IsTrue(scale.IsPressed, "Powered hydraulic scale must activate once breaker restores power.");
        }

        [UnityTest]
        public IEnumerator Stage3_BreakerFuseAndPoweredScale_OpensBulkheadDoor_AndActivatesAmbience()
        {
            var mount = new GameObject("FuseMount").transform;
            mount.SetParent(_root.transform, false);
            mount.position = new Vector3(3f, 1.0f, 0f);

            var socketGo = CreateBox("BreakerSocket", new Vector3(3f, 1.0f, 0f), new Vector3(2.0f, 1.8f, 2.0f), PhysicsLayers.Default, isTrigger: true);
            var socket = socketGo.AddComponent<KeySocket>();
            socket.Configure("main_fuse", mount, null);

            var scaleGo = CreateBox("Scale", new Vector3(-3f, 0.5f, 0f), new Vector3(2.4f, 1.2f, 2.4f), PhysicsLayers.Default, isTrigger: true);
            var scale = scaleGo.AddComponent<PressurePlate>();
            scale.Configure(10f, 0.15f, null, null, latch: false, powerGated: true);

            var ambGo = new GameObject("Ambience");
            ambGo.transform.SetParent(_root.transform, false);
            var ambience = ambGo.AddComponent<MaintenanceAmbienceController>();
            ambience.Configure(mount, mount);

            var workLightGo = new GameObject("WorkLight");
            workLightGo.transform.SetParent(_root.transform, false);
            var workLight = workLightGo.AddComponent<Light>();

            var powerGo = new GameObject("PowerCtrl");
            powerGo.transform.SetParent(_root.transform, false);
            var powerCtrl = powerGo.AddComponent<MaintenancePowerController>();
            powerCtrl.Configure(null, socket, scale, null, null, new[] { workLight }, null, ambience);

            var doorGo = new GameObject("Bulkhead");
            doorGo.transform.SetParent(_root.transform, false);
            var leaf = CreateBox("Leaf", new Vector3(0f, 1.5f, 6f), new Vector3(3f, 3f, 0.4f), PhysicsLayers.Walkable);
            leaf.transform.SetParent(doorGo.transform, true);
            var door = doorGo.AddComponent<PuzzleDoor>();
            door.Configure(new[] { scale }, new[] { socket }, null, leaf.transform, null, new Vector3(0f, 3.6f, 0f));

            // Insert Main Fuse into Breaker Socket -> restores power & ambience
            var fuse = CreateBox("MainFuse", new Vector3(3f, 1.0f, 0f), Vector3.one * 0.4f, PhysicsLayers.DynamicProp);
            fuse.AddComponent<Rigidbody>().mass = 1f;
            fuse.AddComponent<ResettableProp>().Configure("main_fuse", true);
            yield return WaitFixedSteps(10);

            Assert.IsTrue(powerCtrl.IsMainPowerRestored);
            Assert.IsTrue(workLight.enabled);
            Assert.IsTrue(scale.IsPowered);
            Assert.IsTrue(ambience.IsPowerRestored);
            Assert.IsFalse(door.IsOpen, "Bulkhead must stay closed until powered scale also holds >= 10 kg.");

            // Place heavy mass on powered scale -> opens Bulkhead!
            var weight = CreateBox("Weight", new Vector3(-3f, 0.6f, 0f), Vector3.one * 0.6f, PhysicsLayers.DynamicProp);
            weight.AddComponent<Rigidbody>().mass = 12f;
            yield return WaitFixedSteps(25);

            Assert.IsTrue(door.IsOpen, "Bulkhead door must open once fuse and powered scale are satisfied.");
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
