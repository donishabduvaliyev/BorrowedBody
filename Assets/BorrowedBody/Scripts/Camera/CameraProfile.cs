using UnityEngine;

namespace BorrowedBody.CameraRig
{
    [CreateAssetMenu(fileName = "CameraProfile", menuName = "BorrowedBody/Profiles/Camera Profile")]
    public sealed class CameraProfile : ScriptableObject
    {
        public string profileName = "Spirit";
        [Min(0.8f)] public float orbitRadius = 3.8f;
        public Vector3 shoulderOffset = Vector3.zero;
        public float verticalOffset = 0.55f;
        [Range(30f, 100f)] public float targetFov = 60f;
        [Range(-80f, 0f)] public float minPitch = -25f;
        [Range(5f, 85f)] public float maxPitch = 65f;
        public Vector3 positionDamping = new Vector3(0.15f, 0.2f, 0.15f);
        [Min(0.05f)] public float blendTime = 0.25f;
    }
}
