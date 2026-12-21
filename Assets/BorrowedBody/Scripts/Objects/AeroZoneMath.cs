using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Pure static aerodynamic math for Fan AeroZone propulsion and bounded Newtonian recoil.
    /// </summary>
    public static class AeroZoneMath
    {
        public static float ComputeWindForceMagnitude(
            float distance,
            float maxRange,
            float rpmFactor,
            float exposedArea,
            float baseForce,
            float maxForce)
        {
            if (maxRange <= 1e-4f || distance >= maxRange || rpmFactor <= 0f || exposedArea <= 0f)
                return 0f;

            float normDist = Mathf.Clamp01(distance / maxRange);
            float attenuation = (1f - normDist) * (1f - normDist);
            float rawForce = baseForce * attenuation * Mathf.Clamp01(rpmFactor) * exposedArea;
            return Mathf.Clamp(rawForce, 0f, Mathf.Max(0f, maxForce));
        }

        public static float ComputeClampedTargetAcceleration(float forceMagnitude, float targetMass, float maxTargetAccel)
        {
            float safeMass = Mathf.Max(0.05f, targetMass);
            float accel = Mathf.Max(0f, forceMagnitude) / safeMass;
            return Mathf.Min(accel, Mathf.Max(0f, maxTargetAccel));
        }

        public static float ComputeBoundedRecoilAcceleration(
            float rpmFactor,
            float recoilAccel,
            float currentBackwardSpeed,
            float maxRecoilSpeed)
        {
            if (rpmFactor <= 0f || currentBackwardSpeed >= maxRecoilSpeed)
                return 0f;

            return Mathf.Clamp(rpmFactor * recoilAccel, 0f, Mathf.Max(0f, recoilAccel));
        }
    }
}
