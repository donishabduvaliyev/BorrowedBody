using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(menuName = "BorrowedBody/Objects/Trolley Config", fileName = "TrolleyConfig")]
    public sealed class TrolleyConfig : ScriptableObject
    {
        [Header("Chassis Physics")]
        public float mass = 35f;
        public float moveSpeed = 4.6f;
        public float accelGain = 12f;
        public float maxHorizontalAccel = 26f;
        public float turnSpeedDeg = 95f;
        public float linearDamping = 2.2f;
        public float lockedLinearDamping = 18f;
        public float angularDamping = 5.0f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.22f, 0f);

        [Header("Upright Stabilization")]
        public float uprightKp = 48f;
        public float uprightKd = 10f;
        public float maxUprightTorque = 50f;

        [Header("Cargo Retention & Tilt-Dump")]
        public float maxCargoMass = 60f;
        public float cargoFollowGain = 14f;
        public float maxCargoFollowAccel = 18f;
        public float dumpTiltAngleDeg = 38f;
        public float dumpDurationSeconds = 0.85f;
        public float dumpLaunchSpeed = 4.2f;
        public float maxSafeTiltDeg = 45f;
    }
}
