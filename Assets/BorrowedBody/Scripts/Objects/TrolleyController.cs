using System.Collections.Generic;
using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Possessable heavy Utility Trolley with bounded spring-damper cargo tray retention
    /// (up to 60 kg over ramps/seams), Wheel Lock toggle, and Rear Tilt-Dump.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrolleyController : PossessedObjectController, IPuzzleReset
    {
        [SerializeField] private TrolleyConfig config;
        [SerializeField] private Transform trayPivot;
        [SerializeField] private BoxCollider cargoZoneTrigger;

        private Rigidbody _rb;
        private readonly Collider[] _cargoBuffer = new Collider[16];
        private readonly HashSet<Rigidbody> _cargoThisTick = new HashSet<Rigidbody>();
        private Vector2 _pendingMoveInput;
        private Vector3 _pendingCamForward = Vector3.forward;
        private Vector3 _pendingCamRight = Vector3.right;
        private float _dumpTimer;
        private Quaternion _trayRestLocalRot;
        private bool _trayCaptured;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public TrolleyConfig Config => config;
        public bool IsWheelLocked { get; private set; }
        public bool IsDumping => _dumpTimer > 0f;
        public bool IsSolved => false;
        public int CargoCount { get; private set; }
        public float TotalCargoMass { get; private set; }

        public override string ControlsHint =>
            $"WASD Drive  |  LMB Tilt-Dump  |  F Wheel Lock ({(IsWheelLocked ? "ON" : "OFF")})";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            gameObject.layer = PhysicsLayers.Possessable;
            CaptureTrayOrigin();
            ApplyRigidbodySettings();
        }

        public void Configure(TrolleyConfig trolleyConfig, Transform tray, BoxCollider cargoZone)
        {
            config = trolleyConfig;
            trayPivot = tray;
            cargoZoneTrigger = cargoZone;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _trayCaptured = false;
            CaptureTrayOrigin();
            ApplyRigidbodySettings();
        }

        private void CaptureTrayOrigin()
        {
            if (_trayCaptured || trayPivot == null)
                return;
            _trayCaptured = true;
            _trayRestLocalRot = trayPivot.localRotation;
        }

        public void SetWheelLocked(bool locked)
        {
            IsWheelLocked = locked;
            if (_rb != null && config != null)
                _rb.linearDamping = IsWheelLocked ? config.lockedLinearDamping : config.linearDamping;
        }

        public void TriggerDump()
        {
            if (config == null)
                return;

            _dumpTimer = config.dumpDurationSeconds;
            Vector3 dumpDir = (-transform.forward + Vector3.up * 0.25f).normalized;

            GatherCargoBodies();
            foreach (Rigidbody cargoRb in _cargoThisTick)
            {
                cargoRb.WakeUp();
                cargoRb.linearVelocity = dumpDir * config.dumpLaunchSpeed;
            }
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
            TriggerDump();
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;
            base.HandleSecondaryAction();
            SetWheelLocked(!IsWheelLocked);
        }

        private void Update()
        {
            if (trayPivot == null || config == null)
                return;

            float tilt = IsDumping ? -config.dumpTiltAngleDeg : 0f;
            Quaternion targetRot = _trayRestLocalRot * Quaternion.Euler(tilt, 0f, 0f);
            trayPivot.localRotation = Quaternion.Slerp(trayPivot.localRotation, targetRot, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        private void FixedUpdate()
        {
            if (_rb == null || config == null)
                return;

            if (_dumpTimer > 0f)
                _dumpTimer = Mathf.Max(0f, _dumpTimer - Time.fixedDeltaTime);

            Vector3 groundUp = SampleGroundNormal();
            ApplyUprightStabilization(groundUp);

            if (IsPossessed && !IsWheelLocked)
                ApplyMovement(groundUp);

            StabilizeCargo();
        }

        private Vector3 SampleGroundNormal()
        {
            int mask = (1 << PhysicsLayers.Walkable) | (1 << PhysicsLayers.Default);
            Vector3 origin = transform.position + Vector3.up * 0.45f;
            if (Physics.SphereCast(origin, 0.25f, Vector3.down, out RaycastHit hit, 1.0f, mask, QueryTriggerInteraction.Ignore))
            {
                if (Vector3.Angle(hit.normal, Vector3.up) <= 28f)
                    return hit.normal.normalized;
            }
            return Vector3.up;
        }

        private void ApplyMovement(Vector3 groundUp)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(_pendingCamForward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.ProjectOnPlane(_pendingCamRight, Vector3.up);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            right.Normalize();

            Vector3 moveDir = fwd * _pendingMoveInput.y + right * _pendingMoveInput.x;
            float moveMag = moveDir.magnitude;
            if (moveMag > 1f)
            {
                moveDir /= moveMag;
                moveMag = 1f;
            }

            Vector3 slopeMoveDir = Vector3.ProjectOnPlane(moveDir, groundUp);
            if (slopeMoveDir.sqrMagnitude > 1e-4f)
                slopeMoveDir = slopeMoveDir.normalized * moveMag;

            Vector3 desiredVel = slopeMoveDir * config.moveSpeed;
            Vector3 velOnPlane = Vector3.ProjectOnPlane(_rb.linearVelocity, groundUp);
            Vector3 accel = (desiredVel - velOnPlane) * config.accelGain;
            if (accel.sqrMagnitude > config.maxHorizontalAccel * config.maxHorizontalAccel)
                accel = accel.normalized * config.maxHorizontalAccel;

            _rb.AddForce(accel, ForceMode.Acceleration);

            if (slopeMoveDir.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(slopeMoveDir.normalized, groundUp);
                _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, targetRot, config.turnSpeedDeg * Time.fixedDeltaTime));
            }
        }

        private void StabilizeCargo()
        {
            GatherCargoBodies();

            CargoCount = _cargoThisTick.Count;
            float totalMass = 0f;
            foreach (Rigidbody cargoRb in _cargoThisTick)
                totalMass += cargoRb.mass;
            TotalCargoMass = totalMass;

            if (IsDumping || Vector3.Angle(transform.up, Vector3.up) >= config.maxSafeTiltDeg)
                return;

            if (totalMass > config.maxCargoMass)
                return;

            Vector3 trolleyVel = _rb.linearVelocity;
            foreach (Rigidbody cargoRb in _cargoThisTick)
            {
                Vector3 accel = TrolleyMath.ComputeCargoStabilizationAccel(
                    trolleyVel,
                    cargoRb.linearVelocity,
                    config.cargoFollowGain,
                    config.maxCargoFollowAccel);
                cargoRb.AddForce(accel, ForceMode.Acceleration);
            }
        }

        private void GatherCargoBodies()
        {
            _cargoThisTick.Clear();
            if (cargoZoneTrigger == null)
                return;

            Vector3 worldCenter = cargoZoneTrigger.transform.TransformPoint(cargoZoneTrigger.center);
            Vector3 halfExtents = Vector3.Scale(cargoZoneTrigger.size * 0.5f, cargoZoneTrigger.transform.lossyScale);
            int mask = (1 << PhysicsLayers.DynamicProp) | (1 << PhysicsLayers.Default);

            int hits = Physics.OverlapBoxNonAlloc(
                worldCenter,
                halfExtents,
                _cargoBuffer,
                cargoZoneTrigger.transform.rotation,
                mask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider col = _cargoBuffer[i];
                if (col == null)
                    continue;
                Rigidbody cargoRb = col.attachedRigidbody;
                if (cargoRb == null || cargoRb == _rb || cargoRb.isKinematic)
                    continue;
                _cargoThisTick.Add(cargoRb);
            }
        }

        private void ApplyUprightStabilization(Vector3 groundUp)
        {
            Vector3 errorAxis = Vector3.Cross(transform.up, groundUp);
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
            _rb.linearDamping = IsWheelLocked ? config.lockedLinearDamping : config.linearDamping;
            _rb.angularDamping = config.angularDamping;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Low-friction caster material so heavy loaded trolleys roll cleanly instead of dragging on concrete.
            var casterMat = new PhysicsMaterial("TrolleyCasters")
            {
                dynamicFriction = 0.08f,
                staticFriction = 0.08f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            Collider[] cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && !cols[i].isTrigger)
                    cols[i].sharedMaterial = casterMat;
            }
        }

        public void CaptureInitialState()
        {
            CaptureTrayOrigin();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            _dumpTimer = 0f;
            SetWheelLocked(false);
            if (trayPivot != null)
                trayPivot.localRotation = _trayRestLocalRot;
        }
    }
}
