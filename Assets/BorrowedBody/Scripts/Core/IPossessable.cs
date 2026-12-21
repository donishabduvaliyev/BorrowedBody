using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Core contract for any object that can be targeted and possessed by the Spirit.
    /// Includes reservation support for transactional Spirit Hop.
    /// </summary>
    public interface IPossessable
    {
        string ObjectId { get; }
        string DisplayName { get; }
        bool CanBePossessed { get; }
        bool IsReserved { get; }
        float PossessionRange { get; }
        Transform RootTransform { get; }
        Transform CameraAnchor { get; }
        Bounds WorldBounds { get; }

        bool TryReserve(object owner);
        void ReleaseReservation(object owner);
        void SetHighlightState(bool inResonance, bool isBestTarget);
    }
}
