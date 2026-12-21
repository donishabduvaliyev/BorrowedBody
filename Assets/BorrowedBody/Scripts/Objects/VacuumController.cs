using System.Collections.Generic;
using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Possessable Vacuum Cleaner with damped inverse-square suction cone,
    /// HoldSocket capture (preserving identity and reset state), pressurized launch,
    /// and safe cleanup if a held object is destroyed, disabled, or reset.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VacuumController : PossessedObjectController
    {
        [SerializeField] private VacuumConfig config;
        [SerializeField] private Transform nozzleTransform;
        [SerializeField] private Transform holdSocket;

        private Rigidbody _rb;
        private Collider[] _ownColliders;
        private readonly Collider[] _suctionBuffer = new Collider[32];
        private readonly RaycastHit[] _losBuffer = new RaycastHit[16];
        private readonly HashSet<Rigidbody> _seenThisTick = new HashSet<Rigidbody>();

        private Vector2 _pendingMoveInput;
        private Vector3 _pendingCamForward = Vector3.forward;
        private Vector3 _pendingCamRight = Vector3.right;
        private bool _selfRightQueued;
        private float _lastSelfRightTime = float.NegativeInfinity;

        private Rigidbody _heldBody;
        private bool _heldOrigUseGravity;
        private bool _heldOrigIsKinematic;
        private bool _heldOrigDetectCollisions;
        private Transform _heldOrigParent;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public VacuumConfig Config => config;
        public bool IsSuctionActive { get; private set; }
        public Rigidbody HeldBody => _heldBody;
        public bool HasHeldItem => _heldBody != null;
        public Transform NozzleTransform => nozzleTransform != null ? nozzleTransform : transform;
        public Transform HoldSocketTransform => holdSocket != null ? holdSocket : NozzleTransform;

        public override string ControlsHint =>
            $"WASD Drive  |  Hold LMB Suction  |  F Launch {(HasHeldItem ? $"({_heldBody.name})" : "(Empty)")}  |  Space Self-Right";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            gameObject.layer = PhysicsLayers.Possessable;
            ApplyRigidbodySettings();
        }

        public void Configure(VacuumConfig vacuumConfig, Transform nozzle, Transform socket)
        {
            config = vacuumConfig;
            nozzleTransform = nozzle;
            holdSocket = socket;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            ApplyRigidbodySettings();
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
            IsSuctionActive = false;
            _selfRightQueued = false;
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
            IsSuctionActive = IsPossessed && primaryHeld;
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandleSecondaryAction();
            LaunchHeldItem();
        }

        public override void HandleSelfRight()
        {
            if (!IsPossessed)
                return;

            base.HandleSelfRight();
            _selfRightQueued = true;
        }

        public bool LaunchHeldItem()
        {
            ValidateHeldReference();
            if (_heldBody == null || config == null)
                return false;

            Rigidbody released = _heldBody;
            Transform nozzle = NozzleTransform;
            Vector3 launchDir = nozzle.forward.normalized;
            Vector3 spawnPos = nozzle.position + launchDir * 0.7f;

            RestoreHeldPhysics(released);
            released.transform.SetParent(_heldOrigParent, true);
            released.transform.position = spawnPos;
            released.position = spawnPos;
            released.linearVelocity = Vector3.zero;
            released.angularVelocity = Vector3.zero;
            released.AddForce(launchDir * config.launchImpulse, ForceMode.VelocityChange);

            ClearHeldReference();
            return true;
        }

        public void ForceReleaseHeldForReset()
        {
            if (_heldBody == null)
                return;

            Rigidbody released = _heldBody;
            if (released != null)
            {
                RestoreHeldPhysics(released);
                released.transform.SetParent(_heldOrigParent, true);
                released.linearVelocity = Vector3.zero;
                released.angularVelocity = Vector3.zero;
            }
            ClearHeldReference();
        }

        private void FixedUpdate()
        {
            if (_rb == null || config == null)
                return;

            ValidateHeldReference();
            ApplyUprightStabilization();

            if (IsPossessed)
            {
                ApplyMovement();
                ApplyQueuedSelfRight();
            }

            if (IsSuctionActive && !HasHeldItem)
                ApplySuctionCone();
        }

        private void ApplyMovement()
        {
            Vector3 fwd = Vector3.ProjectOnPlane(_pendingCamForward, Vector3.up);
            Vector3 right = Vector3.ProjectOnPlane(_pendingCamRight, Vector3.up);
            if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            if (right.sqrMagnitude > 1e-4f) right.Normalize();

            Vector3 dir = (fwd * _pendingMoveInput.y) + (right * _pendingMoveInput.x);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            if (dir.sqrMagnitude > 0.01f)
            {
                Vector3 horizVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                if (Vector3.Dot(horizVel, dir) < config.maxSpeed)
                    _rb.AddForce(dir * config.moveAcceleration, ForceMode.Acceleration);

                Vector3 localFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (localFwd.sqrMagnitude > 1e-4f)
                {
                    float yawErr = Vector3.SignedAngle(localFwd.normalized, dir, Vector3.up);
                    float step = Mathf.Clamp(yawErr, -config.turnSpeedDegPerSec * Time.fixedDeltaTime, config.turnSpeedDegPerSec * Time.fixedDeltaTime);
                    _rb.MoveRotation(Quaternion.AngleAxis(step, Vector3.up) * _rb.rotation);
                }
            }
        }

        private void ApplyQueuedSelfRight()
        {
            if (!_selfRightQueued)
                return;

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

        private void ApplySuctionCone()
        {
            Transform nozzle = NozzleTransform;
            Vector3 origin = nozzle.position;
            Vector3 fwd = nozzle.forward.normalized;
            float outerCos = Mathf.Cos(config.suctionConeHalfAngleDeg * Mathf.Deg2Rad);

            int hitCount = Physics.OverlapSphereNonAlloc(origin, config.suctionRange, _suctionBuffer, ~0, QueryTriggerInteraction.Ignore);
            _seenThisTick.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _suctionBuffer[i];
                if (col == null)
                    continue;

                Rigidbody targetRb = col.attachedRigidbody;
                if (targetRb == null || targetRb == _rb || targetRb.isKinematic)
                    continue;
                if (targetRb.mass > config.maxCapturableMass)
                    continue;
                if (!_seenThisTick.Add(targetRb))
                    continue;

                var targetPoss = targetRb.GetComponentInParent<PossessableObject>();
                if (targetPoss != null && targetPoss.Controller != null && targetPoss.Controller.IsPossessed)
                    continue;

                Vector3 toTarget = targetRb.worldCenterOfMass - origin;
                float dist = toTarget.magnitude;
                if (dist > config.suctionRange)
                    continue;

                Vector3 dirToTarget = dist > 1e-4f ? toTarget / dist : fwd;
                if (dist > config.captureRadius && Vector3.Dot(dirToTarget, fwd) < outerCos)
                    continue;

                if (!HasUnoccludedSuctionPath(origin, targetRb.worldCenterOfMass, targetRb))
                    continue;

                if (dist <= config.captureRadius)
                {
                    CaptureBody(targetRb);
                    return;
                }

                // Softened inverse-square pull + tangential velocity damping to prevent orbiting.
                Vector3 toNozzleDir = -dirToTarget;
                float forceMag = VacuumSuctionMath.ComputeSoftenedSuctionForce(
                    dist,
                    config.suctionK,
                    config.suctionEpsilon,
                    config.maxSuctionForce);
                float accel = Mathf.Min(forceMag / Mathf.Max(0.05f, targetRb.mass), config.maxSuctionAccel);

                targetRb.linearVelocity = VacuumSuctionMath.ApplyTangentialDamping(
                    targetRb.linearVelocity,
                    toNozzleDir,
                    config.tangentialRetention);
                targetRb.AddForce(toNozzleDir * accel, ForceMode.Acceleration);
            }
        }

        private void CaptureBody(Rigidbody targetRb)
        {
            _heldBody = targetRb;
            _heldOrigUseGravity = targetRb.useGravity;
            _heldOrigIsKinematic = targetRb.isKinematic;
            _heldOrigDetectCollisions = targetRb.detectCollisions;
            _heldOrigParent = targetRb.transform.parent;

            targetRb.linearVelocity = Vector3.zero;
            targetRb.angularVelocity = Vector3.zero;
            targetRb.useGravity = false;
            targetRb.isKinematic = true;
            targetRb.detectCollisions = false;

            Transform socket = HoldSocketTransform;
            targetRb.transform.SetParent(socket, false);
            targetRb.transform.localPosition = Vector3.zero;
            targetRb.transform.localRotation = Quaternion.identity;
        }

        private void RestoreHeldPhysics(Rigidbody body)
        {
            body.isKinematic = _heldOrigIsKinematic;
            body.useGravity = _heldOrigUseGravity;
            body.detectCollisions = _heldOrigDetectCollisions;
        }

        private void ValidateHeldReference()
        {
            if (_heldBody != null && !_heldBody.gameObject.activeInHierarchy)
                ClearHeldReference();
        }

        private void ClearHeldReference()
        {
            _heldBody = null;
            _heldOrigParent = null;
        }

        private bool HasUnoccludedSuctionPath(Vector3 origin, Vector3 targetPos, Rigidbody targetRb)
        {
            Vector3 delta = targetPos - origin;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
                return true;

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
                if (c == null || IsOwnCollider(c) || c.attachedRigidbody == targetRb)
                    continue;
                return false;
            }
            return true;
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
            _rb.linearDamping = config.linearDamping;
            _rb.angularDamping = config.angularDamping;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }
}
