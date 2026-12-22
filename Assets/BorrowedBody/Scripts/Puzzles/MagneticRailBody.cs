using System;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Constrained linear sliding magnetic mechanism (deadbolt, wheeled cabinet, skylight louver,
    /// heavy steel bookcase). Physically impossible to derail or clip glass; includes optional
    /// forward obstruction BoxCast so moving bookcases never crush dynamic possessables.
    /// </summary>
    public sealed class MagneticRailBody : MonoBehaviour, IMagnetic, IMagneticForceReceiver, IPuzzleReset
    {
        [Header("Rail Geometry")]
        [SerializeField] private Vector3 localRailAxis = Vector3.forward;
        [SerializeField] private float minTravel;
        [SerializeField] private float maxTravel = 2.8f;
        [SerializeField] private float initialTravel;

        [Header("Rail Physics")]
        [SerializeField] private float railMass = 25f;
        [SerializeField] private float railDamping = 5.5f;
        [SerializeField] private float maxRailSpeed = 1.6f;
        [SerializeField] private float magneticStrength = 1.2f;
        [SerializeField] private float activationNormalizedThreshold = 0.85f;
        [SerializeField] private bool enableObstructionCheck = true;
        [SerializeField] private Vector3 obstructionHalfExtents = Vector3.zero;
        [SerializeField] private Renderer statusLed;

        private Rigidbody _rb;
        private Collider _mainCollider;
        private readonly RaycastHit[] _castBuffer = new RaycastHit[12];
        private Vector3 _originLocalPos;
        private bool _originCaptured;
        private Vector3 _accumulatedWorldForce;
        private float _railVelocity;
        private MaterialPropertyBlock _mpb;

        public MagneticClassification Classification => MagneticClassification.Anchored;
        public float MagneticStrength => magneticStrength;
        public bool AllowGrappleReaction => false;
        public Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public Vector3 MagneticCenter => _mainCollider != null ? _mainCollider.bounds.center : transform.position;

        public float CurrentTravel { get; private set; }
        public float NormalizedTravel => Mathf.InverseLerp(minTravel, maxTravel, CurrentTravel);
        public bool IsAtTargetEnd { get; private set; }
        public bool IsObstructed { get; private set; }
        public bool IsSolved => IsAtTargetEnd;
        public float RailVelocity => _railVelocity;

        public event Action<bool> TargetEndStateChanged;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _mainCollider = GetComponent<Collider>();
            _mpb = new MaterialPropertyBlock();
            CaptureOrigin();
            ApplyPositionForTravel(CurrentTravel);
            UpdateLed();
        }

        private void OnEnable()
        {
            MagneticRegistry.Register(this);
        }

        private void OnDisable()
        {
            MagneticRegistry.Unregister(this);
        }

        public void Configure(
            Vector3 railAxisLocal,
            float minT,
            float maxT,
            float startT = 0f,
            float mass = 25f,
            float damping = 5.5f,
            float maxSpeed = 1.6f,
            float strength = 1.2f,
            bool checkObstructions = true,
            Renderer led = null)
        {
            localRailAxis = railAxisLocal.sqrMagnitude > 1e-4f ? railAxisLocal.normalized : Vector3.forward;
            minTravel = minT;
            maxTravel = Mathf.Max(minT + 0.05f, maxT);
            initialTravel = Mathf.Clamp(startT, minTravel, maxTravel);
            railMass = Mathf.Max(0.5f, mass);
            railDamping = Mathf.Max(0.1f, damping);
            maxRailSpeed = Mathf.Max(0.1f, maxSpeed);
            magneticStrength = Mathf.Max(0.1f, strength);
            enableObstructionCheck = checkObstructions;
            statusLed = led;

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_mainCollider == null) _mainCollider = GetComponent<Collider>();
            _originCaptured = false;
            CaptureOrigin();
            CurrentTravel = initialTravel;
            _railVelocity = 0f;
            ApplyPositionForTravel(CurrentTravel);
            UpdateTargetState();
        }

        private void CaptureOrigin()
        {
            if (_originCaptured)
                return;
            _originCaptured = true;
            _originLocalPos = transform.localPosition;
            CurrentTravel = Mathf.Clamp(initialTravel, minTravel, maxTravel);
        }

        public void ApplyMagneticForce(Vector3 worldForce, bool isRepelling)
        {
            _accumulatedWorldForce += worldForce;
        }

        private void FixedUpdate()
        {
            CaptureOrigin();

            Vector3 worldAxis = transform.parent != null
                ? transform.parent.TransformDirection(localRailAxis).normalized
                : localRailAxis.normalized;

            float signedForce = Vector3.Dot(_accumulatedWorldForce, worldAxis);
            _accumulatedWorldForce = Vector3.zero;

            _railVelocity = MagnetMath.ComputeRailVelocityStep(
                _railVelocity,
                signedForce,
                railMass,
                railDamping,
                maxRailSpeed,
                Time.fixedDeltaTime);

            float delta = _railVelocity * Time.fixedDeltaTime;
            float proposedTravel = Mathf.Clamp(CurrentTravel + delta, minTravel, maxTravel);
            float actualDelta = proposedTravel - CurrentTravel;

            IsObstructed = false;
            if (Mathf.Abs(actualDelta) > 0.0005f)
            {
                if (enableObstructionCheck && IsPathObstructed(worldAxis * Mathf.Sign(actualDelta), Mathf.Abs(actualDelta)))
                {
                    _railVelocity = 0f;
                    IsObstructed = true;
                }
                else
                {
                    CurrentTravel = proposedTravel;
                    if (Mathf.Abs(proposedTravel - minTravel) < 0.001f || Mathf.Abs(proposedTravel - maxTravel) < 0.001f)
                        _railVelocity = 0f;
                    ApplyPositionForTravel(CurrentTravel);
                }
            }

            UpdateTargetState();
        }

        private bool IsPathObstructed(Vector3 worldDir, float moveDist)
        {
            Vector3 center = _mainCollider != null ? _mainCollider.bounds.center : transform.position;
            Vector3 half = obstructionHalfExtents.sqrMagnitude > 0.001f
                ? obstructionHalfExtents
                : (_mainCollider != null ? _mainCollider.bounds.extents * 0.92f : Vector3.one * 0.4f);

            int mask = (1 << PhysicsLayers.Possessable) | (1 << PhysicsLayers.DynamicProp);
            int hits = Physics.BoxCastNonAlloc(
                center,
                half,
                worldDir,
                _castBuffer,
                transform.rotation,
                moveDist + 0.08f,
                mask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider c = _castBuffer[i].collider;
                if (c == null || c == _mainCollider || c.transform.IsChildOf(transform) || transform.IsChildOf(c.transform))
                    continue;
                if (c.gameObject.layer == PhysicsLayers.Spirit)
                    continue;
                return true;
            }
            return false;
        }

        private void ApplyPositionForTravel(float travel)
        {
            Vector3 targetLocal = _originLocalPos + localRailAxis.normalized * travel;
            if (_rb != null && _rb.isKinematic)
            {
                Vector3 worldPos = transform.parent != null ? transform.parent.TransformPoint(targetLocal) : targetLocal;
                _rb.MovePosition(worldPos);
            }
            else
            {
                transform.localPosition = targetLocal;
            }
        }

        private void UpdateTargetState()
        {
            bool atEnd = NormalizedTravel >= activationNormalizedThreshold;
            if (atEnd != IsAtTargetEnd)
            {
                IsAtTargetEnd = atEnd;
                UpdateLed();
                TargetEndStateChanged?.Invoke(IsAtTargetEnd);
            }
        }

        private void UpdateLed()
        {
            if (statusLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsAtTargetEnd ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.65f, 0.22f);
            statusLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (IsAtTargetEnd ? 2.0f : 0.45f));
            statusLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState()
        {
            CaptureOrigin();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            CaptureOrigin();
            CurrentTravel = initialTravel;
            _railVelocity = 0f;
            _accumulatedWorldForce = Vector3.zero;
            IsObstructed = false;
            ApplyPositionForTravel(CurrentTravel);
            bool prev = IsAtTargetEnd;
            IsAtTargetEnd = NormalizedTravel >= activationNormalizedThreshold;
            UpdateLed();
            if (prev != IsAtTargetEnd)
                TargetEndStateChanged?.Invoke(IsAtTargetEnd);
        }
    }
}
