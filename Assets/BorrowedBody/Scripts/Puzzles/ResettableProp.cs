using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Tracks initial snapshot and safe checkpoint pose for movable puzzle props & key items.
    /// Supports Unsolved-Only Room Reset (preserves IsSolved keys/props unless forced).
    /// </summary>
    public sealed class ResettableProp : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private string itemId;
        [SerializeField] private bool isKeyItem;
        [SerializeField] private float oobMinY = -6f;

        private Rigidbody _rb;
        private Transform _initialParent;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private bool _initialActive;
        private bool _initialIsKinematic;
        private bool _initialUseGravity;
        private bool _initialDetectCollisions = true;
        private Vector3 _safeCheckpointPosition;
        private bool _isSolved;
        private bool _captured;

        public string ItemId => string.IsNullOrEmpty(itemId) ? gameObject.name : itemId;
        public bool IsKeyItem => isKeyItem;
        public bool IsSolved => _isSolved;
        public Vector3 SafeCheckpointPosition => _safeCheckpointPosition;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            CaptureInitialState();
        }

        private void FixedUpdate()
        {
            if (!_isSolved && transform.position.y < oobMinY)
                RespawnAtSafePoint();
        }

        public void Configure(string id, bool keyItem, float minY = -6f)
        {
            itemId = id;
            isKeyItem = keyItem;
            oobMinY = minY;
        }

        public void MarkSolved(bool solved)
        {
            _isSolved = solved;
        }

        public void SetSafeCheckpoint(Vector3 pos)
        {
            _safeCheckpointPosition = pos;
        }

        public void CaptureInitialState()
        {
            if (_captured)
                return;

            _captured = true;
            _initialParent = transform.parent;
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialActive = gameObject.activeSelf;
            _safeCheckpointPosition = _initialPosition;

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _initialIsKinematic = _rb.isKinematic;
                _initialUseGravity = _rb.useGravity;
                _initialDetectCollisions = _rb.detectCollisions;
            }
        }

        public void RespawnAtSafePoint()
        {
            if (_isSolved)
                return;

            RestoreTransformAndPhysics(_safeCheckpointPosition, _initialRotation);
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!_captured)
                CaptureInitialState();

            if (_isSolved && !forceResetSolved)
                return;

            if (forceResetSolved)
                _isSolved = false;

            transform.SetParent(_initialParent, true);
            gameObject.SetActive(_initialActive);
            RestoreTransformAndPhysics(_initialPosition, _initialRotation);
        }

        private void RestoreTransformAndPhysics(Vector3 pos, Quaternion rot)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = _initialIsKinematic;
                _rb.useGravity = _initialUseGravity;
                _rb.detectCollisions = _initialDetectCollisions;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.position = pos;
                _rb.rotation = rot;
                _rb.Sleep();
            }

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
