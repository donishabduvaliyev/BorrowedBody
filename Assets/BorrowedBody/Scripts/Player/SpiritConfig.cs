using UnityEngine;

namespace BorrowedBody.Player
{
    [CreateAssetMenu(fileName = "SpiritConfig", menuName = "BorrowedBody/Profiles/Spirit Config")]
    public sealed class SpiritConfig : ScriptableObject
    {
        [Header("5-Point Hover Spring-Damper")]
        [Min(0.2f)] public float targetHoverHeight = 1.15f;
        [Min(0.5f)] public float rayLength = 2.0f;
        [Min(0.05f)] public float perimeterRayRadius = 0.28f;
        [Min(1f)] public float hoverKp = 55f;
        [Min(0.5f)] public float hoverKd = 13f;
        [Min(1f)] public float maxVerticalAccel = 40f;
        [Range(5f, 80f)] public float maxWalkableSlopeDeg = 42f;

        [Header("Movement")]
        [Min(0.5f)] public float moveSpeed = 6.5f;
        [Min(0.5f)] public float horizontalAccelGain = 10f;
        [Min(1f)] public float maxHorizontalAccel = 40f;
        [Min(0.1f)] public float turnSpeedDegPerSec = 540f;

        [Header("Dash")]
        [Min(0f)] public float dashImpulse = 8.5f;
        [Min(0.1f)] public float dashCooldown = 1.2f;

        [Header("Missing Ground & Recovery")]
        [Range(0.1f, 2f)] public float missingGroundGravityScale = 0.65f;
        [Min(1f)] public float maxFallSpeed = 12f;
        [Min(0.1f)] public float breadcrumbInterval = 0.5f;
        public float oobMinY = -8f;
    }
}
