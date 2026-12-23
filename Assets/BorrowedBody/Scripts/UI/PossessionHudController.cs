using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using UnityEngine;
using UnityEngine.UIElements;

namespace BorrowedBody.UI
{
    /// <summary>
    /// UI Toolkit HUD showing a world-projected diegetic possession/hop prompt,
    /// compact bottom controls strip, and transient exit-blocked toast.
    /// Zero OnGUI calls.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PossessionHudController : MonoBehaviour
    {
        [SerializeField] private PossessionManager possessionManager;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private PuzzleDoor puzzleDoor;
        [SerializeField] private RoomResetController roomResetController;
        [SerializeField] private RoomExitGoalTrigger exitGoalTrigger;
        [SerializeField] private bool showObjectiveChecklist = true;
        [SerializeField] private string victoryMessage = "ARCHIVE ESCAPED";

        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _promptContainer;
        private Label _promptLabel;
        private Label _bodyBadgeLabel;
        private Label _controlsLabel;
        private VisualElement _toastContainer;
        private Label _toastLabel;
        private VisualElement _objectiveCard;
        private Label _objectiveText;
        private VisualElement _resetBarBg;
        private VisualElement _resetBarFill;
        private VisualElement _victoryBanner;
        private Label _victoryText;
        private float _toastUntilTime;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            if (possessionManager == null)
                possessionManager = FindAnyObjectByType<PossessionManager>();
            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();
            if (puzzleDoor == null)
                puzzleDoor = FindAnyObjectByType<PuzzleDoor>();
            if (roomResetController == null)
                roomResetController = FindAnyObjectByType<RoomResetController>();
            if (exitGoalTrigger == null)
                exitGoalTrigger = FindAnyObjectByType<RoomExitGoalTrigger>();
        }

        private void OnEnable()
        {
            BuildVisualTree();
            if (possessionManager != null)
            {
                possessionManager.ExitBlocked += OnExitBlocked;
                possessionManager.StateChanged += OnStateChanged;
            }
            UpdateControlsBar();
        }

        private void OnDisable()
        {
            if (possessionManager != null)
            {
                possessionManager.ExitBlocked -= OnExitBlocked;
                possessionManager.StateChanged -= OnStateChanged;
            }
        }

        private void LateUpdate()
        {
            if (_root == null || possessionManager == null)
                return;

            // When the decoupled UIManager is active, suppress legacy hardcoded HUD elements.
            if (UIManager.Active != null)
            {
                if (_hudContainer != null)
                    _hudContainer.style.display = DisplayStyle.None;
                return;
            }

            if (_hudContainer != null)
                _hudContainer.style.display = DisplayStyle.Flex;

            UpdateDiegeticPrompt();
            UpdateControlsBar();
            UpdateObjectiveAndResetUI();
            UpdateToast();
        }

        private VisualElement _hudContainer;
        private bool _built;

