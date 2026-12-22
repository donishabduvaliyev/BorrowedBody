using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Fires the brass pneumatic dispatch slug upward once both the intake KeySocket
    /// holds the slug and the twin ballast PressurePlate is weighted, physically unfolding
    /// the Attic staircase into A03.
    /// </summary>
    public sealed class PneumaticTubeLauncher : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private KeySocket intakeSocket;
        [SerializeField] private PressurePlate ballastPlate;
        [SerializeField] private Transform slugVisual;
        [SerializeField] private Vector3 tubeEndLocalPos = new Vector3(0f, 5.2f, 0f);
        [SerializeField] private Transform atticStairsTransform;
        [SerializeField] private Vector3 unfoldedLocalPos = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private Vector3 unfoldedLocalEuler = new Vector3(28f, 0f, 0f);
        [SerializeField] private float launchDurationSeconds = 0.45f;
        [SerializeField] private string completionFlag = WorldProgressFlags.A02AtticStairsUnfolded;

        private Vector3 _slugStartLocal;
        private Vector3 _stairsFoldedLocalPos;
        private Quaternion _stairsFoldedLocalRot;
        private float _launchTimer;
        private bool _captured;

        public bool IsLaunching { get; private set; }
        public bool IsStairsUnfolded { get; private set; }
        public bool IsSolved => IsStairsUnfolded;

        public event Action Launched;

        private void Awake()
        {
            CaptureOrigins();
        }

        private void Start()
        {
            if (GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                !string.IsNullOrWhiteSpace(completionFlag) &&
                GameBootstrapper.Instance.Progress.HasFlag(completionFlag))
            {
                ForceUnfold();
            }
        }

        public void Configure(
            KeySocket intake,
            PressurePlate ballast,
            Transform slug,
            Vector3 tubeEnd,
            Transform stairs,
            Vector3 openPos,
            Vector3 openEuler,
            string flag = WorldProgressFlags.A02AtticStairsUnfolded,
            float duration = 0.45f)
        {
            intakeSocket = intake;
            ballastPlate = ballast;
            slugVisual = slug;
            tubeEndLocalPos = tubeEnd;
            atticStairsTransform = stairs;
            unfoldedLocalPos = openPos;
            unfoldedLocalEuler = openEuler;
            completionFlag = flag;
            launchDurationSeconds = Mathf.Max(0.05f, duration);
            _captured = false;
            CaptureOrigins();
        }

        private void CaptureOrigins()
        {
            if (_captured) return;
            _captured = true;
            if (slugVisual != null) _slugStartLocal = slugVisual.localPosition;
            if (atticStairsTransform != null)
            {
                _stairsFoldedLocalPos = atticStairsTransform.localPosition;
                _stairsFoldedLocalRot = atticStairsTransform.localRotation;
            }
        }

        private void FixedUpdate()
        {
            if (IsStairsUnfolded)
                return;

            if (!IsLaunching && intakeSocket != null && ballastPlate != null && intakeSocket.IsUnlocked && ballastPlate.IsPressed)
            {
                CaptureOrigins();
                IsLaunching = true;
                _launchTimer = 0f;
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PowerUp, transform.position, 0.8f);
            }

            if (IsLaunching)
            {
                _launchTimer += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(_launchTimer / Mathf.Max(0.05f, launchDurationSeconds));
                if (slugVisual != null)
                    slugVisual.localPosition = Vector3.Lerp(_slugStartLocal, tubeEndLocalPos, t);

                if (t >= 1f)
                    CompleteLaunch();
            }
        }

        private void CompleteLaunch()
        {
            IsLaunching = false;
            IsStairsUnfolded = true;
            if (atticStairsTransform != null)
            {
                atticStairsTransform.localPosition = unfoldedLocalPos;
                atticStairsTransform.localRotation = Quaternion.Euler(unfoldedLocalEuler);
            }
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.78f);

            if (!string.IsNullOrWhiteSpace(completionFlag) &&
                GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.SetFlag(completionFlag))
            {
                GameBootstrapper.Instance.SaveProgress();
            }

            Launched?.Invoke();
        }

        public void ForceUnfold()
        {
            CaptureOrigins();
            IsLaunching = false;
            IsStairsUnfolded = true;
            if (slugVisual != null) slugVisual.localPosition = tubeEndLocalPos;
            if (atticStairsTransform != null)
            {
                atticStairsTransform.localPosition = unfoldedLocalPos;
                atticStairsTransform.localRotation = Quaternion.Euler(unfoldedLocalEuler);
            }
        }

        public void CaptureInitialState() => CaptureOrigins();

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsStairsUnfolded)
                return;

            IsLaunching = false;
            IsStairsUnfolded = false;
            _launchTimer = 0f;
            if (slugVisual != null) slugVisual.localPosition = _slugStartLocal;
            if (atticStairsTransform != null)
            {
                atticStairsTransform.localPosition = _stairsFoldedLocalPos;
                atticStairsTransform.localRotation = _stairsFoldedLocalRot;
            }
        }
    }
}
