using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Puzzles;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BorrowedBody.UI
{
    /// <summary>
    /// UI Toolkit pause and settings overlay. Zero OnGUI calls.
    /// Automatically pauses Time.timeScale, switches InputRouter to InputMode.UI,
    /// exposes live AccessibilitySettings and master volume, and restores cleanly on resume/unload.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private CameraDirector cameraDirector;
        [SerializeField] private RoomResetController roomResetController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        private UIDocument _document;
        private VisualElement _overlay;
        private Label _statusLabel;
        private Label _sceneLabel;
        private Slider _sensitivitySlider;
        private Toggle _invertYToggle;
        private Slider _cameraShakeSlider;
        private Slider _volumeSlider;

        private AccessibilitySettings _runtimeSettings;
        private InputMode _previousMode = InputMode.Spirit;
        private int _lastToggleFrame = -1;
        private bool _built;

        public bool IsPaused { get; private set; }
        public AccessibilitySettings ActiveSettings => accessibilitySettings;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();
            if (cameraDirector == null)
                cameraDirector = FindAnyObjectByType<CameraDirector>();
            if (roomResetController == null)
                roomResetController = FindAnyObjectByType<RoomResetController>();

            EnsureAccessibilitySettings();
        }

        private void OnEnable()
        {
            EnsureAccessibilitySettings();
            BuildVisualTree();
            SubscribeInput();
            RefreshUiValues();
        }

        private void OnDisable()
        {
            UnsubscribeInput();
            if (IsPaused)
                ForceUnpauseOnUnload();
        }

        private void OnDestroy()
        {
            UnsubscribeInput();
            if (IsPaused)
                ForceUnpauseOnUnload();
            if (_runtimeSettings != null)
            {
                Destroy(_runtimeSettings);
                _runtimeSettings = null;
            }
        }

        public void ConfigureReferences(
            InputRouter router,
            CameraDirector director = null,
            RoomResetController resetController = null,
            AccessibilitySettings settings = null)
        {
            UnsubscribeInput();
            inputRouter = router;
            cameraDirector = director;
            roomResetController = resetController;
            if (settings != null)
                accessibilitySettings = settings;
            EnsureAccessibilitySettings();
            if (isActiveAndEnabled)
                SubscribeInput();
            RefreshUiValues();
        }

        public void OpenPause()
        {
            if (IsPaused)
                return;

            EnsureAccessibilitySettings();
            BuildVisualTree();

            _lastToggleFrame = Time.frameCount;
            _previousMode = inputRouter != null ? inputRouter.CurrentMode : InputMode.Spirit;
            if (_previousMode == InputMode.UI || _previousMode == InputMode.Locked)
                _previousMode = InputMode.Spirit;

            IsPaused = true;
            Time.timeScale = 0f;

            if (inputRouter != null)
                inputRouter.SetMode(InputMode.UI);

            if (Application.isPlaying && !Application.isBatchMode)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
            }

            RefreshUiValues();
            SetStatus(string.Empty);
            if (_overlay != null)
                _overlay.style.display = DisplayStyle.Flex;
        }

        public void ClosePause()
        {
            if (!IsPaused)
                return;

            _lastToggleFrame = Time.frameCount;
            IsPaused = false;
            Time.timeScale = 1f;

            if (_overlay != null)
                _overlay.style.display = DisplayStyle.None;

            if (inputRouter != null)
            {
                InputMode restore = (_previousMode == InputMode.UI || _previousMode == InputMode.Locked)
                    ? InputMode.Spirit
                    : _previousMode;
                inputRouter.SetMode(restore);
            }
        }

        public void TogglePause()
        {
            if (IsPaused)
                ClosePause();
            else
                OpenPause();
        }

        public void SetMouseSensitivity(float value)
        {
            EnsureAccessibilitySettings();
            float clamped = Mathf.Clamp(value, 0.05f, 3.0f);
            accessibilitySettings.mouseSensitivity = clamped;
            if (_sensitivitySlider != null && !Mathf.Approximately(_sensitivitySlider.value, clamped))
                _sensitivitySlider.SetValueWithoutNotify(clamped);
        }

        public void SetInvertY(bool value)
        {
            EnsureAccessibilitySettings();
            accessibilitySettings.invertY = value;
            if (_invertYToggle != null && _invertYToggle.value != value)
                _invertYToggle.SetValueWithoutNotify(value);
        }

        public void SetCameraShake(float value)
        {
            EnsureAccessibilitySettings();
            float clamped = Mathf.Clamp01(value);
            accessibilitySettings.cameraShakeIntensity = clamped;
            if (_cameraShakeSlider != null && !Mathf.Approximately(_cameraShakeSlider.value, clamped))
                _cameraShakeSlider.SetValueWithoutNotify(clamped);
        }

        public void SetMasterVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            AudioListener.volume = clamped;
            if (_volumeSlider != null && !Mathf.Approximately(_volumeSlider.value, clamped))
                _volumeSlider.SetValueWithoutNotify(clamped);
        }

        private void EnsureAccessibilitySettings()
        {
            if (accessibilitySettings != null)
                return;

            if (cameraDirector != null && cameraDirector.AccessibilitySettings != null)
            {
                accessibilitySettings = cameraDirector.AccessibilitySettings;
                return;
            }

            if (_runtimeSettings == null)
                _runtimeSettings = ScriptableObject.CreateInstance<AccessibilitySettings>();

            accessibilitySettings = _runtimeSettings;
            if (cameraDirector != null)
                cameraDirector.SetAccessibilitySettings(accessibilitySettings);
        }

        private void SubscribeInput()
        {
            if (inputRouter == null)
                return;

            inputRouter.PausePressed += OnPausePressed;
            inputRouter.CancelPressed += OnCancelPressed;
        }

        private void UnsubscribeInput()
        {
            if (inputRouter == null)
                return;

            inputRouter.PausePressed -= OnPausePressed;
            inputRouter.CancelPressed -= OnCancelPressed;
        }

        private void OnPausePressed()
        {
            if (IsPaused || Time.frameCount == _lastToggleFrame)
                return;

            if (inputRouter != null &&
                (inputRouter.CurrentMode == InputMode.Spirit || inputRouter.CurrentMode == InputMode.Possessed))
            {
                OpenPause();
            }
        }

        private void OnCancelPressed()
        {
            if (!IsPaused || Time.frameCount == _lastToggleFrame)
                return;

            ClosePause();
        }

        private void ForceUnpauseOnUnload()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_overlay != null)
                _overlay.style.display = DisplayStyle.None;
        }

        private void BuildVisualTree()
        {
            if (_built || _document == null)
                return;

            VisualElement root = _document.rootVisualElement;
            if (root == null)
                return;

            _built = true;

            _overlay = new VisualElement();
            _overlay.name = "PauseMenuOverlay";
            _overlay.pickingMode = PickingMode.Position;
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = 0;
            _overlay.style.right = 0;
            _overlay.style.top = 0;
            _overlay.style.bottom = 0;
            _overlay.style.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 0.78f);
            _overlay.style.justifyContent = Justify.Center;
            _overlay.style.alignItems = Align.Center;
            _overlay.style.display = DisplayStyle.None;

            var card = new VisualElement();
            card.style.width = 420;
            card.style.paddingLeft = 24;
            card.style.paddingRight = 24;
            card.style.paddingTop = 20;
            card.style.paddingBottom = 20;
            card.style.backgroundColor = new Color(0.08f, 0.11f, 0.15f, 0.96f);
            card.style.borderTopLeftRadius = 10;
            card.style.borderTopRightRadius = 10;
            card.style.borderBottomLeftRadius = 10;
            card.style.borderBottomRightRadius = 10;
            card.style.borderLeftWidth = 2;
            card.style.borderRightWidth = 2;
            card.style.borderTopWidth = 2;
            card.style.borderBottomWidth = 2;
            card.style.borderLeftColor = new Color(0.35f, 0.80f, 0.95f, 0.85f);
            card.style.borderRightColor = new Color(0.35f, 0.80f, 0.95f, 0.85f);
            card.style.borderTopColor = new Color(0.35f, 0.80f, 0.95f, 0.85f);
            card.style.borderBottomColor = new Color(0.35f, 0.80f, 0.95f, 0.85f);

            var title = new Label("BORROWED BODY — PAUSED");
            title.style.fontSize = 18;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = new Color(0.92f, 0.97f, 1f, 1f);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.marginBottom = 4;
            card.Add(title);

            _sceneLabel = new Label();
            _sceneLabel.style.fontSize = 11;
            _sceneLabel.style.color = new Color(0.65f, 0.78f, 0.86f, 0.95f);
            _sceneLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _sceneLabel.style.marginBottom = 12;
            card.Add(_sceneLabel);

            card.Add(MakeButton("Resume [Esc]", ClosePause));

            _sensitivitySlider = new Slider("Mouse Sensitivity", 0.05f, 3.0f);
            StyleControl(_sensitivitySlider);
            _sensitivitySlider.RegisterValueChangedCallback(e => SetMouseSensitivity(e.newValue));
            card.Add(_sensitivitySlider);

            _invertYToggle = new Toggle("Invert Look Y");
            StyleControl(_invertYToggle);
            _invertYToggle.RegisterValueChangedCallback(e => SetInvertY(e.newValue));
            card.Add(_invertYToggle);

            _cameraShakeSlider = new Slider("Camera Shake", 0f, 1.0f);
            StyleControl(_cameraShakeSlider);
            _cameraShakeSlider.RegisterValueChangedCallback(e => SetCameraShake(e.newValue));
            card.Add(_cameraShakeSlider);

            _volumeSlider = new Slider("Master Volume", 0f, 1.0f);
            StyleControl(_volumeSlider);
            _volumeSlider.RegisterValueChangedCallback(e => SetMasterVolume(e.newValue));
            card.Add(_volumeSlider);

            card.Add(MakeButton("Save Progress", OnSaveClicked));
            card.Add(MakeButton("Reset Unsolved Room", OnResetRoomClicked));
            card.Add(MakeButton("Return to Grand Lobby", OnReturnToLobbyClicked));
            card.Add(MakeButton("Quit", OnQuitClicked));

            _statusLabel = new Label();
            _statusLabel.style.fontSize = 11;
            _statusLabel.style.color = new Color(0.45f, 0.92f, 0.72f, 1f);
            _statusLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _statusLabel.style.marginTop = 8;
            card.Add(_statusLabel);

            _overlay.Add(card);
            root.Add(_overlay);
            _overlay.BringToFront();
        }

        private void RefreshUiValues()
        {
            if (_sceneLabel != null)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                _sceneLabel.text = $"Location: {sceneName}";
            }

            if (accessibilitySettings != null)
            {
                _sensitivitySlider?.SetValueWithoutNotify(accessibilitySettings.mouseSensitivity);
                _invertYToggle?.SetValueWithoutNotify(accessibilitySettings.invertY);
                _cameraShakeSlider?.SetValueWithoutNotify(accessibilitySettings.cameraShakeIntensity);
            }

            _volumeSlider?.SetValueWithoutNotify(AudioListener.volume);
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null)
                _statusLabel.text = message;
        }

        private void OnSaveClicked()
        {
            if (GameBootstrapper.Instance == null)
            {
                SetStatus("Save unavailable (no Bootstrap loaded).");
                return;
            }

            bool ok = GameBootstrapper.Instance.SaveProgress();
            SetStatus(ok ? "Progress saved." : "Save failed.");
        }

        private void OnResetRoomClicked()
        {
            ClosePause();
            if (roomResetController != null)
                roomResetController.ResetRoom(forceResetSolved: false);
        }

        private void OnReturnToLobbyClicked()
        {
            ClosePause();
            GameBootstrapper.Instance?.SceneFlow?.TryLoadWorldScene("R00_GrandLobby", "Lobby_Awakening");
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            Debug.Log("[PauseMenuController] Quit requested (ignored in Unity Editor).");
            SetStatus("Quit is disabled in Editor mode.");
#else
            Application.Quit();
#endif
        }

        private static Button MakeButton(string text, System.Action onClick)
        {
            var btn = new Button(onClick) { text = text };
            btn.style.height = 32;
            btn.style.marginTop = 4;
            btn.style.marginBottom = 4;
            btn.style.backgroundColor = new Color(0.14f, 0.21f, 0.28f, 1f);
            btn.style.color = new Color(0.95f, 0.98f, 1f, 1f);
            btn.style.borderTopLeftRadius = 5;
            btn.style.borderTopRightRadius = 5;
            btn.style.borderBottomLeftRadius = 5;
            btn.style.borderBottomRightRadius = 5;
            btn.style.fontSize = 13;
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            return btn;
        }

        private static void StyleControl(VisualElement element)
        {
            element.style.marginTop = 5;
            element.style.marginBottom = 5;
            element.style.color = new Color(0.88f, 0.93f, 0.97f, 1f);
        }
    }
}
