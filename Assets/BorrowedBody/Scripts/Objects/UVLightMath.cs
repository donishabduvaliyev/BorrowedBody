using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Pure static spotlight cone evaluation math matching UVRevealSurface.shader.
    /// </summary>
    public static class UVLightMath
    {
        public static bool EvaluateSpotCone(
            Vector3 lightPos,
            Vector3 lightDir,
            Vector3 targetPos,
            float range,
            float spotHalfAngleDeg,
            out float intensity)
        {
            intensity = 0f;
            if (range <= 1e-4f || lightDir.sqrMagnitude <= 1e-6f)
                return false;

            Vector3 toTarget = targetPos - lightPos;
            float dist = toTarget.magnitude;
            if (dist > range)
                return false;

            Vector3 dirNorm = dist > 1e-5f ? toTarget / dist : lightDir.normalized;
            Vector3 fwd = lightDir.normalized;
            float cosAngle = Vector3.Dot(dirNorm, fwd);
            float outerCos = Mathf.Cos(Mathf.Clamp(spotHalfAngleDeg, 1f, 89f) * Mathf.Deg2Rad);

            if (cosAngle < outerCos)
                return false;

            float angleFactor = Mathf.Clamp01((cosAngle - outerCos) / Mathf.Max(1e-4f, 1f - outerCos));
            float distFactor = Mathf.Clamp01(1f - (dist / range));
            intensity = Mathf.Clamp01(angleFactor * distFactor * 1.5f);
            return intensity > 0f;
        }
    }
}
