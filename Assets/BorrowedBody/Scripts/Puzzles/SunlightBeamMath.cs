using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Pure static ray/reflection alignment math for Conservatory daylight mirror puzzles.
    /// </summary>
    public static class SunlightBeamMath
    {
        public static Vector3 ComputeReflectedDirection(Vector3 incomingDir, Vector3 mirrorNormal)
        {
            if (incomingDir.sqrMagnitude < 1e-6f || mirrorNormal.sqrMagnitude < 1e-6f)
                return Vector3.forward;
            return Vector3.Reflect(incomingDir.normalized, mirrorNormal.normalized).normalized;
        }

        public static bool IsReceptorAligned(
            Vector3 beamOrigin,
            Vector3 beamDir,
            Vector3 receptorPos,
            float maxRange,
            float catchRadius,
            float maxAngleDeg = 12f)
        {
            if (beamDir.sqrMagnitude < 1e-6f || maxRange <= 0f)
                return false;

            Vector3 dir = beamDir.normalized;
            Vector3 toTarget = receptorPos - beamOrigin;
            float proj = Vector3.Dot(toTarget, dir);
            if (proj <= 0f || proj > maxRange)
                return false;

            Vector3 closest = beamOrigin + dir * proj;
            float perpDist = Vector3.Distance(closest, receptorPos);
            float angle = Vector3.Angle(dir, toTarget);
            return perpDist <= catchRadius && angle <= maxAngleDeg;
        }
    }
}
