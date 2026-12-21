using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Stabilized Playful Physics office chair controller.
    /// Real Rigidbody rolling + anisotropic drift + bounded PD upright torque + boost/brake/self-righting.
    /// Retains physical velocity and final position cleanly when released.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class OfficeChairController : PossessedObjectController
    {
        [SerializeField] private OfficeChairConfig config;

        private Rigidbody _rb;
        private Vector2 _pendingMoveInput;
        private Vector3 _pendingCamForward = Vector3.forward;
        private Vector3 _pendingCamRight = Vector3.right;
        private bool _boostQueued;
        private bool _selfRightQueued;
        private float _brakeUntilTime = float.NegativeInfinity;
        private float _lastBoostTime = float.NegativeInfinity;
        private float _lastSelfRightTime = float.NegativeInfinity;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public OfficeChairConfig Config => config;
        public bool IsBraking => Time.fixedTime < _brakeUntilTime;
        public override string ControlsHint => "WASD Drive  |  LMB Boost  |  F Brake  |  Space Self-Right";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            gameObject.layer = PhysicsLayers.Possessable;
            ApplyRigidbodySettings();
        }

        public void Configure(OfficeChairConfig chairConfig)
        {
            config = chairConfig;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            ApplyRigidbodySettings();
        }

        public override void OnPossessed()
        {
            base.OnPossessed();
            _pendingMoveInput = Vector2.zero;
            if (_rb != null)
            {
                _rb.WakeUp();
                _rb.linearDamping = config != null ? config.baseLinearDamping : 1.0f;
            }
        }

        public override void OnReleased()
        {
            base.OnReleased();
            _pendingMoveInput = Vector2.zero;
            _boostQueued = false;
            _selfRightQueued = false;
            _brakeUntilTime = float.NegativeInfinity;
            if (_rb != null)
                _rb.linearDamping = config != null ? config.baseLinearDamping : 1.0f;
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

        public override void HandlePrimaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandlePrimaryAction();
            _boostQueued = true;
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandleSecondaryAction();
            float dur = config != null ? config.brakeDuration : 0.35f;
            _brakeUntilTime = Time.fixedTime + dur;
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

            ApplyUprightStabilization(IsPossessed ? 1f : config.unpossessedUprightFactor);

            if (!IsPossessed)
                return;

            _rb.linearDamping = IsBraking ? config.brakeLinearDamping : config.baseLinearDamping;

            Vector3 fwd = Vector3.ProjectOnPlane(_pendingCamForward, Vector3.up);
            Vector3 right = Vector3.ProjectOnPlane(_pendingCamRight, Vector3.up);
            if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            if (right.sqrMagnitude > 1e-4f) right.Normalize();

            Vector3 moveDir = (fwd * _pendingMoveInput.y) + (right * _pendingMoveInput.x);
            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            if (moveDir.sqrMagnitude > 0.01f && !IsBraking)
            {
                Vector3 horizVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                float speedAlongDir = Vector3.Dot(horizVel, moveDir);
                if (speedAlongDir < config.maxSpeed)
                    _rb.AddForce(moveDir * config.moveAcceleration, ForceMode.Acceleration);

                // Anisotropic caster grip: dampen sideways slip for crisp drifting.
                Vector3 lateralDir = Vector3.Cross(Vector3.up, moveDir);
                float lateralSpeed = Vector3.Dot(horizVel, lateralDir);
                _rb.AddForce(-lateralDir * (lateralSpeed * config.lateralGrip), ForceMode.Acceleration);

                Quaternion targetYaw = Quaternion.LookRotation(moveDir, Vector3.up);
                Vector3 localFwdFlat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (localFwdFlat.sqrMagnitude > 1e-4f)
                {
                    float yawErrorDeg = Vector3.SignedAngle(localFwdFlat.normalized, moveDir, Vector3.up);
                    float maxStep = config.turnSpeedDegPerSec * Time.fixedDeltaTime;
                    float clampedStep = Mathf.Clamp(yawErrorDeg, -maxStep, maxStep);
                    _rb.MoveRotation(Quaternion.AngleAxis(clampedStep, Vector3.up) * _rb.rotation);
                }
            }

            if (_boostQueued)
            {
                _boostQueued = false;
                if (Time.fixedTime - _lastBoostTime >= config.boostCooldown)
                {
                    Vector3 boostDir = moveDir.sqrMagnitude > 0.01f
                        ? moveDir
                        : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                    if (boostDir.sqrMagnitude > 1e-4f)
                        _rb.AddForce(boostDir * config.boostImpulse, ForceMode.VelocityChange);
                    _lastBoostTime = Time.fixedTime;
                }
            }

            if (_selfRightQueued)
            {
                _selfRightQueued = false;
                if (Time.fixedTime - _lastSelfRightTime >= config.selfRightCooldown)
                {
                    _rb.AddForce(Vector3.up * config.selfRightUpImpulse, ForceMode.VelocityChange);
                    Vector3 tiltAxis = Vector3.Cross(transform.up, Vector3.up);
                    if (tiltAxis.sqrMagnitude > 1e-4f)
                        _rb.AddTorque(tiltAxis.normalized * 12f, ForceMode.VelocityChange);
                    _lastSelfRightTime = Time.fixedTime;
                }
            }
        }

        private void ApplyUprightStabilization(float scale)
        {
            if (scale <= 0f)
                return;

            Vector3 errorAxis = Vector3.Cross(transform.up, Vector3.up);
            Vector3 angularHoriz = new Vector3(_rb.angularVelocity.x, 0f, _rb.angularVelocity.z);
            Vector3 torque = ((errorAxis * config.uprightKp) - (angularHoriz * config.uprightKd)) * scale;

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
            _rb.linearDamping = config.baseLinearDamping;
            _rb.angularDamping = config.angularDamping;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }
}
