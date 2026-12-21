using System.Collections;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase2PossessionPlayModeTests
    {
        private GameObject _root;
        private SpiritConfig _spiritConfig;
        private OfficeChairConfig _chairConfig;
        private PossessableProfile _chairProfile;
        private CameraProfile _spiritCamProfile;
        private CameraProfile _chairCamProfile;

        private InputRouter _inputRouter;
        private SpiritController _spirit;
        private CameraDirector _cameraDirector;
        private TargetSelector _selector;
        private SafeExitSolver _exitSolver;
        private PossessionManager _manager;
        private Camera _cam;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("Phase2TestRoot");

            _spiritConfig = ScriptableObject.CreateInstance<SpiritConfig>();
            _chairConfig = ScriptableObject.CreateInstance<OfficeChairConfig>();
            _spiritCamProfile = ScriptableObject.CreateInstance<CameraProfile>();
            _chairCamProfile = ScriptableObject.CreateInstance<CameraProfile>();
            _chairCamProfile.orbitRadius = 3.0f;
            _chairProfile = ScriptableObject.CreateInstance<PossessableProfile>();
            _chairProfile.objectId = "test_chair";
            _chairProfile.displayName = "Office Chair";
            _chairProfile.possessionRange = 10f;
            _chairProfile.cameraProfile = _chairCamProfile;
            _chairProfile.enterDuration = 0.08f;
            _chairProfile.exitDuration = 0.08f;
            _chairProfile.hopDuration = 0.14f;
            _chairProfile.hopTimeoutSeconds = 0.5f;

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), PhysicsLayers.Walkable);

            var inputGo = new GameObject("InputRouter");
            inputGo.transform.SetParent(_root.transform, false);
            _inputRouter = inputGo.AddComponent<InputRouter>();

            var spiritGo = new GameObject("Spirit");
            spiritGo.layer = PhysicsLayers.Spirit;
            spiritGo.transform.SetParent(_root.transform, false);
            spiritGo.transform.position = new Vector3(0f, 1.15f, 0f);
            var sCap = spiritGo.AddComponent<CapsuleCollider>();
            sCap.radius = 0.35f;
            sCap.height = 1.0f;
            var sRb = spiritGo.AddComponent<Rigidbody>();
            sRb.useGravity = false;
            sRb.constraints = RigidbodyConstraints.FreezeRotation;
            spiritGo.AddComponent<SpiritBreadcrumbTracker>();
            _spirit = spiritGo.AddComponent<SpiritController>();

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            camGo.transform.position = new Vector3(0f, 2f, -3.5f);
            camGo.transform.rotation = Quaternion.identity;
            _cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<CinemachineBrain>();

            var proxy = new GameObject("Proxy").transform;
            proxy.SetParent(_root.transform, false);

            var vcamGo = new GameObject("VCam");
            vcamGo.transform.SetParent(_root.transform, false);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            vcamGo.AddComponent<CinemachineDeoccluder>();

            _cameraDirector = vcamGo.AddComponent<CameraDirector>();
            _cameraDirector.ConfigureReferences(vcam, _inputRouter, null, proxy);
            _cameraDirector.SetTarget(_spirit.CameraAnchor, _spiritCamProfile, snapImmediately: true);
            _cameraDirector.SetOrbitAngles(0f, 10f);

            _spirit.Initialize(_spiritConfig, _inputRouter, _cam.transform);

            var possGo = new GameObject("PossessionSystem");
            possGo.transform.SetParent(_root.transform, false);
            _selector = possGo.AddComponent<TargetSelector>();
            _exitSolver = possGo.AddComponent<SafeExitSolver>();
            _manager = possGo.AddComponent<PossessionManager>();
            _manager.ConfigureReferences(_spirit, _cameraDirector, _spiritCamProfile, _inputRouter, _selector, _exitSolver);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_spiritConfig != null) Object.Destroy(_spiritConfig);
            if (_chairConfig != null) Object.Destroy(_chairConfig);
            if (_chairProfile != null) Object.Destroy(_chairProfile);
            if (_spiritCamProfile != null) Object.Destroy(_spiritCamProfile);
            if (_chairCamProfile != null) Object.Destroy(_chairCamProfile);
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

        private PossessableObject CreateChair(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.layer = PhysicsLayers.Possessable;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.4f, 0f);
            col.size = new Vector3(0.7f, 0.8f, 0.7f);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = _chairConfig.mass;

            var ctrl = go.AddComponent<OfficeChairController>();
            ctrl.Configure(_chairConfig);

            var anchor = new GameObject("Anchor").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = new Vector3(0f, 0.65f, 0f);

            var poss = go.AddComponent<PossessableObject>();
            poss.Configure(_chairProfile, ctrl, anchor);
            return poss;
        }

        [UnityTest]
        public IEnumerator PossessNearbyChair_Move_Release_RetainsPhysicalPosition()
        {
            var chair = CreateChair("Chair_A", new Vector3(0f, 0.05f, 3.0f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chair));
            yield return WaitUntilState(PossessionState.Possessed, 1.0f);

            Assert.AreEqual(chair, _manager.ActiveObject);
            Assert.IsTrue(chair.Controller.IsPossessed);

            Vector3 startPos = chair.transform.position;
            _manager.SetOverrideMoveInput(new Vector2(0f, 1f));
            yield return WaitFixedSteps(45);
            _manager.SetOverrideMoveInput(null);

            Vector3 movedPos = chair.transform.position;
            Assert.Greater(movedPos.z, startPos.z + 1.0f, "Chair should physically roll forward when driven.");

            Assert.IsTrue(_manager.TryReleaseToSpirit());
            yield return WaitUntilState(PossessionState.Spirit, 1.0f);

            Assert.IsFalse(chair.Controller.IsPossessed);
            Assert.GreaterOrEqual(chair.transform.position.z, movedPos.z - 0.1f, "Released chair must retain its forward position.");
        }

        [UnityTest]
        public IEnumerator SpiritHop_BetweenTwoChairs_CommitsAndPreservesOriginMomentum()
        {
            var chairA = CreateChair("Chair_A", new Vector3(-1.0f, 0.05f, 3.0f));
            var chairB = CreateChair("Chair_B", new Vector3(2.0f, 0.05f, 3.0f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chairA));
            yield return WaitUntilState(PossessionState.Possessed, 1.0f);

            chairA.Controller.Body.linearVelocity = Vector3.forward * 5.0f;
            float speedBeforeHop = chairA.Controller.Body.linearVelocity.magnitude;

            Assert.IsTrue(_manager.TrySpiritHop(chairB));
            Assert.AreEqual(PossessionState.Hopping, _manager.CurrentState);
            Assert.Greater(chairA.Controller.Body.linearVelocity.magnitude, speedBeforeHop * 0.8f, "Origin must retain momentum when hopped off.");

            yield return WaitUntilState(PossessionState.Possessed, 1.0f);
            Assert.AreEqual(chairB, _manager.ActiveObject);
            Assert.IsFalse(chairA.Controller.IsPossessed);
            Assert.IsTrue(chairB.Controller.IsPossessed);
        }

        [UnityTest]
        public IEnumerator OutOfRangeChair_IsRejected()
        {
            CreateChair("Chair_Far", new Vector3(0f, 0.05f, 18.0f));
            yield return WaitFixedSteps(3);

            var best = _selector.RefreshSelection(_spirit.transform.position, _cam.transform.position, Vector3.forward, null, false, true);
            Assert.IsNull(best);
            Assert.IsFalse(_manager.TryPossessBestTarget());
            Assert.AreEqual(PossessionState.Spirit, _manager.CurrentState);
        }

        [UnityTest]
        public IEnumerator ChairBehindWall_IsRejectedByDualLOS()
        {
            CreateBox("ObstructingWall", new Vector3(0f, 1.5f, 2.0f), new Vector3(8f, 3f, 0.4f), PhysicsLayers.Walkable);
            CreateChair("Chair_Behind", new Vector3(0f, 0.05f, 4.5f));
            yield return WaitFixedSteps(3);

            var best = _selector.RefreshSelection(_spirit.transform.position, _cam.transform.position, Vector3.forward, null, false, true);
            Assert.IsNull(best, "Obstructing wall must block TargetSelector dual LOS.");
        }

        [UnityTest]
        public IEnumerator MidTransition_RejectsConcurrentPossessionRequests()
        {
            var chairA = CreateChair("Chair_A", new Vector3(-1f, 0.05f, 3f));
            var chairB = CreateChair("Chair_B", new Vector3(1f, 0.05f, 3f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chairA));
            Assert.AreEqual(PossessionState.Entering, _manager.CurrentState);

            int beforeRejected = _manager.RejectedTransitionRequests;
            Assert.IsFalse(_manager.TryPossess(chairB), "Concurrent possess during Entering must be rejected.");
            Assert.IsFalse(_manager.TryReleaseToSpirit(), "Release during Entering must be rejected.");
            Assert.Greater(_manager.RejectedTransitionRequests, beforeRejected);

            yield return WaitUntilState(PossessionState.Possessed, 1.0f);
            Assert.AreEqual(chairA, _manager.ActiveObject);
        }

        [UnityTest]
        public IEnumerator SingleControllerExclusivity_OnlyActiveControllerReceivesInput()
        {
            var chairA = CreateChair("Chair_A", new Vector3(-1.5f, 0.05f, 3f));
            var chairB = CreateChair("Chair_B", new Vector3(1.5f, 0.05f, 3f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chairA));
            yield return WaitUntilState(PossessionState.Possessed, 1.0f);

            Assert.IsFalse(_spirit.ControlEnabled, "Spirit control must be disabled while possessed.");
            Assert.IsTrue(_inputRouter.IsPossessedMapEnabled);
            Assert.IsFalse(_inputRouter.IsSpiritMapEnabled);

            int bMovesBefore = chairB.Controller.MoveCallsReceived;
            chairA.Controller.HandleMove(new Vector2(0f, 1f), Vector3.forward, Vector3.right);
            yield return WaitFrames(5);

            Assert.Greater(chairA.Controller.MoveCallsReceived, 0);
            Assert.AreEqual(bMovesBefore, chairB.Controller.MoveCallsReceived, "Inactive chair must never receive input.");
        }

        [UnityTest]
        public IEnumerator SafeExitSolver_RejectsWallHazardAndTrappedExit()
        {
            var chair = CreateChair("Chair_Trapped", new Vector3(0f, 0.05f, 0f));
            // Tightly wall in all 4 sides and ceiling so all 10 exit candidates fail.
            CreateBox("Trap_N", new Vector3(0f, 1.5f, 0.9f), new Vector3(3f, 3f, 0.5f), PhysicsLayers.Walkable);
            CreateBox("Trap_S", new Vector3(0f, 1.5f, -0.9f), new Vector3(3f, 3f, 0.5f), PhysicsLayers.Walkable);
            CreateBox("Trap_E", new Vector3(0.9f, 1.5f, 0f), new Vector3(0.5f, 3f, 3f), PhysicsLayers.Walkable);
            CreateBox("Trap_W", new Vector3(-0.9f, 1.5f, 0f), new Vector3(0.5f, 3f, 3f), PhysicsLayers.Walkable);
            CreateBox("Trap_Top", new Vector3(0f, 1.6f, 0f), new Vector3(3f, 0.5f, 3f), PhysicsLayers.Walkable);
            yield return WaitFixedSteps(3);

            bool found = _exitSolver.TryFindSafeExit(chair, Vector3.forward, out _);
            Assert.IsFalse(found, "Fully trapped chair must reject all exit candidates.");

            // Hazard volume check on an otherwise open chair
            var hazardChair = CreateChair("Chair_InHazard", new Vector3(10f, 0.05f, 0f));
            CreateBox("HazardZone", new Vector3(10f, 1.0f, 0f), new Vector3(6f, 3f, 6f), PhysicsLayers.Hazard, isTrigger: true);
            yield return WaitFixedSteps(3);

            bool foundInHazard = _exitSolver.TryFindSafeExit(hazardChair, Vector3.forward, out _);
            Assert.IsFalse(foundInHazard, "Exit candidates inside Hazard layer must be rejected.");
        }

        [UnityTest]
        public IEnumerator TransactionalSpiritHop_TargetInvalidatedMidFlight_RollsBackToOriginAndBreadcrumb()
        {
            var chairA = CreateChair("Chair_A", new Vector3(-1f, 0.05f, 3f));
            var chairB = CreateChair("Chair_B", new Vector3(2f, 0.05f, 3f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chairA));
            yield return WaitUntilState(PossessionState.Possessed, 1.0f);

            int rollbacksBefore = _manager.RollbackCount;
            Assert.IsTrue(_manager.TrySpiritHop(chairB));
            Assert.AreEqual(PossessionState.Hopping, _manager.CurrentState);

            // Invalidate destination mid-hop -> must roll back to origin chairA.
            chairB.SetCanBePossessed(false);
            yield return WaitUntilState(PossessionState.Possessed, 1.0f);

            Assert.AreEqual(chairA, _manager.ActiveObject, "Failed hop must roll back to valid origin.");
            Assert.Greater(_manager.RollbackCount, rollbacksBefore);

            // Now invalidate BOTH destination and origin mid-hop -> must recover Spirit cleanly.
            chairB.SetCanBePossessed(true);
            Assert.IsTrue(_manager.TrySpiritHop(chairB));
            chairB.SetCanBePossessed(false);
            chairA.SetCanBePossessed(false);
            yield return WaitUntilState(PossessionState.Spirit, 1.0f);

            Assert.IsTrue(_spirit.gameObject.activeInHierarchy, "Spirit must recover cleanly when both origin and destination fail.");
            Assert.IsTrue(_spirit.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator TargetSelector_BufferSaturation_UsesFallbackBufferAndFindsBestTarget()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Primary buffer saturated"));
            _selector.ConfigureBufferSizesForTest(primaryCapacity: 2, fallbackCapacity: 32);

            CreateChair("Chair_1", new Vector3(-2.5f, 0.05f, 4.0f));
            CreateChair("Chair_2", new Vector3(-1.2f, 0.05f, 4.0f));
            var bestChair = CreateChair("Chair_Center", new Vector3(0f, 0.05f, 3.2f));
            CreateChair("Chair_4", new Vector3(1.5f, 0.05f, 4.0f));
            yield return WaitFixedSteps(3);

            var selected = _selector.RefreshSelection(_spirit.transform.position, _cam.transform.position, Vector3.forward, null, false, true);
            Assert.IsTrue(_selector.BufferSaturated, "Primary buffer size 2 with 4 chairs must trigger saturation fallback.");
            Assert.AreEqual(bestChair, selected, "Fallback buffer must still evaluate and pick the centered closest chair.");
        }

        [UnityTest]
        public IEnumerator ResetDuringTransition_CancelsCleanlyReleasesReservationAndRestoresSpirit()
        {
            var chair = CreateChair("Chair_Reset", new Vector3(0f, 0.05f, 3.0f));
            yield return WaitFrames(2);

            Assert.IsTrue(_manager.TryPossess(chair));
            Assert.AreEqual(PossessionState.Entering, _manager.CurrentState);
            Assert.IsTrue(chair.IsReserved);

            _manager.ForceCancelAndReleaseForReset();

            Assert.AreEqual(PossessionState.Spirit, _manager.CurrentState);
            Assert.IsFalse(chair.IsReserved, "Reservation must be cleared on transition cancellation.");
            Assert.IsTrue(_spirit.gameObject.activeInHierarchy);
            Assert.IsTrue(_spirit.ControlEnabled);
        }

        private IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
                yield return null;
        }

        private IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }

        private IEnumerator WaitUntilState(PossessionState target, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (_manager.CurrentState != target && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.AreEqual(target, _manager.CurrentState, $"Timed out waiting for state {target} (current={_manager.CurrentState}).");
        }
    }
}
