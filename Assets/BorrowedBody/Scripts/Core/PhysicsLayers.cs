using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Authoritative physics layer indices and URP Rendering Layer Masks for Borrowed Body.
    /// Rendering Layer Masks are strictly decoupled from Physics Layers.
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
        public const int DynamicProp = 13;

        // URP Rendering Layer Masks (used exclusively for Resonance Vision outlines)
        public const int ResonanceOutlineIndex = 8;
        public const int TargetHighlightIndex = 9;
        public const uint ResonanceOutlineMask = 1u << ResonanceOutlineIndex;
        public const uint TargetHighlightMask = 1u << TargetHighlightIndex;

        public static int WalkableMask => 1 << Walkable;
        public static int ObstacleMask => (1 << Walkable) | (1 << ThinBarrier) | (1 << CameraBlocker);
        public static int CameraObstacleMask => (1 << Walkable) | (1 << ThinBarrier) | (1 << CameraBlocker);
        public static int SpiritLineOfSightObstacleMask => (1 << Walkable) | (1 << CameraBlocker);
        public static int HazardMask => 1 << Hazard;

        /// <summary>
        /// Configures the Layer Collision Matrix so Spirit passes through ThinBarrier grates/vents,
        /// Possessable bodies, and DynamicProp crates without getting trapped or pushing props,
        /// while Possessable objects remain physically blocked by ThinBarrier.
        /// </summary>
        public static void ApplyCollisionMatrixDefaults()
        {
            Physics.IgnoreLayerCollision(Spirit, ThinBarrier, true);
            Physics.IgnoreLayerCollision(Spirit, Possessable, true);
            Physics.IgnoreLayerCollision(Spirit, DynamicProp, true);
            Physics.IgnoreLayerCollision(Possessable, ThinBarrier, false);
        }
    }
}
