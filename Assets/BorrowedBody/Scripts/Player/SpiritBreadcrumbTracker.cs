using UnityEngine;

namespace BorrowedBody.Player
{
    /// <summary>
    /// Records the last verified grounded, non-hazard position of the Spirit.
    /// Serves as the guaranteed rollback anchor for Transactional Spirit Hop and OOB recovery.
    /// </summary>
    public sealed class SpiritBreadcrumbTracker : MonoBehaviour
    {
        private bool _hasSafePosition;
        private Vector3 _lastSafePosition;
        private float _lastSampleTime = float.NegativeInfinity;

        public bool HasSafePosition => _hasSafePosition;
        public Vector3 LastSafePosition => _lastSafePosition;

        public void SetInitialSafePosition(Vector3 position)
        {
            _lastSafePosition = position;
            _hasSafePosition = true;
            _lastSampleTime = Time.fixedTime;
        }

        public bool RecordIfSafe(Vector3 position, bool isGrounded, bool inHazard, float minInterval)
        {
            if (!isGrounded || inHazard)
                return false;

            if (_hasSafePosition && (Time.fixedTime - _lastSampleTime) < minInterval)
                return false;

            _lastSafePosition = position;
            _hasSafePosition = true;
            _lastSampleTime = Time.fixedTime;
            return true;
        }

        public bool TryGetLastSafePosition(out Vector3 position)
        {
            position = _lastSafePosition;
            return _hasSafePosition;
        }
    }
}
