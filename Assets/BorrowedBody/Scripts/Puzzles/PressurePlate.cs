using System;
using System.Collections.Generic;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Mass-gated, dwell-debounced Pressure Plate. Prevents physics-bounce flicker
    /// by requiring sustained mass >= requiredMass for requiredDwellSeconds.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PressurePlate : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private float requiredMass = 10f;
        [SerializeField] private float requiredDwellSeconds = 0.25f;
        [SerializeField] private float releaseGraceSeconds = 0.15f;
        [SerializeField] private bool latchWhenActivated;
        [SerializeField] private bool requiresPower;
        [SerializeField] private Transform plateVisual;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color unpoweredColor = new Color(0.24f, 0.27f, 0.31f);
        [SerializeField] private Color idleColor = new Color(0.85f, 0.50f, 0.18f);
        [SerializeField] private Color pressedColor = new Color(0.24f, 0.90f, 0.45f);

        private readonly HashSet<Rigidbody> _bodiesOnPlate = new HashSet<Rigidbody>();
        private readonly List<Rigidbody> _staleBodies = new List<Rigidbody>();
        private MaterialPropertyBlock _mpb;
        private Vector3 _visualRestLocalPos;
        private float _dwellTimer;
        private float _releaseTimer;
        private bool _isPowered = true;
        private bool _isPressed;
        private bool _isLatched;

        public float RequiredMass => requiredMass;
        public float TotalMass { get; private set; }
        public float DwellProgress => Mathf.Clamp01(_dwellTimer / Mathf.Max(0.01f, requiredDwellSeconds));
        public bool IsPowered => !requiresPower || _isPowered;
        public bool IsPressed => _isPressed || _isLatched;
        public bool IsSolved => _isLatched;

        public event Action<bool> StateChanged;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _isPowered = !requiresPower;
            if (plateVisual != null)
                _visualRestLocalPos = plateVisual.localPosition;
            UpdateVisuals();
        }

        public void SetPowered(bool powered)
        {
            _isPowered = powered;
            if (!powered && !_isLatched)
            {
                _dwellTimer = 0f;
                _releaseTimer = 0f;
                if (_isPressed)
                {
                    _isPressed = false;
                    StateChanged?.Invoke(false);
                }
            }
            UpdateVisuals();
        }

        public void Configure(float massThreshold, float dwellSeconds, Transform visual, Renderer indicator, bool latch = false, bool powerGated = false)
        {
            requiredMass = massThreshold;
            requiredDwellSeconds = dwellSeconds;
            plateVisual = visual;
            indicatorRenderer = indicator;
            latchWhenActivated = latch;
            requiresPower = powerGated;
            _isPowered = !powerGated;
            if (plateVisual != null)
                _visualRestLocalPos = plateVisual.localPosition;
            UpdateVisuals();
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody rb = other != null ? other.attachedRigidbody : null;
            if (rb != null && !rb.isKinematic && rb.gameObject.layer != PhysicsLayers.Spirit)
            {
                _bodiesOnPlate.Add(rb);
                if (!IsPowered)
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, "Power unavailable — mechanism offline");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            Rigidbody rb = other != null ? other.attachedRigidbody : null;
            if (rb != null)
                _bodiesOnPlate.Remove(rb);
        }

        private void FixedUpdate()
        {
            ComputeActiveMass();

            bool meetsThreshold = IsPowered && TotalMass >= requiredMass;
            if (meetsThreshold)
            {
                _releaseTimer = 0f;
                _dwellTimer = Mathf.Min(requiredDwellSeconds, _dwellTimer + Time.fixedDeltaTime);
                if (!_isPressed && _dwellTimer >= requiredDwellSeconds)
                {
                    _isPressed = true;
                    if (latchWhenActivated)
                        _isLatched = true;
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.55f);
                    StateChanged?.Invoke(true);
                }
            }
            else if (!_isLatched)
            {
                _dwellTimer = Mathf.Max(0f, _dwellTimer - Time.fixedDeltaTime * 2f);
                if (_isPressed)
                {
                    _releaseTimer += Time.fixedDeltaTime;
                    if (_releaseTimer >= releaseGraceSeconds)
                    {
                        _isPressed = false;
                        _releaseTimer = 0f;
                        SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.35f);
                        StateChanged?.Invoke(false);
                    }
                }
            }

            UpdateVisuals();
        }

        private void ComputeActiveMass()
        {
            _staleBodies.Clear();
            float sum = 0f;
            foreach (Rigidbody rb in _bodiesOnPlate)
            {
                if (rb == null || !rb.gameObject.activeInHierarchy || rb.isKinematic)
                {
                    _staleBodies.Add(rb);
                    continue;
                }
                sum += rb.mass;
            }
            for (int i = 0; i < _staleBodies.Count; i++)
                _bodiesOnPlate.Remove(_staleBodies[i]);

            TotalMass = sum;
        }

        private void UpdateVisuals()
        {
            if (plateVisual != null)
            {
                Vector3 target = _visualRestLocalPos + (IsPressed ? Vector3.down * 0.055f : Vector3.zero);
                plateVisual.localPosition = Vector3.Lerp(plateVisual.localPosition, target, 0.35f);
            }

            if (indicatorRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                Color c = !IsPowered
                    ? unpoweredColor
                    : (IsPressed ? pressedColor : Color.Lerp(idleColor, pressedColor, DwellProgress * 0.5f));
                float emissionScale = !IsPowered ? 0f : (IsPressed ? 1.8f : 0.3f);
                indicatorRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_EmissionColor", c * emissionScale);
                indicatorRenderer.SetPropertyBlock(_mpb);
            }
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (_isLatched && !forceResetSolved)
                return;

            _bodiesOnPlate.Clear();
            TotalMass = 0f;
            _dwellTimer = 0f;
            _releaseTimer = 0f;
            _isPressed = false;
            if (forceResetSolved)
                _isLatched = false;
            UpdateVisuals();
        }
    }
}
