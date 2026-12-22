using System;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Player;
using UnityEngine;

namespace BorrowedBody.Possession
{
    /// <summary>
    /// Single authoritative owner of player possession state, input routing,
    /// transactional Spirit Hop (with rollback hierarchy), and transition cancellation.
    /// </summary>
    public sealed class PossessionManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private SpiritController spiritController;
        [SerializeField] private CameraDirector cameraDirector;
        [SerializeField] private CameraProfile spiritCameraProfile;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private TargetSelector targetSelector;
        [SerializeField] private SafeExitSolver safeExitSolver;
        [SerializeField] private Transform transitionProxy;

        [Header("Transition Defaults")]
        [Min(0.05f)] [SerializeField] private float defaultEnterDuration = 0.24f;
        [Min(0.05f)] [SerializeField] private float defaultExitDuration = 0.22f;
        [Min(0.05f)] [SerializeField] private float defaultHopDuration = 0.28f;
        [Min(0.1f)] [SerializeField] private float defaultHopArcHeight = 1.25f;
        [Min(0.15f)] [SerializeField] private float defaultHopTimeout = 0.6f;

        private const float RecentReleaseWindow = 1.25f;

        private PossessionState _state = PossessionState.Spirit;
        private PossessableObject _activeObject;
        private PossessableObject _originObject;
        private PossessableObject _pendingTarget;
        private PossessableObject _recentlyReleasedObject;
        private float _recentlyReleasedUntilTime;

        private Vector3 _arcStart;
        private Vector3 _arcEnd;
        private float _arcElapsed;
        private float _arcDuration;
        private float _arcHeight;
        private float _arcTimeout;

        private bool? _overrideResonanceActive;
        private Vector2? _overrideMoveInput;
        private bool? _overridePrimaryHeld;
        private bool? _overrideSecondaryHeld;
        private bool _isDestroying;
        private SceneFlowManager _subscribedSceneFlow;

        public PossessionState CurrentState => _state;
        public PossessableObject ActiveObject => _activeObject;
        public PossessableObject PendingTarget => _pendingTarget;
        public bool IsTransitioning => _state == PossessionState.Entering || _state == PossessionState.Hopping || _state == PossessionState.Exiting;
        public bool TransitionsLocked { get; private set; }
        public SpiritController Spirit => spiritController;
        public TargetSelector Selector => targetSelector;
        public SafeExitSolver ExitSolver => safeExitSolver;
        public CameraDirector CameraRigDirector => cameraDirector;
        public int RejectedTransitionRequests { get; private set; }
        public int RollbackCount { get; private set; }

        public event Action<PossessionState> StateChanged;
        public event Action<PossessableObject> ObjectPossessed;
        public event Action<PossessableObject> ObjectReleased;
        public event Action<string> ExitBlocked;
        public event Action<string> TransitionRolledBack;

        private void Awake()
        {
            if (spiritController == null) spiritController = FindAnyObjectByType<SpiritController>();
            if (cameraDirector == null) cameraDirector = FindAnyObjectByType<CameraDirector>();
            if (inputRouter == null) inputRouter = FindAnyObjectByType<InputRouter>();
            if (targetSelector == null) targetSelector = GetComponent<TargetSelector>();
            if (safeExitSolver == null) safeExitSolver = GetComponent<SafeExitSolver>();

            if (transitionProxy == null)
            {
                GameObject proxy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                proxy.name = "SpiritTransitionProxy";
                Collider col = proxy.GetComponent<Collider>();
                if (col != null) Destroy(col);
                proxy.transform.localScale = Vector3.one * 0.4f;
                proxy.SetActive(false);
                transitionProxy = proxy.transform;
            }
            else
            {
                transitionProxy.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (inputRouter != null)
            {
                inputRouter.PossessPressed += HandlePossessInput;
                inputRouter.SpiritHopPressed += HandleSpiritHopInput;
                inputRouter.ReleasePressed += HandleReleaseInput;
                inputRouter.PrimaryActionPressed += HandlePrimaryActionInput;
                inputRouter.SecondaryActionPressed += HandleSecondaryActionInput;
                inputRouter.SelfRightPressed += HandleSelfRightInput;
            }

            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.SceneFlow != null)
            {
                _subscribedSceneFlow = GameBootstrapper.Instance.SceneFlow;
                _subscribedSceneFlow.WorldSceneUnloading += HandleWorldSceneUnloading;
            }
        }

