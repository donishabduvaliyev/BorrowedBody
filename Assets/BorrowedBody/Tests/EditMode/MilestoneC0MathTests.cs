using BorrowedBody.Atmosphere;
using BorrowedBody.Objects;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class MilestoneC0MathTests
    {
        [Test]
        public void MagnetMath_DipoleForceClampsAndFadesSmoothlyAtMaxRange()
        {
            float near = MagnetMath.ComputeDipoleForceMagnitude(0.1f, 6.5f, 120f, 165f, 1.0f);
            float mid = MagnetMath.ComputeDipoleForceMagnitude(3.0f, 6.5f, 120f, 165f, 1.0f);
            float outOfRange = MagnetMath.ComputeDipoleForceMagnitude(6.5f, 6.5f, 120f, 165f, 1.0f);

            Assert.AreEqual(165f, near, 0.01f);
            Assert.Greater(mid, 0f);
            Assert.Less(mid, near);
            Assert.AreEqual(0f, outOfRange, 0.0001f);
        }

        [Test]
        public void MagnetMath_RailVelocityStepClampsMaxSpeedAndDamps()
        {
            float v = MagnetMath.ComputeRailVelocityStep(0f, 5000f, 10f, 2f, 1.6f, 0.2f);
            Assert.AreEqual(1.6f, v, 0.0001f);

            float damped = MagnetMath.ComputeRailVelocityStep(1.5f, 0f, 10f, 5.5f, 1.6f, 0.2f);
            Assert.Less(damped, 1.5f);
            Assert.Greater(damped, 0f);
        }

        [Test]
        public void TrolleyMath_CargoStabilizationMatchesVelocityAndClampsAccel()
        {
            Vector3 accel = TrolleyMath.ComputeCargoStabilizationAccel(new Vector3(4f, 0f, 0f), Vector3.zero, 14f, 18f);
            Assert.AreEqual(18f, accel.magnitude, 0.01f);
            Assert.Greater(accel.x, 0f);

            Vector3 matched = TrolleyMath.ComputeCargoStabilizationAccel(new Vector3(2f, 0f, 1f), new Vector3(2f, 0f, 1f), 14f, 18f);
            Assert.AreEqual(0f, matched.magnitude, 0.0001f);
        }

        [Test]
        public void SunlightBeamMath_ReflectsAccuratelyAndChecksCatchCone()
        {
            Vector3 refl = SunlightBeamMath.ComputeReflectedDirection(new Vector3(0f, -1f, 0f), new Vector3(0f, 0.7071f, 0.7071f));
            Assert.Greater(refl.z, 0.99f);

            Assert.IsTrue(SunlightBeamMath.IsReceptorAligned(Vector3.zero, Vector3.forward, new Vector3(0.4f, 0f, 6f), 12f, 1.1f, 12f));
            Assert.IsFalse(SunlightBeamMath.IsReceptorAligned(Vector3.zero, Vector3.forward, new Vector3(3.0f, 0f, 6f), 12f, 1.1f, 12f));
            Assert.IsFalse(SunlightBeamMath.IsReceptorAligned(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f), 12f, 1.1f, 12f));
        }

        [Test]
        public void AtmosphereDirector_ComputesTensionTierFromProgressAndDisplacement()
        {
            Assert.AreEqual(0, AtmosphereDirector.ComputeTensionTier(0, 0, 0));
            Assert.AreEqual(1, AtmosphereDirector.ComputeTensionTier(0, 0, 2));
            Assert.AreEqual(1, AtmosphereDirector.ComputeTensionTier(1, 0, 0));
            Assert.AreEqual(2, AtmosphereDirector.ComputeTensionTier(2, 1, 0));
            Assert.AreEqual(2, AtmosphereDirector.ComputeTensionTier(0, 2, 0));
            Assert.AreEqual(3, AtmosphereDirector.ComputeTensionTier(0, 3, 0));
        }
    }
}