        private void BuildVisualTree()
        {
            if (_built || _document == null)
                return;

            _root = _document.rootVisualElement;
            if (_root == null)
                return;

            _built = true;
            _root.style.flexGrow = 1;
            _root.pickingMode = PickingMode.Ignore;

            _hudContainer = new VisualElement();
            _hudContainer.pickingMode = PickingMode.Ignore;
            _hudContainer.style.flexGrow = 1;
            _hudContainer.style.position = Position.Absolute;
            _hudContainer.style.left = 0;
            _hudContainer.style.right = 0;
            _hudContainer.style.top = 0;
            _hudContainer.style.bottom = 0;
            _root.Add(_hudContainer);

            // World-projected diegetic prompt
            _promptContainer = new VisualElement();
            _promptContainer.pickingMode = PickingMode.Ignore;
            _promptContainer.style.position = Position.Absolute;
            _promptContainer.style.backgroundColor = new Color(0.06f, 0.09f, 0.12f, 0.86f);
            _promptContainer.style.borderTopLeftRadius = 6;
            _promptContainer.style.borderTopRightRadius = 6;
            _promptContainer.style.borderBottomLeftRadius = 6;
            _promptContainer.style.borderBottomRightRadius = 6;
            _promptContainer.style.borderLeftWidth = 2;
            _promptContainer.style.borderRightWidth = 2;
            _promptContainer.style.borderTopWidth = 2;
            _promptContainer.style.borderBottomWidth = 2;
            _promptContainer.style.borderLeftColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            _promptContainer.style.borderRightColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            _promptContainer.style.borderTopColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            _promptContainer.style.borderBottomColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            _promptContainer.style.paddingLeft = 10;
            _promptContainer.style.paddingRight = 10;
            _promptContainer.style.paddingTop = 5;
            _promptContainer.style.paddingBottom = 5;
            _promptContainer.style.display = DisplayStyle.None;

            _promptLabel = new Label();
            _promptLabel.pickingMode = PickingMode.Ignore;
            _promptLabel.style.color = new Color(0.95f, 0.98f, 1f, 1f);
            _promptLabel.style.fontSize = 14;
            _promptLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _promptContainer.Add(_promptLabel);
            _hudContainer.Add(_promptContainer);

            // Exit-blocked toast
            _toastContainer = new VisualElement();
            _toastContainer.pickingMode = PickingMode.Ignore;
            _toastContainer.style.position = Position.Absolute;
            _toastContainer.style.bottom = 64;
            _toastContainer.style.alignSelf = Align.Center;
            _toastContainer.style.backgroundColor = new Color(0.45f, 0.14f, 0.12f, 0.90f);
            _toastContainer.style.borderTopLeftRadius = 6;
            _toastContainer.style.borderTopRightRadius = 6;
            _toastContainer.style.borderBottomLeftRadius = 6;
            _toastContainer.style.borderBottomRightRadius = 6;
            _toastContainer.style.paddingLeft = 14;
            _toastContainer.style.paddingRight = 14;
            _toastContainer.style.paddingTop = 7;
            _toastContainer.style.paddingBottom = 7;
            _toastContainer.style.display = DisplayStyle.None;

            _toastLabel = new Label();
            _toastLabel.pickingMode = PickingMode.Ignore;
            _toastLabel.style.color = Color.white;
            _toastLabel.style.fontSize = 13;
            _toastContainer.Add(_toastLabel);
            _hudContainer.Add(_toastContainer);

            // Bottom compact controls bar
            var bottomBar = new VisualElement();
            bottomBar.pickingMode = PickingMode.Ignore;
            bottomBar.style.position = Position.Absolute;
            bottomBar.style.bottom = 14;
            bottomBar.style.left = 14;
            bottomBar.style.right = 14;
            bottomBar.style.flexDirection = FlexDirection.Row;
            bottomBar.style.justifyContent = Justify.SpaceBetween;
            bottomBar.style.alignItems = Align.Center;

            _bodyBadgeLabel = new Label("BODY: SPIRIT");
            _bodyBadgeLabel.pickingMode = PickingMode.Ignore;
            _bodyBadgeLabel.style.backgroundColor = new Color(0.06f, 0.09f, 0.12f, 0.78f);
            _bodyBadgeLabel.style.color = new Color(0.45f, 0.92f, 1f, 1f);
            _bodyBadgeLabel.style.paddingLeft = 10;
            _bodyBadgeLabel.style.paddingRight = 10;
            _bodyBadgeLabel.style.paddingTop = 4;
            _bodyBadgeLabel.style.paddingBottom = 4;
            _bodyBadgeLabel.style.borderTopLeftRadius = 4;
            _bodyBadgeLabel.style.borderTopRightRadius = 4;
            _bodyBadgeLabel.style.borderBottomLeftRadius = 4;
            _bodyBadgeLabel.style.borderBottomRightRadius = 4;
            _bodyBadgeLabel.style.fontSize = 12;
            _bodyBadgeLabel.style.unityFontStyleAndWeight = FontStyle.Bold;

            _controlsLabel = new Label();
            _controlsLabel.pickingMode = PickingMode.Ignore;
            _controlsLabel.style.backgroundColor = new Color(0.06f, 0.09f, 0.12f, 0.70f);
            _controlsLabel.style.color = new Color(0.88f, 0.92f, 0.95f, 0.95f);
            _controlsLabel.style.paddingLeft = 10;
            _controlsLabel.style.paddingRight = 10;
            _controlsLabel.style.paddingTop = 4;
            _controlsLabel.style.paddingBottom = 4;
            _controlsLabel.style.borderTopLeftRadius = 4;
            _controlsLabel.style.borderTopRightRadius = 4;
            _controlsLabel.style.borderBottomLeftRadius = 4;
            _controlsLabel.style.borderBottomRightRadius = 4;
            _controlsLabel.style.fontSize = 12;

            bottomBar.Add(_bodyBadgeLabel);
            bottomBar.Add(_controlsLabel);
            _hudContainer.Add(bottomBar);

            // Top-right Objective Card (shown only in puzzle rooms)
            _objectiveCard = new VisualElement();
            _objectiveCard.pickingMode = PickingMode.Ignore;
            _objectiveCard.style.position = Position.Absolute;
            _objectiveCard.style.top = 14;
            _objectiveCard.style.right = 14;
            _objectiveCard.style.backgroundColor = new Color(0.06f, 0.09f, 0.12f, 0.80f);
            _objectiveCard.style.borderTopLeftRadius = 6;
            _objectiveCard.style.borderTopRightRadius = 6;
            _objectiveCard.style.borderBottomLeftRadius = 6;
            _objectiveCard.style.borderBottomRightRadius = 6;
            _objectiveCard.style.borderLeftWidth = 3;
            _objectiveCard.style.borderLeftColor = new Color(0.90f, 0.65f, 0.25f, 0.9f);
            _objectiveCard.style.paddingLeft = 12;
            _objectiveCard.style.paddingRight = 12;
            _objectiveCard.style.paddingTop = 8;
            _objectiveCard.style.paddingBottom = 8;
            _objectiveCard.style.display = DisplayStyle.None;

            _objectiveText = new Label();
            _objectiveText.pickingMode = PickingMode.Ignore;
            _objectiveText.style.color = new Color(0.93f, 0.95f, 0.98f, 1f);
            _objectiveText.style.fontSize = 12;
            _objectiveCard.Add(_objectiveText);
            _hudContainer.Add(_objectiveCard);

            // Hold-R Reset progress bar
            _resetBarBg = new VisualElement();
            _resetBarBg.pickingMode = PickingMode.Ignore;
            _resetBarBg.style.position = Position.Absolute;
            _resetBarBg.style.bottom = 104;
            _resetBarBg.style.alignSelf = Align.Center;
            _resetBarBg.style.width = 240;
            _resetBarBg.style.height = 14;
            _resetBarBg.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 0.86f);
            _resetBarBg.style.borderTopLeftRadius = 4;
            _resetBarBg.style.borderTopRightRadius = 4;
            _resetBarBg.style.borderBottomLeftRadius = 4;
            _resetBarBg.style.borderBottomRightRadius = 4;
            _resetBarBg.style.display = DisplayStyle.None;

