using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Authoritative physics layer indices for Borrowed Body.
    /// Kept separate from URP Rendering Layer Masks used for outlines.
    /// </summary>
    public static class PhysicsLayers
    {
        public const int Default = 0;
        public const int Walkable = 6;
        public const int Spirit = 7;
        public const int Possessable = 8;
        public const int ThinBarrier = 9;
        public const int Hazard = 10;
        public const int SpiritTransparent = 11;
        public const int CameraBlocker = 12;

        public static int WalkableMask => (1 << Default) | (1 << Walkable);
        public static int ObstacleMask => (1 << Default) | (1 << Walkable) | (1 << ThinBarrier) | (1 << CameraBlocker);
        public static int CameraObstacleMask => (1 << Default) | (1 << Walkable) | (1 << ThinBarrier) | (1 << CameraBlocker);
        public static int HazardMask => 1 << Hazard;

        /// <summary>
        /// Configures the Layer Collision Matrix so Spirit passes through ThinBarrier grates/vents
        /// while Possessable objects remain physically blocked.
        /// </summary>
        public static void ApplyCollisionMatrixDefaults()
        {
            Physics.IgnoreLayerCollision(Spirit, ThinBarrier, true);
            Physics.IgnoreLayerCollision(Possessable, ThinBarrier, false);
        }
    }
}