        private void Start()
        {
            EnterSpiritStateImmediate();
        }

        private void OnDisable()
        {
            if (inputRouter != null)
            {
                inputRouter.PossessPressed -= HandlePossessInput;
                inputRouter.SpiritHopPressed -= HandleSpiritHopInput;
                inputRouter.ReleasePressed -= HandleReleaseInput;
                inputRouter.PrimaryActionPressed -= HandlePrimaryActionInput;
                inputRouter.SecondaryActionPressed -= HandleSecondaryActionInput;
                inputRouter.SelfRightPressed -= HandleSelfRightInput;
            }

            if (_subscribedSceneFlow != null)
            {
                _subscribedSceneFlow.WorldSceneUnloading -= HandleWorldSceneUnloading;
                _subscribedSceneFlow = null;
            }
        }

        private void OnDestroy()
        {
            _isDestroying = true;
            if (_pendingTarget != null) _pendingTarget.ReleaseReservation(this);
            if (_originObject != null) _originObject.ReleaseReservation(this);
        }

        public void ConfigureReferences(
            SpiritController spirit,
            CameraDirector camDirector,
            CameraProfile spiritCamProfile,
            InputRouter router,
            TargetSelector selector,
            SafeExitSolver exitSolver)
        {
            if (inputRouter != null && isActiveAndEnabled)
            {
                inputRouter.PossessPressed -= HandlePossessInput;
                inputRouter.SpiritHopPressed -= HandleSpiritHopInput;
                inputRouter.ReleasePressed -= HandleReleaseInput;
                inputRouter.PrimaryActionPressed -= HandlePrimaryActionInput;
                inputRouter.SecondaryActionPressed -= HandleSecondaryActionInput;
                inputRouter.SelfRightPressed -= HandleSelfRightInput;
            }

            spiritController = spirit;
            cameraDirector = camDirector;
            spiritCameraProfile = spiritCamProfile;
            inputRouter = router;
            targetSelector = selector;
            safeExitSolver = exitSolver;

            if (inputRouter != null && isActiveAndEnabled)
            {
                inputRouter.PossessPressed += HandlePossessInput;
                inputRouter.SpiritHopPressed += HandleSpiritHopInput;
                inputRouter.ReleasePressed += HandleReleaseInput;
                inputRouter.PrimaryActionPressed += HandlePrimaryActionInput;
                inputRouter.SecondaryActionPressed += HandleSecondaryActionInput;
                inputRouter.SelfRightPressed += HandleSelfRightInput;
            }
        }

        public void SetOverrideResonanceActive(bool? active)
        {
            _overrideResonanceActive = active;
        }

        public void SetOverrideMoveInput(Vector2? moveInput)
        {
            _overrideMoveInput = moveInput;
        }

        public void SetOverridePrimaryHeld(bool? held)
        {
            _overridePrimaryHeld = held;
        }

        public void SetOverrideSecondaryHeld(bool? held)
        {
            _overrideSecondaryHeld = held;
        }

        public void SetTransitionsLocked(bool locked)
        {
            TransitionsLocked = locked;
        }