            _resetBarFill = new VisualElement();
            _resetBarFill.pickingMode = PickingMode.Ignore;
            _resetBarFill.style.height = 14;
            _resetBarFill.style.width = Length.Percent(0f);
            _resetBarFill.style.backgroundColor = new Color(0.95f, 0.68f, 0.22f, 1f);
            _resetBarFill.style.borderTopLeftRadius = 4;
            _resetBarFill.style.borderTopRightRadius = 4;
            _resetBarFill.style.borderBottomLeftRadius = 4;
            _resetBarFill.style.borderBottomRightRadius = 4;
            _resetBarBg.Add(_resetBarFill);
            _hudContainer.Add(_resetBarBg);

            // Victory banner
            _victoryBanner = new VisualElement();
            _victoryBanner.pickingMode = PickingMode.Ignore;
            _victoryBanner.style.position = Position.Absolute;
            _victoryBanner.style.top = 72;
            _victoryBanner.style.alignSelf = Align.Center;
            _victoryBanner.style.backgroundColor = new Color(0.10f, 0.34f, 0.22f, 0.92f);
            _victoryBanner.style.borderTopLeftRadius = 8;
            _victoryBanner.style.borderTopRightRadius = 8;
            _victoryBanner.style.borderBottomLeftRadius = 8;
            _victoryBanner.style.borderBottomRightRadius = 8;
            _victoryBanner.style.paddingLeft = 20;
            _victoryBanner.style.paddingRight = 20;
            _victoryBanner.style.paddingTop = 12;
            _victoryBanner.style.paddingBottom = 12;
            _victoryBanner.style.display = DisplayStyle.None;

