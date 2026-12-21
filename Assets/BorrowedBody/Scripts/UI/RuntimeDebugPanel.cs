using BorrowedBody.Atmosphere;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BorrowedBody.UI
{
    /// <summary>
    /// Development-only UI Toolkit runtime diagnostic overlay toggled with F3.
    /// Automatically disabled in non-development release builds via Debug.isDebugBuild.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class RuntimeDebugPanel : MonoBehaviour
    {
        [SerializeField] private PossessionManager possessionManager;
        [SerializeField] private bool startVisible;

        private PuzzleDoor _puzzleDoor;
        private RoomResetController _resetController;
        private SurfaceFoleyRouter _foleyRouter;
        private VisualElement _panel;
        private Label _text;
        private bool _visible;

        private void Awake()
        {
            if (!Debug.isDebugBuild && !Application.isEditor)
            {
                enabled = false;
                return;
            }

            _visible = startVisible;
            if (possessionManager == null)
                possessionManager = FindAnyObjectByType<PossessionManager>();
            _puzzleDoor = FindAnyObjectByType<PuzzleDoor>();
            _resetController = FindAnyObjectByType<RoomResetController>();
            _foleyRouter = FindAnyObjectByType<SurfaceFoleyRouter>();
        }

        private void OnEnable()
        {
            if (!Debug.isDebugBuild && !Application.isEditor)
                return;

            var doc = GetComponent<UIDocument>();
            if (doc == null || doc.rootVisualElement == null)
                return;

            _panel = new VisualElement();
            _panel.pickingMode = PickingMode.Ignore;
            _panel.style.position = Position.Absolute;
            _panel.style.top = 12;
            _panel.style.left = 12;
            _panel.style.paddingLeft = 10;
            _panel.style.paddingRight = 10;
            _panel.style.paddingTop = 8;
            _panel.style.paddingBottom = 8;
            _panel.style.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 0.84f);
            _panel.style.borderTopLeftRadius = 5;
            _panel.style.borderTopRightRadius = 5;
            _panel.style.borderBottomLeftRadius = 5;
            _panel.style.borderBottomRightRadius = 5;
            _panel.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;

            _text = new Label();
            _text.pickingMode = PickingMode.Ignore;
            _text.style.color = new Color(0.85f, 0.96f, 0.88f, 1f);
            _text.style.fontSize = 11;
            _panel.Add(_text);

            doc.rootVisualElement.Add(_panel);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                _visible = !_visible;
                if (_panel != null)
                    _panel.style.display = _visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!_visible || _text == null || possessionManager == null)
                return;

            var sel = possessionManager.Selector;
            var exit = possessionManager.ExitSolver;
            var sp = possessionManager.Spirit;
            var active = possessionManager.ActiveObject;
            var activeRb = active != null && active.Controller != null ? active.Controller.Body : (sp != null ? sp.Body : null);

            string targetName = sel != null && sel.BestTarget != null ? sel.BestTarget.DisplayName : "None";
            float targetScore = sel != null ? sel.BestTargetScore : -1f;
            int candCount = sel != null ? sel.CandidateCount : 0;
            bool saturated = sel != null && sel.BufferSaturated;
            Vector3 linVel = activeRb != null ? activeRb.linearVelocity : Vector3.zero;
            Vector3 angVel = activeRb != null ? activeRb.angularVelocity : Vector3.zero;
            string groundStr = sp != null
                ? $"rays={sp.ValidGroundRayCount}/5 dist={sp.CurrentHoverDistance:F2}m grounded={sp.IsGrounded} missing={sp.IsMissingGround}"
                : "n/a";
            string crumbStr = sp != null && sp.Breadcrumbs != null
                ? sp.Breadcrumbs.LastSafePosition.ToString("F2")
                : "n/a";

            string puzzleStr = _puzzleDoor != null
                ? $"Locks: {_puzzleDoor.SatisfiedCount}/{_puzzleDoor.TotalConditionCount} Open={_puzzleDoor.IsOpen}"
                : "n/a";
            string resetStr = _resetController != null
                ? $"hold={_resetController.HoldProgress:P0} count={_resetController.ResetCount}"
                : "n/a";
            string noiseStr = _foleyRouter != null ? _foleyRouter.LastNoiseSummary : "n/a";

            _text.text =
                $"[BORROWED BODY DEBUG — F3]\n" +
                $"State: {possessionManager.CurrentState} | Active: {(active != null ? active.DisplayName : "Spirit")}\n" +
                $"Target: {targetName} (score={targetScore:F2}, candidates={candCount}, sat={saturated})\n" +
                $"Body Vel: {linVel.magnitude:F2} m/s {linVel:F1} | AngVel: {angVel.magnitude:F2} rad/s\n" +
                $"Rejected: {possessionManager.RejectedTransitionRequests} | Rollbacks: {possessionManager.RollbackCount}\n" +
                $"SafeExit: {(exit != null ? exit.LastSummary : "n/a")}\n" +
                $"Spirit Ground: {groundStr}\n" +
                $"Breadcrumb: {crumbStr}\n" +
                $"Puzzle: {puzzleStr} | Reset: {resetStr}\n" +
                $"LastNoise: {noiseStr}";
        }
    }
}
