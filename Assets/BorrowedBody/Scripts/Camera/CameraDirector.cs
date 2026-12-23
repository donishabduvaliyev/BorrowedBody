using BorrowedBody.Core;
using BorrowedBody.Input;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BorrowedBody.CameraRig
{
    /// <summary>
    /// Single-rig Cinemachine 3 camera director.
    /// Smoothly blends orbit radius, target offset, FOV, and tracking anchor across Spirit and Possessed bodies.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class CameraDirector : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private CinemachineOrbitalFollow orbitalFollow;
        [SerializeField] private CinemachineRotationComposer rotationComposer;
        [SerializeField] private CinemachineDeoccluder deoccluder;
        [SerializeField] private CameraWallGuardExtension wallGuard;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private Transform anchorProxy;
        [SerializeField] private Transform initialTarget;
        [SerializeField] private CameraProfile initialProfile;

        private Transform _activeTarget;
        private CameraProfile _activeProfile;
        private Vector3 _switchStartPos;
        private float _switchBlendElapsed = 1f;
        private float _radiusVelocity;
        private float _fovVelocity;
        private float _yaw;
        private float _pitch = 22f;
        private float _cameraDistanceScale = 1f;
        private float _cameraSmoothingScale = 1f;
        private bool _isRepositioning;
        private float _repositionTargetYaw;
        private float _repositionTargetPitch;
        private float _repositionElapsed;
        private bool _menuOrbitEnabled;
        private Vector3 _menuOrbitPivot;
        private float _menuOrbitRadius = 6.5f;
        private float _menuOrbitPitch = 18f;
        private float _menuOrbitSpeed = 5f;

        public Transform ActiveTarget => _activeTarget;
        public CameraProfile ActiveProfile => _activeProfile;
        public CinemachineCamera VirtualCamera => cinemachineCamera;
        public CinemachineOrbitalFollow OrbitalFollow => orbitalFollow;
        public CinemachineDeoccluder Deoccluder => deoccluder;
        public CameraWallGuardExtension WallGuard => wallGuard;
        public AccessibilitySettings AccessibilitySettings => accessibilitySettings;
        public void SetAccessibilitySettings(AccessibilitySettings settings) => accessibilitySettings = settings;
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public bool IsMenuOrbitMode => _menuOrbitEnabled;

        public Vector3 CameraForward => Camera.main != null ? Camera.main.transform.forward : transform.forward;
        public Vector3 CameraRight => Camera.main != null ? Camera.main.transform.right : transform.right;

        private void Awake()
        {
            if (cinemachineCamera == null)
                cinemachineCamera = GetComponentInChildren<CinemachineCamera>();

            if (cinemachineCamera != null)
            {
                if (orbitalFollow == null)
                    orbitalFollow = cinemachineCamera.GetComponent<CinemachineOrbitalFollow>();
                if (rotationComposer == null)
                    rotationComposer = cinemachineCamera.GetComponent<CinemachineRotationComposer>();
                if (deoccluder == null)
                    deoccluder = cinemachineCamera.GetComponent<CinemachineDeoccluder>();
                if (wallGuard == null)
                    wallGuard = cinemachineCamera.GetComponent<CameraWallGuardExtension>() ?? cinemachineCamera.gameObject.AddComponent<CameraWallGuardExtension>();
            }

            if (anchorProxy == null)
            {
                GameObject proxyGo = new GameObject("CameraAnchorProxy");
                proxyGo.transform.SetParent(null);
                anchorProxy = proxyGo.transform;
            }

            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();

            ConfigureDeoccluderDefaults();

            if (initialTarget != null)
                SetTarget(initialTarget, initialProfile, snapImmediately: true);
        }

        private void OnEnable()
        {
            GameSettingsService.SettingsChanged += HandleSettingsChanged;
            ApplyGameSettings(GameSettingsService.Current);
        }

        private void OnDisable()
        {
            GameSettingsService.SettingsChanged -= HandleSettingsChanged;
            if (Application.isPlaying && !Application.isBatchMode && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void HandleSettingsChanged(GameSettingsData data) => ApplyGameSettings(data);

        private void ApplyGameSettings(GameSettingsData data)
        {
            if (data == null)
                return;
            SetCameraTuning(data.cameraDistanceScale, data.cameraSmoothing);
            if (accessibilitySettings != null)
            {
                accessibilitySettings.mouseSensitivity = data.mouseSensitivity;
                accessibilitySettings.controllerSensitivity = data.controllerSensitivity;
                accessibilitySettings.invertY = data.invertY;
                accessibilitySettings.cameraShakeIntensity = data.cameraShakeIntensity;
                accessibilitySettings.motionEffectIntensity = data.motionEffectIntensity;
            }
        }

        private void LateUpdate()
        {
            UpdateCursorLock();

            if (anchorProxy == null)
                return;

            float dt = Time.deltaTime;

            if (_menuOrbitEnabled)
            {
                anchorProxy.position = _menuOrbitPivot;
                _yaw = Mathf.Repeat(_yaw + _menuOrbitSpeed * Time.unscaledDeltaTime, 360f);
                _pitch = _menuOrbitPitch;
                ApplyOrbitAxes();
                if (orbitalFollow != null)
                    orbitalFollow.Radius = _menuOrbitRadius;
                return;
            }

            if (_activeTarget == null)
                return;

            float smooth = _activeProfile != null ? Mathf.Max(0.02f, _activeProfile.blendTime) : 0.25f;

            Vector3 desiredAnchor = _activeTarget.position + GetTargetWorldOffset();
            if (_switchBlendElapsed < smooth)
            {
                _switchBlendElapsed += dt;
                float u = Mathf.Clamp01(_switchBlendElapsed / smooth);
                float eased = u * u * (3f - 2f * u);
                anchorProxy.position = Vector3.Lerp(_switchStartPos, desiredAnchor, eased);
            }
            else
            {
                anchorProxy.position = desiredAnchor;
            }

            UpdateOrbitInput(dt);
            BlendCameraProfile(dt, smooth);
        }

        public void ConfigureReferences(
            CinemachineCamera vcam,
            InputRouter router,
            AccessibilitySettings settings,
            Transform proxy)
        {
            cinemachineCamera = vcam;
            orbitalFollow = vcam != null ? vcam.GetComponent<CinemachineOrbitalFollow>() : null;
            rotationComposer = vcam != null ? vcam.GetComponent<CinemachineRotationComposer>() : null;
            deoccluder = vcam != null ? vcam.GetComponent<CinemachineDeoccluder>() : null;
            wallGuard = vcam != null
                ? (vcam.GetComponent<CameraWallGuardExtension>() ?? vcam.gameObject.AddComponent<CameraWallGuardExtension>())
                : null;
            inputRouter = router;
            accessibilitySettings = settings;
            anchorProxy = proxy;
            ConfigureDeoccluderDefaults();
        }

        public void SetCameraTuning(float distanceScale, float smoothingScale)
        {
            _cameraDistanceScale = Mathf.Clamp(distanceScale, 0.70f, 1.35f);
            _cameraSmoothingScale = Mathf.Clamp(smoothingScale, 0.40f, 2.0f);
            wallGuard?.SetSmoothingScale(_cameraSmoothingScale);
        }

        public void SetMenuOrbitMode(bool enabled, Vector3 pivot = default, float radius = 6.5f, float pitch = 18f, float degreesPerSec = 5f)
        {
            _menuOrbitEnabled = enabled;
            if (enabled)
            {
                _menuOrbitPivot = pivot;
                _menuOrbitRadius = Mathf.Max(2f, radius);
                _menuOrbitPitch = Mathf.Clamp(pitch, -5f, 45f);
                _menuOrbitSpeed = degreesPerSec;
                _isRepositioning = false;
                if (anchorProxy != null)
                    anchorProxy.position = _menuOrbitPivot;
                wallGuard?.ResetSmoothing();
            }
            else if (_activeTarget != null && anchorProxy != null)
            {
                anchorProxy.position = _activeTarget.position + GetTargetWorldOffset();
                ApplyProfileImmediate();
                wallGuard?.ResetSmoothing();
            }
        }

        public void SetTarget(Transform target, CameraProfile profile, bool snapImmediately = false)
        {
            Transform previousTarget = _activeTarget;
            _activeTarget = target;
            if (profile != null)
                _activeProfile = profile;

            if (cinemachineCamera != null && anchorProxy != null)
            {
                CameraTarget ct = cinemachineCamera.Target;
                ct.TrackingTarget = anchorProxy;
                ct.CustomLookAtTarget = false;
                cinemachineCamera.Target = ct;

                _switchStartPos = anchorProxy.position;
                _switchBlendElapsed = snapImmediately ? 1f : 0f;
            }

            SyncVerticalAxisRange();
            ApplyTargetFramingBounds(target);

            if (snapImmediately && target != null && anchorProxy != null)
            {
                _isRepositioning = false;
                anchorProxy.position = target.position + GetTargetWorldOffset();
                ApplyProfileImmediate();
                wallGuard?.ResetSmoothing();
            }
            else if (!snapImmediately && target != null && target != previousTarget)
            {
                EvaluateSmartPossessionReposition(target.position + GetTargetWorldOffset());
            }
        }

        public void SetOrbitAngles(float yawDegrees, float pitchDegrees)
        {
            _isRepositioning = false;
            _yaw = Mathf.Repeat(yawDegrees, 360f);
            float minP = _activeProfile != null ? _activeProfile.minPitch : -25f;
            float maxP = _activeProfile != null ? _activeProfile.maxPitch : 65f;
            _pitch = Mathf.Clamp(pitchDegrees, minP, maxP);
            ApplyOrbitAxes();
        }

        private void ConfigureDeoccluderDefaults()
        {
            if (deoccluder != null)
            {
                deoccluder.CollideAgainst = PhysicsLayers.CameraObstacleMask;
                deoccluder.TransparentLayers = 1 << PhysicsLayers.SpiritTransparent;
                deoccluder.MinimumDistanceFromTarget = 0.05f;

                var avoid = deoccluder.AvoidObstacles;
                avoid.Enabled = true;
                avoid.CameraRadius = 0.30f;
                avoid.MinimumOcclusionTime = 0f;
                avoid.DampingWhenOccluded = 0f;
                avoid.Damping = 0.25f;
                avoid.SmoothingTime = 0f;
                avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;

                var useFollow = avoid.UseFollowTarget;
                useFollow.Enabled = true;
                useFollow.YOffset = 0f;
                avoid.UseFollowTarget = useFollow;

                deoccluder.AvoidObstacles = avoid;
            }

            if (wallGuard != null)
                wallGuard.Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);
        }

        private void UpdateCursorLock()
        {
            if (!Application.isPlaying || Application.isBatchMode || inputRouter == null)
                return;

            bool escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escapePressed || inputRouter.CurrentMode == InputMode.UI)
            {
                if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void SyncVerticalAxisRange()
        {
            if (_activeProfile == null || orbitalFollow == null)
                return;

            var v = orbitalFollow.VerticalAxis;
            v.Range = new Vector2(_activeProfile.minPitch, _activeProfile.maxPitch);
            v.Wrap = false;
            _pitch = Mathf.Clamp(_pitch, _activeProfile.minPitch, _activeProfile.maxPitch);
            v.Value = _pitch;
            orbitalFollow.VerticalAxis = v;
        }

        private void UpdateOrbitInput(float dt)
        {
            if (orbitalFollow == null)
                return;

            if (inputRouter != null)
            {
                Vector2 look = inputRouter.LookInput;
                if (look.sqrMagnitude > 1e-6f)
                {
                    _isRepositioning = false;
                    float mouseSens = accessibilitySettings != null ? accessibilitySettings.mouseSensitivity : 0.18f;
                    float padSens = accessibilitySettings != null ? accessibilitySettings.controllerSensitivity : 140f;
                    bool invertY = accessibilitySettings != null && accessibilitySettings.invertY;

                    float scale = inputRouter.IsLookFromPointer ? mouseSens : padSens * dt;
                    _yaw += look.x * scale;
                    _pitch += (invertY ? look.y : -look.y) * scale;
                }
            }

            if (_isRepositioning)
            {
                _repositionElapsed += dt;
                float t = 1f - Mathf.Exp(-8f * _cameraSmoothingScale * dt);
                _yaw = Mathf.LerpAngle(_yaw, _repositionTargetYaw, t);
                _pitch = Mathf.Lerp(_pitch, _repositionTargetPitch, t);
                if (_repositionElapsed >= 0.45f ||
                    (Mathf.Abs(Mathf.DeltaAngle(_yaw, _repositionTargetYaw)) < 1.5f && Mathf.Abs(_pitch - _repositionTargetPitch) < 1.0f))
                {
                    _isRepositioning = false;
                }
            }

            float minP = _activeProfile != null ? _activeProfile.minPitch : -25f;
            float maxP = _activeProfile != null ? _activeProfile.maxPitch : 65f;
            _pitch = Mathf.Clamp(_pitch, minP, maxP);
            ApplyOrbitAxes();
        }

        private void ApplyTargetFramingBounds(Transform target)
        {
            if (wallGuard == null)
                return;

            float baseMin = _activeProfile != null ? _activeProfile.minSafeDistance : 0.70f;
            float radius = _activeProfile != null ? _activeProfile.cameraRadius : 0.30f;
            float pullIn = _activeProfile != null ? _activeProfile.collisionPullInSpeed : 28f;
            float pullOut = _activeProfile != null ? _activeProfile.collisionPullOutSpeed : 5.5f;
            float lift = _activeProfile != null ? _activeProfile.tightSpacePitchLift : 0.45f;

            float computedMin = baseMin;
            if (target != null)
            {
                Transform bodyRoot = target.GetComponentInParent<Rigidbody>()?.transform ?? target.parent ?? target;
                Collider[] cols = bodyRoot.GetComponentsInChildren<Collider>(false);
                float maxHoriz = 0f;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null || cols[i].isTrigger)
                        continue;
                    Vector3 ext = cols[i].bounds.extents;
                    float horiz = Mathf.Max(ext.x, ext.z);
                    if (horiz > maxHoriz)
                        maxHoriz = horiz;
                }

                if (maxHoriz > 0.05f && maxHoriz < 3.0f)
                    computedMin = Mathf.Max(baseMin, maxHoriz + 0.15f);
            }

            wallGuard.ConfigureFraming(computedMin, radius, pullIn, pullOut, lift);
            wallGuard.SetSmoothingScale(_cameraSmoothingScale);
        }

        private void EvaluateSmartPossessionReposition(Vector3 pivot)
        {
            _isRepositioning = false;
            float desiredDist = (_activeProfile != null ? _activeProfile.orbitRadius : 4.2f) * _cameraDistanceScale;
            int mask = PhysicsLayers.CameraObstacleMask;

            float currentClear = MeasureOrbitClearance(pivot, _yaw, _pitch, desiredDist, mask);
            if (currentClear >= desiredDist * 0.50f)
                return;

            float[] offsets = { 45f, -45f, 90f, -90f, 135f, -135f };
            float candidatePitch = Mathf.Clamp(20f,
                _activeProfile != null ? _activeProfile.minPitch : -10f,
                _activeProfile != null ? _activeProfile.maxPitch : 58f);

            float bestYaw = _yaw;
            float bestClear = currentClear;
            for (int i = 0; i < offsets.Length; i++)
            {
                float testYaw = Mathf.Repeat(_yaw + offsets[i], 360f);
                float clear = MeasureOrbitClearance(pivot, testYaw, candidatePitch, desiredDist, mask);
                if (clear > bestClear + 0.35f)
                {
                    bestClear = clear;
                    bestYaw = testYaw;
                }
            }

            if (bestClear > currentClear + 0.50f)
            {
                _repositionTargetYaw = bestYaw;
                _repositionTargetPitch = candidatePitch;
                _repositionElapsed = 0f;
                _isRepositioning = true;
            }
        }

        private static float MeasureOrbitClearance(Vector3 pivot, float yawDeg, float pitchDeg, float maxDist, int mask)
        {
            Vector3 backDir = Quaternion.Euler(pitchDeg, yawDeg, 0f) * Vector3.back;
            if (Physics.SphereCast(pivot, 0.25f, backDir, out RaycastHit hit, maxDist, mask, QueryTriggerInteraction.Ignore))
                return hit.distance;
            return maxDist;
        }

        private void ApplyOrbitAxes()
        {
            if (orbitalFollow == null)
                return;

            var h = orbitalFollow.HorizontalAxis;
            h.Value = _yaw;
            orbitalFollow.HorizontalAxis = h;

            var v = orbitalFollow.VerticalAxis;
            v.Value = _pitch;
            orbitalFollow.VerticalAxis = v;
        }

        private void BlendCameraProfile(float dt, float smoothTime)
        {
            if (_activeProfile == null || orbitalFollow == null || cinemachineCamera == null)
                return;

            float targetRadius = _activeProfile.orbitRadius * _cameraDistanceScale;
            orbitalFollow.Radius = Mathf.SmoothDamp(orbitalFollow.Radius, targetRadius, ref _radiusVelocity, smoothTime / _cameraSmoothingScale, Mathf.Infinity, dt);

            var tracker = orbitalFollow.TrackerSettings;
            tracker.PositionDamping = _activeProfile.positionDamping;
            orbitalFollow.TrackerSettings = tracker;

            orbitalFollow.TargetOffset = Vector3.zero;

            var lens = cinemachineCamera.Lens;
            lens.FieldOfView = Mathf.SmoothDamp(lens.FieldOfView, _activeProfile.targetFov, ref _fovVelocity, smoothTime, Mathf.Infinity, dt);
            cinemachineCamera.Lens = lens;
        }

        private void ApplyProfileImmediate()
        {
            if (_activeProfile == null || orbitalFollow == null || cinemachineCamera == null)
                return;

            orbitalFollow.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbitalFollow.Radius = _activeProfile.orbitRadius * _cameraDistanceScale;
            orbitalFollow.TargetOffset = Vector3.zero;

            var tracker = orbitalFollow.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = _activeProfile.positionDamping;
            orbitalFollow.TrackerSettings = tracker;

            var h = orbitalFollow.HorizontalAxis;
            h.Range = new Vector2(-180f, 180f);
            h.Wrap = true;
            h.Value = _yaw;
            orbitalFollow.HorizontalAxis = h;

            var v = orbitalFollow.VerticalAxis;
            v.Range = new Vector2(_activeProfile.minPitch, _activeProfile.maxPitch);
            v.Wrap = false;
            v.Value = _pitch;
            orbitalFollow.VerticalAxis = v;

            var lens = cinemachineCamera.Lens;
            lens.FieldOfView = _activeProfile.targetFov;
            cinemachineCamera.Lens = lens;
        }

        private Vector3 GetTargetWorldOffset()
        {
            if (_activeProfile == null)
                return new Vector3(0f, 0.5f, 0f);

            Vector3 vertical = new Vector3(0f, _activeProfile.verticalOffset, 0f);
            Vector3 shoulder = _activeProfile.shoulderOffset;
            if (shoulder.sqrMagnitude < 1e-5f)
                return vertical;

            Vector3 worldShoulder = Quaternion.Euler(0f, _yaw, 0f) * shoulder;
            if (_activeTarget != null)
            {
                Vector3 basePivot = _activeTarget.position + vertical;
                float len = worldShoulder.magnitude;
                if (len > 1e-4f && Physics.Raycast(basePivot, worldShoulder / len, out RaycastHit hit, len + 0.25f, PhysicsLayers.CameraObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    float clamped = Mathf.Max(0f, hit.distance - 0.25f);
                    worldShoulder = (worldShoulder / len) * clamped;
                }
            }

            return vertical + worldShoulder;
        }
    }
}