        private void Update()
        {
            if (_isDestroying)
                return;

            bool resonanceHeld = _overrideResonanceActive ?? (inputRouter != null && inputRouter.IsResonanceHeld);
            Vector3 camOrigin = cameraDirector != null && Camera.main != null ? Camera.main.transform.position : GetActiveBodyCenter();
            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;

            switch (_state)
            {
                case PossessionState.Spirit:
                    if (targetSelector != null)
                        targetSelector.RefreshSelection(GetActiveBodyCenter(), camOrigin, camFwd, null, resonanceHeld, requireAimCone: true, recentlyReleased: GetActiveRecentlyReleased());
                    break;

                case PossessionState.Possessed:
                    if (_activeObject == null || !_activeObject.CanBePossessed)
                    {
                        ForceCancelAndReleaseForReset();
                        break;
                    }

                    if (resonanceHeld && targetSelector != null)
                        targetSelector.RefreshSelection(GetActiveBodyCenter(), camOrigin, camFwd, _activeObject, showResonanceOutlines: true, requireAimCone: true);
                    else if (targetSelector != null)
                        targetSelector.ClearHighlights();

                    RouteMoveInput();
                    break;

                case PossessionState.Entering:
                    TickEnteringTransition(Time.deltaTime);
                    break;

                case PossessionState.Hopping:
                    TickHoppingTransition(Time.deltaTime);
                    break;

                case PossessionState.Exiting:
                    TickExitingTransition(Time.deltaTime);
                    break;
            }
        }

        public bool TryPossessBestTarget()
        {
            if (_state != PossessionState.Spirit)
            {
                RejectedTransitionRequests++;
                return false;
            }

            Vector3 camOrigin = Camera.main != null ? Camera.main.transform.position : GetActiveBodyCenter();
            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;
            PossessableObject best = targetSelector != null
                ? targetSelector.RefreshSelection(GetActiveBodyCenter(), camOrigin, camFwd, null, showResonanceOutlines: false, requireAimCone: true, recentlyReleased: GetActiveRecentlyReleased())
                : null;

            return best != null && TryPossess(best);
        }

        public bool TryPossess(PossessableObject target)
        {
            if (TransitionsLocked || _state != PossessionState.Spirit || target == null || !target.CanBePossessed)
            {
                RejectedTransitionRequests++;
                return false;
            }

            if (!target.TryReserve(this))
            {
                RejectedTransitionRequests++;
                return false;
            }

            _pendingTarget = target;
            _arcStart = spiritController != null ? spiritController.transform.position : target.WorldBounds.center;
            _arcEnd = target.WorldBounds.center;
            _arcElapsed = 0f;
            _arcDuration = target.Profile != null ? target.Profile.enterDuration : defaultEnterDuration;
            _arcHeight = target.Profile != null ? target.Profile.hopArcHeight * 0.65f : defaultHopArcHeight * 0.65f;
            _arcTimeout = target.Profile != null ? target.Profile.hopTimeoutSeconds : defaultHopTimeout;

            targetSelector?.ClearHighlights();
            spiritController?.SetControlEnabled(false);
            if (spiritController != null)
            {
                spiritController.Body.linearVelocity = Vector3.zero;
                spiritController.Body.angularVelocity = Vector3.zero;
                spiritController.gameObject.SetActive(false);
            }

            ActivateTransitionProxy(_arcStart);
            SetState(PossessionState.Entering, InputMode.Transitioning);
            cameraDirector?.SetTarget(transitionProxy, target.Profile != null ? target.Profile.cameraProfile : null);
            return true;
        }

        public bool TrySpiritHopBestTarget()
        {
            if (_state != PossessionState.Possessed)
            {
                RejectedTransitionRequests++;
                return false;
            }

            Vector3 camOrigin = Camera.main != null ? Camera.main.transform.position : GetActiveBodyCenter();
            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;
            PossessableObject best = targetSelector != null
                ? targetSelector.RefreshSelection(GetActiveBodyCenter(), camOrigin, camFwd, _activeObject, showResonanceOutlines: true, requireAimCone: true)
                : null;

            return best != null && TrySpiritHop(best);
        }

