using System.Collections;
using BorrowedBody.Atmosphere;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase4PuzzleRoomPlayModeTests
    {
        private GameObject _root;
        private SoundBus _soundBus;
        private VacuumConfig _vacuumConfig;
        private SpiritConfig _spiritConfig;
        private CameraProfile _spiritCamProfile;
        private PossessableProfile _chairProfile;
        private OfficeChairConfig _chairConfig;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("Phase4TestRoot");
            _soundBus = ScriptableObject.CreateInstance<SoundBus>();
            _vacuumConfig = ScriptableObject.CreateInstance<VacuumConfig>();
            _spiritConfig = ScriptableObject.CreateInstance<SpiritConfig>();
            _spiritCamProfile = ScriptableObject.CreateInstance<CameraProfile>();
            _chairConfig = ScriptableObject.CreateInstance<OfficeChairConfig>();
            _chairProfile = ScriptableObject.CreateInstance<PossessableProfile>();
            _chairProfile.enterDuration = 0.08f;
            _chairProfile.exitDuration = 0.08f;
            _chairProfile.hopDuration = 0.12f;

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), PhysicsLayers.Walkable);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_soundBus != null) Object.Destroy(_soundBus);
            if (_vacuumConfig != null) Object.Destroy(_vacuumConfig);
            if (_spiritConfig != null) Object.Destroy(_spiritConfig);
            if (_spiritCamProfile != null) Object.Destroy(_spiritCamProfile);
            if (_chairProfile != null) Object.Destroy(_chairProfile);
            if (_chairConfig != null) Object.Destroy(_chairConfig);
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
        public IEnumerator PressurePlate_DebouncesDwellTime_AndDoesNotFlicker()
        {
            var plateGo = CreateBox("Plate", new Vector3(0f, 0.5f, 0f), new Vector3(2.5f, 1f, 2.5f), PhysicsLayers.Default, isTrigger: true);
            var plate = plateGo.AddComponent<PressurePlate>();
            plate.Configure(10f, 0.25f, null, null, latch: false);

            var heavy = CreateBox("HeavyCrate", new Vector3(0f, 0.6f, 0f), Vector3.one * 0.6f, PhysicsLayers.Default);
            heavy.AddComponent<Rigidbody>().mass = 12f;

            yield return WaitFixedSteps(5);
            Assert.IsFalse(plate.IsPressed, "Plate must NOT activate immediately before 0.25s dwell time.");

            yield return WaitFixedSteps(25);
            Assert.IsTrue(plate.IsPressed, "Plate must activate after sustained mass >= requiredMass.");
        }

        [UnityTest]
        public IEnumerator KeySocket_SnapsMatchingKey_AndPreservesSolvedAcrossUnsolvedOnlyReset()
        {
            var mount = new GameObject("SocketMount").transform;
            mount.SetParent(_root.transform, false);
            mount.position = new Vector3(4f, 1.0f, 0f);

            var socketGo = CreateBox("Socket", new Vector3(4f, 1.0f, 0f), new Vector3(1.5f, 1.5f, 1.5f), PhysicsLayers.Default, isTrigger: true);
            var socket = socketGo.AddComponent<KeySocket>();
            socket.Configure("archive_key", mount, null);

            var key = CreateBox("ArchiveKey", new Vector3(0f, 0.5f, 0f), Vector3.one * 0.4f, PhysicsLayers.Default);
            key.AddComponent<Rigidbody>().mass = 1.0f;
            var prop = key.AddComponent<ResettableProp>();
            prop.Configure("archive_key", keyItem: true);
            prop.CaptureInitialState();

            // Move key gently into socket trigger
            key.transform.position = new Vector3(4f, 1.0f, 0f);
            key.GetComponent<Rigidbody>().position = new Vector3(4f, 1.0f, 0f);
            yield return WaitFixedSteps(5);

            Assert.IsTrue(socket.IsUnlocked, "Matching key inside socket should unlock it.");
            Assert.IsTrue(prop.IsSolved);

            // Unsolved-only reset must preserve the unlocked socket and slotted key!
            socket.ResetToInitialState(forceResetSolved: false);
            prop.ResetToInitialState(forceResetSolved: false);
            Assert.IsTrue(socket.IsUnlocked);
            Assert.IsTrue(prop.IsSolved);
        }

        [UnityTest]
        public IEnumerator RoomResetController_CancelsTransitionReleasesVacuumHold_AndRestoresUnsolvedProps()
        {
            var spiritGo = new GameObject("Spirit");
            spiritGo.layer = PhysicsLayers.Spirit;
            spiritGo.transform.SetParent(_root.transform, false);
            spiritGo.transform.position = new Vector3(0f, 1.15f, -3f);
            spiritGo.AddComponent<CapsuleCollider>().radius = 0.35f;
            var sRb = spiritGo.AddComponent<Rigidbody>();
            sRb.useGravity = false;
            sRb.constraints = RigidbodyConstraints.FreezeRotation;
            spiritGo.AddComponent<SpiritBreadcrumbTracker>();
            var spirit = spiritGo.AddComponent<SpiritController>();
            spirit.Initialize(_spiritConfig, null, null);

            var possGo = new GameObject("PossessionSystem");
            possGo.transform.SetParent(_root.transform, false);
            var selector = possGo.AddComponent<TargetSelector>();
            var exitSolver = possGo.AddComponent<SafeExitSolver>();
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spirit, null, _spiritCamProfile, null, selector, exitSolver);

            // Chair to start Entering transition
            var chairGo = CreateBox("Chair", new Vector3(0f, 0.5f, 2f), new Vector3(0.7f, 0.8f, 0.7f), PhysicsLayers.Possessable);
            chairGo.AddComponent<Rigidbody>();
            var chairCtrl = chairGo.AddComponent<OfficeChairController>();
            chairCtrl.Configure(_chairConfig);
            var chairPoss = chairGo.AddComponent<PossessableObject>();
            chairPoss.Configure(_chairProfile, chairCtrl, chairGo.transform);

            // Vacuum holding a prop
            var vacGo = new GameObject("Vacuum");
            vacGo.layer = PhysicsLayers.Possessable;
            vacGo.transform.SetParent(_root.transform, false);
            vacGo.transform.position = new Vector3(4f, 0.4f, 0f);
            vacGo.AddComponent<BoxCollider>().size = new Vector3(0.7f, 0.7f, 0.9f);
            vacGo.AddComponent<Rigidbody>();
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(vacGo.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.3f, 0.6f);
            var socket = new GameObject("Socket").transform;
            socket.SetParent(nozzle, false);
            var vac = vacGo.AddComponent<VacuumController>();
            vac.Configure(_vacuumConfig, nozzle, socket);

            var cube = CreateBox("UnsolvedCube", new Vector3(4f, 0.4f, 1.0f), Vector3.one * 0.35f, PhysicsLayers.Default);
            cube.AddComponent<Rigidbody>().mass = 0.8f;
            var cubeProp = cube.AddComponent<ResettableProp>();
            cubeProp.Configure("cube_1", false);
            cubeProp.CaptureInitialState();

            var resetGo = new GameObject("ResetCtrl");
            resetGo.transform.SetParent(_root.transform, false);
            var resetCtrl = resetGo.AddComponent<RoomResetController>();
            resetCtrl.ConfigureReferences(manager, null);
            resetCtrl.RegisterResettable(chairPoss);
            resetCtrl.RegisterResettable(cubeProp);
            resetCtrl.RegisterVacuum(vac);

            // Capture cube with Vacuum
            vac.OnPossessed();
            vac.HandleActionHoldState(true, false);
            yield return WaitFixedSteps(25);
            Assert.IsTrue(vac.HasHeldItem, "Vacuum should hold cube before reset.");

            // Start Entering transition on Chair and call ResetRoom mid-transition
            Assert.IsTrue(manager.TryPossess(chairPoss));
            Assert.AreEqual(PossessionState.Entering, manager.CurrentState);

            resetCtrl.ResetRoom(forceResetSolved: false);

            Assert.AreEqual(PossessionState.Spirit, manager.CurrentState, "Reset must cancel transition and restore Spirit.");
            Assert.IsFalse(chairPoss.IsReserved, "Reset must clear pending reservation.");
            Assert.IsFalse(vac.HasHeldItem, "Reset must release held Vacuum item cleanly.");
            Assert.IsFalse(manager.TransitionsLocked, "Reset must unlock transitions upon completion.");
            Assert.That(Vector3.Distance(cube.transform.position, cubeProp.SafeCheckpointPosition), Is.LessThan(0.15f));
        }

        [UnityTest]
        public IEnumerator PropOOBRecoveryVolume_RespawnsDroppedKeyToSafePoint()
        {
            var oobGo = CreateBox("OOB", new Vector3(0f, -5f, 0f), new Vector3(40f, 2f, 40f), PhysicsLayers.Default, isTrigger: true);
            oobGo.AddComponent<PropOOBRecoveryVolume>();

            var key = CreateBox("Key", new Vector3(2f, 1.0f, 2f), Vector3.one * 0.4f, PhysicsLayers.Default);
            var rb = key.AddComponent<Rigidbody>();
            rb.mass = 1.0f;
            var prop = key.AddComponent<ResettableProp>();
            prop.Configure("oob_key", keyItem: true, minY: -20f);
            prop.CaptureInitialState();
            Vector3 safePos = prop.SafeCheckpointPosition;

            // Drop key into OOB volume
            key.transform.position = new Vector3(2f, -5f, 2f);
            rb.position = new Vector3(2f, -5f, 2f);
            yield return WaitFixedSteps(6);

            Assert.That(Vector3.Distance(key.transform.position, safePos), Is.LessThan(0.25f), "OOB volume must respawn dropped key.");
        }

        [UnityTest]
        public IEnumerator MultiConditionPuzzleDoor_OpensWhenAllGatesMet_AndStaysOpenAfterReset()
        {
            var plateGo = CreateBox("Plate", new Vector3(-3f, 0.5f, 0f), new Vector3(2f, 1f, 2f), PhysicsLayers.Default, isTrigger: true);
            var plate = plateGo.AddComponent<PressurePlate>();
            plate.Configure(5f, 0.1f, null, null, latch: false);

            var mount = new GameObject("Mount").transform;
            mount.SetParent(_root.transform, false);
            var socketGo = CreateBox("Socket", new Vector3(3f, 0.5f, 0f), new Vector3(1.5f, 1.5f, 1.5f), PhysicsLayers.Default, isTrigger: true);
            var socket = socketGo.AddComponent<KeySocket>();
            socket.Configure("door_key", mount, null);

            var doorGo = new GameObject("Door");
            doorGo.transform.SetParent(_root.transform, false);
            var leaf = CreateBox("Leaf", new Vector3(0f, 1.5f, 6f), new Vector3(3f, 3f, 0.4f), PhysicsLayers.Walkable);
            leaf.transform.SetParent(doorGo.transform, true);
            var door = doorGo.AddComponent<PuzzleDoor>();
            door.Configure(new[] { plate }, new[] { socket }, null, leaf.transform, null, new Vector3(0f, 3.5f, 0f));

            // Satisfy plate only -> door stays closed
            var weight = CreateBox("Weight", new Vector3(-3f, 0.5f, 0f), Vector3.one * 0.5f, PhysicsLayers.Default);
            weight.AddComponent<Rigidbody>().mass = 8f;
            yield return WaitFixedSteps(15);
            Assert.IsTrue(plate.IsPressed);
            Assert.IsFalse(door.IsOpen);

            // Satisfy socket -> door opens and latches!
            var key = CreateBox("DoorKey", new Vector3(3f, 0.5f, 0f), Vector3.one * 0.4f, PhysicsLayers.Default);
            key.AddComponent<Rigidbody>().mass = 1f;
            key.AddComponent<ResettableProp>().Configure("door_key", true);
            yield return WaitFixedSteps(10);

            Assert.IsTrue(door.IsOpen, "Door must open once all required locks are satisfied.");
            Assert.IsTrue(door.IsSolved);

            door.ResetToInitialState(forceResetSolved: false);
            Assert.IsTrue(door.IsOpen, "Solved latched door must stay open across Unsolved-Only reset.");
        }

        [UnityTest]
        public IEnumerator PhysicsNoiseEmitter_PublishesSurfaceTaggedNoiseOnImpact()
        {
            var floor = GameObject.Find("Floor");
            floor.AddComponent<SurfaceTag>().SetSurface(SurfaceType.Metal);

            var box = CreateBox("NoisyBox", new Vector3(0f, 4.0f, 0f), Vector3.one * 0.6f, PhysicsLayers.Default);
            box.AddComponent<Rigidbody>().mass = 4f;
            var emitter = box.AddComponent<PhysicsNoiseEmitter>();
            emitter.Configure(_soundBus, SurfaceType.Concrete, spatialAudio: false);

            yield return WaitFixedSteps(90);

            Assert.IsTrue(_soundBus.HasLastEvent, "Dropping rigidbody onto tagged floor must publish NoiseEvent.");
            Assert.AreEqual(SurfaceType.Metal, _soundBus.LastNoiseEvent.Surface);
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
