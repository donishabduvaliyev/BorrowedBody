using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Pure static dipole and constrained-rail math for Electromagnet physics (EditMode-testable).
    /// </summary>
    public static class MagnetMath
    {
        public static float ComputeDipoleForceMagnitude(
            float distance,
            float maxRange,
            float baseForce,
            float maxForce,
            float targetStrength,
            float softening = 0.65f)
        {
            if (maxRange <= 1e-4f || distance >= maxRange || targetStrength <= 0f || baseForce <= 0f)
                return 0f;

            float d = Mathf.Max(0f, distance);
            float falloff = 1f - Mathf.Clamp01(d / maxRange);
            float safeSoft = Mathf.Max(0.1f, softening);
            float invSq = 1f / (d * d + safeSoft * safeSoft);
            float raw = baseForce * targetStrength * invSq * (0.35f + 0.65f * falloff);
            return Mathf.Clamp(raw, 0f, Mathf.Max(0f, maxForce));
        }

        public static float ComputeRailVelocityStep(
            float currentVelocity,
            float signedForce,
            float railMass,
            float damping,
            float maxSpeed,
            float deltaTime)
        {
            if (deltaTime <= 0f)
                return currentVelocity;

            float safeMass = Mathf.Max(0.25f, railMass);
            float accel = signedForce / safeMass;
            float nextVel = currentVelocity + accel * deltaTime;
            nextVel *= Mathf.Exp(-Mathf.Max(0f, damping) * deltaTime);
            float safeMax = Mathf.Max(0.05f, maxSpeed);
            return Mathf.Clamp(nextVel, -safeMax, safeMax);
        }
    }
}
