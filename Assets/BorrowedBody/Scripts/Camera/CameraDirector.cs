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

        public Transform ActiveTarget => _activeTarget;
        public CameraProfile ActiveProfile => _activeProfile;
        public CinemachineCamera VirtualCamera => cinemachineCamera;
        public CinemachineOrbitalFollow OrbitalFollow => orbitalFollow;
        public CinemachineDeoccluder Deoccluder => deoccluder;
        public AccessibilitySettings AccessibilitySettings => accessibilitySettings;
        public void SetAccessibilitySettings(AccessibilitySettings settings) => accessibilitySettings = settings;
        public float Yaw => _yaw;
        public float Pitch => _pitch;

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

        private void OnDisable()
        {
            if (Application.isPlaying && !Application.isBatchMode && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void LateUpdate()
        {
            UpdateCursorLock();

            if (_activeTarget == null || anchorProxy == null)
                return;

            float dt = Time.deltaTime;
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

        public void SetTarget(Transform target, CameraProfile profile, bool snapImmediately = false)
        {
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

            if (snapImmediately && target != null && anchorProxy != null)
            {
                anchorProxy.position = target.position + GetTargetWorldOffset();
                ApplyProfileImmediate();
            }
        }

        public void SetOrbitAngles(float yawDegrees, float pitchDegrees)
        {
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
                    float mouseSens = accessibilitySettings != null ? accessibilitySettings.mouseSensitivity : 0.18f;
                    float padSens = accessibilitySettings != null ? accessibilitySettings.controllerSensitivity : 140f;
                    bool invertY = accessibilitySettings != null && accessibilitySettings.invertY;

                    float scale = inputRouter.IsLookFromPointer ? mouseSens : padSens * dt;
                    _yaw += look.x * scale;
                    _pitch += (invertY ? look.y : -look.y) * scale;
                }
            }

            float minP = _activeProfile != null ? _activeProfile.minPitch : -25f;
            float maxP = _activeProfile != null ? _activeProfile.maxPitch : 65f;
            _pitch = Mathf.Clamp(_pitch, minP, maxP);
            ApplyOrbitAxes();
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

            orbitalFollow.Radius = Mathf.SmoothDamp(orbitalFollow.Radius, _activeProfile.orbitRadius, ref _radiusVelocity, smoothTime, Mathf.Infinity, dt);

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
            orbitalFollow.Radius = _activeProfile.orbitRadius;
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
            return _activeProfile != null ? new Vector3(0f, _activeProfile.verticalOffset, 0f) : new Vector3(0f, 0.5f, 0f);
        }
    }
}
