using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Possession
{
    /// <summary>
    /// Marks a GameObject as possessable by the Spirit, managing reservation locks,
    /// URP Rendering Layer Mask highlights, collider bounds, and reset snapshots.
    /// </summary>
    public sealed class PossessableObject : MonoBehaviour, IPossessable, IPuzzleReset
    {
        [SerializeField] private PossessableProfile profile;
        [SerializeField] private PossessedObjectController controller;
        [SerializeField] private Transform cameraAnchor;
        [SerializeField] private bool canBePossessed = true;

        private Collider[] _colliders;
        private Renderer[] _renderers;
        private object _reservedOwner;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private bool _initialActive;
        private bool _isSolved;

        public PossessableProfile Profile => profile;
        public PossessedObjectController Controller => controller;
        public string ObjectId => profile != null ? profile.objectId : gameObject.name;
        public string DisplayName => profile != null ? profile.displayName : gameObject.name;
        public bool CanBePossessed => canBePossessed && isActiveAndEnabled && gameObject.activeInHierarchy && controller != null;
        public bool IsReserved => _reservedOwner != null;
        public object ReservedOwner => _reservedOwner;
        public float PossessionRange => profile != null ? profile.possessionRange : 8.5f;
        public Transform RootTransform => transform;
        public Transform CameraAnchor => cameraAnchor != null ? cameraAnchor : transform;
        public Collider[] Colliders => _colliders ?? System.Array.Empty<Collider>();
        public bool IsSolved => _isSolved;

        public Bounds WorldBounds
        {
            get
            {
                if (_colliders == null || _colliders.Length == 0)
                    _colliders = GetComponentsInChildren<Collider>(true);

                bool hasAny = false;
                Bounds combined = new Bounds(transform.position, Vector3.one * 0.5f);
                for (int i = 0; i < _colliders.Length; i++)
                {
                    Collider col = _colliders[i];
                    if (col == null || !col.enabled || col.isTrigger)
                        continue;

                    if (!hasAny)
                    {
                        combined = col.bounds;
                        hasAny = true;
                    }
                    else
                    {
                        combined.Encapsulate(col.bounds);
                    }
                }
                return combined;
            }
        }

        private void Awake()
        {
            CacheComponents();
            CaptureInitialState();
        }

        private void OnDisable()
        {
            SetHighlightState(false, false);
        }

        public void Configure(PossessableProfile newProfile, PossessedObjectController newController, Transform newCameraAnchor)
        {
            profile = newProfile;
            controller = newController;
            cameraAnchor = newCameraAnchor;
            CacheComponents();
        }

        public void SetCanBePossessed(bool allowed)
        {
            canBePossessed = allowed;
            if (!allowed)
                SetHighlightState(false, false);
        }

        public bool TryReserve(object owner)
        {
            if (owner == null || !CanBePossessed)
                return false;

            if (_reservedOwner != null && !ReferenceEquals(_reservedOwner, owner))
                return false;

            _reservedOwner = owner;
            return true;
        }

        public void ReleaseReservation(object owner)
        {
            if (owner == null || ReferenceEquals(_reservedOwner, owner))
                _reservedOwner = null;
        }

        public void ForceClearReservation()
        {
            _reservedOwner = null;
        }

        public void SetHighlightState(bool inResonance, bool isBestTarget)
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                    continue;

                uint mask = r.renderingLayerMask;
                mask &= ~(PhysicsLayers.ResonanceOutlineMask | PhysicsLayers.TargetHighlightMask);

                if (inResonance)
                    mask |= PhysicsLayers.ResonanceOutlineMask;
                if (isBestTarget)
                    mask |= PhysicsLayers.TargetHighlightMask;

                r.renderingLayerMask = mask;
            }
        }

        public void CaptureInitialState()
        {
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialActive = gameObject.activeSelf;
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (_isSolved && !forceResetSolved)
                return;

            ForceClearReservation();
            gameObject.SetActive(_initialActive);
            transform.SetPositionAndRotation(_initialPosition, _initialRotation);

            if (controller != null && controller.Body != null)
            {
                Rigidbody rb = controller.Body;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = _initialPosition;
                rb.rotation = _initialRotation;
                rb.Sleep();
            }

            if (forceResetSolved)
                _isSolved = false;
        }

        public bool ContainsCollider(Collider col)
        {
            if (col == null)
                return false;
            if (_colliders == null)
                CacheComponents();

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] == col)
                    return true;
            }
            return false;
        }

        private void CacheComponents()
        {
            if (controller == null)
                controller = GetComponent<PossessedObjectController>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
        }
    }
}
