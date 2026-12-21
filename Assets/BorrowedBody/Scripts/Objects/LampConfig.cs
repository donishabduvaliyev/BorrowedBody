using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(fileName = "LampConfig", menuName = "BorrowedBody/Profiles/Lamp Config")]
    public sealed class LampConfig : ScriptableObject
    {
        [Header("Rigidbody & Shuffle")]
        [Min(1f)] public float mass = 8f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.25f, 0f);
        [Min(0.1f)] public float linearDamping = 4.5f;
        [Min(0.1f)] public float angularDamping = 3.0f;
        [Min(1f)] public float shuffleAcceleration = 12f;
        [Min(0.5f)] public float maxShuffleSpeed = 2.6f;

        [Header("UV Beam Modes")]
        [Range(5f, 60f)] public float wideHalfAngleDeg = 28f;
        [Min(2f)] public float wideRange = 9.0f;
        [Range(4f, 40f)] public float focusedHalfAngleDeg = 14f;
        [Min(2f)] public float focusedRange = 14.5f;

        [Header("Head Aiming")]
        [Min(30f)] public float headAimSpeedDeg = 240f;
        [Range(-70f, 0f)] public float minPitchDeg = -45f;
        [Range(0f, 70f)] public float maxPitchDeg = 55f;

        [Header("PD Upright Stabilization")]
        [Min(0f)] public float uprightKp = 44f;
        [Min(0f)] public float uprightKd = 9f;
        [Min(1f)] public float maxUprightTorque = 32f;
        [Min(0f)] public float selfRightUpImpulse = 3.5f;
        [Min(0.1f)] public float selfRightCooldown = 0.8f;
    }
}
