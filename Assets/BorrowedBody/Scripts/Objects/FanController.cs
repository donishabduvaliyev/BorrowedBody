using System.Collections.Generic;
using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Possessable Desk Fan with occluded volumetric AeroZone, RPM spin ramp,
    /// yaw/pitch aiming, brake toggle, and bounded Newtonian recoil when unbraked.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FanController : PossessedObjectController, IPuzzleReset
    {
        [SerializeField] private FanConfig config;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform bladePivot;
        [SerializeField] private Transform nozzleOrigin;

        private Rigidbody _rb;
        private Collider[] _ownColliders;
        private readonly Collider[] _aeroBuffer = new Collider[32];
        private readonly RaycastHit[] _losBuffer = new RaycastHit[16];
        private readonly HashSet<Rigidbody> _affectedThisTick = new HashSet<Rigidbody>();
        private readonly HashSet<IWindSensitive> _windSensitiveThisTick = new HashSet<IWindSensitive>();

        private Vector2 _pendingMoveInput;
        private bool _windHeld;
        private bool _selfRightQueued;
        private float _headPitch;
        private float _lastSelfRightTime = float.NegativeInfinity;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public FanConfig Config => config;
        public bool IsBraked { get; private set; } = true;
        public bool IsWindLatched { get; private set; }
        public bool IsSolved => false;
        public float CurrentRpm { get; private set; }
        public int LastAffectedBodyCount { get; private set; }
        public Transform NozzleTransform => nozzleOrigin != null ? nozzleOrigin : (headPivot != null ? headPivot : transform);

        public override string ControlsHint =>
            $"A/D Turn  |  W/S Tilt  |  Hold LMB Wind  |  F Brake ({(IsBraked ? "ON" : "OFF")})  |  Space Self-Right";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            gameObject.layer = PhysicsLayers.Possessable;
            ApplyRigidbodySettings();
        }

        public void Configure(FanConfig fanConfig, Transform head, Transform blades, Transform nozzle)
        {
            config = fanConfig;
            headPivot = head;
            bladePivot = blades;
            nozzleOrigin = nozzle;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            ApplyRigidbodySettings();
        }

        public void SetBraked(bool braked)
        {
            IsBraked = braked;
            if (!braked)
                IsWindLatched = false;
            if (_rb != null && config != null)
                _rb.linearDamping = IsBraked ? config.brakedLinearDamping : config.unbrakedLinearDamping;
        }

        public void SetWindLatched(bool latched)
        {
            IsWindLatched = latched && IsBraked;
        }

        public void ForceStopWind()
        {
            _windHeld = false;
            IsWindLatched = false;
            CurrentRpm = 0f;
            LastAffectedBodyCount = 0;
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            ForceStopWind();
        }

        public override void OnPossessed()
        {
            base.OnPossessed();
            IsWindLatched = false;
            _pendingMoveInput = Vector2.zero;
            _rb?.WakeUp();
        }

        public override void OnReleased()
        {
            base.OnReleased();
            _pendingMoveInput = Vector2.zero;
            IsWindLatched = IsBraked && CurrentRpm >= 0.75f;
            _windHeld = false;
            _selfRightQueued = false;
        }

        public override void HandleMove(Vector2 moveInput, Vector3 cameraForward, Vector3 cameraRight)
        {
            if (!IsPossessed)
                return;

            MoveCallsReceived++;
            _pendingMoveInput = moveInput;
        }

        public override void HandleActionHoldState(bool primaryHeld, bool secondaryHeld)
        {
            _windHeld = IsPossessed && primaryHeld;
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandleSecondaryAction();
            SetBraked(!IsBraked);
        }

        public override void HandleSelfRight()
        {
            if (!IsPossessed)
                return;

            base.HandleSelfRight();
            _selfRightQueued = true;
        }

        private void Update()
        {
            if (config == null || bladePivot == null)
                return;

            if (CurrentRpm > 0.005f)
                bladePivot.Rotate(Vector3.forward, CurrentRpm * 1440f * Time.deltaTime, Space.Self);
        }

        private void FixedUpdate()
        {
            if (_rb == null || config == null)
                return;

            ApplyUprightStabilization();

            bool windActive = _windHeld || (IsWindLatched && IsBraked);
            float rate = windActive ? config.rpmRampUpRate : -config.rpmRampDownRate;
            CurrentRpm = Mathf.Clamp01(CurrentRpm + rate * Time.fixedDeltaTime);

            if (IsPossessed)
            {
                if (Mathf.Abs(_pendingMoveInput.x) > 0.01f)
                {
                    float yawDelta = _pendingMoveInput.x * config.pivotYawSpeedDeg * Time.fixedDeltaTime;
                    _rb.MoveRotation(Quaternion.AngleAxis(yawDelta, Vector3.up) * _rb.rotation);
                }

                if (headPivot != null && Mathf.Abs(_pendingMoveInput.y) > 0.01f)
                {
                    _headPitch = Mathf.Clamp(
                        _headPitch - _pendingMoveInput.y * config.headPitchSpeedDeg * Time.fixedDeltaTime,
                        config.minHeadPitchDeg,
                        config.maxHeadPitchDeg);
                    headPivot.localRotation = Quaternion.Euler(_headPitch, 0f, 0f);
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

            if (CurrentRpm > 0.02f)
            {
                ApplyAeroZoneForces();
                ApplyBoundedRecoil();
            }
            else
            {
                LastAffectedBodyCount = 0;
            }
        }

        private void ApplyAeroZoneForces()
        {
            Transform nozzle = NozzleTransform;
            Vector3 origin = nozzle.position;
            Vector3 windDir = nozzle.forward.normalized;
            Vector3 boxCenter = origin + windDir * (config.windRange * 0.5f);
            Vector3 halfExtents = new Vector3(config.windHalfWidth, config.windHalfHeight, config.windRange * 0.5f);

            int hitCount = Physics.OverlapBoxNonAlloc(
                boxCenter,
                halfExtents,
                _aeroBuffer,
                nozzle.rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            _affectedThisTick.Clear();
            _windSensitiveThisTick.Clear();
            int pushed = 0;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _aeroBuffer[i];
                if (col == null)
                    continue;

                Rigidbody targetRb = col.attachedRigidbody;

                IWindSensitive windSensitive = col.GetComponentInParent<IWindSensitive>();
                if (windSensitive != null && _windSensitiveThisTick.Add(windSensitive))
                {
                    Vector3 windTargetPos = windSensitive.WindTargetTransform != null
                        ? windSensitive.WindTargetTransform.position
                        : col.bounds.center;

                    if (HasUnoccludedWindPathForCollider(origin, windTargetPos, col, targetRb))
                    {
                        float wDist = Vector3.Distance(origin, windTargetPos);
                        float wForce = AeroZoneMath.ComputeWindForceMagnitude(
                            wDist,
                            config.windRange,
                            CurrentRpm,
                            EstimateExposedArea(col.bounds),
                            config.baseWindForce,
                            config.maxWindForce);
                        float intensity = Mathf.Clamp01(wForce / Mathf.Max(1f, config.maxWindForce));
                        if (intensity > 0f)
                            windSensitive.OnWindExposureTick(Time.fixedDeltaTime, intensity, windDir, origin);
                    }
                }

                if (targetRb == null || targetRb == _rb || targetRb.isKinematic)
                    continue;

                if (!_affectedThisTick.Add(targetRb))
                    continue;

                Vector3 targetCenter = targetRb.worldCenterOfMass;
                if (!HasUnoccludedWindPath(origin, targetCenter, targetRb))
                    continue;

                float dist = Vector3.Distance(origin, targetCenter);
                float area = EstimateExposedArea(col.bounds);
                float forceMag = AeroZoneMath.ComputeWindForceMagnitude(
                    dist,
                    config.windRange,
                    CurrentRpm,
                    area,
                    config.baseWindForce,
                    config.maxWindForce);

                float accel = AeroZoneMath.ComputeClampedTargetAcceleration(forceMag, targetRb.mass, config.maxTargetAccel);
                if (accel > 0f)
                {
                    targetRb.AddForce(windDir * accel, ForceMode.Acceleration);
                    pushed++;
                }
            }

            LastAffectedBodyCount = pushed;
        }

        private bool HasUnoccludedWindPath(Vector3 origin, Vector3 targetCenter, Rigidbody targetRb)
        {
            return HasUnoccludedWindPathForCollider(origin, targetCenter, null, targetRb);
        }

        private bool HasUnoccludedWindPathForCollider(Vector3 origin, Vector3 targetCenter, Collider targetCollider, Rigidbody targetRb)
        {
            Vector3 delta = targetCenter - origin;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
                return true;

            Transform targetRoot = targetCollider != null ? targetCollider.transform.root : null;

            int hits = Physics.RaycastNonAlloc(
                origin,
                delta / dist,
                _losBuffer,
                dist,
                PhysicsLayers.ObstacleMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider c = _losBuffer[i].collider;
                if (c == null || IsOwnCollider(c))
                    continue;
                if (targetRb != null && c.attachedRigidbody == targetRb)
                    continue;
                if (targetCollider != null && (c == targetCollider || c.transform.IsChildOf(targetCollider.transform) || targetCollider.transform.IsChildOf(c.transform)))
                    continue;
                if (targetRoot != null && targetCollider != null && targetCollider.GetComponentInParent<IWindSensitive>() != null && c.GetComponentInParent<IWindSensitive>() == targetCollider.GetComponentInParent<IWindSensitive>())
                    continue;

                return false;
            }
            return true;
        }

        private void ApplyBoundedRecoil()
        {
            if (IsBraked)
                return;

            Vector3 recoilDir = -NozzleTransform.forward.normalized;
            recoilDir.y = 0f;
            if (recoilDir.sqrMagnitude < 1e-4f)
                return;
            recoilDir.Normalize();

            float currentBackwardSpeed = Vector3.Dot(_rb.linearVelocity, recoilDir);
            float accel = AeroZoneMath.ComputeBoundedRecoilAcceleration(
                CurrentRpm,
                config.recoilAcceleration,
                currentBackwardSpeed,
                config.maxRecoilSpeed);

            if (accel > 0f)
                _rb.AddForce(recoilDir * accel, ForceMode.Acceleration);
        }

        private static float EstimateExposedArea(Bounds bounds)
        {
            Vector3 size = bounds.size;
            return Mathf.Clamp(Mathf.Max(size.x, size.z) * size.y, 0.35f, 3.0f);
        }

        private bool IsOwnCollider(Collider col)
        {
            if (_ownColliders == null)
                return false;
            for (int i = 0; i < _ownColliders.Length; i++)
            {
                if (_ownColliders[i] == col)
                    return true;
            }
            return false;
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
            _rb.linearDamping = IsBraked ? config.brakedLinearDamping : config.unbrakedLinearDamping;
            _rb.angularDamping = config.angularDamping;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }
}
