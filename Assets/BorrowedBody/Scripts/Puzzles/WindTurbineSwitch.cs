using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Duct-mounted brass wind turbine that accumulates rotational charge from FanController's
    /// occluded AeroZone, raises a counterweighted platform/catwalk bridge, and holds a ratcheted
    /// decay window once airflow stops (or stays raised indefinitely with a latched braked Fan).
    /// </summary>
    public sealed class WindTurbineSwitch : MonoBehaviour, IWindSensitive, IPuzzleReset
    {
        [Header("Charge & Ratchet Decay")]
        [SerializeField] private float chargeDurationSeconds = 2.2f;
        [SerializeField] private float decayDurationSeconds = 12.0f;
        [SerializeField] private float minWindIntensity = 0.20f;
        [SerializeField] private float activateThreshold = 0.98f;
        [SerializeField] private float deactivateThreshold = 0.15f;
        [SerializeField] private bool latchPermanently;

        [Header("Visuals & Linked Platform")]
        [SerializeField] private Transform rotorVisual;
        [SerializeField] private Transform gaugeNeedle;
        [SerializeField] private Transform linkedPlatform;
        [SerializeField] private Vector3 platformRaisedLocalOffset = new Vector3(0f, 0.53f, 0f);
        [SerializeField] private float platformMoveSpeed = 2.4f;
        [SerializeField] private Renderer statusLed;
        [SerializeField] private Transform windTargetPoint;

        private Rigidbody _platformRb;
        private Vector3 _platformLoweredLocalPos;
        private Vector3 _platformRaisedLocalPos;
        private bool _platformCaptured;
        private bool _windReceivedThisStep;
        private float _peakWindIntensityThisStep;
        private MaterialPropertyBlock _mpb;

        public float Charge { get; private set; }
        public bool IsActivated { get; private set; }
        public bool IsReceivingWind => _windReceivedThisStep;
        public bool IsSolved => IsActivated && latchPermanently;
        public Transform WindTargetTransform => windTargetPoint != null ? windTargetPoint : transform;
        public float ChargeDurationSeconds => chargeDurationSeconds;
        public float DecayDurationSeconds => decayDurationSeconds;

        public event Action Activated;
        public event Action Deactivated;
        public event Action<float> ChargeChanged;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            CapturePlatformPositions();
            UpdateStatusLed();
        }

        public void Configure(
            float chargeDuration,
            float decayDuration,
            Transform rotor,
            Transform needle,
            Transform platform,
            Vector3 raisedOffset,
            float moveSpeed = 2.4f,
            Renderer led = null,
            bool permanentLatch = false,
            Transform targetPoint = null)
        {
            chargeDurationSeconds = Mathf.Max(0.1f, chargeDuration);
            decayDurationSeconds = Mathf.Max(0.5f, decayDuration);
            rotorVisual = rotor;
            gaugeNeedle = needle;
            linkedPlatform = platform;
            platformRaisedLocalOffset = raisedOffset;
            platformMoveSpeed = Mathf.Max(0.1f, moveSpeed);
            statusLed = led;
            latchPermanently = permanentLatch;
            windTargetPoint = targetPoint;

            _platformCaptured = false;
            CapturePlatformPositions();
            UpdateStatusLed();
        }

        private void CapturePlatformPositions()
        {
            if (_platformCaptured || linkedPlatform == null)
                return;

            _platformCaptured = true;
            _platformLoweredLocalPos = linkedPlatform.localPosition;
            _platformRaisedLocalPos = _platformLoweredLocalPos + platformRaisedLocalOffset;
            _platformRb = linkedPlatform.GetComponent<Rigidbody>();
        }

        public void OnWindExposureTick(float deltaTime, float normalizedWindIntensity, Vector3 windDirection, Vector3 windOrigin)
        {
            _windReceivedThisStep = true;
            if (normalizedWindIntensity > _peakWindIntensityThisStep)
                _peakWindIntensityThisStep = normalizedWindIntensity;
        }

        private void FixedUpdate()
        {
            if (!(IsActivated && latchPermanently))
            {
                float prevCharge = Charge;
                Charge = WindTurbineMath.ComputeNextCharge(
                    Charge,
                    _windReceivedThisStep,
                    _peakWindIntensityThisStep,
                    Time.fixedDeltaTime,
                    chargeDurationSeconds,
                    decayDurationSeconds,
                    minWindIntensity);

                if (Mathf.Abs(Charge - prevCharge) > 0.0001f)
                    ChargeChanged?.Invoke(Charge);

                bool nextActive = WindTurbineMath.EvaluateActivatedState(IsActivated, Charge, activateThreshold, deactivateThreshold);
                if (nextActive != IsActivated)
                {
                    IsActivated = nextActive;
                    if (IsActivated)
                    {
                        SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.7f);
                        Activated?.Invoke();
                    }
                    else
                    {
                        Deactivated?.Invoke();
                    }
                }
            }

            MoveLinkedPlatform(Time.fixedDeltaTime);

            _windReceivedThisStep = false;
            _peakWindIntensityThisStep = 0f;
        }

        private void MoveLinkedPlatform(float dt)
        {
            if (linkedPlatform == null)
                return;

            CapturePlatformPositions();
            Vector3 targetLocal = IsActivated ? _platformRaisedLocalPos : _platformLoweredLocalPos;
            Vector3 nextLocal = Vector3.MoveTowards(linkedPlatform.localPosition, targetLocal, platformMoveSpeed * dt);

            if ((nextLocal - linkedPlatform.localPosition).sqrMagnitude <= 1e-8f)
                return;

            if (_platformRb != null && _platformRb.isKinematic)
            {
                Vector3 nextWorld = linkedPlatform.parent != null
                    ? linkedPlatform.parent.TransformPoint(nextLocal)
                    : nextLocal;
                _platformRb.MovePosition(nextWorld);
            }
            else
            {
                linkedPlatform.localPosition = nextLocal;
            }
        }

        private void Update()
        {
            if (rotorVisual != null)
            {
                float spinFactor = Mathf.Max(Charge, _windReceivedThisStep ? 0.45f : 0f);
                if (spinFactor > 0.005f)
                    rotorVisual.Rotate(Vector3.forward, spinFactor * 540f * Time.deltaTime, Space.Self);
            }

            if (gaugeNeedle != null)
            {
                float angle = Mathf.Lerp(-60f, 60f, Charge);
                gaugeNeedle.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }

            UpdateStatusLed();
        }

        private void UpdateStatusLed()
        {
            if (statusLed == null)
                return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color baseColor;
            float emissionScale;

            if (IsActivated)
            {
                if (!latchPermanently && Charge < 0.35f)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 12f);
                    baseColor = Color.Lerp(new Color(0.95f, 0.65f, 0.15f), new Color(0.20f, 0.90f, 0.45f), pulse);
                    emissionScale = 1.6f * pulse;
                }
                else
                {
                    baseColor = new Color(0.20f, 0.90f, 0.45f);
                    emissionScale = 2.0f;
                }
            }
            else if (Charge > 0.02f)
            {
                baseColor = new Color(0.96f, 0.68f, 0.22f);
                emissionScale = 0.5f + Charge * 1.4f;
            }
            else
            {
                baseColor = new Color(0.60f, 0.42f, 0.18f);
                emissionScale = 0.25f;
            }

            statusLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", baseColor);
            _mpb.SetColor("_EmissionColor", baseColor * emissionScale);
            statusLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState()
        {
            CapturePlatformPositions();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsSolved)
                return;

            Charge = 0f;
            IsActivated = false;
            _windReceivedThisStep = false;
            _peakWindIntensityThisStep = 0f;

            if (linkedPlatform != null)
            {
                CapturePlatformPositions();
                linkedPlatform.localPosition = _platformLoweredLocalPos;
                if (_platformRb != null)
                {
                    Vector3 worldPos = linkedPlatform.parent != null
                        ? linkedPlatform.parent.TransformPoint(_platformLoweredLocalPos)
                        : _platformLoweredLocalPos;
                    _platformRb.position = worldPos;
                }
            }

            UpdateStatusLed();
            ChargeChanged?.Invoke(0f);
        }
    }
}
