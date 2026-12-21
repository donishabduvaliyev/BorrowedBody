using UnityEngine;

namespace BorrowedBody.Core
{
    [CreateAssetMenu(fileName = "AccessibilitySettings", menuName = "BorrowedBody/Settings/Accessibility Settings")]
    public sealed class AccessibilitySettings : ScriptableObject
    {
        [Header("Look Sensitivity")]
        [Range(0.05f, 3f)] public float mouseSensitivity = 0.18f;
        [Range(20f, 360f)] public float controllerSensitivity = 140f;
        public bool invertY;

        [Header("Comfort")]
        [Range(0f, 1f)] public float cameraShakeIntensity = 1f;
        [Range(0f, 1f)] public float motionEffectIntensity = 1f;
    }
}
