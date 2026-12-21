using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Tags geometry with a physical surface type for impulse-scaled Foley audio
    /// and future Caretaker AI noise investigation hooks.
    /// </summary>
    public sealed class SurfaceTag : MonoBehaviour
    {
        [SerializeField] private SurfaceType surfaceType = SurfaceType.Concrete;

        public SurfaceType Surface => surfaceType;

        public void SetSurface(SurfaceType surface)
        {
            surfaceType = surface;
        }
    }
}
