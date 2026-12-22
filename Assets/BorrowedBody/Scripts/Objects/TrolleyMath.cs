using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Pure static cargo retention math for Utility Trolley (EditMode-testable).
    /// </summary>
    public static class TrolleyMath
    {
        public static Vector3 ComputeCargoStabilizationAccel(
            Vector3 trolleyVelocity,
            Vector3 cargoVelocity,
            float followGain,
            float maxAccel)
        {
            Vector3 delta = trolleyVelocity - cargoVelocity;
            delta.y *= 0.25f; // Let gravity keep cargo firmly seated against the tray floor.
            Vector3 accel = delta * Mathf.Max(0f, followGain);
            float safeMax = Mathf.Max(0f, maxAccel);
            if (accel.sqrMagnitude > safeMax * safeMax)
                accel = accel.normalized * safeMax;
            return accel;
        }
    }
}
