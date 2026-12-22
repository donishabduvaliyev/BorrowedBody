using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Possessable industrial horseshoe Electromagnet with clamped dipole Attract/Repel field,
    /// instant polarity toggle, zero glass occlusion, and automatic shutoff on release.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MagnetController : PossessedObjectController, IPuzzleReset
    {
        [SerializeField] private MagnetConfig config;
        [SerializeField] private Transform fieldOrigin;
        [SerializeField] private Renderer polarityLed;

        private Rigidbody _rb;
        private Vector2 _pendingMoveInput;
        private Vector3 _pendingCamForward = Vector3.forward;
        private Vector3 _pendingCamRight = Vector3.right;
        private bool _fieldHeld;
        private bool _selfRightQueued;
        private float _lastPolarityToggleTime = float.NegativeInfinity;
        private float _lastSelfRightTime = float.NegativeInfinity;
        private MaterialPropertyBlock _mpb;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public MagnetConfig Config => config;
        public bool IsRepelling { get; private set; }
        public bool IsFieldActive { get; private set; }
        public bool IsSolved => false;
        public int LastAffectedTargetCount { get; private set; }
        public Vector3 FieldOriginPosition => fieldOrigin != null ? fieldOrigin.position : (Body != null ? Body.worldCenterOfMass : transform.position);

        public override string ControlsHint =>
            $"WASD Move  |  Hold LMB Field ({(IsRepelling ? "REPEL" : "ATTRACT")})  |  F Polarity  |  Space Self-Right";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _mpb = new MaterialPropertyBlock();
            gameObject.layer = PhysicsLayers.Possessable;
            ApplyRigidbodySettings();
            UpdatePolarityLed();
        }

        public void Configure(MagnetConfig magnetConfig, Transform origin = null, Renderer led = null)
        {
            config = magnetConfig;
            fieldOrigin = origin;
            polarityLed = led;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            ApplyRigidbodySettings();
            UpdatePolarityLed();
        }

        public void SetRepelling(bool repelling)
        {
            IsRepelling = repelling;
            UpdatePolarityLed();
        }

        public override void OnPossessed()
        {
            base.OnPossessed();
            _pendingMoveInput = Vector2.zero;
            _rb?.WakeUp();
        }

        public override void OnReleased()
        {
            base.OnReleased();
            _pendingMoveInput = Vector2.zero;
            _fieldHeld = false;
            IsFieldActive = false;
            LastAffectedTargetCount = 0;
            _selfRightQueued = false;
            UpdatePolarityLed();
        }

        public override void HandleMove(Vector2 moveInput, Vector3 cameraForward, Vector3 cameraRight)
        {
            if (!IsPossessed)
                return;
            MoveCallsReceived++;
            _pendingMoveInput = moveInput;
            _pendingCamForward = cameraForward;
            _pendingCamRight = cameraRight;
        }

        public override void HandleActionHoldState(bool primaryHeld, bool secondaryHeld)
        {
            _fieldHeld = IsPossessed && primaryHeld;
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;

            float cooldown = config != null ? config.polarityToggleCooldown : 0.15f;
            if (Time.unscaledTime - _lastPolarityToggleTime < cooldown)
                return;

            base.HandleSecondaryAction();
            _lastPolarityToggleTime = Time.unscaledTime;
            IsRepelling = !IsRepelling;
            UpdatePolarityLed();
        }

        public override void HandleSelfRight()
        {
            if (!IsPossessed)
                return;
            base.HandleSelfRight();
            _selfRightQueued = true;
        }

        private void FixedUpdate()
        {
            if (_rb == null || config == null)
                return;

            ApplyUprightStabilization();

            if (IsPossessed)
            {
                ApplyMovement();
                if (_selfRightQueued)
                {
                    _selfRightQueued = false;
                    if (Time.fixedTime - _lastSelfRightTime >= config.selfRightCooldown)
                    {
                        _rb.AddForce(Vector3.up * config.selfRightUpImpulse, ForceMode.VelocityChange);
                        _lastSelfRightTime = Time.fixedTime;
                    }
                }
            }

            IsFieldActive = IsPossessed && _fieldHeld;
            if (IsFieldActive)
                ApplyMagneticField();
            else
                LastAffectedTargetCount = 0;

            UpdatePolarityLed();
        }

        private void ApplyMovement()
        {
            Vector3 fwd = Vector3.ProjectOnPlane(_pendingCamForward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.ProjectOnPlane(_pendingCamRight, Vector3.up);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            right.Normalize();

            Vector3 moveDir = (fwd * _pendingMoveInput.y + right * _pendingMoveInput.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            Vector3 desiredVel = moveDir * config.moveSpeed;
            Vector3 horizVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            Vector3 accel = (desiredVel - horizVel) * config.accelGain;
            if (accel.sqrMagnitude > config.maxHorizontalAccel * config.maxHorizontalAccel)
                accel = accel.normalized * config.maxHorizontalAccel;

            _rb.AddForce(accel, ForceMode.Acceleration);

            if (moveDir.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, targetRot, config.turnSpeedDeg * Time.fixedDeltaTime));
            }
        }

        private void ApplyMagneticField()
        {
            var targets = MagneticRegistry.Targets;
            Vector3 origin = FieldOriginPosition;
            int affected = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                IMagnetic target = targets[i];
                if (target == null || target.Body == _rb)
                    continue;
                if (target.Classification == MagneticClassification.Static)
                    continue;

                Vector3 targetCenter = target.MagneticCenter;
                Vector3 toMagnet = origin - targetCenter;
                float dist = toMagnet.magnitude;
                if (dist >= config.maxRange || dist <= 0.01f)
                    continue;

                float forceMag = MagnetMath.ComputeDipoleForceMagnitude(
                    dist,
                    config.maxRange,
                    config.baseForce,
                    config.maxForce,
                    target.MagneticStrength,
                    config.softening);

                if (forceMag <= 0.001f)
                    continue;

                Vector3 dir = toMagnet / dist;
                if (IsRepelling)
                    dir = -dir;

                Vector3 worldForce = dir * forceMag;

                if (target is IMagneticForceReceiver receiver)
                {
                    receiver.ApplyMagneticForce(worldForce, IsRepelling);
                    affected++;
                }
                else if (target.Body != null && !target.Body.isKinematic)
                {
                    float accel = Mathf.Min(forceMag / Mathf.Max(0.25f, target.Body.mass), config.maxTargetAccel);
                    target.Body.AddForce(dir * accel, ForceMode.Acceleration);
                    affected++;
                }
            }

            LastAffectedTargetCount = affected;
        }

        private void ApplyUprightStabilization()
        {
            Vector3 errorAxis = Vector3.Cross(transform.up, Vector3.up);
            Vector3 angularHoriz = new Vector3(_rb.angularVelocity.x, 0f, _rb.angularVelocity.z);
            Vector3 torque = (errorAxis * config.uprightKp) - (angularHoriz * config.uprightKd);
            float maxT = config.maxUprightTorque;
            if (torque.sqrMagnitude > maxT * maxT)
                torque = torque.normalized * maxT;
            _rb.AddTorque(torque, ForceMode.Acceleration);
        }

        private void ApplyRigidbodySettings()
        {
            if (_rb == null || config == null)
                return;
            _rb.mass = config.mass;
            _rb.linearDamping = config.linearDamping;
            _rb.angularDamping = config.angularDamping;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void UpdatePolarityLed()
        {
            if (polarityLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsRepelling ? new Color(0.96f, 0.42f, 0.24f) : new Color(0.32f, 0.85f, 1.0f);
            float scale = IsFieldActive ? 2.4f : 0.65f;
            polarityLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * scale);
            polarityLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            _fieldHeld = false;
            IsFieldActive = false;
            LastAffectedTargetCount = 0;
            UpdatePolarityLed();
        }
    }
}
