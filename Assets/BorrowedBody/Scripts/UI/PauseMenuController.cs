using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Puzzles;
using UnityEngine;
using UnityEngine.UIElements;

namespace BorrowedBody.UI
{
    /// <summary>
    /// Backwards-compatible public facade delegating Pause & Settings controls to UIManager.
    /// Keeps existing APIs intact for tests and scene references.
    /// </summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private CameraDirector cameraDirector;
        [SerializeField] private RoomResetController roomResetController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        private UIManager _ui;
        private AccessibilitySettings _runtimeSettings;

        public bool IsPaused => _ui != null && _ui.IsPaused;
        public AccessibilitySettings ActiveSettings
        {
            get
            {
                if (_ui != null && _ui.ActiveSettings != null)
                    return _ui.ActiveSettings;
                if (accessibilitySettings != null)
                    return accessibilitySettings;
                if (_runtimeSettings == null)
                    _runtimeSettings = ScriptableObject.CreateInstance<AccessibilitySettings>();
                return _runtimeSettings;
            }
        }

        private void Awake()
        {
            ResolveUiManager();
        }

        private void OnDestroy()
        {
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
            inputRouter = router;
            cameraDirector = director;
            roomResetController = resetController;
            if (settings != null)
                accessibilitySettings = settings;
            ResolveUiManager();
            _ui?.ConfigureReferences(FindAnyObjectByType<Possession.PossessionManager>(), router, director, resetController);
        }

        public void OpenPause() { ResolveUiManager(); _ui?.OpenPause(); }
        public void ClosePause() { ResolveUiManager(); _ui?.ClosePause(); }
        public void TogglePause() { if (IsPaused) ClosePause(); else OpenPause(); }

        public void SetMouseSensitivity(float value)
        {
            ResolveUiManager();
            if (_ui != null) _ui.ApplySettingsUpdate(d => d.mouseSensitivity = value);
            else ActiveSettings.mouseSensitivity = Mathf.Clamp(value, 0.05f, 3.0f);
        }

        public void SetInvertY(bool value)
        {
            ResolveUiManager();
            if (_ui != null) _ui.ApplySettingsUpdate(d => d.invertY = value);
            else ActiveSettings.invertY = value;
        }

        public void SetCameraShake(float value)
        {
            ResolveUiManager();
            if (_ui != null) _ui.ApplySettingsUpdate(d => d.cameraShakeIntensity = value);
            else ActiveSettings.cameraShakeIntensity = Mathf.Clamp01(value);
        }

        public void SetMasterVolume(float value)
        {
            ResolveUiManager();
            if (_ui != null) _ui.ApplySettingsUpdate(d => d.masterVolume = value);
            else AudioListener.volume = Mathf.Clamp01(value);
        }

        private void ResolveUiManager()
        {
            if (_ui != null)
                return;
            _ui = UIManager.Active != null ? UIManager.Active : FindAnyObjectByType<UIManager>();
            if (_ui == null)
                _ui = GetComponent<UIManager>();
            if (_ui == null)
            {
                if (GetComponent<UIDocument>() == null)
                    gameObject.AddComponent<UIDocument>();
                _ui = gameObject.AddComponent<UIManager>();
            }
        }
    }
}
