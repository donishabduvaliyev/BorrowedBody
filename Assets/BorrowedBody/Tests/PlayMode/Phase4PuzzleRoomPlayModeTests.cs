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

        [UnityTest]
        public IEnumerator CameraWallGuard_PreventsWallClipping_WhenPossessedChairIsFlushAgainstWall()
        {
            // Solid wall centered at z = -1.0 with thickness 0.6 -> room face is at z = -0.7.
            CreateBox("SouthWall", new Vector3(0f, 2.0f, -1.0f), new Vector3(12f, 4f, 0.6f), PhysicsLayers.Walkable);

            var chairProfile = ScriptableObject.CreateInstance<CameraProfile>();
            chairProfile.orbitRadius = 4.2f;
            chairProfile.verticalOffset = 0.40f;
            chairProfile.minPitch = -8f;
            chairProfile.maxPitch = 65f;
            chairProfile.blendTime = 0.05f;

            var chairGo = CreateBox("Chair_Flush", new Vector3(0f, 0.4f, -0.25f), new Vector3(0.7f, 0.8f, 0.7f), PhysicsLayers.Possessable);
            var chairRb = chairGo.AddComponent<Rigidbody>();
            chairRb.isKinematic = true;
            var anchor = new GameObject("Anchor").transform;
            anchor.SetParent(chairGo.transform, false);
            anchor.localPosition = new Vector3(0f, 0.65f, 0f);

            var camGo = new GameObject("TestMainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            camGo.AddComponent<Camera>();
            camGo.AddComponent<CinemachineBrain>();

            var proxy = new GameObject("Proxy").transform;
            proxy.SetParent(_root.transform, false);

            var vcamGo = new GameObject("TestVCam");
            vcamGo.transform.SetParent(_root.transform, false);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            vcamGo.AddComponent<CinemachineDeoccluder>();
            vcamGo.AddComponent<CameraWallGuardExtension>();

            var director = vcamGo.AddComponent<CameraDirector>();
            director.ConfigureReferences(vcam, null, null, proxy);
            director.SetTarget(anchor, chairProfile, snapImmediately: true);
            director.SetOrbitAngles(0f, 10f); // Orbit behind chair straight toward -Z wall.

            yield return null;
            yield return WaitFixedSteps(10);
            yield return null;

            Object.Destroy(chairProfile);
            Assert.Greater(camGo.transform.position.z, -0.68f,
                $"Camera must remain strictly in front of wall face z=-0.70 (actual z={camGo.transform.position.z:F3}).");
        }

        [UnityTest]
        public IEnumerator Spirit_DoesNotGetStuckOrPushMisplacedDynamicPropCrates()
        {
            var camPivot = new GameObject("CamPivot").transform;
            camPivot.SetParent(_root.transform, false);
            camPivot.rotation = Quaternion.identity;

            var spiritGo = new GameObject("Spirit");
            spiritGo.layer = PhysicsLayers.Spirit;
            spiritGo.transform.SetParent(_root.transform, false);
            spiritGo.transform.position = new Vector3(0f, _spiritConfig.targetHoverHeight, -1.5f);
            var sCap = spiritGo.AddComponent<CapsuleCollider>();
            sCap.radius = 0.35f;
            sCap.height = 1.0f;
            var sRb = spiritGo.AddComponent<Rigidbody>();
            sRb.useGravity = false;
            sRb.constraints = RigidbodyConstraints.FreezeRotation;
            spiritGo.AddComponent<SpiritBreadcrumbTracker>();
            var spirit = spiritGo.AddComponent<SpiritController>();
            spirit.Initialize(_spiritConfig, null, camPivot);

            // Place a cluster of DynamicProp crates directly blocking the Spirit's forward path.
            var crateCenter = CreateBox("Crate_Center", new Vector3(0f, 0.42f, 0.5f), Vector3.one * 0.8f, PhysicsLayers.DynamicProp);
            var crateLeft = CreateBox("Crate_Left", new Vector3(-0.7f, 0.42f, 1.3f), Vector3.one * 0.8f, PhysicsLayers.DynamicProp);
            var crateRight = CreateBox("Crate_Right", new Vector3(0.7f, 0.42f, 1.3f), Vector3.one * 0.8f, PhysicsLayers.DynamicProp);
            crateCenter.AddComponent<Rigidbody>().mass = 3.5f;
            crateLeft.AddComponent<Rigidbody>().mass = 3.5f;
            crateRight.AddComponent<Rigidbody>().mass = 3.5f;

            Vector3 cStart = crateCenter.transform.position;
            Vector3 lStart = crateLeft.transform.position;
            Vector3 rStart = crateRight.transform.position;

            spirit.SetOverrideMoveInput(new Vector2(0f, 1f));
            yield return WaitFixedSteps(90);
            spirit.SetOverrideMoveInput(Vector2.zero);

            Assert.Greater(spirit.transform.position.z, 3.0f, "Spirit must glide freely past DynamicProp crates without getting stuck.");
            Assert.Less(spirit.transform.position.y, 1.55f, "Spirit hover rays must ignore DynamicProp crates and not spike upward.");
            Assert.Less(Vector3.Distance(crateCenter.transform.position, cStart), 0.05f, "Spirit must not push crates.");
            Assert.Less(Vector3.Distance(crateLeft.transform.position, lStart), 0.05f, "Spirit must not push crates.");
            Assert.Less(Vector3.Distance(crateRight.transform.position, rStart), 0.05f, "Spirit must not push crates.");
        }

        [UnityTest]
        public IEnumerator TargetSelector_AfterRelease_SelectsNearbyNewObject_NotPreviousBehindSpirit()
        {
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            camGo.transform.position = new Vector3(0f, 1.6f, -3.5f);
            camGo.transform.rotation = Quaternion.identity;
            camGo.AddComponent<Camera>();

            var spiritPos = new Vector3(0f, 1.15f, 0f);

            var chairA = CreateBox("Chair_A_Old", new Vector3(0f, 0.45f, -1.2f), new Vector3(0.7f, 0.8f, 0.7f), PhysicsLayers.Possessable);
            var ctrlA = chairA.AddComponent<OfficeChairController>();
            chairA.GetComponent<Rigidbody>().isKinematic = true;
            var possA = chairA.AddComponent<PossessableObject>();
            possA.Configure(_chairProfile, ctrlA, chairA.transform);

            var chairB = CreateBox("Chair_B_New", new Vector3(0.4f, 0.45f, 1.8f), new Vector3(0.7f, 0.8f, 0.7f), PhysicsLayers.Possessable);
            var ctrlB = chairB.AddComponent<OfficeChairController>();
            chairB.GetComponent<Rigidbody>().isKinematic = true;
            var possB = chairB.AddComponent<PossessableObject>();
            possB.Configure(_chairProfile, ctrlB, chairB.transform);

            // Loose DynamicProp crate positioned directly in front of Chair B's low center.
            CreateBox("LooseCrate", new Vector3(0.25f, 0.35f, 1.0f), new Vector3(0.6f, 0.6f, 0.6f), PhysicsLayers.DynamicProp);

            var selectorGo = new GameObject("Selector");
            selectorGo.transform.SetParent(_root.transform, false);
            var selector = selectorGo.AddComponent<TargetSelector>();

            yield return WaitFixedSteps(3);

            PossessableObject best = selector.RefreshSelection(
                spiritPos,
                camGo.transform.position,
                Vector3.forward,
                excludedObject: null,
                showResonanceOutlines: false,
                requireAimCone: true,
                recentlyReleased: possA);

            Assert.AreEqual(possB, best, "TargetSelector must choose nearby Chair B in front of Spirit, not recently released Chair A behind Spirit.");
        }

        [UnityTest]
        public IEnumerator Vacuum_LaunchAgainstSolidPedestal_NeverEmbedsKeyInsidePedestal()
        {
            var pedestal = CreateBox("Pedestal", new Vector3(0f, 0.35f, 1.6f), new Vector3(1.1f, 0.70f, 1.1f), PhysicsLayers.Walkable);
            var pedestalCol = pedestal.GetComponent<Collider>();

            var vacGo = new GameObject("Vacuum");
            vacGo.layer = PhysicsLayers.Possessable;
            vacGo.transform.SetParent(_root.transform, false);
            vacGo.transform.position = new Vector3(0f, 0.05f, 0f);
            vacGo.AddComponent<BoxCollider>().size = new Vector3(0.7f, 0.7f, 0.9f);
            vacGo.AddComponent<Rigidbody>().isKinematic = true;
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(vacGo.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.34f, 0.68f);
            var socket = new GameObject("Socket").transform;
            socket.SetParent(nozzle, false);
            var vac = vacGo.AddComponent<VacuumController>();
            vac.Configure(_vacuumConfig, nozzle, socket);

            var key = CreateBox("ArchiveKey", new Vector3(0f, 0.34f, 0.90f), new Vector3(0.45f, 0.32f, 0.65f), PhysicsLayers.DynamicProp);
            key.AddComponent<Rigidbody>().mass = 1.0f;

            vac.OnPossessed();
            vac.HandleActionHoldState(true, false);
            yield return WaitFixedSteps(15);
            Assert.IsTrue(vac.HasHeldItem, "Vacuum should capture ArchiveKey before launch test.");

            Assert.IsTrue(vac.LaunchHeldItem());
            yield return WaitFixedSteps(20);

            Assert.Greater(key.transform.position.y, 0.05f, $"Launched key must never sink into floor (actual y={key.transform.position.y:F3}).");
            Assert.IsFalse(pedestalCol.bounds.Contains(key.transform.position),
                $"Launched key must never embed inside solid pedestal (keyPos={key.transform.position}, pedBounds={pedestalCol.bounds}).");
        }

        [UnityTest]
        public IEnumerator KeySocket_AcceptsKeyDirectlyFromVacuum_AndUnlocks()
        {
            var mount = new GameObject("SocketMount").transform;
            mount.SetParent(_root.transform, false);
            mount.position = new Vector3(0f, 0.92f, 2.0f);

            var socketGo = CreateBox("KeySocket", new Vector3(0f, 0.95f, 2.0f), new Vector3(2.4f, 1.9f, 2.4f), PhysicsLayers.Default, isTrigger: true);
            var socket = socketGo.AddComponent<KeySocket>();
            socket.Configure("archive_key", mount, null);

            var vacGo = new GameObject("Vacuum");
            vacGo.layer = PhysicsLayers.Possessable;
            vacGo.transform.SetParent(_root.transform, false);
            vacGo.transform.position = new Vector3(0f, 0.05f, 0f);
            vacGo.AddComponent<BoxCollider>().size = new Vector3(0.7f, 0.7f, 0.9f);
            var vacRb = vacGo.AddComponent<Rigidbody>();
            vacRb.isKinematic = true;
            var nozzle = new GameObject("Nozzle").transform;
            nozzle.SetParent(vacGo.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.34f, 0.68f);
            var holdSocket = new GameObject("HoldSocket").transform;
            holdSocket.SetParent(nozzle, false);
            var vac = vacGo.AddComponent<VacuumController>();
            vac.Configure(_vacuumConfig, nozzle, holdSocket);

            var key = CreateBox("ArchiveKey", new Vector3(0f, 0.34f, 0.9f), new Vector3(0.45f, 0.32f, 0.65f), PhysicsLayers.DynamicProp);
            key.AddComponent<Rigidbody>().mass = 1.0f;
            var keyProp = key.AddComponent<ResettableProp>();
            keyProp.Configure("archive_key", keyItem: true);
            keyProp.CaptureInitialState();

            vac.OnPossessed();
            vac.HandleActionHoldState(true, false);
            yield return WaitFixedSteps(15);
            Assert.IsTrue(vac.HasHeldItem, "Vacuum should hold ArchiveKey.");

            // Move Vacuum directly into the KeySocket trigger zone.
            vacGo.transform.position = new Vector3(0f, 0.05f, 1.6f);
            vacRb.position = new Vector3(0f, 0.05f, 1.6f);
            yield return WaitFixedSteps(10);

            Assert.IsFalse(vac.HasHeldItem, "KeySocket must release key from Vacuum on delivery.");
            Assert.IsTrue(socket.IsUnlocked, "KeySocket must unlock on direct Vacuum delivery.");
            Assert.IsTrue(keyProp.IsSolved, "Key prop must be marked solved once slotted.");
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
