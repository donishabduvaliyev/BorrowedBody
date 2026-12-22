using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Pure static charge/decay math for WindTurbineSwitch (EditMode-testable).
    /// </summary>
    public static class WindTurbineMath
    {
        public static float ComputeNextCharge(
            float currentCharge,
            bool receivingWind,
            float windIntensity,
            float deltaTime,
            float chargeDuration,
            float decayDuration,
            float minWindIntensity = 0.20f)
        {
            float clampedCurrent = Mathf.Clamp01(currentCharge);
            if (deltaTime <= 0f)
                return clampedCurrent;

            if (receivingWind && windIntensity >= minWindIntensity)
            {
                float effectiveRate = Mathf.Clamp01(windIntensity) / Mathf.Max(0.05f, chargeDuration);
                return Mathf.Clamp01(clampedCurrent + effectiveRate * deltaTime);
            }

            float decayRate = 1f / Mathf.Max(0.1f, decayDuration);
            return Mathf.Clamp01(clampedCurrent - decayRate * deltaTime);
        }

        public static bool EvaluateActivatedState(
            bool currentlyActivated,
            float charge,
            float activateThreshold = 0.98f,
            float deactivateThreshold = 0.15f)
        {
            if (!currentlyActivated && charge >= activateThreshold)
                return true;
            if (currentlyActivated && charge <= deactivateThreshold)
                return false;
            return currentlyActivated;
        }
    }
}