            _victoryText = new Label();
            _victoryText.pickingMode = PickingMode.Ignore;
            _victoryText.style.color = Color.white;
            _victoryText.style.fontSize = 18;
            _victoryText.style.unityFontStyleAndWeight = FontStyle.Bold;
            _victoryBanner.Add(_victoryText);
            _hudContainer.Add(_victoryBanner);
        }

        private void UpdateObjectiveAndResetUI()
        {
            if (_objectiveCard != null && _objectiveText != null)
            {
                if (showObjectiveChecklist && puzzleDoor != null)
                {
                    bool pOk = puzzleDoor.ArePlatesSatisfied;
                    bool kOk = puzzleDoor.AreSocketsSatisfied;
                    bool uOk = puzzleDoor.AreUVSensorsSatisfied;

                    string doorState = puzzleDoor.IsOpen ? "DOOR OPEN — EXIT NORTH" : $"{puzzleDoor.SatisfiedCount}/{puzzleDoor.TotalConditionCount} LOCKS";
                    _objectiveText.text =
                        $"ARCHIVE EXIT ({doorState})\n" +
                        $"{(pOk ? "[✓]" : "[ ]")} Weight Plate (>=10 kg)\n" +
                        $"{(kOk ? "[✓]" : "[ ]")} Archive Key Socket\n" +
                        $"{(uOk ? "[✓]" : "[ ]")} UV Security Lock\n" +
                        $"Hold [R] Reset Unsolved Props";
                    _objectiveCard.style.display = DisplayStyle.Flex;
                }
                else
                {
                    _objectiveCard.style.display = DisplayStyle.None;
                }
            }

            if (_resetBarBg != null && _resetBarFill != null)
            {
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

            if (_victoryBanner != null && _victoryText != null)
            {
                if (exitGoalTrigger != null && exitGoalTrigger.IsCompleted)
                {
                    _victoryText.text = $"{victoryMessage}  ({exitGoalTrigger.ElapsedSeconds:F1}s)";
                    _victoryBanner.style.display = DisplayStyle.Flex;
                }
                else
                {
                    _victoryBanner.style.display = DisplayStyle.None;
                }
            }
        }

        private void UpdateDiegeticPrompt()
        {
            PossessionState state = possessionManager.CurrentState;
            TargetSelector selector = possessionManager.Selector;
            PossessableObject target = selector != null ? selector.BestTarget : null;
            bool resonanceHeld = inputRouter != null && inputRouter.IsResonanceHeld;

            bool show = target != null &&
                        (state == PossessionState.Spirit || (state == PossessionState.Possessed && resonanceHeld));

            if (!show || Camera.main == null)
            {
                _promptContainer.style.display = DisplayStyle.None;
                return;
            }

            Vector3 worldPos = target.WorldBounds.center + Vector3.up * (target.WorldBounds.extents.y + 0.45f);
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.1f)
            {
                _promptContainer.style.display = DisplayStyle.None;
                return;
            }

            _promptLabel.text = state == PossessionState.Spirit
                ? $"[E] Possess {target.DisplayName}"
                : $"[E] Spirit Hop → {target.DisplayName}";

            float panelW = _root.resolvedStyle.width > 1f ? _root.resolvedStyle.width : Screen.width;
            float panelH = _root.resolvedStyle.height > 1f ? _root.resolvedStyle.height : Screen.height;

            float x = Mathf.Clamp((screenPos.x / Screen.width) * panelW - 70f, 12f, Mathf.Max(12f, panelW - 210f));
            float y = Mathf.Clamp(((Screen.height - screenPos.y) / Screen.height) * panelH - 28f, 12f, Mathf.Max(12f, panelH - 60f));

            _promptContainer.style.left = x;
            _promptContainer.style.top = y;
            _promptContainer.style.display = DisplayStyle.Flex;
        }

        private void UpdateControlsBar()
        {
            if (_bodyBadgeLabel == null || _controlsLabel == null || possessionManager == null)
                return;

            PossessionState state = possessionManager.CurrentState;
            if (state == PossessionState.Possessed && possessionManager.ActiveObject != null)
            {
                _bodyBadgeLabel.text = $"BODY: {possessionManager.ActiveObject.DisplayName.ToUpperInvariant()}";
                _bodyBadgeLabel.style.color = new Color(1f, 0.85f, 0.35f, 1f);
                string hint = possessionManager.ActiveObject.Controller != null
                    ? possessionManager.ActiveObject.Controller.ControlsHint
                    : "WASD Move  |  LMB Primary  |  F Secondary";
                _controlsLabel.text = $"{hint}  |  RMB+E Hop  |  Q Release  |  Esc Pause  |  F3 Debug";
            }
            else if (possessionManager.IsTransitioning)
            {
                _bodyBadgeLabel.text = $"BODY: {state.ToString().ToUpperInvariant()}...";
                _bodyBadgeLabel.style.color = new Color(0.75f, 0.85f, 1f, 1f);
                _controlsLabel.text = "Transitioning...";
            }
            else
            {
                _bodyBadgeLabel.text = "BODY: SPIRIT";
                _bodyBadgeLabel.style.color = new Color(0.45f, 0.92f, 1f, 1f);
                _controlsLabel.text = "WASD Hover  |  Mouse Orbit  |  Space Dash  |  Hold RMB Resonance  |  E Possess  |  Esc Pause  |  F3 Debug";
            }
        }

        private void OnStateChanged(PossessionState _)
        {
            UpdateControlsBar();
        }

        private void OnExitBlocked(string reason)
        {
            if (_toastLabel != null)
                _toastLabel.text = "Exit Blocked — Self-Right [Space] or Spirit Hop [RMB+E]";
            _toastUntilTime = Time.unscaledTime + 1.8f;
        }

        private void UpdateToast()
        {
            if (_toastContainer == null)
                return;
            _toastContainer.style.display = Time.unscaledTime < _toastUntilTime ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