        /// <summary>
        /// 7-step Transactional Spirit Hop: validates and reserves destination, leaves origin momentum intact,
        /// revalidates target during arc, commits on arrival, or rolls back safely on failure.
        /// </summary>
        public bool TrySpiritHop(PossessableObject destination)
        {
            if (TransitionsLocked || _state != PossessionState.Possessed || destination == null || destination == _activeObject || !destination.CanBePossessed)
            {
                RejectedTransitionRequests++;
                return false;
            }

            if (!destination.TryReserve(this))
            {
                RejectedTransitionRequests++;
                return false;
            }

            _originObject = _activeObject;
            _pendingTarget = destination;

            // Step 3: Release control of origin WITHOUT killing its Rigidbody momentum (mid-roll launch).
            if (_originObject != null && _originObject.Controller != null)
            {
                _originObject.Controller.HandleActionHoldState(false, false);
                _originObject.Controller.OnReleased();
            }
            _overridePrimaryHeld = null;
            _overrideSecondaryHeld = null;

            _activeObject = null;
            _arcStart = _originObject != null ? _originObject.WorldBounds.center : destination.WorldBounds.center;
            _arcEnd = destination.WorldBounds.center;
            _arcElapsed = 0f;
            _arcDuration = destination.Profile != null ? destination.Profile.hopDuration : defaultHopDuration;
            _arcHeight = destination.Profile != null ? destination.Profile.hopArcHeight : defaultHopArcHeight;
            _arcTimeout = destination.Profile != null ? destination.Profile.hopTimeoutSeconds : defaultHopTimeout;

            targetSelector?.ClearHighlights();
            ActivateTransitionProxy(_arcStart);
            SetState(PossessionState.Hopping, InputMode.Transitioning);
            cameraDirector?.SetTarget(transitionProxy, destination.Profile != null ? destination.Profile.cameraProfile : null);
            return true;
        }

        public bool TryReleaseToSpirit()
        {
            if (TransitionsLocked || _state != PossessionState.Possessed || _activeObject == null)
            {
                RejectedTransitionRequests++;
                return false;
            }

            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;
            if (safeExitSolver == null || !safeExitSolver.TryFindSafeExit(_activeObject, camFwd, out Vector3 safeExitPos))
            {
                string reason = safeExitSolver != null ? safeExitSolver.LastSummary : "No SafeExitSolver configured.";
                ExitBlocked?.Invoke(reason);
                return false;
            }

            PossessableObject releasing = _activeObject;
            _originObject = releasing;
            _recentlyReleasedObject = releasing;
            _recentlyReleasedUntilTime = Time.unscaledTime + RecentReleaseWindow;
            if (releasing.Controller != null)
            {
                releasing.Controller.HandleActionHoldState(false, false);
                releasing.Controller.OnReleased();
            }
            _overridePrimaryHeld = null;
            _overrideSecondaryHeld = null;

            _activeObject = null;
            _arcStart = releasing.WorldBounds.center;
            _arcEnd = safeExitPos;
            _arcElapsed = 0f;
            _arcDuration = releasing.Profile != null ? releasing.Profile.exitDuration : defaultExitDuration;
            _arcHeight = 0.55f;
            _arcTimeout = defaultHopTimeout;

            targetSelector?.ClearHighlights();
            ActivateTransitionProxy(_arcStart);
            SetState(PossessionState.Exiting, InputMode.Transitioning);
            cameraDirector?.SetTarget(transitionProxy, spiritCameraProfile);
            ObjectReleased?.Invoke(releasing);
            return true;
        }

