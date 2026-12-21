using UnityEngine;

namespace BorrowedBody.Possession
{
    /// <summary>
    /// Pure static utility-scoring math for TargetSelector (zero scene dependencies).
    /// </summary>
    public static class TargetScoringMath
    {
        public static float ComputeUtilityScore(
            Vector3 viewerPos,
            Vector3 camForward,
            Vector3 targetPos,
            float maxRange,
            float maxAimHalfAngleDeg,
            float aimWeight,
            float distWeight,
            bool isCurrentTarget,
            float hysteresisBonus,
            out bool insideAimCone)
        {
            Vector3 toTarget = targetPos - viewerPos;
            float distance = toTarget.magnitude;
            if (maxRange <= 1e-4f || distance > maxRange)
            {
                insideAimCone = false;
                return -1f;
            }

            Vector3 dirToTarget = distance > 1e-5f ? toTarget / distance : camForward;
            Vector3 fwd = camForward.sqrMagnitude > 1e-5f ? camForward.normalized : Vector3.forward;

            float cosAngle = Vector3.Dot(fwd, dirToTarget);
            float cosMax = Mathf.Cos(Mathf.Clamp(maxAimHalfAngleDeg, 1f, 179f) * Mathf.Deg2Rad);
            float denom = Mathf.Max(1e-4f, 1f - cosMax);

            float aimScore = Mathf.Clamp01((cosAngle - cosMax) / denom);
            insideAimCone = cosAngle >= cosMax;

            float distScore = Mathf.Clamp01(1f - (distance / maxRange));
            float score = (aimWeight * aimScore) + (distWeight * distScore);
            if (isCurrentTarget)
                score += hysteresisBonus;

            return score;
        }

        public static float ComputeBodyAwareUtilityScore(
            Vector3 bodyPos,
            Vector3 cameraPos,
            Vector3 camForward,
            Vector3 targetPos,
            float maxBodyRange,
            float maxAimHalfAngleDeg,
            float aimWeight,
            float distWeight,
            bool isCurrentTarget,
            float hysteresisBonus,
            bool isRecentlyReleased,
            out bool insideAimCone)
        {
            Vector3 bodyDelta = targetPos - bodyPos;
            float bodyDist = bodyDelta.magnitude;
            if (maxBodyRange <= 1e-4f || bodyDist > maxBodyRange)
            {
                insideAimCone = false;
                return -1f;
            }

            Vector3 toTargetFromCam = targetPos - cameraPos;
            float camDist = toTargetFromCam.magnitude;
            Vector3 dirToTarget = camDist > 1e-5f ? toTargetFromCam / camDist : camForward;
            Vector3 fwd = camForward.sqrMagnitude > 1e-5f ? camForward.normalized : Vector3.forward;

            float cosAngle = Vector3.Dot(fwd, dirToTarget);
            float cosMax = Mathf.Cos(Mathf.Clamp(maxAimHalfAngleDeg, 1f, 179f) * Mathf.Deg2Rad);
            float denom = Mathf.Max(1e-4f, 1f - cosMax);

            float aimScore = Mathf.Clamp01((cosAngle - cosMax) / denom);
            insideAimCone = cosAngle >= cosMax;

            float distScore = Mathf.Clamp01(1f - (bodyDist / maxBodyRange));
            float score = (aimWeight * aimScore) + (distWeight * distScore);

            // Strongly penalize targets located behind the Spirit body relative to camera look direction.
            Vector3 camFlat = Vector3.ProjectOnPlane(fwd, Vector3.up);
            Vector3 bodyFlat = Vector3.ProjectOnPlane(bodyDelta, Vector3.up);
            if (bodyDist > 0.65f && camFlat.sqrMagnitude > 1e-4f && bodyFlat.sqrMagnitude > 1e-4f)
            {
                if (Vector3.Dot(camFlat.normalized, bodyFlat.normalized) < -0.15f)
                    score -= 0.50f;
            }

            if (isRecentlyReleased)
                score -= 0.25f;
            else if (isCurrentTarget)
                score += hysteresisBonus;

            return score;
        }
    }
}
