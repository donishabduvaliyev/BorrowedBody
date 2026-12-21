using BorrowedBody.Objects;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class Phase3ObjectMathTests
    {
        [Test]
        public void AeroZoneMath_AttenuatesWithDistance_AndClampsForceAndRecoil()
        {
            float near = AeroZoneMath.ComputeWindForceMagnitude(1f, 9f, 1f, 1f, 34f, 45f);
            float far = AeroZoneMath.ComputeWindForceMagnitude(7f, 9f, 1f, 1f, 34f, 45f);
            float outOfRange = AeroZoneMath.ComputeWindForceMagnitude(10f, 9f, 1f, 1f, 34f, 45f);

            Assert.Greater(near, far);
            Assert.AreEqual(0f, outOfRange);

            float clampedForce = AeroZoneMath.ComputeWindForceMagnitude(0f, 9f, 1f, 10f, 100f, 45f);
            Assert.That(clampedForce, Is.EqualTo(45f).Within(1e-5f));

            float clampedAccel = AeroZoneMath.ComputeClampedTargetAcceleration(45f, 0.1f, 26f);
            Assert.That(clampedAccel, Is.EqualTo(26f).Within(1e-5f));

            Assert.AreEqual(0f, AeroZoneMath.ComputeBoundedRecoilAcceleration(1f, 10f, 5.5f, 5.5f));
            Assert.Greater(AeroZoneMath.ComputeBoundedRecoilAcceleration(1f, 10f, 2.0f, 5.5f), 0f);
        }

        [Test]
        public void UVLightMath_EvaluatesConeRangeAndCenterFalloff()
        {
            bool insideCenter = UVLightMath.EvaluateSpotCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 4f), 10f, 28f, out float centerInt);
            bool insideEdge = UVLightMath.EvaluateSpotCone(Vector3.zero, Vector3.forward, new Vector3(1.5f, 0f, 4f), 10f, 28f, out float edgeInt);
            bool outsideCone = UVLightMath.EvaluateSpotCone(Vector3.zero, Vector3.forward, new Vector3(5f, 0f, 2f), 10f, 28f, out _);
            bool outOfRange = UVLightMath.EvaluateSpotCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 12f), 10f, 28f, out _);

            Assert.IsTrue(insideCenter);
            Assert.IsTrue(insideEdge);
            Assert.Greater(centerInt, edgeInt);
            Assert.IsFalse(outsideCone);
            Assert.IsFalse(outOfRange);
        }

        [Test]
        public void VacuumSuctionMath_SoftenedInverseSquare_AndTangentialDamping()
        {
            float atZero = VacuumSuctionMath.ComputeSoftenedSuctionForce(0f, 48f, 0.45f, 60f);
            Assert.IsFalse(float.IsNaN(atZero));
            Assert.IsFalse(float.IsInfinity(atZero));
            Assert.That(atZero, Is.EqualTo(60f).Within(1e-5f));

            float atFar = VacuumSuctionMath.ComputeSoftenedSuctionForce(5f, 48f, 0.45f, 60f);
            Assert.Less(atFar, atZero);

            // Tangential damping preserves inward radial velocity and reduces sideways orbiting velocity.
            Vector3 vel = new Vector3(5f, 0f, 4f); // +Z radial inward, +X tangential
            Vector3 damped = VacuumSuctionMath.ApplyTangentialDamping(vel, Vector3.forward, 0.5f);
            Assert.That(damped.z, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(damped.x, Is.EqualTo(2.5f).Within(1e-5f));
        }
    }
}