        /// <summary>
        /// Centralized interruption & reset cancellation policy.
        /// Safe to call during Spirit, Possessed, Entering, Hopping, or Exiting.
        /// </summary>
        public void ForceCancelAndReleaseForReset()
        {
            if (_pendingTarget != null)
            {
                _pendingTarget.ReleaseReservation(this);
                _pendingTarget = null;
            }

            PossessableObject sourceForExit = _activeObject != null ? _activeObject : _originObject;
            if (_activeObject != null && _activeObject.Controller != null)
            {
                _activeObject.Controller.HandleActionHoldState(false, false);
                _activeObject.Controller.OnReleased();
            }
            if (_originObject != null)
                _originObject.ReleaseReservation(this);
            _overridePrimaryHeld = null;
            _overrideSecondaryHeld = null;

            _activeObject = null;
            _originObject = null;
            _recentlyReleasedObject = null;
            _recentlyReleasedUntilTime = 0f;
            targetSelector?.ClearHighlights();
            DeactivateTransitionProxy();

            Vector3 restorePos = GetGuaranteedSafeSpiritPosition(sourceForExit);
            PlaceSpiritAt(restorePos);
            EnterSpiritStateImmediate();
            if (sourceForExit != null)
                ObjectReleased?.Invoke(sourceForExit);
        }

        /// <summary>
        /// Deterministic teardown hook invoked right before this object's world scene unloads.
        /// Releases reservations and input ownership without touching Spirit Rigidbodies or FSM rules.
        /// </summary>
        public void PrepareForSceneUnload()
        {
            TransitionsLocked = true;

            if (_pendingTarget != null)
            {
                _pendingTarget.ReleaseReservation(this);
                _pendingTarget = null;
            }

            if (_activeObject != null && _activeObject.Controller != null)
            {
                _activeObject.Controller.HandleActionHoldState(false, false);
                _activeObject.Controller.OnReleased();
            }

            if (_originObject != null)
                _originObject.ReleaseReservation(this);

            _activeObject = null;
            _originObject = null;
            _recentlyReleasedObject = null;
            _recentlyReleasedUntilTime = 0f;
            _overrideMoveInput = null;
            _overridePrimaryHeld = null;
            _overrideSecondaryHeld = null;
            _overrideResonanceActive = null;

            targetSelector?.ClearHighlights();
            DeactivateTransitionProxy();
            inputRouter?.SetMode(InputMode.Locked);
        }

        private void HandleWorldSceneUnloading(string unloadingSceneName)
        {
            if (unloadingSceneName == gameObject.scene.name)
                PrepareForSceneUnload();
        }

        private void TickEnteringTransition(float dt)
        {
            _arcElapsed += dt;
            if (_pendingTarget == null || !_pendingTarget.CanBePossessed || _arcElapsed > _arcTimeout)
            {
                RollbackFromEntering("Target invalidated or timed out during entry.");
                return;
            }

            _arcEnd = _pendingTarget.WorldBounds.center;
            float t = Mathf.Clamp01(_arcElapsed / Mathf.Max(0.01f, _arcDuration));
            if (transitionProxy != null)
                transitionProxy.position = EvaluateQuadraticArc(_arcStart, _arcEnd, _arcHeight, t);

            if (t >= 1f)
                CommitPossession(_pendingTarget);
        }

        private void TickHoppingTransition(float dt)
        {
            _arcElapsed += dt;
            if (_pendingTarget == null || !_pendingTarget.CanBePossessed || _arcElapsed > _arcTimeout)
            {
                RollbackFromHop("Hop destination invalidated or timed out mid-flight.");
                return;
            }

            _arcEnd = _pendingTarget.WorldBounds.center;
            float t = Mathf.Clamp01(_arcElapsed / Mathf.Max(0.01f, _arcDuration));
            if (transitionProxy != null)
                transitionProxy.position = EvaluateQuadraticArc(_arcStart, _arcEnd, _arcHeight, t);

            if (t >= 1f)
            {
                PossessableObject formerOrigin = _originObject;
                _originObject = null;
                if (formerOrigin != null)
                {
                    _recentlyReleasedObject = formerOrigin;
                    _recentlyReleasedUntilTime = Time.unscaledTime + RecentReleaseWindow;
                    ObjectReleased?.Invoke(formerOrigin);
                }

                CommitPossession(_pendingTarget);
            }
        }

