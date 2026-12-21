using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(fileName = "VacuumConfig", menuName = "BorrowedBody/Profiles/Vacuum Config")]
    public sealed class VacuumConfig : ScriptableObject
    {
        [Header("Rigidbody & Steering")]
        [Min(1f)] public float mass = 16f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.25f, 0f);
        [Min(0.1f)] public float linearDamping = 1.6f;
        [Min(0.1f)] public float angularDamping = 2.5f;
        [Min(1f)] public float moveAcceleration = 20f;
        [Min(1f)] public float maxSpeed = 6.2f;
        [Min(10f)] public float turnSpeedDegPerSec = 340f;

        [Header("Suction Intake & HoldSocket")]
        [Min(1f)] public float suctionRange = 7.5f;
        [Range(10f, 75f)] public float suctionConeHalfAngleDeg = 34f;
        [Min(1f)] public float suctionK = 150f;
        [Min(0.05f)] public float suctionEpsilon = 0.45f;
        [Min(1f)] public float maxSuctionForce = 95f;
        [Min(1f)] public float maxSuctionAccel = 42f;
        [Range(0f, 1f)] public float tangentialRetention = 0.70f;
        [Min(0.2f)] public float captureRadius = 1.0f;
        [Min(0.1f)] public float maxCapturableMass = 5.0f;
        [Min(1f)] public float launchImpulse = 13.5f;

        [Header("PD Upright Stabilization")]
        [Min(0f)] public float uprightKp = 46f;
        [Min(0f)] public float uprightKd = 9.5f;
        [Min(1f)] public float maxUprightTorque = 36f;
        [Min(0f)] public float selfRightUpImpulse = 4.0f;
        [Min(0.1f)] public float selfRightCooldown = 0.8f;
    }
}
