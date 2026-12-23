using System;
using System.Collections.Generic;
using BorrowedBody.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BorrowedBody.Input
{
    public readonly struct ControlBindingInfo
    {
        public readonly string ActionMap;
        public readonly string ActionName;
        public readonly string DisplayLabel;
        public readonly string BindingText;

        public ControlBindingInfo(string actionMap, string actionName, string displayLabel, string bindingText)
        {
            ActionMap = actionMap;
            ActionName = actionName;
            DisplayLabel = displayLabel;
            BindingText = bindingText;
        }
    }
    /// <summary>
    /// Single authority for Input System action-map switching.
    /// Guarantees only one gameplay action map (Spirit, Possessed, or UI) is active at a time.
    /// Builds default KB/M + Gamepad bindings automatically if no asset is assigned.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class InputRouter : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActionAsset;
        [SerializeField] private InputMode initialMode = InputMode.Spirit;

        private InputActionAsset _runtimeAsset;
        private bool _ownsRuntimeAsset;

        private InputActionMap _spiritMap;
        private InputActionMap _possessedMap;
        private InputActionMap _transitionLookMap;
        private InputActionMap _uiMap;

        private InputAction _spiritMove;
        private InputAction _spiritLook;
        private InputAction _spiritResonance;
        private InputAction _spiritPossess;
        private InputAction _spiritDash;
        private InputAction _spiritReset;
        private InputAction _spiritPause;

        private InputAction _possessedMove;
        private InputAction _possessedLook;
        private InputAction _possessedResonance;
        private InputAction _possessedHop;
        private InputAction _possessedRelease;
        private InputAction _possessedPrimary;
        private InputAction _possessedSecondary;
        private InputAction _possessedSelfRight;
        private InputAction _possessedReset;
        private InputAction _possessedPause;

        private InputAction _transitionLook;
        private InputAction _uiCancel;

        private bool? _overrideResonanceHeld;

        public InputMode CurrentMode { get; private set; } = InputMode.Locked;
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool IsLookFromPointer { get; private set; }
        public bool IsResonanceHeld { get; private set; }
        public bool IsResetHeld { get; private set; }
        public bool IsPrimaryActionHeld { get; private set; }
        public bool IsSecondaryActionHeld { get; private set; }

        public bool IsSpiritMapEnabled => _spiritMap != null && _spiritMap.enabled;
        public bool IsPossessedMapEnabled => _possessedMap != null && _possessedMap.enabled;
        public bool IsTransitionLookMapEnabled => _transitionLookMap != null && _transitionLookMap.enabled;
        public bool IsUiMapEnabled => _uiMap != null && _uiMap.enabled;
        public bool IsUsingGamepad { get; private set; }

        public void SetOverrideResonanceHeld(bool? held)
        {
            _overrideResonanceHeld = held;
            if (held.HasValue)
                IsResonanceHeld = held.Value;
        }

        public event Action PossessPressed;
        public event Action DashPressed;
        public event Action SpiritHopPressed;
        public event Action ReleasePressed;
        public event Action PrimaryActionPressed;
        public event Action SecondaryActionPressed;
        public event Action SelfRightPressed;
        public event Action PausePressed;
        public event Action CancelPressed;
        public event Action<InputMode> ModeChanged;

        private void Awake()
        {
            InitializeActions();
            SetMode(initialMode);
        }

        private void OnEnable()
        {
            if (_runtimeAsset == null)
                InitializeActions();

            SetMode(CurrentMode == InputMode.Locked ? initialMode : CurrentMode);
        }

        private void OnDisable()
        {
            DisableAllMaps();
            ClearCachedValues();
        }

        private void OnDestroy()
        {
            UnsubscribeCallbacks();
            DisableAllMaps();
            if (_ownsRuntimeAsset && _runtimeAsset != null)
            {
                Destroy(_runtimeAsset);
                _runtimeAsset = null;
            }
        }

        private void Update()
        {
            DetectActiveDevice();
            ReadContinuousValues();
        }

        private void DetectActiveDevice()
        {
            if (Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame &&
                (Gamepad.current.leftStick.IsActuated() || Gamepad.current.rightStick.IsActuated() || Gamepad.current.buttonSouth.wasPressedThisFrame))
            {
                IsUsingGamepad = true;
            }
            else if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                     (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)))
            {
                IsUsingGamepad = false;
            }
        }

        public string GetBindingLabel(string actionName, InputMode? mapOverride = null)
        {
            if (_runtimeAsset == null)
                InitializeActions();

            InputMode mode = mapOverride ?? CurrentMode;
            InputActionMap map = mode switch
            {
                InputMode.Spirit => _spiritMap,
                InputMode.Possessed => _possessedMap,
                InputMode.UI => _uiMap,
                _ => _spiritMap
            };

            InputAction action = map?.FindAction(actionName, false)
                                 ?? _spiritMap?.FindAction(actionName, false)
                                 ?? _possessedMap?.FindAction(actionName, false)
                                 ?? _uiMap?.FindAction(actionName, false);

            if (action == null)
                return actionName;

            string label = FormatBindingForDevice(action, IsUsingGamepad);
            return string.IsNullOrWhiteSpace(label) ? actionName : label;
        }

        public IReadOnlyList<ControlBindingInfo> GetAllControlBindings()
        {
            if (_runtimeAsset == null)
                InitializeActions();

            var list = new List<ControlBindingInfo>(16);
            AppendAction(list, _spiritMap, "Spirit", "Move", "Move / Hover");
            AppendAction(list, _spiritMap, "Spirit", "Resonance", "Resonance Vision");
            AppendAction(list, _spiritMap, "Spirit", "Possess", "Possess Object");
            AppendAction(list, _spiritMap, "Spirit", "Dash", "Spirit Dash");
            AppendAction(list, _spiritMap, "Spirit", "ResetRoom", "Hold: Reset Unsolved Room");
            AppendAction(list, _spiritMap, "Spirit", "Pause", "Pause Menu");

            AppendAction(list, _possessedMap, "Possessed", "PrimaryAction", "Primary Ability");
            AppendAction(list, _possessedMap, "Possessed", "SecondaryAction", "Secondary Ability");
            AppendAction(list, _possessedMap, "Possessed", "SelfRight", "Self-Right / Jump");
            AppendAction(list, _possessedMap, "Possessed", "SpiritHop", "Spirit Hop (with Resonance)");
            AppendAction(list, _possessedMap, "Possessed", "Release", "Release Object");
            return list;
        }

        private void AppendAction(List<ControlBindingInfo> list, InputActionMap map, string mapName, string actionName, string label)
        {
            InputAction action = map?.FindAction(actionName, false);
            if (action == null)
                return;
            list.Add(new ControlBindingInfo(mapName, actionName, label, FormatBindingForDevice(action, IsUsingGamepad)));
        }

        private static string FormatBindingForDevice(InputAction action, bool preferGamepad)
        {
            string wantedPrefix = preferGamepad ? "<Gamepad>" : "<Keyboard>";
            string altPrefix = preferGamepad ? "<Gamepad>" : "<Mouse>";

            for (int i = 0; i < action.bindings.Count; i++)
            {
                var b = action.bindings[i];
                if (b.isComposite)
                {
                    if (!preferGamepad)
                        return action.GetBindingDisplayString(i);
                    continue;
                }
                if (b.isPartOfComposite)
                    continue;

                string path = b.effectivePath ?? string.Empty;
                if (path.StartsWith(wantedPrefix, StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(altPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string display = action.GetBindingDisplayString(i);
                    if (!string.IsNullOrWhiteSpace(display))
                        return display;
                }
            }

            return action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
        }

        /// <summary>
        /// Ensures actions exist even when called from EditMode tests.
        /// </summary>
        public void InitializeForTests()
        {
            if (_runtimeAsset == null)
                InitializeActions();
        }

        public void DisposeForTests()
        {
            UnsubscribeCallbacks();
            DisableAllMaps();
            if (_ownsRuntimeAsset && _runtimeAsset != null)
            {
                DestroyImmediate(_runtimeAsset);
                _runtimeAsset = null;
            }
        }

        public void SetMode(InputMode mode)
        {
            if (_runtimeAsset == null)
                InitializeActions();

            DisableAllMaps();
            ClearCachedValues();
            CurrentMode = mode;

            switch (mode)
            {
                case InputMode.Spirit:
                    _spiritMap?.Enable();
                    break;
                case InputMode.Possessed:
                    _possessedMap?.Enable();
                    break;
                case InputMode.Transitioning:
                    _transitionLookMap?.Enable();
                    break;
                case InputMode.UI:
                    _uiMap?.Enable();
                    break;
                case InputMode.Locked:
                default:
                    break;
            }

            ModeChanged?.Invoke(mode);
        }

        private void InitializeActions()
        {
            if (inputActionAsset != null)
            {
                _runtimeAsset = Instantiate(inputActionAsset);
                _ownsRuntimeAsset = true;
            }
            else
            {
                _runtimeAsset = BuildDefaultAsset();
                _ownsRuntimeAsset = true;
            }

            _spiritMap = _runtimeAsset.FindActionMap("Spirit", true);
            _possessedMap = _runtimeAsset.FindActionMap("Possessed", true);
            _transitionLookMap = _runtimeAsset.FindActionMap("TransitionLook", false);
            _uiMap = _runtimeAsset.FindActionMap("UI", true);

            _spiritMove = _spiritMap.FindAction("Move", true);
            _spiritLook = _spiritMap.FindAction("Look", true);
            _spiritResonance = _spiritMap.FindAction("Resonance", true);
            _spiritPossess = _spiritMap.FindAction("Possess", true);
            _spiritDash = _spiritMap.FindAction("Dash", true);
            _spiritReset = _spiritMap.FindAction("ResetRoom", true);
            _spiritPause = _spiritMap.FindAction("Pause", false);

            _possessedMove = _possessedMap.FindAction("Move", true);
            _possessedLook = _possessedMap.FindAction("Look", true);
            _possessedResonance = _possessedMap.FindAction("Resonance", true);
            _possessedHop = _possessedMap.FindAction("SpiritHop", true);
            _possessedRelease = _possessedMap.FindAction("Release", true);
            _possessedPrimary = _possessedMap.FindAction("PrimaryAction", true);
            _possessedSecondary = _possessedMap.FindAction("SecondaryAction", true);
            _possessedSelfRight = _possessedMap.FindAction("SelfRight", true);
            _possessedReset = _possessedMap.FindAction("ResetRoom", true);
            _possessedPause = _possessedMap.FindAction("Pause", false);

            _transitionLook = _transitionLookMap != null ? _transitionLookMap.FindAction("Look", false) : null;
            _uiCancel = _uiMap.FindAction("Cancel", true);

            SubscribeCallbacks();
        }

        private void SubscribeCallbacks()
        {
            _spiritPossess.performed += OnSpiritPossess;
            _spiritDash.performed += OnSpiritDash;
            if (_spiritPause != null) _spiritPause.performed += OnPause;
            _possessedHop.performed += OnPossessedHop;
            _possessedRelease.performed += OnPossessedRelease;
            _possessedPrimary.performed += OnPossessedPrimary;
            _possessedSecondary.performed += OnPossessedSecondary;
            _possessedSelfRight.performed += OnPossessedSelfRight;
            if (_possessedPause != null) _possessedPause.performed += OnPause;
            _uiCancel.performed += OnUiCancel;
        }

        private void UnsubscribeCallbacks()
        {
            if (_spiritPossess != null) _spiritPossess.performed -= OnSpiritPossess;
            if (_spiritDash != null) _spiritDash.performed -= OnSpiritDash;
            if (_spiritPause != null) _spiritPause.performed -= OnPause;
            if (_possessedHop != null) _possessedHop.performed -= OnPossessedHop;
            if (_possessedRelease != null) _possessedRelease.performed -= OnPossessedRelease;
            if (_possessedPrimary != null) _possessedPrimary.performed -= OnPossessedPrimary;
            if (_possessedSecondary != null) _possessedSecondary.performed -= OnPossessedSecondary;
            if (_possessedSelfRight != null) _possessedSelfRight.performed -= OnPossessedSelfRight;
            if (_possessedPause != null) _possessedPause.performed -= OnPause;
            if (_uiCancel != null) _uiCancel.performed -= OnUiCancel;
        }

        private void OnSpiritPossess(InputAction.CallbackContext _) => PossessPressed?.Invoke();
        private void OnSpiritDash(InputAction.CallbackContext _) => DashPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnPossessedHop(InputAction.CallbackContext _)
        {
            if (IsResonanceHeld)
                SpiritHopPressed?.Invoke();
        }
        private void OnPossessedRelease(InputAction.CallbackContext _) => ReleasePressed?.Invoke();
        private void OnPossessedPrimary(InputAction.CallbackContext _) => PrimaryActionPressed?.Invoke();
        private void OnPossessedSecondary(InputAction.CallbackContext _) => SecondaryActionPressed?.Invoke();
        private void OnPossessedSelfRight(InputAction.CallbackContext _) => SelfRightPressed?.Invoke();
        private void OnUiCancel(InputAction.CallbackContext _) => CancelPressed?.Invoke();

        private void ReadContinuousValues()
        {
            switch (CurrentMode)
            {
                case InputMode.Spirit:
                    MoveInput = _spiritMove != null ? _spiritMove.ReadValue<Vector2>() : Vector2.zero;
                    LookInput = _spiritLook != null ? _spiritLook.ReadValue<Vector2>() : Vector2.zero;
                    IsLookFromPointer = _spiritLook?.activeControl?.device is Mouse;
                    IsResonanceHeld = _overrideResonanceHeld ?? (_spiritResonance != null && _spiritResonance.IsPressed());
                    IsResetHeld = _spiritReset != null && _spiritReset.IsPressed();
                    break;

                case InputMode.Possessed:
                    MoveInput = _possessedMove != null ? _possessedMove.ReadValue<Vector2>() : Vector2.zero;
                    LookInput = _possessedLook != null ? _possessedLook.ReadValue<Vector2>() : Vector2.zero;
                    IsLookFromPointer = _possessedLook?.activeControl?.device is Mouse;
                    IsResonanceHeld = _overrideResonanceHeld ?? (_possessedResonance != null && _possessedResonance.IsPressed());
                    IsResetHeld = _possessedReset != null && _possessedReset.IsPressed();
                    IsPrimaryActionHeld = _possessedPrimary != null && _possessedPrimary.IsPressed();
                    IsSecondaryActionHeld = _possessedSecondary != null && _possessedSecondary.IsPressed();
                    break;

                case InputMode.Transitioning:
                    MoveInput = Vector2.zero;
                    LookInput = _transitionLook != null ? _transitionLook.ReadValue<Vector2>() : Vector2.zero;
                    IsLookFromPointer = _transitionLook?.activeControl?.device is Mouse;
                    IsResonanceHeld = false;
                    IsResetHeld = false;
                    IsPrimaryActionHeld = false;
                    IsSecondaryActionHeld = false;
                    break;

                default:
                    ClearCachedValues();
                    break;
            }
        }

        private void DisableAllMaps()
        {
            _spiritMap?.Disable();
            _possessedMap?.Disable();
            _transitionLookMap?.Disable();
            _uiMap?.Disable();
        }

        private void ClearCachedValues()
        {
            MoveInput = Vector2.zero;
            LookInput = Vector2.zero;
            IsLookFromPointer = false;
            IsResonanceHeld = false;
            IsResetHeld = false;
            IsPrimaryActionHeld = false;
            IsSecondaryActionHeld = false;
        }

        private static InputActionAsset BuildDefaultAsset()
        {
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "BorrowedBodyDefaultActions";

            // Spirit map
            InputActionMap spirit = new InputActionMap("Spirit");
            AddMoveBindings(spirit.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2"));
            AddLookBindings(spirit.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2"));

            InputAction sRes = spirit.AddAction("Resonance", InputActionType.Button);
            sRes.AddBinding("<Mouse>/rightButton");
            sRes.AddBinding("<Gamepad>/leftTrigger");

            InputAction sPos = spirit.AddAction("Possess", InputActionType.Button);
            sPos.AddBinding("<Keyboard>/e");
            sPos.AddBinding("<Gamepad>/buttonWest");

            InputAction sDash = spirit.AddAction("Dash", InputActionType.Button);
            sDash.AddBinding("<Keyboard>/space");
            sDash.AddBinding("<Gamepad>/buttonSouth");

            InputAction sReset = spirit.AddAction("ResetRoom", InputActionType.Button);
            sReset.AddBinding("<Keyboard>/r");
            sReset.AddBinding("<Gamepad>/select");

            InputAction sPause = spirit.AddAction("Pause", InputActionType.Button);
            sPause.AddBinding("<Keyboard>/escape");
            sPause.AddBinding("<Gamepad>/start");

            asset.AddActionMap(spirit);

            // Possessed map
            InputActionMap possessed = new InputActionMap("Possessed");
            AddMoveBindings(possessed.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2"));
            AddLookBindings(possessed.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2"));

            InputAction pRes = possessed.AddAction("Resonance", InputActionType.Button);
            pRes.AddBinding("<Mouse>/rightButton");
            pRes.AddBinding("<Gamepad>/leftTrigger");

            InputAction pHop = possessed.AddAction("SpiritHop", InputActionType.Button);
            pHop.AddBinding("<Keyboard>/e");
            pHop.AddBinding("<Gamepad>/buttonWest");

            InputAction pRel = possessed.AddAction("Release", InputActionType.Button);
            pRel.AddBinding("<Keyboard>/q");
            pRel.AddBinding("<Gamepad>/buttonEast");

            InputAction pPri = possessed.AddAction("PrimaryAction", InputActionType.Button);
            pPri.AddBinding("<Mouse>/leftButton");
            pPri.AddBinding("<Gamepad>/rightTrigger");

            InputAction pSec = possessed.AddAction("SecondaryAction", InputActionType.Button);
            pSec.AddBinding("<Keyboard>/f");
            pSec.AddBinding("<Gamepad>/rightShoulder");

            InputAction pSelf = possessed.AddAction("SelfRight", InputActionType.Button);
            pSelf.AddBinding("<Keyboard>/space");
            pSelf.AddBinding("<Gamepad>/buttonSouth");

            InputAction pReset = possessed.AddAction("ResetRoom", InputActionType.Button);
            pReset.AddBinding("<Keyboard>/r");
            pReset.AddBinding("<Gamepad>/select");

            InputAction pPause = possessed.AddAction("Pause", InputActionType.Button);
            pPause.AddBinding("<Keyboard>/escape");
            pPause.AddBinding("<Gamepad>/start");

            asset.AddActionMap(possessed);

            // TransitionLook map (keeps camera orbit alive during possession arcs while blocking all gameplay inputs)
            InputActionMap transitionLook = new InputActionMap("TransitionLook");
            AddLookBindings(transitionLook.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2"));
            asset.AddActionMap(transitionLook);

            // UI map
            InputActionMap ui = new InputActionMap("UI");
            InputAction cancel = ui.AddAction("Cancel", InputActionType.Button);
            cancel.AddBinding("<Keyboard>/escape");
            cancel.AddBinding("<Gamepad>/start");
            asset.AddActionMap(ui);

            return asset;
        }

        private static void AddMoveBindings(InputAction move)
        {
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
        }

        private static void AddLookBindings(InputAction look)
        {
            look.AddBinding("<Mouse>/delta");
            look.AddBinding("<Gamepad>/rightStick");
        }
    }
}