        private void TickExitingTransition(float dt)
        {
            _arcElapsed += dt;
            float t = Mathf.Clamp01(_arcElapsed / Mathf.Max(0.01f, _arcDuration));
            if (transitionProxy != null)
                transitionProxy.position = EvaluateQuadraticArc(_arcStart, _arcEnd, _arcHeight, t);

            if (t >= 1f || _arcElapsed > _arcTimeout)
            {
                _originObject = null;
                DeactivateTransitionProxy();
                PlaceSpiritAt(_arcEnd);
                EnterSpiritStateImmediate();
            }
        }

        private void CommitPossession(PossessableObject target)
        {
            target.ReleaseReservation(this);
            _pendingTarget = null;
            _activeObject = target;
            if (target != _recentlyReleasedObject)
            {
                _recentlyReleasedObject = null;
                _recentlyReleasedUntilTime = 0f;
            }
            DeactivateTransitionProxy();

            if (target.Controller != null)
                target.Controller.OnPossessed();

            CameraProfile camProfile = target.Profile != null ? target.Profile.cameraProfile : null;
            cameraDirector?.SetTarget(target.CameraAnchor, camProfile);
            SetState(PossessionState.Possessed, InputMode.Possessed);
            ObjectPossessed?.Invoke(target);
        }

        private void RollbackFromEntering(string reason)
        {
            RollbackCount++;
            if (_pendingTarget != null)
            {
                _pendingTarget.ReleaseReservation(this);
                _pendingTarget = null;
            }

            DeactivateTransitionProxy();
            PlaceSpiritAt(_arcStart);
            EnterSpiritStateImmediate();
            TransitionRolledBack?.Invoke(reason);
        }

        private void RollbackFromHop(string reason)
        {
            RollbackCount++;
            if (_pendingTarget != null)
            {
                _pendingTarget.ReleaseReservation(this);
                _pendingTarget = null;
            }

            DeactivateTransitionProxy();

            // Rollback hierarchy: 1) Valid Origin -> 2) SafeExitSolver -> 3) Grounded Spirit Breadcrumb
            if (_originObject != null && _originObject.CanBePossessed)
            {
                PossessableObject restored = _originObject;
                _originObject = null;
                _activeObject = restored;
                if (restored.Controller != null)
                    restored.Controller.OnPossessed();

                cameraDirector?.SetTarget(restored.CameraAnchor, restored.Profile != null ? restored.Profile.cameraProfile : null);
                SetState(PossessionState.Possessed, InputMode.Possessed);
                TransitionRolledBack?.Invoke(reason + " Rolled back to origin.");
                return;
            }

            PossessableObject invalidOrigin = _originObject;
            _originObject = null;

            Vector3 safePos = GetGuaranteedSafeSpiritPosition(invalidOrigin);
            PlaceSpiritAt(safePos);
            EnterSpiritStateImmediate();
            TransitionRolledBack?.Invoke(reason + " Restored Spirit to safe fallback.");
        }

        private Vector3 GetGuaranteedSafeSpiritPosition(PossessableObject source)
        {
            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;
            if (source != null && safeExitSolver != null && safeExitSolver.TryFindSafeExit(source, camFwd, out Vector3 safeExit))
                return safeExit;

            if (spiritController != null && spiritController.Breadcrumbs != null && spiritController.Breadcrumbs.TryGetLastSafePosition(out Vector3 crumb))
                return crumb;

            return spiritController != null ? spiritController.transform.position : transform.position;
        }

        private void PlaceSpiritAt(Vector3 pos)
        {
            if (spiritController == null)
                return;

            spiritController.gameObject.SetActive(true);
            spiritController.transform.position = pos;
            if (spiritController.Body != null)
            {
                spiritController.Body.position = pos;
                spiritController.Body.linearVelocity = Vector3.zero;
                spiritController.Body.angularVelocity = Vector3.zero;
            }
        }

