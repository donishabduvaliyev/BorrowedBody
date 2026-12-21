using UnityEngine;

namespace BorrowedBody.Core
{
    public enum MagneticClassification
    {
        Movable,
        HeavyMovable,
        Anchored,
        Static
    }

    public interface IMagnetic
    {
        MagneticClassification Classification { get; }
        float MagneticStrength { get; }
        bool AllowGrappleReaction { get; }
        Rigidbody Body { get; }
        Vector3 MagneticCenter { get; }
    }
}
