using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(menuName = "BorrowedBody/Objects/Magnet Config", fileName = "MagnetConfig")]
    public sealed class MagnetConfig : ScriptableObject
    {
        [Header("Chassis Physics")]
        public float mass = 18f;
        public float moveSpeed = 5.0f;
        public float accelGain = 14f;
        public float maxHorizontalAccel = 26f;
        public float turnSpeedDeg = 160f;
        public float linearDamping = 2.0f;
        public float angularDamping = 4.0f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.18f, 0f);

        [Header("Upright Stabilization")]
        public float uprightKp = 42f;
        public float uprightKd = 8f;
        public float maxUprightTorque = 45f;
        public float selfRightCooldown = 0.8f;
        public float selfRightUpImpulse = 5.5f;

        [Header("Dipole Field")]
        public float maxRange = 6.5f;
        public float baseForce = 520f;
        public float maxForce = 650f;
        public float maxTargetAccel = 32f;
        public float softening = 0.85f;
        public float polarityToggleCooldown = 0.15f;
    }
}