        private void EnterSpiritStateImmediate()
        {
            if (spiritController != null)
            {
                spiritController.gameObject.SetActive(true);
                spiritController.SetControlEnabled(true);
                cameraDirector?.SetTarget(spiritController.CameraAnchor, spiritCameraProfile);
            }
            SetState(PossessionState.Spirit, InputMode.Spirit);
        }

        private void SetState(PossessionState newState, InputMode inputMode)
        {
            _state = newState;
            inputRouter?.SetMode(inputMode);
            StateChanged?.Invoke(newState);
        }

        private void RouteMoveInput()
        {
            if (_activeObject == null || _activeObject.Controller == null)
                return;

            Vector2 move = _overrideMoveInput ?? (inputRouter != null ? inputRouter.MoveInput : Vector2.zero);
            Vector3 camFwd = cameraDirector != null ? cameraDirector.CameraForward : Vector3.forward;
            Vector3 camRight = cameraDirector != null ? cameraDirector.CameraRight : Vector3.right;
            _activeObject.Controller.HandleMove(move, camFwd, camRight);

            bool primaryHeld = _overridePrimaryHeld ?? (inputRouter != null && inputRouter.IsPrimaryActionHeld);
            bool secondaryHeld = _overrideSecondaryHeld ?? (inputRouter != null && inputRouter.IsSecondaryActionHeld);
            _activeObject.Controller.HandleActionHoldState(primaryHeld, secondaryHeld);

            if (inputRouter != null)
                _activeObject.Controller.HandleLook(inputRouter.LookInput);
        }

        private void HandlePossessInput()
        {
            if (_state == PossessionState.Spirit)
                TryPossessBestTarget();
            else
                RejectedTransitionRequests++;
        }

        private void HandleSpiritHopInput()
        {
            if (_state == PossessionState.Possessed)
                TrySpiritHopBestTarget();
            else
                RejectedTransitionRequests++;
        }

        private void HandleReleaseInput()
        {
            if (_state == PossessionState.Possessed)
                TryReleaseToSpirit();
            else
                RejectedTransitionRequests++;
        }

        private void HandlePrimaryActionInput()
        {
            if (_state == PossessionState.Possessed && _activeObject != null && _activeObject.Controller != null)
                _activeObject.Controller.HandlePrimaryAction();
        }

        private void HandleSecondaryActionInput()
        {
            if (_state == PossessionState.Possessed && _activeObject != null && _activeObject.Controller != null)
                _activeObject.Controller.HandleSecondaryAction();
        }

        private void HandleSelfRightInput()
        {
            if (_state == PossessionState.Possessed && _activeObject != null && _activeObject.Controller != null)
                _activeObject.Controller.HandleSelfRight();
        }

        private PossessableObject GetActiveRecentlyReleased()
        {
            return (_recentlyReleasedObject != null && Time.unscaledTime < _recentlyReleasedUntilTime)
                ? _recentlyReleasedObject
                : null;
        }

        private Vector3 GetActiveBodyCenter()
        {
            if (_state == PossessionState.Possessed && _activeObject != null)
                return _activeObject.WorldBounds.center;
            if (spiritController != null)
                return spiritController.transform.position;
            return transform.position;
        }

        private void ActivateTransitionProxy(Vector3 pos)
        {
            if (transitionProxy == null)
                return;
            transitionProxy.position = pos;
            transitionProxy.gameObject.SetActive(true);
        }

        private void DeactivateTransitionProxy()
        {
            if (transitionProxy != null)
                transitionProxy.gameObject.SetActive(false);
        }

        private static Vector3 EvaluateQuadraticArc(Vector3 start, Vector3 end, float arcHeight, float t)
        {
            Vector3 mid = (start + end) * 0.5f + Vector3.up * arcHeight;
            float inv = 1f - t;
            return (inv * inv * start) + (2f * inv * t * mid) + (t * t * end);
        }
    }
}
