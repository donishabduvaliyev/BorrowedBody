using BorrowedBody.CameraRig;
using UnityEngine;

namespace BorrowedBody.Possession
{
    [CreateAssetMenu(fileName = "PossessableProfile", menuName = "BorrowedBody/Profiles/Possessable Profile")]
    public sealed class PossessableProfile : ScriptableObject
    {
        [Header("Identity")]
        public string objectId = "object";
        public string displayName = "Object";

        [Header("Targeting & Camera")]
        [Min(1f)] public float possessionRange = 9.0f;
        public CameraProfile cameraProfile;

        [Header("Exit & Transition Arc")]
        public Vector3 preferredLocalExitOffset = new Vector3(0f, 0f, -1.35f);
        [Min(0.05f)] public float enterDuration = 0.24f;
        [Min(0.05f)] public float exitDuration = 0.22f;
        [Min(0.05f)] public float hopDuration = 0.28f;
        [Min(0.1f)] public float hopArcHeight = 1.25f;
        [Min(0.15f)] public float hopTimeoutSeconds = 0.6f;
    }
}
