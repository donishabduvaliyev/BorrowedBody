using UnityEngine;

namespace BorrowedBody.Objects
{
    [CreateAssetMenu(fileName = "FanConfig", menuName = "BorrowedBody/Profiles/Fan Config")]
    public sealed class FanConfig : ScriptableObject
    {
        [Header("Rigidbody & Brake")]
        [Min(1f)] public float mass = 12f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.25f, 0f);
        [Min(0.1f)] public float brakedLinearDamping = 8.0f;
        [Min(0.1f)] public float unbrakedLinearDamping = 1.2f;
        [Min(0.1f)] public float angularDamping = 3.0f;

        [Header("Aiming")]
        [Min(10f)] public float pivotYawSpeedDeg = 130f;
        [Min(10f)] public float headPitchSpeedDeg = 75f;
        [Range(-60f, 0f)] public float minHeadPitchDeg = -20f;
        [Range(0f, 60f)] public float maxHeadPitchDeg = 25f;

        [Header("Volumetric AeroZone")]
        [Min(1f)] public float windRange = 9.0f;
        [Min(0.3f)] public float windHalfWidth = 1.5f;
        [Min(0.3f)] public float windHalfHeight = 1.35f;
        [Min(1f)] public float baseWindForce = 85f;
        [Min(1f)] public float maxWindForce = 110f;
        [Min(1f)] public float maxTargetAccel = 32f;
        [Min(0.2f)] public float rpmRampUpRate = 4.0f;
        [Min(0.2f)] public float rpmRampDownRate = 2.0f;

        [Header("Bounded Newtonian Recoil (Unbraked)")]
        [Min(0f)] public float recoilAcceleration = 16f;
        [Min(0.5f)] public float maxRecoilSpeed = 5.5f;

        [Header("PD Upright Stabilization")]
        [Min(0f)] public float uprightKp = 48f;
        [Min(0f)] public float uprightKd = 10f;
        [Min(1f)] public float maxUprightTorque = 38f;
        [Min(0f)] public float selfRightUpImpulse = 3.8f;
        [Min(0.1f)] public float selfRightCooldown = 0.8f;
    }
}
