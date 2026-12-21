using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Player;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class SpiritHoverMathTests
    {
        [Test]
        public void VerticalHover_AtTargetWithZeroVelocity_ReturnsZero()
        {
            float accel = SpiritHoverMath.ComputeVerticalHoverAcceleration(1.15f, 1.15f, 0f, 55f, 13f, 40f);
            Assert.That(accel, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void VerticalHover_BelowTarget_PushesUp_AboveTarget_PushesDown()
        {
            float pushUp = SpiritHoverMath.ComputeVerticalHoverAcceleration(1.15f, 0.8f, 0f, 55f, 13f, 40f);
            float pushDown = SpiritHoverMath.ComputeVerticalHoverAcceleration(1.15f, 1.6f, 0f, 55f, 13f, 40f);
            Assert.Greater(pushUp, 0f);
            Assert.Less(pushDown, 0f);
        }

        [Test]
        public void VerticalHover_DampingOpposesVerticalVelocity()
        {
            float movingUp = SpiritHoverMath.ComputeVerticalHoverAcceleration(1.15f, 1.15f, 2f, 55f, 13f, 40f);
            float movingDown = SpiritHoverMath.ComputeVerticalHoverAcceleration(1.15f, 1.15f, -2f, 55f, 13f, 40f);
            Assert.Less(movingUp, 0f);
            Assert.Greater(movingDown, 0f);
        }

        [Test]
        public void VerticalHover_ExtremeError_ClampsToMaxAcceleration()
        {
            float up = SpiritHoverMath.ComputeVerticalHoverAcceleration(100f, 0f, 0f, 55f, 13f, 35f);
            float down = SpiritHoverMath.ComputeVerticalHoverAcceleration(0f, 100f, 0f, 55f, 13f, 35f);
            Assert.That(up, Is.EqualTo(35f).Within(1e-5f));
            Assert.That(down, Is.EqualTo(-35f).Within(1e-5f));
        }

        [Test]
        public void EvaluateGroundSample_IgnoresMissesAndRejectsSteepSlopes()
        {
            Vector3 steepNormal = Quaternion.Euler(0f, 0f, 65f) * Vector3.up;
            var hits = new[]
            {
                new GroundRayHit(false, 0f, Vector3.up),
                new GroundRayHit(true, 1.0f, Vector3.up),
                new GroundRayHit(true, 1.4f, Vector3.up),
                new GroundRayHit(true, 0.2f, steepNormal),
                new GroundRayHit(false, 0f, Vector3.up)
            };

            bool ok = SpiritHoverMath.EvaluateGroundSample(hits, 42f, out float avgDist, out Vector3 avgNormal, out int count);
            Assert.IsTrue(ok);
            Assert.AreEqual(2, count);
            Assert.That(avgDist, Is.EqualTo(1.2f).Within(1e-4f));
            Assert.That(avgNormal.y, Is.GreaterThan(0.99f));
        }

        [Test]
        public void EvaluateGroundSample_AllMissOrSteep_ReturnsFalse()
        {
            var hits = new[]
            {
                new GroundRayHit(false, 0f, Vector3.up),
                new GroundRayHit(true, 0.5f, Vector3.right)
            };

            bool ok = SpiritHoverMath.EvaluateGroundSample(hits, 42f, out float avgDist, out _, out int count);
            Assert.IsFalse(ok);
            Assert.AreEqual(0, count);
            Assert.AreEqual(0f, avgDist);
        }

        [Test]
        public void ProjectMoveInputToGround_RemovesVerticalComponentAndNormalizes()
        {
            Vector3 fwd = new Vector3(0f, 0.8f, 0.6f).normalized;
            Vector3 right = new Vector3(1f, 0.3f, 0f).normalized;

            Vector3 dir = SpiritHoverMath.ProjectMoveInputToGround(new Vector2(1f, 1f), fwd, right);
            Assert.That(dir.y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(dir.magnitude, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void InputRouter_SetMode_EnforcesExclusiveActionMaps()
        {
            var go = new GameObject("TestInputRouter");
            var router = go.AddComponent<InputRouter>();
            try
            {
                router.InitializeForTests();

                router.SetMode(InputMode.Spirit);
                Assert.IsTrue(router.IsSpiritMapEnabled);
                Assert.IsFalse(router.IsPossessedMapEnabled);
                Assert.IsFalse(router.IsUiMapEnabled);

                router.SetMode(InputMode.Possessed);
                Assert.IsFalse(router.IsSpiritMapEnabled);
                Assert.IsTrue(router.IsPossessedMapEnabled);
                Assert.IsFalse(router.IsUiMapEnabled);

                router.SetMode(InputMode.UI);
                Assert.IsFalse(router.IsSpiritMapEnabled);
                Assert.IsFalse(router.IsPossessedMapEnabled);
                Assert.IsTrue(router.IsUiMapEnabled);

                router.SetMode(InputMode.Locked);
                Assert.IsFalse(router.IsSpiritMapEnabled);
                Assert.IsFalse(router.IsPossessedMapEnabled);
                Assert.IsFalse(router.IsUiMapEnabled);
            }
            finally
            {
                router.DisposeForTests();
                Object.DestroyImmediate(go);
            }
        }
    }
}
