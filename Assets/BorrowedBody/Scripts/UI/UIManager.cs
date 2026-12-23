using System;
using System.Collections.Generic;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BorrowedBody.UI
{
    /// <summary>
    /// Standalone, decoupled UI Toolkit coordinator organized into 3 layers:
    /// Global UI (PossessionHUD, MainMenu, PauseMenu, shared Settings & Controls),
    /// Room UI (RoomIntroBanner, live IRoomObjectiveSource ObjectiveTracker), and
    /// Contextual UI (world-projected ContextPrompts, PuzzleFeedbackBanner).
    /// Zero OnGUI calls. Zero hardcoded key letters.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(UIDocument))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class UIManager : MonoBehaviour
    {
        private static readonly HashSet<string> s_IntroShownRooms = new HashSet<string>();

        [SerializeField] private PossessionManager possessionManager;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private CameraDirector cameraDirector;
        [SerializeField] private RoomResetController roomResetController;
        [SerializeField] private MonoBehaviour objectiveSourceBehaviour;

        private UIDocument _document;
        private VisualElement _root;
        private bool _built;

        // Layer 1: Global UI — Possession HUD
        private VisualElement _hudLayer;
        private VisualElement _possessionCard;
        private Label _bodyNameLabel;
        private Label _stateChipLabel;
        private VisualElement _abilityRow;

        // Layer 1: Global UI — Main Menu / Pause / Confirm / Settings / Controls
        private VisualElement _mainMenuOverlay;
        private Button _continueBtn;
        private VisualElement _pauseOverlay;
        private Label _pauseLocationLabel;
        private Label _pauseStatusLabel;
        private VisualElement _confirmOverlay;
        private Label _confirmTitleLabel;
        private Label _confirmBodyLabel;
        private Action _pendingConfirmAction;
        private VisualElement _settingsOverlay;
        private Label _settingsReturnTargetLabel;
        private VisualElement _settingsTabContent;
        private int _activeSettingsTab;
        private VisualElement _controlsOverlay;
        private VisualElement _controlsListContainer;

        // Layer 2: Room UI — Intro Banner & Objective Tracker
        private VisualElement _roomIntroBanner;
        private Label _introRoomLabel;
        private Label _introRegionLabel;
        private Label _introSubtitleLabel;
        private float _introHideAtTime;
        private VisualElement _objectiveCard;
        private Label _objectiveRoomLabel;
        private Label _objectiveMainLabel;
        private Label _objectiveStepLabel;

        // Layer 3: Contextual UI — World Prompt, Reset Bar & Feedback Toast
        private VisualElement _contextPromptBox;
        private Label _contextPromptLabel;
        private VisualElement _feedbackBox;
        private Label _feedbackLabel;
        private float _feedbackHideAtTime;
        private VisualElement _resetBarBg;
        private VisualElement _resetBarFill;

        private AccessibilitySettings _runtimeSettings;
        private PanelSettings _runtimePanelSettings;
        private IRoomObjectiveSource _objectiveSource;
        private InputMode _previousMode = InputMode.Spirit;
        private int _lastToggleFrame = -1;
        private string _returnOverlayFromSubmenu = "pause";
        private string _lastAbilitySignature = string.Empty;

        public static UIManager Active { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsMainMenuOpen { get; private set; }
        public bool IsConfirmOpen => _confirmOverlay != null && _confirmOverlay.style.display == DisplayStyle.Flex;
        public bool IsSettingsOpen => _settingsOverlay != null && _settingsOverlay.style.display == DisplayStyle.Flex;
        public bool IsControlsOpen => _controlsOverlay != null && _controlsOverlay.style.display == DisplayStyle.Flex;
        public bool IsRoomIntroVisible => _roomIntroBanner != null && _roomIntroBanner.style.display == DisplayStyle.Flex;
        public string LastRoomIntroTitle => _introRoomLabel != null ? _introRoomLabel.text : string.Empty;
        public string LastObjectiveMain => _objectiveMainLabel != null ? _objectiveMainLabel.text : string.Empty;
        public string LastObjectiveStep => _objectiveStepLabel != null ? _objectiveStepLabel.text : string.Empty;
        public string LastFeedbackMessage => _feedbackLabel != null ? _feedbackLabel.text : string.Empty;
        public AccessibilitySettings ActiveSettings => GetOrEnsureAccessibility();

        public static void ResetIntroHistoryForTests() => s_IntroShownRooms.Clear();

        private static bool s_AutoHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureSceneLoadHook()
        {
            if (s_AutoHookRegistered)
                return;
            s_AutoHookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoadedEnsureUI;
            EnsureUIManagerInScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoadedEnsureUI(Scene scene, LoadSceneMode mode)
        {
            EnsureUIManagerInScene(scene);
        }

        private static void EnsureUIManagerInScene(Scene targetScene)
        {
            if (!targetScene.IsValid() || !targetScene.isLoaded)
                return;
            if (targetScene.name == "Bootstrap" || targetScene.name == "DontDestroyOnLoad")
                return;

            GameObject[] roots = targetScene.GetRootGameObjects();
            bool hasUi = false;
            bool hasRouter = false;
            PanelSettings scenePanel = null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (!hasUi && roots[i].GetComponentInChildren<UIManager>(true) != null)
                    hasUi = true;
                if (!hasRouter && roots[i].GetComponentInChildren<InputRouter>(true) != null)
                    hasRouter = true;
                if (scenePanel == null)
                {
                    var d = roots[i].GetComponentInChildren<UIDocument>(true);
                    if (d != null && d.panelSettings != null)
                        scenePanel = d.panelSettings;
                }
            }

            if (hasUi || !hasRouter)
                return;

            var uiGo = new GameObject("UIRoot");
            SceneManager.MoveGameObjectToScene(uiGo, targetScene);
            var doc = uiGo.AddComponent<UIDocument>();
            doc.panelSettings = scenePanel != null ? scenePanel : Resources.Load<PanelSettings>("HUD_PanelSettings");
            doc.sortingOrder = 5;
            uiGo.AddComponent<UIManager>();
            uiGo.AddComponent<PauseMenuController>();
        }

        private void Awake()
        {
            Active = this;
            _document = GetComponent<UIDocument>();
            if (_document != null && _document.panelSettings == null)
            {
                var ps = Resources.Load<PanelSettings>("HUD_PanelSettings");
                if (ps == null)
                {
                    _runtimePanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                    ps = _runtimePanelSettings;
                }
                _document.panelSettings = ps;
            }
            if (possessionManager == null) possessionManager = FindAnyObjectByType<PossessionManager>();
            if (inputRouter == null) inputRouter = FindAnyObjectByType<InputRouter>();
            if (cameraDirector == null) cameraDirector = FindAnyObjectByType<CameraDirector>();
            if (roomResetController == null) roomResetController = FindAnyObjectByType<RoomResetController>();
            ResolveObjectiveSource();
            GameSettingsService.EnsureLoaded();
            GameSettingsService.ApplyAll(GetOrEnsureAccessibility(), _document != null ? _document.panelSettings : null);
        }

        private void OnEnable()
        {
            BuildVisualTree();
            Subscribe();
            ShowRoomIntroIfFirstVisit();
            RefreshPossessionHud(force: true);
            RefreshObjectiveCard();
        }

        private void Start()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            bool shouldOpenMenu = sceneName == "R00_GrandLobby" &&
                                  GameBootstrapper.Instance != null &&
                                  GameBootstrapper.Instance.ShowMainMenuOnBoot &&
                                  !GameBootstrapper.Instance.HasStartedGameplay;
            if (shouldOpenMenu)
                OpenMainMenu();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (IsPaused)
                ForceRestoreTimeScale();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (IsPaused)
                ForceRestoreTimeScale();
            if (Active == this)
                Active = null;
            if (_runtimeSettings != null)
            {
                Destroy(_runtimeSettings);
                _runtimeSettings = null;
            }
            if (_runtimePanelSettings != null)
            {
                Destroy(_runtimePanelSettings);
                _runtimePanelSettings = null;
            }
        }

        private void LateUpdate()
        {
            if (IsMainMenuOpen && inputRouter != null && inputRouter.CurrentMode != InputMode.UI)
                inputRouter.SetMode(InputMode.UI);

            if (!_built)
                return;

            UpdateRoomIntroFade();
            UpdateFeedbackToast();
            UpdateResetBar();

            if (!IsMainMenuOpen && !IsPaused)
            {
                RefreshPossessionHud(force: false);
                RefreshObjectiveCard();
                UpdateContextPrompt();
            }
        }

        public void ConfigureReferences(
            PossessionManager manager,
            InputRouter router,
            CameraDirector director,
            RoomResetController resetCtrl,
            MonoBehaviour objSource = null)
        {
            Unsubscribe();
            possessionManager = manager;
            inputRouter = router;
            cameraDirector = director;
            roomResetController = resetCtrl;
            objectiveSourceBehaviour = objSource;
            ResolveObjectiveSource();
            if (isActiveAndEnabled)
            {
                Subscribe();
                RefreshPossessionHud(force: true);
                RefreshObjectiveCard();
            }
        }

        // === MAIN MENU & GAME LIFECYCLE ===
        public void OpenMainMenu()
        {
            BuildVisualTree();
            if (IsPaused)
                ForceRestoreTimeScale();

            IsMainMenuOpen = true;
            IsPaused = false;
            _lastToggleFrame = Time.frameCount;

            if (_hudLayer != null) _hudLayer.style.display = DisplayStyle.None;
            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.None;
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.None;
            if (_controlsOverlay != null) _controlsOverlay.style.display = DisplayStyle.None;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.None;
            if (_mainMenuOverlay != null) _mainMenuOverlay.style.display = DisplayStyle.Flex;

            if (_continueBtn != null)
            {
                bool hasSave = GameBootstrapper.Instance != null && GameBootstrapper.Instance.HasExistingSave();
                _continueBtn.SetEnabled(hasSave);
            }

            if (inputRouter == null) inputRouter = FindAnyObjectByType<InputRouter>();
            if (cameraDirector == null) cameraDirector = FindAnyObjectByType<CameraDirector>();

            if (inputRouter != null)
                inputRouter.SetMode(InputMode.UI);

            cameraDirector?.SetMenuOrbitMode(true, new Vector3(0f, 2.4f, 0f), 7.8f, 16f, 4.0f);
            UnlockCursorIfWindowed();
        }

        public void StartGameplayFromMenu(bool resetProgress)
        {
            if (resetProgress && GameBootstrapper.Instance != null)
                GameBootstrapper.Instance.ResetProgress(deleteSaveFile: true);

            GameBootstrapper.Instance?.MarkGameplayStarted();
            IsMainMenuOpen = false;
            Time.timeScale = 1f;

            if (_mainMenuOverlay != null) _mainMenuOverlay.style.display = DisplayStyle.None;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.None;
            if (_hudLayer != null) _hudLayer.style.display = DisplayStyle.Flex;

            cameraDirector?.SetMenuOrbitMode(false);
            if (inputRouter != null)
                inputRouter.SetMode(InputMode.Spirit);

            ShowRoomIntroIfFirstVisit();
            RefreshPossessionHud(force: true);
            RefreshObjectiveCard();
        }

        public void RequestContinue()
        {
            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.HasExistingSave())
            {
                var result = GameBootstrapper.Instance.LoadSavedProgress();
                string targetScene = result.Data?.lastSceneName;
                string targetSpawn = result.Data?.lastSpawnId;
                if (!string.IsNullOrWhiteSpace(targetScene) &&
                    targetScene != SceneManager.GetActiveScene().name &&
                    Application.CanStreamedLevelBeLoaded(targetScene))
                {
                    GameBootstrapper.Instance.MarkGameplayStarted();
                    IsMainMenuOpen = false;
                    cameraDirector?.SetMenuOrbitMode(false);
                    GameBootstrapper.Instance.SceneFlow?.TryLoadWorldScene(targetScene, targetSpawn);
                    return;
                }
            }
            StartGameplayFromMenu(resetProgress: false);
        }

        public void RequestNewGame()
        {
            bool hasSave = GameBootstrapper.Instance != null && GameBootstrapper.Instance.HasExistingSave();
            if (hasSave)
            {
                ShowConfirmation("Start New Game?", "This will erase your current save progress.", () => StartGameplayFromMenu(resetProgress: true));
            }
            else
            {
                StartGameplayFromMenu(resetProgress: true);
            }
        }

        public void ReturnToMainMenu()
        {
            GameBootstrapper.Instance?.SaveProgress();
            possessionManager?.ForceCancelAndReleaseForReset();
            ForceRestoreTimeScale();
            IsPaused = false;

            if (GameBootstrapper.Instance != null)
            {
                GameBootstrapper.Instance.ReturnToMainMenuState();
                if (SceneManager.GetActiveScene().name != "R00_GrandLobby" && GameBootstrapper.Instance.SceneFlow != null)
                {
                    GameBootstrapper.Instance.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "Lobby_Awakening");
                    return;
                }
            }

            OpenMainMenu();
        }

        // === PAUSE MENU ===
        public void OpenPause()
        {
            if (IsPaused || IsMainMenuOpen)
                return;

            BuildVisualTree();
            _lastToggleFrame = Time.frameCount;
            _previousMode = inputRouter != null ? inputRouter.CurrentMode : InputMode.Spirit;
            if (_previousMode == InputMode.UI || _previousMode == InputMode.Locked)
                _previousMode = InputMode.Spirit;

            if (inputRouter == null) inputRouter = FindAnyObjectByType<InputRouter>();
            if (cameraDirector == null) cameraDirector = FindAnyObjectByType<CameraDirector>();

            IsPaused = true;
            Time.timeScale = 0f;
            if (inputRouter != null)
                inputRouter.SetMode(InputMode.UI);

            if (_pauseLocationLabel != null)
            {
                RoomMetadataCatalog.TryGet(SceneManager.GetActiveScene().name, out RoomInfo info);
                _pauseLocationLabel.text = $"{info.RoomName}  —  {info.RegionName}";
            }

            SetPauseStatus(string.Empty);
            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.Flex;
            UnlockCursorIfWindowed();
        }

        public void ClosePause()
        {
            if (!IsPaused)
                return;

            _lastToggleFrame = Time.frameCount;
            IsPaused = false;
            ForceRestoreTimeScale();

            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.None;
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.None;
            if (_controlsOverlay != null) _controlsOverlay.style.display = DisplayStyle.None;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.None;

            if (inputRouter != null)
            {
                InputMode restore = (_previousMode == InputMode.UI || _previousMode == InputMode.Locked)
                    ? InputMode.Spirit
                    : _previousMode;
                inputRouter.SetMode(restore);
            }
        }

        public void RequestRestartRoom()
        {
            ShowConfirmation("Restart Room?", "All unsolved objects and puzzle states in this room will reset.", () =>
            {
                ClosePause();
                roomResetController?.ResetRoom(forceResetSolved: false);
                PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Info, "Room reset to initial state");
            });
        }

        public void OpenSettings(string returnTarget)
        {
            _returnOverlayFromSubmenu = returnTarget;
            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.None;
            if (_mainMenuOverlay != null) _mainMenuOverlay.style.display = DisplayStyle.None;
            if (_controlsOverlay != null) _controlsOverlay.style.display = DisplayStyle.None;
            if (_settingsReturnTargetLabel != null)
                _settingsReturnTargetLabel.text = returnTarget == "main" ? "Main Menu  >  Settings" : "Paused  >  Settings";
            RenderSettingsTab(_activeSettingsTab);
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.Flex;
        }

        public void CloseSettings()
        {
            GameSettingsService.Save();
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.None;
            RestoreParentMenuOverlay();
        }

        public void OpenControls(string returnTarget)
        {
            _returnOverlayFromSubmenu = returnTarget;
            if (_pauseOverlay != null) _pauseOverlay.style.display = DisplayStyle.None;
            if (_mainMenuOverlay != null) _mainMenuOverlay.style.display = DisplayStyle.None;
            if (_settingsOverlay != null) _settingsOverlay.style.display = DisplayStyle.None;
            PopulateControlsList();
            if (_controlsOverlay != null) _controlsOverlay.style.display = DisplayStyle.Flex;
        }

        public void CloseControls()
        {
            if (_controlsOverlay != null) _controlsOverlay.style.display = DisplayStyle.None;
            RestoreParentMenuOverlay();
        }

        public void ConfirmPendingAction()
        {
            var act = _pendingConfirmAction;
            _pendingConfirmAction = null;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.None;
            act?.Invoke();
        }

        public void CancelPendingConfirmation()
        {
            _pendingConfirmAction = null;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.None;
        }

        // === LIVE SETTINGS MUTATORS ===
        public void ApplySettingsUpdate(Action<GameSettingsData> mutate)
        {
            GameSettingsData data = GameSettingsService.Current;
            mutate?.Invoke(data);
            GameSettingsService.ApplyAll(GetOrEnsureAccessibility(), _document != null ? _document.panelSettings : null);
            GameSettingsService.Save();
        }

        public void ForceShowRoomIntro()
        {
            BuildVisualTree();
            ShowRoomIntro(SceneManager.GetActiveScene().name);
        }

        private void ShowConfirmation(string title, string body, Action onConfirm)
        {
            _pendingConfirmAction = onConfirm;
            if (_confirmTitleLabel != null) _confirmTitleLabel.text = title;
            if (_confirmBodyLabel != null) _confirmBodyLabel.text = body;
            if (_confirmOverlay != null) _confirmOverlay.style.display = DisplayStyle.Flex;
        }

        private void RestoreParentMenuOverlay()
        {
            if (_returnOverlayFromSubmenu == "main" && IsMainMenuOpen && _mainMenuOverlay != null)
                _mainMenuOverlay.style.display = DisplayStyle.Flex;
            else if (IsPaused && _pauseOverlay != null)
                _pauseOverlay.style.display = DisplayStyle.Flex;
        }

        private void Subscribe()
        {
            if (inputRouter != null)
            {
                inputRouter.PausePressed += OnPausePressed;
                inputRouter.CancelPressed += OnCancelPressed;
            }
            if (possessionManager != null)
            {
                possessionManager.StateChanged += OnPossessionStateChanged;
                possessionManager.ExitBlocked += OnExitBlocked;
            }
            PuzzleFeedbackBus.FeedbackPublished += OnFeedbackPublished;
        }

        private void Unsubscribe()
        {
            if (inputRouter != null)
            {
                inputRouter.PausePressed -= OnPausePressed;
                inputRouter.CancelPressed -= OnCancelPressed;
            }
            if (possessionManager != null)
            {
                possessionManager.StateChanged -= OnPossessionStateChanged;
                possessionManager.ExitBlocked -= OnExitBlocked;
            }
            PuzzleFeedbackBus.FeedbackPublished -= OnFeedbackPublished;
        }

        private void OnPausePressed()
        {
            if (IsMainMenuOpen || IsPaused || Time.frameCount == _lastToggleFrame)
                return;
            if (inputRouter != null && (inputRouter.CurrentMode == InputMode.Spirit || inputRouter.CurrentMode == InputMode.Possessed))
                OpenPause();
        }

        private void OnCancelPressed()
        {
            if (Time.frameCount == _lastToggleFrame)
                return;

            if (IsConfirmOpen) { CancelPendingConfirmation(); return; }
            if (IsSettingsOpen) { CloseSettings(); return; }
            if (IsControlsOpen) { CloseControls(); return; }
            if (IsPaused) ClosePause();
        }

        private void OnPossessionStateChanged(PossessionState _) => RefreshPossessionHud(force: true);

        private void OnExitBlocked(string reason) =>
            PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, "Exit blocked — self-right or Spirit Hop to clear space");

        private void OnFeedbackPublished(PuzzleFeedbackEvent evt)
        {
            if (_feedbackBox == null || _feedbackLabel == null)
                return;

            _feedbackLabel.text = evt.Message;
            _feedbackBox.style.borderLeftColor = evt.Kind switch
            {
                PuzzleFeedbackKind.Blocked => new Color(0.95f, 0.36f, 0.30f, 1f),
                PuzzleFeedbackKind.Completed => new Color(0.28f, 0.90f, 0.56f, 1f),
                PuzzleFeedbackKind.Progress => new Color(0.35f, 0.85f, 1.0f, 1f),
                _ => new Color(0.92f, 0.74f, 0.35f, 1f)
            };
            _feedbackHideAtTime = Time.unscaledTime + 3.0f;
            _feedbackBox.style.display = DisplayStyle.Flex;
        }

        private void ResolveObjectiveSource()
        {
            if (objectiveSourceBehaviour is IRoomObjectiveSource src)
            {
                _objectiveSource = src;
                return;
            }

            var all = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is IRoomObjectiveSource found)
                {
                    objectiveSourceBehaviour = all[i];
                    _objectiveSource = found;
                    return;
                }
            }
            _objectiveSource = null;
        }

        private void ShowRoomIntroIfFirstVisit()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || s_IntroShownRooms.Contains(sceneName))
                return;

            s_IntroShownRooms.Add(sceneName);
            ShowRoomIntro(sceneName);
        }

        private void ShowRoomIntro(string sceneName)
        {
            if (_roomIntroBanner == null)
                return;
            RoomMetadataCatalog.TryGet(sceneName, out RoomInfo info);
            _introRoomLabel.text = info.RoomName.ToUpperInvariant();
            _introRegionLabel.text = info.RegionName.ToUpperInvariant();
            _introSubtitleLabel.text = info.Subtitle;
            _introSubtitleLabel.style.display = string.IsNullOrWhiteSpace(info.Subtitle) ? DisplayStyle.None : DisplayStyle.Flex;
            _introHideAtTime = Time.unscaledTime + 4.0f;
            _roomIntroBanner.style.display = DisplayStyle.Flex;
        }

        private void UpdateRoomIntroFade()
        {
            if (_roomIntroBanner != null && _roomIntroBanner.style.display == DisplayStyle.Flex && Time.unscaledTime >= _introHideAtTime)
                _roomIntroBanner.style.display = DisplayStyle.None;
        }

        private void UpdateFeedbackToast()
        {
            if (_feedbackBox != null && _feedbackBox.style.display == DisplayStyle.Flex && Time.unscaledTime >= _feedbackHideAtTime)
                _feedbackBox.style.display = DisplayStyle.None;
        }

        private void UpdateResetBar()
        {
            if (_resetBarBg == null || _resetBarFill == null)
                return;
            if (roomResetController != null && roomResetController.IsHoldingReset)
            {
                _resetBarFill.style.width = Length.Percent(roomResetController.HoldProgress * 100f);
                _resetBarBg.style.display = DisplayStyle.Flex;
            }
            else
            {
                _resetBarBg.style.display = DisplayStyle.None;
            }
        }

        private void RefreshPossessionHud(bool force)
        {
            if (_possessionCard == null || _bodyNameLabel == null || _abilityRow == null || possessionManager == null)
                return;

            PossessionState state = possessionManager.CurrentState;
            string bodyTitle = state == PossessionState.Possessed && possessionManager.ActiveObject != null
                ? possessionManager.ActiveObject.DisplayName.ToUpperInvariant()
                : "SPIRIT";
            string deviceTag = inputRouter != null && inputRouter.IsUsingGamepad ? "PAD" : "KBM";
            string sig = $"{state}|{bodyTitle}|{deviceTag}";
            if (!force && sig == _lastAbilitySignature)
                return;
            _lastAbilitySignature = sig;

            _bodyNameLabel.text = bodyTitle;
            bool isPossessed = state == PossessionState.Possessed && possessionManager.ActiveObject != null;
            _stateChipLabel.text = isPossessed ? "POSSESSED" : (possessionManager.IsTransitioning ? state.ToString().ToUpperInvariant() : "UNBOUND");
            _bodyNameLabel.style.color = isPossessed ? new Color(0.98f, 0.80f, 0.34f, 1f) : new Color(0.45f, 0.92f, 1f, 1f);

            _abilityRow.Clear();
            string Key(string act, InputMode m) => inputRouter != null ? inputRouter.GetBindingLabel(act, m) : act;

            if (isPossessed)
            {
                AddAbilityChip($"[{Key("PrimaryAction", InputMode.Possessed)}] Primary");
                AddAbilityChip($"[{Key("SecondaryAction", InputMode.Possessed)}] Secondary");
                AddAbilityChip($"[{Key("SelfRight", InputMode.Possessed)}] Self-Right");
                AddAbilityChip($"[{Key("Resonance", InputMode.Possessed)}]+[{Key("SpiritHop", InputMode.Possessed)}] Hop");
                AddAbilityChip($"[{Key("Release", InputMode.Possessed)}] Release");
                AddAbilityChip($"[{Key("Pause", InputMode.Possessed)}] Pause");
            }
            else
            {
                AddAbilityChip($"[{Key("Move", InputMode.Spirit)}] Move");
                AddAbilityChip($"[{Key("Dash", InputMode.Spirit)}] Dash");
                AddAbilityChip($"[{Key("Resonance", InputMode.Spirit)}] Resonance");
                AddAbilityChip($"[{Key("Possess", InputMode.Spirit)}] Possess");
                AddAbilityChip($"[{Key("Pause", InputMode.Spirit)}] Pause");
            }
        }

        private void AddAbilityChip(string text)
        {
            var lbl = new Label(text);
            lbl.pickingMode = PickingMode.Ignore;
            lbl.style.fontSize = 11;
            lbl.style.color = new Color(0.90f, 0.94f, 0.97f, 0.96f);
            lbl.style.backgroundColor = new Color(0.11f, 0.16f, 0.21f, 0.88f);
            lbl.style.paddingLeft = 7; lbl.style.paddingRight = 7;
            lbl.style.paddingTop = 3; lbl.style.paddingBottom = 3;
            lbl.style.marginRight = 5;
            lbl.style.borderTopLeftRadius = 4; lbl.style.borderTopRightRadius = 4;
            lbl.style.borderBottomLeftRadius = 4; lbl.style.borderBottomRightRadius = 4;
            _abilityRow.Add(lbl);
        }

        private void RefreshObjectiveCard()
        {
            if (_objectiveCard == null)
                return;

            if (_objectiveSource == null)
            {
                _objectiveCard.style.display = DisplayStyle.None;
                return;
            }

            ObjectiveSnapshot snap = _objectiveSource.EvaluateObjective();
            _objectiveRoomLabel.text = _objectiveSource.Info.RoomName.ToUpperInvariant();
            _objectiveMainLabel.text = snap.MainObjective;
            _objectiveStepLabel.text = snap.IsCompleted ? $"✓ {snap.CurrentStep}" : snap.CurrentStep;
            _objectiveCard.style.borderLeftColor = snap.IsCompleted
                ? new Color(0.28f, 0.90f, 0.56f, 1f)
                : new Color(0.92f, 0.68f, 0.26f, 1f);
            _objectiveCard.style.display = DisplayStyle.Flex;
        }

        private void UpdateContextPrompt()
        {
            if (_contextPromptBox == null || possessionManager == null || Camera.main == null || _root == null)
                return;

            PossessionState state = possessionManager.CurrentState;
            PossessableObject target = possessionManager.Selector != null ? possessionManager.Selector.BestTarget : null;
            bool resHeld = inputRouter != null && inputRouter.IsResonanceHeld;
            bool show = target != null && (state == PossessionState.Spirit || (state == PossessionState.Possessed && resHeld));

            if (!show)
            {
                _contextPromptBox.style.display = DisplayStyle.None;
                return;
            }

            Vector3 wp = target.WorldBounds.center + Vector3.up * (target.WorldBounds.extents.y + 0.45f);
            Vector3 sp = Camera.main.WorldToScreenPoint(wp);
            if (sp.z <= 0.1f)
            {
                _contextPromptBox.style.display = DisplayStyle.None;
                return;
            }

            string k = state == PossessionState.Spirit
                ? (inputRouter != null ? inputRouter.GetBindingLabel("Possess", InputMode.Spirit) : "E")
                : (inputRouter != null ? inputRouter.GetBindingLabel("SpiritHop", InputMode.Possessed) : "E");
            _contextPromptLabel.text = state == PossessionState.Spirit
                ? $"[{k}] Possess {target.DisplayName}"
                : $"[{k}] Spirit Hop → {target.DisplayName}";

            float pw = _root.resolvedStyle.width > 1f ? _root.resolvedStyle.width : Screen.width;
            float ph = _root.resolvedStyle.height > 1f ? _root.resolvedStyle.height : Screen.height;
            _contextPromptBox.style.left = Mathf.Clamp((sp.x / Screen.width) * pw - 76f, 12f, Mathf.Max(12f, pw - 220f));
            _contextPromptBox.style.top = Mathf.Clamp(((Screen.height - sp.y) / Screen.height) * ph - 28f, 12f, Mathf.Max(12f, ph - 60f));
            _contextPromptBox.style.display = DisplayStyle.Flex;
        }

        private void BuildVisualTree()
        {
            if (_built || _document == null || _document.rootVisualElement == null)
                return;

            _built = true;
            _root = _document.rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1;

            _hudLayer = MakeLayer("HUDLayer", PickingMode.Ignore);
            _root.Add(_hudLayer);

            // Room Intro Banner (top center)
            _roomIntroBanner = MakeCard(new Color(0.05f, 0.08f, 0.11f, 0.90f), new Color(0.92f, 0.68f, 0.26f, 0.85f));
            _roomIntroBanner.pickingMode = PickingMode.Ignore;
            _roomIntroBanner.style.position = Position.Absolute;
            _roomIntroBanner.style.top = 28; _roomIntroBanner.style.alignSelf = Align.Center;
            _roomIntroBanner.style.minWidth = 340;
            _roomIntroBanner.style.alignItems = Align.Center;
            _roomIntroBanner.style.display = DisplayStyle.None;
            _introRegionLabel = MakeLabel("", 10, new Color(0.65f, 0.80f, 0.88f, 1f), bold: true);
            _introRoomLabel = MakeLabel("", 20, new Color(0.96f, 0.98f, 1f, 1f), bold: true);
            _introSubtitleLabel = MakeLabel("", 12, new Color(0.84f, 0.89f, 0.92f, 0.95f), bold: false);
            _roomIntroBanner.Add(_introRegionLabel);
            _roomIntroBanner.Add(_introRoomLabel);
            _roomIntroBanner.Add(_introSubtitleLabel);
            _hudLayer.Add(_roomIntroBanner);

            // Objective Tracker (top right)
            _objectiveCard = MakeCard(new Color(0.05f, 0.08f, 0.11f, 0.84f), new Color(0.92f, 0.68f, 0.26f, 0.95f));
            _objectiveCard.pickingMode = PickingMode.Ignore;
            _objectiveCard.style.position = Position.Absolute;
            _objectiveCard.style.top = 16; _objectiveCard.style.right = 16;
            _objectiveCard.style.maxWidth = 310;
            _objectiveCard.style.display = DisplayStyle.None;
            _objectiveRoomLabel = MakeLabel("", 10, new Color(0.62f, 0.78f, 0.88f, 1f), bold: true);
            _objectiveMainLabel = MakeLabel("", 13, new Color(0.96f, 0.98f, 1f, 1f), bold: true);
            _objectiveStepLabel = MakeLabel("", 12, new Color(0.88f, 0.91f, 0.94f, 0.95f), bold: false);
            _objectiveStepLabel.style.whiteSpace = WhiteSpace.Normal;
            _objectiveCard.Add(_objectiveRoomLabel);
            _objectiveCard.Add(_objectiveMainLabel);
            _objectiveCard.Add(_objectiveStepLabel);
            _hudLayer.Add(_objectiveCard);

            // Possession HUD (bottom left)
            _possessionCard = MakeCard(new Color(0.05f, 0.08f, 0.11f, 0.84f), new Color(0.35f, 0.82f, 0.96f, 0.9f));
            _possessionCard.pickingMode = PickingMode.Ignore;
            _possessionCard.style.position = Position.Absolute;
            _possessionCard.style.bottom = 14; _possessionCard.style.left = 14;
            var headerRow = new VisualElement { pickingMode = PickingMode.Ignore };
            headerRow.style.flexDirection = FlexDirection.Row;
            headerRow.style.alignItems = Align.Center;
            headerRow.style.marginBottom = 4;
            _bodyNameLabel = MakeLabel("SPIRIT", 14, new Color(0.45f, 0.92f, 1f, 1f), bold: true);
            _bodyNameLabel.style.marginRight = 8;
            _stateChipLabel = MakeLabel("UNBOUND", 10, new Color(0.75f, 0.83f, 0.89f, 1f), bold: true);
            headerRow.Add(_bodyNameLabel);
            headerRow.Add(_stateChipLabel);
            _abilityRow = new VisualElement { pickingMode = PickingMode.Ignore };
            _abilityRow.style.flexDirection = FlexDirection.Row;
            _abilityRow.style.flexWrap = Wrap.Wrap;
            _possessionCard.Add(headerRow);
            _possessionCard.Add(_abilityRow);
            _hudLayer.Add(_possessionCard);

            // Context Prompt
            _contextPromptBox = MakeCard(new Color(0.05f, 0.08f, 0.11f, 0.90f), new Color(0.35f, 0.85f, 1f, 0.95f));
            _contextPromptBox.pickingMode = PickingMode.Ignore;
            _contextPromptBox.style.position = Position.Absolute;
            _contextPromptBox.style.display = DisplayStyle.None;
            _contextPromptLabel = MakeLabel("", 13, Color.white, bold: true);
            _contextPromptBox.Add(_contextPromptLabel);
            _hudLayer.Add(_contextPromptBox);

            // Puzzle Feedback Toast (center bottom)
            _feedbackBox = MakeCard(new Color(0.06f, 0.09f, 0.12f, 0.92f), new Color(0.35f, 0.85f, 1f, 1f));
            _feedbackBox.pickingMode = PickingMode.Ignore;
            _feedbackBox.style.position = Position.Absolute;
            _feedbackBox.style.bottom = 86; _feedbackBox.style.alignSelf = Align.Center;
            _feedbackBox.style.display = DisplayStyle.None;
            _feedbackLabel = MakeLabel("", 13, Color.white, bold: true);
            _feedbackBox.Add(_feedbackLabel);
            _hudLayer.Add(_feedbackBox);

            // Reset hold progress bar
            _resetBarBg = new VisualElement { pickingMode = PickingMode.Ignore };
            _resetBarBg.style.position = Position.Absolute;
            _resetBarBg.style.bottom = 128; _resetBarBg.style.alignSelf = Align.Center;
            _resetBarBg.style.width = 240; _resetBarBg.style.height = 12;
            _resetBarBg.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 0.88f);
            _resetBarBg.style.display = DisplayStyle.None;
            _resetBarFill = new VisualElement { pickingMode = PickingMode.Ignore };
            _resetBarFill.style.height = 12; _resetBarFill.style.width = Length.Percent(0f);
            _resetBarFill.style.backgroundColor = new Color(0.95f, 0.68f, 0.22f, 1f);
            _resetBarBg.Add(_resetBarFill);
            _hudLayer.Add(_resetBarBg);

            BuildMainMenuOverlay();
            BuildPauseOverlay();
            BuildSettingsOverlay();
            BuildControlsOverlay();
            BuildConfirmOverlay();
        }

        private void BuildMainMenuOverlay()
        {
            _mainMenuOverlay = MakeLayer("MainMenuOverlay", PickingMode.Position);
            _mainMenuOverlay.style.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 0.42f);
            _mainMenuOverlay.style.justifyContent = Justify.Center;
            _mainMenuOverlay.style.alignItems = Align.FlexStart;
            _mainMenuOverlay.style.paddingLeft = 64;
            _mainMenuOverlay.style.display = DisplayStyle.None;

            var panel = MakeCard(new Color(0.05f, 0.08f, 0.12f, 0.90f), new Color(0.92f, 0.68f, 0.26f, 0.95f));
            panel.style.width = 320;
            panel.Add(MakeLabel("ALDER HOUSE — 1987", 11, new Color(0.92f, 0.72f, 0.34f, 1f), bold: true));
            var title = MakeLabel("BORROWED BODY", 26, new Color(0.96f, 0.98f, 1f, 1f), bold: true);
            title.style.marginBottom = 14;
            panel.Add(title);

            _continueBtn = MakeButton("Continue", RequestContinue);
            panel.Add(_continueBtn);
            panel.Add(MakeButton("New Game", RequestNewGame));
            panel.Add(MakeButton("Settings", () => OpenSettings("main")));
            panel.Add(MakeButton("Controls", () => OpenControls("main")));
            panel.Add(MakeButton("Quit Game", OnQuitClicked));

            _mainMenuOverlay.Add(panel);
            _root.Add(_mainMenuOverlay);
        }

        private void BuildPauseOverlay()
        {
            _pauseOverlay = MakeLayer("PauseOverlay", PickingMode.Position);
            _pauseOverlay.style.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 0.78f);
            _pauseOverlay.style.justifyContent = Justify.Center;
            _pauseOverlay.style.alignItems = Align.Center;
            _pauseOverlay.style.display = DisplayStyle.None;

            var card = MakeCard(new Color(0.07f, 0.10f, 0.14f, 0.96f), new Color(0.35f, 0.80f, 0.95f, 0.9f));
            card.style.width = 380;
            card.Add(MakeLabel("PAUSED", 20, Color.white, bold: true));
            _pauseLocationLabel = MakeLabel("", 11, new Color(0.65f, 0.78f, 0.88f, 1f), bold: false);
            _pauseLocationLabel.style.marginBottom = 10;
            card.Add(_pauseLocationLabel);

            card.Add(MakeButton("Resume", ClosePause));
            card.Add(MakeButton("Restart Room", RequestRestartRoom));
            card.Add(MakeButton("Settings", () => OpenSettings("pause")));
            card.Add(MakeButton("Controls", () => OpenControls("pause")));
            card.Add(MakeButton("Return to Main Menu", ReturnToMainMenu));
            card.Add(MakeButton("Quit Game", OnQuitClicked));

            _pauseStatusLabel = MakeLabel("", 11, new Color(0.42f, 0.90f, 0.65f, 1f), bold: false);
            card.Add(_pauseStatusLabel);

            _pauseOverlay.Add(card);
            _root.Add(_pauseOverlay);
        }

        private void BuildSettingsOverlay()
        {
            _settingsOverlay = MakeLayer("SettingsOverlay", PickingMode.Position);
            _settingsOverlay.style.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 0.84f);
            _settingsOverlay.style.justifyContent = Justify.Center;
            _settingsOverlay.style.alignItems = Align.Center;
            _settingsOverlay.style.display = DisplayStyle.None;

            var card = MakeCard(new Color(0.07f, 0.10f, 0.14f, 0.97f), new Color(0.92f, 0.68f, 0.26f, 0.9f));
            card.style.width = 480;
            _settingsReturnTargetLabel = MakeLabel("Settings", 11, new Color(0.92f, 0.72f, 0.34f, 1f), bold: true);
            card.Add(_settingsReturnTargetLabel);

            var tabRow = new VisualElement();
            tabRow.style.flexDirection = FlexDirection.Row;
            tabRow.style.marginTop = 8; tabRow.style.marginBottom = 10;
            string[] tabs = { "Audio", "Graphics", "Camera", "Accessibility" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                var b = MakeButton(tabs[i], () => { _activeSettingsTab = idx; RenderSettingsTab(idx); });
                b.style.flexGrow = 1; b.style.marginRight = i < tabs.Length - 1 ? 4 : 0;
                tabRow.Add(b);
            }
            card.Add(tabRow);

            _settingsTabContent = new VisualElement();
            _settingsTabContent.style.minHeight = 190;
            card.Add(_settingsTabContent);

            var footer = new VisualElement();
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.marginTop = 10;
            var resetBtn = MakeButton("Reset Defaults", () => { GameSettingsService.ResetToDefaults(); RenderSettingsTab(_activeSettingsTab); });
            resetBtn.style.flexGrow = 1; resetBtn.style.marginRight = 6;
            var backBtn = MakeButton("Back", CloseSettings);
            backBtn.style.flexGrow = 1;
            footer.Add(resetBtn); footer.Add(backBtn);
            card.Add(footer);

            _settingsOverlay.Add(card);
            _root.Add(_settingsOverlay);
        }

        private void RenderSettingsTab(int tab)
        {
            if (_settingsTabContent == null)
                return;
            _settingsTabContent.Clear();
            GameSettingsData d = GameSettingsService.Current;

            switch (tab)
            {
                case 0: // Audio
                    AddSlider("Master Volume", 0f, 1f, d.masterVolume, v => ApplySettingsUpdate(s => s.masterVolume = v));
                    AddSlider("Music Volume", 0f, 1f, d.musicVolume, v => ApplySettingsUpdate(s => s.musicVolume = v));
                    AddSlider("SFX Volume", 0f, 1f, d.sfxVolume, v => ApplySettingsUpdate(s => s.sfxVolume = v));
                    AddSlider("Ambient Volume", 0f, 1f, d.ambientVolume, v => ApplySettingsUpdate(s => s.ambientVolume = v));
                    break;
                case 1: // Graphics
                    string[] qualities = QualitySettings.names != null && QualitySettings.names.Length > 0 ? QualitySettings.names : new[] { "Default" };
                    int qIdx = d.qualityLevel >= 0 && d.qualityLevel < qualities.Length ? d.qualityLevel : QualitySettings.GetQualityLevel();
                    var qChoice = new DropdownField("Quality Preset", new List<string>(qualities), Mathf.Clamp(qIdx, 0, qualities.Length - 1));
                    qChoice.RegisterValueChangedCallback(_ => ApplySettingsUpdate(s => s.qualityLevel = qChoice.index));
                    StyleControl(qChoice);
                    _settingsTabContent.Add(qChoice);
                    AddToggle("Fullscreen", d.fullscreen, v => ApplySettingsUpdate(s => s.fullscreen = v));
                    AddToggle("VSync", d.vSyncCount > 0, v => ApplySettingsUpdate(s => s.vSyncCount = v ? 1 : 0));
                    break;
                case 2: // Camera
                    AddSlider("Mouse Sensitivity", 0.05f, 3.0f, d.mouseSensitivity, v => ApplySettingsUpdate(s => s.mouseSensitivity = v));
                    AddSlider("Controller Sensitivity", 20f, 360f, d.controllerSensitivity, v => ApplySettingsUpdate(s => s.controllerSensitivity = v));
                    AddToggle("Invert Look Y", d.invertY, v => ApplySettingsUpdate(s => s.invertY = v));
                    AddSlider("Camera Distance", 0.75f, 1.25f, d.cameraDistanceScale, v => ApplySettingsUpdate(s => s.cameraDistanceScale = v));
                    AddSlider("Camera Smoothing", 0.50f, 1.50f, d.cameraSmoothing, v => ApplySettingsUpdate(s => s.cameraSmoothing = v));
                    break;
                default: // Accessibility
                    AddToggle("Subtitles", d.subtitlesEnabled, v => ApplySettingsUpdate(s => s.subtitlesEnabled = v));
                    AddSlider("UI Scale", 0.85f, 1.30f, d.uiScale, v => ApplySettingsUpdate(s => s.uiScale = v));
                    AddSlider("Camera Shake", 0f, 1f, d.cameraShakeIntensity, v => ApplySettingsUpdate(s => s.cameraShakeIntensity = v));
                    AddSlider("Motion Effects", 0f, 1f, d.motionEffectIntensity, v => ApplySettingsUpdate(s => s.motionEffectIntensity = v));
                    break;
            }
        }

        private void BuildControlsOverlay()
        {
            _controlsOverlay = MakeLayer("ControlsOverlay", PickingMode.Position);
            _controlsOverlay.style.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 0.84f);
            _controlsOverlay.style.justifyContent = Justify.Center;
            _controlsOverlay.style.alignItems = Align.Center;
            _controlsOverlay.style.display = DisplayStyle.None;

            var card = MakeCard(new Color(0.07f, 0.10f, 0.14f, 0.97f), new Color(0.35f, 0.82f, 0.96f, 0.9f));
            card.style.width = 480;
            card.Add(MakeLabel("CONTROLS (LIVE BINDINGS)", 16, Color.white, bold: true));
            _controlsListContainer = new VisualElement();
            _controlsListContainer.style.marginTop = 8; _controlsListContainer.style.marginBottom = 10;
            card.Add(_controlsListContainer);
            card.Add(MakeButton("Back", CloseControls));
            _controlsOverlay.Add(card);
            _root.Add(_controlsOverlay);
        }

        private void PopulateControlsList()
        {
            if (_controlsListContainer == null)
                return;
            _controlsListContainer.Clear();
            if (inputRouter == null)
            {
                _controlsListContainer.Add(MakeLabel("No InputRouter found.", 12, Color.white, bold: false));
                return;
            }

            foreach (var entry in inputRouter.GetAllControlBindings())
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.paddingTop = 2; row.style.paddingBottom = 2;
                row.Add(MakeLabel($"{entry.ActionMap}: {entry.DisplayLabel}", 12, new Color(0.86f, 0.91f, 0.95f, 1f), bold: false));
                row.Add(MakeLabel(entry.BindingText, 12, new Color(0.98f, 0.80f, 0.34f, 1f), bold: true));
                _controlsListContainer.Add(row);
            }
        }

        private void BuildConfirmOverlay()
        {
            _confirmOverlay = MakeLayer("ConfirmOverlay", PickingMode.Position);
            _confirmOverlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.72f);
            _confirmOverlay.style.justifyContent = Justify.Center;
            _confirmOverlay.style.alignItems = Align.Center;
            _confirmOverlay.style.display = DisplayStyle.None;

            var card = MakeCard(new Color(0.09f, 0.11f, 0.15f, 0.98f), new Color(0.95f, 0.42f, 0.34f, 0.95f));
            card.style.width = 360;
            _confirmTitleLabel = MakeLabel("Confirm?", 17, Color.white, bold: true);
            _confirmBodyLabel = MakeLabel("", 12, new Color(0.85f, 0.89f, 0.92f, 1f), bold: false);
            _confirmBodyLabel.style.whiteSpace = WhiteSpace.Normal;
            _confirmBodyLabel.style.marginBottom = 10;
            card.Add(_confirmTitleLabel);
            card.Add(_confirmBodyLabel);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            var ok = MakeButton("Confirm", ConfirmPendingAction);
            ok.style.flexGrow = 1; ok.style.marginRight = 6;
            var cancel = MakeButton("Cancel", CancelPendingConfirmation);
            cancel.style.flexGrow = 1;
            row.Add(ok); row.Add(cancel);
            card.Add(row);
            _confirmOverlay.Add(card);
            _root.Add(_confirmOverlay);
        }

        private void AddSlider(string label, float min, float max, float val, Action<float> onChanged)
        {
            var s = new Slider(label, min, max) { value = val };
            s.RegisterValueChangedCallback(e => onChanged?.Invoke(e.newValue));
            StyleControl(s);
            _settingsTabContent.Add(s);
        }

        private void AddToggle(string label, bool val, Action<bool> onChanged)
        {
            var t = new Toggle(label) { value = val };
            t.RegisterValueChangedCallback(e => onChanged?.Invoke(e.newValue));
            StyleControl(t);
            _settingsTabContent.Add(t);
        }

        private void SetPauseStatus(string msg)
        {
            if (_pauseStatusLabel != null)
                _pauseStatusLabel.text = msg;
        }

        private void ForceRestoreTimeScale()
        {
            Time.timeScale = 1f;
        }

        private AccessibilitySettings GetOrEnsureAccessibility()
        {
            if (cameraDirector != null && cameraDirector.AccessibilitySettings != null)
                return cameraDirector.AccessibilitySettings;
            if (_runtimeSettings == null)
                _runtimeSettings = ScriptableObject.CreateInstance<AccessibilitySettings>();
            if (cameraDirector != null)
                cameraDirector.SetAccessibilitySettings(_runtimeSettings);
            return _runtimeSettings;
        }

        private static void UnlockCursorIfWindowed()
        {
            if (Application.isPlaying && !Application.isBatchMode)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
            }
        }

        private static void OnQuitClicked()
        {
#if UNITY_EDITOR
            Debug.Log("[UIManager] Quit requested (safe no-op in Unity Editor).");
#else
            Application.Quit();
#endif
        }

        private static VisualElement MakeLayer(string name, PickingMode picking)
        {
            var el = new VisualElement { name = name, pickingMode = picking };
            el.style.position = Position.Absolute;
            el.style.left = 0; el.style.right = 0; el.style.top = 0; el.style.bottom = 0;
            return el;
        }

        private static VisualElement MakeCard(Color bg, Color accent)
        {
            var c = new VisualElement();
            c.style.backgroundColor = bg;
            c.style.borderLeftWidth = 3; c.style.borderLeftColor = accent;
            c.style.borderTopLeftRadius = 6; c.style.borderTopRightRadius = 6;
            c.style.borderBottomLeftRadius = 6; c.style.borderBottomRightRadius = 6;
            c.style.paddingLeft = 16; c.style.paddingRight = 16;
            c.style.paddingTop = 12; c.style.paddingBottom = 12;
            return c;
        }

        private static Label MakeLabel(string text, int size, Color color, bool bold)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size; l.style.color = color;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            return l;
        }

        private static Button MakeButton(string text, Action onClick)
        {
            var b = new Button(onClick) { text = text, focusable = true };
            b.style.height = 32; b.style.marginTop = 3; b.style.marginBottom = 3;
            b.style.backgroundColor = new Color(0.14f, 0.20f, 0.27f, 1f);
            b.style.color = new Color(0.95f, 0.98f, 1f, 1f);
            b.style.borderTopLeftRadius = 4; b.style.borderTopRightRadius = 4;
            b.style.borderBottomLeftRadius = 4; b.style.borderBottomRightRadius = 4;
            b.style.fontSize = 13; b.style.unityFontStyleAndWeight = FontStyle.Bold;
            return b;
        }

        private static void StyleControl(VisualElement el)
        {
            el.focusable = true;
            el.style.marginTop = 5; el.style.marginBottom = 5;
            el.style.color = new Color(0.90f, 0.94f, 0.97f, 1f);
        }
    }
}
