using System.Collections;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Player;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase1FoundationPlayModeTests
    {
        private GameObject _root;
        private SpiritConfig _spiritConfig;
        private CameraProfile _cameraProfile;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("TestSandboxRoot");
            _spiritConfig = ScriptableObject.CreateInstance<SpiritConfig>();
            _cameraProfile = ScriptableObject.CreateInstance<CameraProfile>();
            _cameraProfile.orbitRadius = 5f;
            _cameraProfile.verticalOffset = 0.5f;
            _cameraProfile.blendTime = 0.05f;
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.Destroy(_root);
            if (_spiritConfig != null)
                Object.Destroy(_spiritConfig);
            if (_cameraProfile != null)
                Object.Destroy(_cameraProfile);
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

        private SpiritController CreateSpirit(Vector3 position, Transform camRef = null)
        {
            var go = new GameObject("TestSpirit");
            go.layer = PhysicsLayers.Spirit;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = position;

            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = 0.35f;
            cap.height = 1.0f;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            go.AddComponent<SpiritBreadcrumbTracker>();
            var controller = go.AddComponent<SpiritController>();
            controller.Initialize(_spiritConfig, null, camRef);
            return controller;
        }

        [UnityTest]
        public IEnumerator Spirit_StabilizesAtTargetHoverHeight_OnFlatFloor()
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), PhysicsLayers.Walkable);
            var spirit = CreateSpirit(new Vector3(0f, 1.65f, 0f));

            yield return WaitFixedSteps(120);

            Assert.IsTrue(spirit.IsGrounded, "Spirit should detect walkable floor.");
            Assert.That(spirit.transform.position.y, Is.EqualTo(_spiritConfig.targetHoverHeight).Within(0.18f));
            Assert.That(Mathf.Abs(spirit.Body.linearVelocity.y), Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator Spirit_ClimbsWalkableRamp_WhileMaintainingHover()
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 30f), PhysicsLayers.Walkable);
            var ramp = CreateBox("Ramp", new Vector3(0f, 0.8f, 4.5f), new Vector3(4f, 0.4f, 8f), PhysicsLayers.Walkable);
            ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);

            var camPivot = new GameObject("CamPivot").transform;
            camPivot.SetParent(_root.transform, false);
            camPivot.rotation = Quaternion.identity;

            var spirit = CreateSpirit(new Vector3(0f, _spiritConfig.targetHoverHeight, -1.5f), camPivot);
            yield return WaitFixedSteps(30);

            float startY = spirit.transform.position.y;
            spirit.SetOverrideMoveInput(new Vector2(0f, 1f));
            yield return WaitFixedSteps(90);
            spirit.SetOverrideMoveInput(Vector2.zero);

            Assert.Greater(spirit.transform.position.z, 2.5f, "Spirit should have moved up the ramp.");
            Assert.Greater(spirit.transform.position.y, startY + 0.5f, "Spirit Y should rise smoothly while climbing.");
            Assert.IsTrue(spirit.IsGrounded, "Spirit should remain grounded over the walkable ramp.");
        }

        [UnityTest]
        public IEnumerator Spirit_MissingGroundAndOOB_RecoversToLastSafeBreadcrumb()
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(6f, 1f, 6f), PhysicsLayers.Walkable);
            var spirit = CreateSpirit(new Vector3(0f, _spiritConfig.targetHoverHeight, 0f));

            // Settle to record a valid grounded breadcrumb.
            yield return WaitFixedSteps(45);
            Assert.IsTrue(spirit.IsGrounded);
            Vector3 recordedBreadcrumb = spirit.Breadcrumbs.LastSafePosition;

            // Place Spirit over empty void well outside floor bounds.
            spirit.Body.position = new Vector3(20f, 1.5f, 0f);
            spirit.transform.position = new Vector3(20f, 1.5f, 0f);
            spirit.Body.linearVelocity = Vector3.zero;

            yield return WaitFixedSteps(20);
            Assert.IsTrue(spirit.IsMissingGround, "Spirit over void must flag IsMissingGround.");
            Assert.GreaterOrEqual(spirit.Body.linearVelocity.y, -_spiritConfig.maxFallSpeed - 0.5f, "Fall speed must stay clamped.");

            bool recovered = false;
            spirit.RecoveredToBreadcrumb += () => recovered = true;

            // Push below OOB threshold and step physics.
            spirit.Body.position = new Vector3(20f, _spiritConfig.oobMinY - 1f, 0f);
            spirit.transform.position = new Vector3(20f, _spiritConfig.oobMinY - 1f, 0f);
            yield return WaitFixedSteps(5);

            Assert.IsTrue(recovered, "Spirit should recover automatically when falling below oobMinY.");
            Assert.That(Vector3.Distance(spirit.transform.position, recordedBreadcrumb), Is.LessThan(0.5f));
            Assert.That(spirit.Body.linearVelocity.magnitude, Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator Spirit_PassesThroughThinBarrier_WhilePossessableIsBlocked()
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), PhysicsLayers.Walkable);
            CreateBox("ThinBarrierWall", new Vector3(0f, 1.5f, 2f), new Vector3(10f, 3f, 0.2f), PhysicsLayers.ThinBarrier);

            var camPivot = new GameObject("CamPivot").transform;
            camPivot.SetParent(_root.transform, false);
            camPivot.rotation = Quaternion.identity;

            var spirit = CreateSpirit(new Vector3(-1.5f, _spiritConfig.targetHoverHeight, 0f), camPivot);
            spirit.SetOverrideMoveInput(new Vector2(0f, 1f));

            var crate = CreateBox("PossessableCrate", new Vector3(1.5f, 0.45f, 0f), new Vector3(0.8f, 0.8f, 0.8f), PhysicsLayers.Possessable);
            var crateRb = crate.AddComponent<Rigidbody>();
            crateRb.mass = 2f;
            crateRb.constraints = RigidbodyConstraints.FreezeRotation;

            for (int i = 0; i < 90; i++)
            {
                crateRb.AddForce(Vector3.forward * 15f, ForceMode.Acceleration);
                yield return new WaitForFixedUpdate();
            }
            spirit.SetOverrideMoveInput(Vector2.zero);

            Assert.Greater(spirit.transform.position.z, 3.0f, "Spirit must pass through ThinBarrier.");
            Assert.Less(crate.transform.position.z, 1.9f, "Possessable crate must be blocked by ThinBarrier.");
        }

        [UnityTest]
        public IEnumerator CameraDirector_Deoccludes_WhenWallBlocksLineOfSight()
        {
            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), PhysicsLayers.Walkable);
            // Wall placed at z = -2.0 blocking orbit radius 5.0 behind target at (0, 1, 0).
            CreateBox("BlockingWall", new Vector3(0f, 2.0f, -2.0f), new Vector3(12f, 4f, 0.4f), PhysicsLayers.CameraBlocker);

            var target = new GameObject("Target").transform;
            target.SetParent(_root.transform, false);
            target.position = new Vector3(0f, 1.0f, 0f);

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

            var director = vcamGo.AddComponent<CameraDirector>();
            director.ConfigureReferences(vcam, null, null, proxy);
            director.SetTarget(target, _cameraProfile, snapImmediately: true);
            director.SetOrbitAngles(0f, 0f); // Camera looks toward +Z from -Z.

            yield return null;
            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();
            yield return null;

            float camDistToTarget = Vector3.Distance(camGo.transform.position, proxy.position);
            Assert.Less(camDistToTarget, 2.3f, $"CinemachineDeoccluder should pull camera in front of wall at z=-2.0 (actual dist={camDistToTarget:F2}).");
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
