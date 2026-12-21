using System;
using UnityEngine;

namespace BorrowedBody.Player
{
    public readonly struct GroundRayHit
    {
        public readonly bool HasHit;
        public readonly float Distance;
        public readonly Vector3 Normal;

        public GroundRayHit(bool hasHit, float distance, Vector3 normal)
        {
            HasHit = hasHit;
            Distance = distance;
            Normal = normal;
        }
    }

    /// <summary>
    /// Pure static math helpers for the 5-point PD spring-damper Spirit hover controller.
    /// Zero Unity scene dependencies so all invariants are directly unit-testable in EditMode.
    /// </summary>
    public static class SpiritHoverMath
    {
        public static bool EvaluateGroundSample(
            ReadOnlySpan<GroundRayHit> hits,
            float maxWalkableSlopeDeg,
            out float averageDistance,
            out Vector3 averageNormal,
            out int validHitCount)
        {
            float distanceSum = 0f;
            Vector3 normalSum = Vector3.zero;
            validHitCount = 0;

            float minNormalY = Mathf.Cos(Mathf.Clamp(maxWalkableSlopeDeg, 0f, 89f) * Mathf.Deg2Rad);

            for (int i = 0; i < hits.Length; i++)
            {
                GroundRayHit hit = hits[i];
                if (!hit.HasHit)
                    continue;

                Vector3 n = hit.Normal.normalized;
                if (n.y < minNormalY)
                    continue;

                distanceSum += hit.Distance;
                normalSum += n;
                validHitCount++;
            }

            if (validHitCount == 0)
            {
                averageDistance = 0f;
                averageNormal = Vector3.up;
                return false;
            }

            averageDistance = distanceSum / validHitCount;
            averageNormal = normalSum.sqrMagnitude > 1e-6f ? normalSum.normalized : Vector3.up;
            return true;
        }

        public static float ComputeVerticalHoverAcceleration(
            float targetHeight,
            float currentHeight,
            float verticalVelocity,
            float kp,
            float kd,
            float maxAcceleration)
        {
            float error = targetHeight - currentHeight;
            float accel = (kp * error) - (kd * verticalVelocity);
            float limit = Mathf.Max(0f, maxAcceleration);
            return Mathf.Clamp(accel, -limit, limit);
        }

        public static Vector3 ComputeHorizontalAcceleration(
            Vector3 targetVelocity,
            Vector3 currentVelocity,
            float accelGain,
            float maxAcceleration)
        {
            Vector3 delta = new Vector3(
                targetVelocity.x - currentVelocity.x,
                0f,
                targetVelocity.z - currentVelocity.z);

            Vector3 accel = delta * Mathf.Max(0f, accelGain);
            float limit = Mathf.Max(0f, maxAcceleration);
            if (accel.sqrMagnitude > limit * limit)
                accel = accel.normalized * limit;

            return accel;
        }

        public static Vector3 ProjectMoveInputToGround(
            Vector2 moveInput,
            Vector3 cameraForward,
            Vector3 cameraRight)
        {
            if (moveInput.sqrMagnitude <= 1e-6f)
                return Vector3.zero;

            Vector3 fwd = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            Vector3 right = Vector3.ProjectOnPlane(cameraRight, Vector3.up);

            if (fwd.sqrMagnitude > 1e-6f) fwd.Normalize();
            if (right.sqrMagnitude > 1e-6f) right.Normalize();

            Vector3 dir = (fwd * moveInput.y) + (right * moveInput.x);
            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            return dir;
        }
    }
}
