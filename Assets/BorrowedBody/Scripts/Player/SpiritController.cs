using System;
using BorrowedBody.Core;
using BorrowedBody.Input;
using UnityEngine;

namespace BorrowedBody.Player
{
    /// <summary>
    /// Ground-hugging 5-point PD spring-damper Spirit character controller.
    /// Uses Unity 6 Rigidbody APIs (linearVelocity / ForceMode.Acceleration).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(SpiritBreadcrumbTracker))]
    public sealed class SpiritController : MonoBehaviour
    {
        [SerializeField] private SpiritConfig config;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private Transform cameraReference;
        [SerializeField] private Transform cameraAnchor;

        private Rigidbody _rb;
        private CapsuleCollider _capsule;
        private SpiritBreadcrumbTracker _breadcrumbTracker;
        private readonly GroundRayHit[] _groundHits = new GroundRayHit[5];

        private bool _controlEnabled = true;
        private bool _dashQueued;
        private float _lastDashTime = float.NegativeInfinity;
        private Vector2? _overrideMoveInput;
        private bool _isGrounded;
        private bool _isMissingGround;
        private int _validGroundRayCount;
        private float _currentHoverDistance;
        private Vector3 _currentGroundNormal = Vector3.up;

        public bool IsGrounded => _isGrounded;
        public bool IsMissingGround => _isMissingGround;
        public int ValidGroundRayCount => _validGroundRayCount;
        public float CurrentHoverDistance => _currentHoverDistance;
        public Vector3 CurrentGroundNormal => _currentGroundNormal;
        public bool ControlEnabled => _controlEnabled;
        public SpiritConfig Config => config;
        public Transform CameraAnchor => cameraAnchor != null ? cameraAnchor : transform;
        public Rigidbody Body => _rb;
        public SpiritBreadcrumbTracker Breadcrumbs => _breadcrumbTracker;
        public bool CanDash => (Time.fixedTime - _lastDashTime) >= (config != null ? config.dashCooldown : 1.2f);

        public event Action RecoveredToBreadcrumb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();
            _breadcrumbTracker = GetComponent<SpiritBreadcrumbTracker>();

            ConfigureRigidbody();
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();

            if (cameraReference == null && Camera.main != null)
                cameraReference = Camera.main.transform;

            _breadcrumbTracker.SetInitialSafePosition(transform.position);
        }

        private void OnEnable()
        {
            if (inputRouter != null)
                inputRouter.DashPressed += OnDashInput;
        }

        private void OnDisable()
        {
            if (inputRouter != null)
                inputRouter.DashPressed -= OnDashInput;
            _dashQueued = false;
        }

