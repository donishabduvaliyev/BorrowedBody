using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Player;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Final playable beat in R00 Grand Lobby: once A03's tether is broken, crossing the
    /// chained front street doors marks GameCompleted and fires the credits/title hook.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class EndingStreetExitTrigger : MonoBehaviour
    {
        public bool IsGameCompleted { get; private set; }
        public bool IsUnlocked =>
            GameBootstrapper.Instance != null &&
            GameBootstrapper.Instance.Progress != null &&
            GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A03TetherBroken);

        public event Action GameCompleted;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => TryCompleteEnding(other);

        public bool TryCompleteEnding(Collider other)
        {
            if (IsGameCompleted || !IsUnlocked || other == null)
                return false;

            if (other.GetComponentInParent<SpiritController>() == null)
                return false;

            IsGameCompleted = true;
            if (GameBootstrapper.Instance.Progress.SetFlag(WorldProgressFlags.GameCompleted))
                GameBootstrapper.Instance.SaveProgress();

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.8f);
            GameCompleted?.Invoke();
            return true;
        }
    }
}
