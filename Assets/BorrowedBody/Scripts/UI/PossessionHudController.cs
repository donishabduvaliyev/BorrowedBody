using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Possession;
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

        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _promptContainer;
        private Label _promptLabel;
        private Label _bodyBadgeLabel;
        private Label _controlsLabel;
        private VisualElement _toastContainer;
        private Label _toastLabel;
        private float _toastUntilTime;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            if (possessionManager == null)
                possessionManager = FindAnyObjectByType<PossessionManager>();
            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();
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

            UpdateDiegeticPrompt();
            UpdateControlsBar();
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
                _controlsLabel.text = $"{hint}  |  RMB+E Hop  |  Q Release  |  F3 Debug";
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
                _controlsLabel.text = "WASD Hover  |  Mouse Orbit  |  Space Dash  |  Hold RMB Resonance  |  E Possess  |  F3 Debug";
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
