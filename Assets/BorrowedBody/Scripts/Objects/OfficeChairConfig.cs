using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(fileName = "OfficeChairConfig", menuName = "BorrowedBody/Profiles/Office Chair Config")]
    public sealed class OfficeChairConfig : ScriptableObject
    {
        [Header("Rigidbody & Stability")]
        [Min(1f)] public float mass = 14f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.32f, 0f);
        [Min(0.05f)] public float baseLinearDamping = 1.0f;
        [Min(0.05f)] public float brakeLinearDamping = 6.5f;
        [Min(0.05f)] public float angularDamping = 2.0f;

        [Header("Caster Movement")]
        [Min(1f)] public float moveAcceleration = 26f;
        [Min(1f)] public float maxSpeed = 8.5f;
        [Min(0f)] public float lateralGrip = 7.5f;
        [Min(10f)] public float turnSpeedDegPerSec = 420f;

        [Header("Actions")]
        [Min(0f)] public float boostImpulse = 7.0f;
        [Min(0.1f)] public float boostCooldown = 1.0f;
        [Min(0.1f)] public float brakeDuration = 0.35f;
        [Min(0f)] public float selfRightUpImpulse = 4.5f;
        [Min(0.1f)] public float selfRightCooldown = 0.8f;

        [Header("PD Upright Stabilization")]
        [Min(0f)] public float uprightKp = 42f;
        [Min(0f)] public float uprightKd = 8.5f;
        [Min(1f)] public float maxUprightTorque = 35f;
        [Range(0f, 1f)] public float unpossessedUprightFactor = 0.25f;
    }
}
