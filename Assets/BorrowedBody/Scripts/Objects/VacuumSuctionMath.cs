using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Pure static suction and anti-orbit tangential damping math for VacuumController.
    /// </summary>
    public static class VacuumSuctionMath
    {
        public static float ComputeSoftenedSuctionForce(float distance, float k, float epsilon, float maxForce)
        {
            float safeEps = Mathf.Max(1e-4f, epsilon);
            float safeDist = Mathf.Max(0f, distance);
            float force = Mathf.Max(0f, k) / (safeDist * safeDist + safeEps);
            return Mathf.Clamp(force, 0f, Mathf.Max(0f, maxForce));
        }

        public static Vector3 ApplyTangentialDamping(Vector3 velocity, Vector3 radialDirNormalized, float tangentialRetention)
        {
            if (radialDirNormalized.sqrMagnitude <= 1e-6f)
                return velocity;

            Vector3 radialDir = radialDirNormalized.normalized;
            float radialSpeed = Vector3.Dot(velocity, radialDir);
            Vector3 vParallel = radialDir * radialSpeed;
            Vector3 vPerp = velocity - vParallel;
            return vParallel + vPerp * Mathf.Clamp01(tangentialRetention);
        }
    }
}
