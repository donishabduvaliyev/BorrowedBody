using UnityEngine;

namespace BorrowedBody.Core
{
    public enum SurfaceType
    {
        Concrete,
        Wood,
        Tile,
        Carpet,
        Metal
    }

    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Intensity;
        public readonly SurfaceType Surface;

        public NoiseEvent(Vector3 position, float intensity, SurfaceType surface)
        {
            Position = position;
            Intensity = Mathf.Clamp01(intensity);
            Surface = surface;
        }
    }
}
