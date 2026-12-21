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
    }
}
