using BorrowedBody.Core;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Possessable UV Lamp with articulated head aiming, Wide/Focused cone toggle,
    /// global shader vector broadcast for UVRevealSurface, and CPU occluded sensor detection.
    /// Beam remains active after release so players can position it for multi-object puzzles.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LampController : PossessedObjectController
    {
        private static readonly int s_UVLightPosId = Shader.PropertyToID("_UVLightPos");
        private static readonly int s_UVLightDirId = Shader.PropertyToID("_UVLightDir");
        private static readonly int s_UVLightParamsId = Shader.PropertyToID("_UVLightParams");

        [SerializeField] private LampConfig config;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform beamOrigin;
        [SerializeField] private Light spotLight;
        [SerializeField] private bool startBeamOn;

        private Rigidbody _rb;
        private Collider[] _ownColliders;
        private readonly Collider[] _sensorBuffer = new Collider[32];
        private readonly RaycastHit[] _losBuffer = new RaycastHit[16];

        private Vector2 _pendingMoveInput;
        private Vector3 _aimForward = Vector3.forward;
        private bool _selfRightQueued;
        private float _lastSelfRightTime = float.NegativeInfinity;

        public override Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public LampConfig Config => config;
        public bool IsBeamOn { get; private set; }
        public bool IsFocused { get; private set; }
        public float CurrentRange => config != null ? (IsFocused ? config.focusedRange : config.wideRange) : 9f;
        public float CurrentHalfAngleDeg => config != null ? (IsFocused ? config.focusedHalfAngleDeg : config.wideHalfAngleDeg) : 28f;
        public int LastLitSensorCount { get; private set; }
        public Transform BeamTransform => beamOrigin != null ? beamOrigin : (headPivot != null ? headPivot : transform);

        public override string ControlsHint =>
            $"WASD Shuffle  |  Mouse Aim  |  LMB UV Beam ({(IsBeamOn ? "ON" : "OFF")})  |  F Cone ({(IsFocused ? "Focused" : "Wide")})";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            gameObject.layer = PhysicsLayers.Possessable;
            IsBeamOn = startBeamOn;
            _aimForward = BeamTransform.forward;
            ApplyRigidbodySettings();
            SyncSpotLight();
        }

        public void Configure(LampConfig lampConfig, Transform head, Transform emitter, Light lightComp, bool beamOn = false)
        {
            config = lampConfig;
            headPivot = head;
            beamOrigin = emitter;
            spotLight = lightComp;
            IsBeamOn = beamOn;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            _aimForward = BeamTransform.forward;
            ApplyRigidbodySettings();
            SyncSpotLight();
        }

        public void SetBeamOn(bool on)
        {
            IsBeamOn = on;
            SyncSpotLight();
        }

        public void SetFocused(bool focused)
        {
            IsFocused = focused;
            SyncSpotLight();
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
            _selfRightQueued = false;
            // Intentionally keep IsBeamOn unchanged so players can aim a lamp and hop away.
        }

        public override void HandleMove(Vector2 moveInput, Vector3 cameraForward, Vector3 cameraRight)
        {
            if (!IsPossessed)
                return;

            MoveCallsReceived++;
            _pendingMoveInput = moveInput;
            if (cameraForward.sqrMagnitude > 1e-4f)
                _aimForward = cameraForward.normalized;
        }

        public override void HandlePrimaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandlePrimaryAction();
            SetBeamOn(!IsBeamOn);
        }

        public override void HandleSecondaryAction()
        {
            if (!IsPossessed)
                return;

            base.HandleSecondaryAction();
            SetFocused(!IsFocused);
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
                ApplyBaseShuffle();
                AimHeadTowardCamera();
                ApplyQueuedSelfRight();
            }

            if (IsBeamOn)
                EvaluateLightSensors();
            else
                LastLitSensorCount = 0;
        }

        private void LateUpdate()
        {
            BroadcastShaderUniforms();
        }

        private void OnDisable()
        {
            if (IsBeamOn)
                Shader.SetGlobalVector(s_UVLightParamsId, Vector4.zero);
        }

        private void ApplyBaseShuffle()
        {
            Vector3 fwd = Vector3.ProjectOnPlane(_aimForward, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            if (right.sqrMagnitude > 1e-4f) right.Normalize();

            Vector3 dir = (fwd * _pendingMoveInput.y) + (right * _pendingMoveInput.x);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            if (dir.sqrMagnitude > 0.01f)
            {
                Vector3 horizVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                if (Vector3.Dot(horizVel, dir) < config.maxShuffleSpeed)
                    _rb.AddForce(dir * config.shuffleAcceleration, ForceMode.Acceleration);
            }
        }

        private void AimHeadTowardCamera()
        {
            if (headPivot == null || _aimForward.sqrMagnitude <= 1e-4f)
                return;

            Vector3 flat = Vector3.ProjectOnPlane(_aimForward, Vector3.up);
            if (flat.sqrMagnitude > 1e-4f)
            {
                Quaternion targetBaseYaw = Quaternion.LookRotation(flat.normalized, Vector3.up);
                _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, targetBaseYaw, config.headAimSpeedDeg * Time.fixedDeltaTime));
            }

            float rawPitch = -Mathf.Asin(Mathf.Clamp(_aimForward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float clampedPitch = Mathf.Clamp(rawPitch, config.minPitchDeg, config.maxPitchDeg);
            Quaternion targetLocal = Quaternion.Euler(clampedPitch, 0f, 0f);
            headPivot.localRotation = Quaternion.RotateTowards(headPivot.localRotation, targetLocal, config.headAimSpeedDeg * Time.fixedDeltaTime);
        }

        private void ApplyQueuedSelfRight()
        {
            if (!_selfRightQueued)
                return;

            _selfRightQueued = false;
            if (Time.fixedTime - _lastSelfRightTime >= config.selfRightCooldown)
            {
                _rb.AddForce(Vector3.up * config.selfRightUpImpulse, ForceMode.VelocityChange);
                _lastSelfRightTime = Time.fixedTime;
            }
        }

        private void EvaluateLightSensors()
        {
            Transform emitter = BeamTransform;
            Vector3 origin = emitter.position;
            Vector3 forward = emitter.forward.normalized;
            float range = CurrentRange;
            float halfAngle = CurrentHalfAngleDeg;

            int hitCount = Physics.OverlapSphereNonAlloc(origin, range, _sensorBuffer, ~0, QueryTriggerInteraction.Collide);
            int lit = 0;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _sensorBuffer[i];
                if (col == null)
                    continue;

                var sensor = col.GetComponentInParent<ILightSensitive>();
                if (sensor == null || sensor.LightTargetTransform == null)
                    continue;

                Vector3 targetPos = sensor.LightTargetTransform.position;
                if (!UVLightMath.EvaluateSpotCone(origin, forward, targetPos, range, halfAngle, out float intensity))
                    continue;

                if (!HasUnoccludedLightPath(origin, targetPos, col))
                    continue;

                sensor.OnLightExposureTick(Time.fixedDeltaTime, intensity, origin);
                lit++;
            }

            LastLitSensorCount = lit;
        }

        private bool HasUnoccludedLightPath(Vector3 origin, Vector3 targetPos, Collider targetCollider)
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
                if (c == null || IsOwnCollider(c) || c == targetCollider)
                    continue;
                if (c.GetComponentInParent<ILightSensitive>() != null)
                    continue;

                return false;
            }
            return true;
        }

        private void BroadcastShaderUniforms()
        {
            Transform emitter = BeamTransform;
            Vector3 origin = emitter.position;
            Vector3 dir = emitter.forward.normalized;
            float range = CurrentRange;
            float outerCos = Mathf.Cos(CurrentHalfAngleDeg * Mathf.Deg2Rad);
            float innerCos = Mathf.Cos(Mathf.Max(1f, CurrentHalfAngleDeg * 0.65f) * Mathf.Deg2Rad);

            Shader.SetGlobalVector(s_UVLightPosId, new Vector4(origin.x, origin.y, origin.z, range));
            Shader.SetGlobalVector(s_UVLightDirId, new Vector4(dir.x, dir.y, dir.z, outerCos));
            Shader.SetGlobalVector(s_UVLightParamsId, new Vector4(IsBeamOn ? 1f : 0f, innerCos, 0f, 0f));
        }

        private void SyncSpotLight()
        {
            if (spotLight == null)
                return;

            spotLight.enabled = IsBeamOn;
            spotLight.type = LightType.Spot;
            spotLight.range = CurrentRange;
            spotLight.spotAngle = CurrentHalfAngleDeg * 2f;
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