        public void Initialize(SpiritConfig spiritConfig, InputRouter router, Transform camRef)
        {
            config = spiritConfig;
            if (inputRouter != null && isActiveAndEnabled)
                inputRouter.DashPressed -= OnDashInput;

            inputRouter = router;
            cameraReference = camRef;

            if (inputRouter != null && isActiveAndEnabled)
                inputRouter.DashPressed += OnDashInput;
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled)
            {
                _dashQueued = false;
                _overrideMoveInput = null;
            }
        }

        public void SetOverrideMoveInput(Vector2? moveInput)
        {
            _overrideMoveInput = moveInput;
        }

        public void TriggerDash()
        {
            if (_controlEnabled)
                _dashQueued = true;
        }

        public void RecoverToBreadcrumb()
        {
            if (!_breadcrumbTracker.TryGetLastSafePosition(out Vector3 safePos))
                return;

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.position = safePos;
            transform.position = safePos;
            _isMissingGround = false;
            RecoveredToBreadcrumb?.Invoke();
        }

        private void OnDashInput()
        {
            if (_controlEnabled)
                _dashQueued = true;
        }

        private void FixedUpdate()
        {
            if (config == null)
                return;

            if (transform.position.y < config.oobMinY)
            {
                RecoverToBreadcrumb();
                return;
            }

            SampleFivePointGround();
            ApplyVerticalHoverOrFall();

            if (_controlEnabled)
            {
                ApplyHorizontalMovement();
                ApplyQueuedDash();
            }

            bool inHazard = Physics.CheckSphere(transform.position, _capsule.radius * 0.9f, PhysicsLayers.HazardMask, QueryTriggerInteraction.Collide);
            _breadcrumbTracker.RecordIfSafe(transform.position, _isGrounded, inHazard, config.breadcrumbInterval);
        }

        private void ConfigureRigidbody()
        {
            gameObject.layer = PhysicsLayers.Spirit;
            _rb.useGravity = false; // Handled explicitly by PD hover + clamped missing-ground gravity.
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.linearDamping = 0.5f;

            if (_capsule != null && _capsule.sharedMaterial == null)
            {
                _capsule.sharedMaterial = new PhysicsMaterial("SpiritFrictionless")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
            }
        }

        private void SampleFivePointGround()
        {
            Vector3 origin = _rb.position;
            float r = config.perimeterRayRadius;
            float len = config.rayLength;
            int mask = PhysicsLayers.WalkableMask;

            _groundHits[0] = CastGroundRay(origin, len, mask);
            _groundHits[1] = CastGroundRay(origin + new Vector3(r, 0f, 0f), len, mask);
            _groundHits[2] = CastGroundRay(origin + new Vector3(-r, 0f, 0f), len, mask);
            _groundHits[3] = CastGroundRay(origin + new Vector3(0f, 0f, r), len, mask);
            _groundHits[4] = CastGroundRay(origin + new Vector3(0f, 0f, -r), len, mask);

            bool hasGround = SpiritHoverMath.EvaluateGroundSample(
                _groundHits,
                config.maxWalkableSlopeDeg,
                out _currentHoverDistance,
                out _currentGroundNormal,
                out _validGroundRayCount);

            _isGrounded = hasGround && _currentHoverDistance <= (config.targetHoverHeight + 0.55f);
            _isMissingGround = !hasGround;
        }

        private static GroundRayHit CastGroundRay(Vector3 origin, float length, int mask)
        {
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, length, mask, QueryTriggerInteraction.Ignore))
                return new GroundRayHit(true, hit.distance, hit.normal);

            return new GroundRayHit(false, 0f, Vector3.up);
        }

        private void ApplyVerticalHoverOrFall()
        {
            Vector3 vel = _rb.linearVelocity;

            if (!_isMissingGround)
            {
                float hoverAccel = SpiritHoverMath.ComputeVerticalHoverAcceleration(
                    config.targetHoverHeight,
                    _currentHoverDistance,
                    vel.y,
                    config.hoverKp,
                    config.hoverKd,
                    config.maxVerticalAccel);

                _rb.AddForce(Vector3.up * hoverAccel, ForceMode.Acceleration);
            }
            else
            {
                // Missing-ground policy: never reuse stale ground data; fall gently with clamped speed.
                float gravityAccel = Physics.gravity.y * config.missingGroundGravityScale;
                if (vel.y > -config.maxFallSpeed)
                    _rb.AddForce(Vector3.up * gravityAccel, ForceMode.Acceleration);
                else
                    _rb.linearVelocity = new Vector3(vel.x, -config.maxFallSpeed, vel.z);
            }
        }

        private void ApplyHorizontalMovement()
        {
            Vector2 moveInput = _overrideMoveInput ?? (inputRouter != null ? inputRouter.MoveInput : Vector2.zero);

            Vector3 camFwd = cameraReference != null ? cameraReference.forward : Vector3.forward;
            Vector3 camRight = cameraReference != null ? cameraReference.right : Vector3.right;
            Vector3 moveDir = SpiritHoverMath.ProjectMoveInputToGround(moveInput, camFwd, camRight);

            Vector3 targetVel = moveDir * config.moveSpeed;
            Vector3 accel = SpiritHoverMath.ComputeHorizontalAcceleration(
                targetVel,
                _rb.linearVelocity,
                config.horizontalAccelGain,
                config.maxHorizontalAccel);

            _rb.AddForce(accel, ForceMode.Acceleration);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                Quaternion nextRot = Quaternion.RotateTowards(
                    _rb.rotation,
                    targetRot,
                    config.turnSpeedDegPerSec * Time.fixedDeltaTime);
                _rb.MoveRotation(nextRot);
            }
        }

        private void ApplyQueuedDash()
        {
            if (!_dashQueued)
                return;

            _dashQueued = false;
            if (!CanDash)
                return;

            Vector2 moveInput = _overrideMoveInput ?? (inputRouter != null ? inputRouter.MoveInput : Vector2.zero);
            Vector3 camFwd = cameraReference != null ? cameraReference.forward : Vector3.forward;
            Vector3 camRight = cameraReference != null ? cameraReference.right : Vector3.right;
            Vector3 dashDir = SpiritHoverMath.ProjectMoveInputToGround(moveInput, camFwd, camRight);

            if (dashDir.sqrMagnitude <= 1e-4f)
                dashDir = transform.forward;

            _rb.AddForce(dashDir * config.dashImpulse, ForceMode.VelocityChange);
            _lastDashTime = Time.fixedTime;
        }
    }
}
