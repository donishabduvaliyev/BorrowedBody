using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Smoothly drains a flooded sump pit once its configured physical pipe prerequisites
    /// (clog removal, pipe trough float switch, prime treadle) are simultaneously satisfied.
    /// Never re-floods after completion unless forceResetSolved is requested.
    /// </summary>
    public sealed class DrainableWaterController : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private ClogSocket clogPipe;
        [SerializeField] private PipeTroughSwitch troughPipe;
        [SerializeField] private PressurePlate primeTreadle;
        [SerializeField] private Transform waterSurface;
        [SerializeField] private Collider waterHazardCollider;
        [SerializeField] private float drainDepth = 1.8f;
        [SerializeField] private float drainDurationSeconds = 4.0f;
        [SerializeField] private string completionProgressFlag = "m03_sump_drained";

        private Vector3 _initialWaterLocalPos;
        private bool _captured;

        public bool IsDraining { get; private set; }
        public bool IsDrained { get; private set; }
        public bool IsSolved => IsDrained;
        public float DrainProgress { get; private set; }
        public int SatisfiedCount { get; private set; }
        public int TotalRequiredCount { get; private set; }

        public event Action DrainStarted;
        public event Action DrainCompleted;

        private void Awake()
        {
            CaptureWaterOrigin();
            EvaluatePrerequisites();
        }

        public void Configure(
            ClogSocket clog,
            PipeTroughSwitch trough,
            PressurePlate treadle,
            Transform surface,
            Collider hazard,
            float depth = 1.8f,
            float duration = 4.0f,
            string progressFlag = "m03_sump_drained")
        {
            clogPipe = clog;
            troughPipe = trough;
            primeTreadle = treadle;
            waterSurface = surface;
            waterHazardCollider = hazard;
            drainDepth = Mathf.Max(0.1f, depth);
            drainDurationSeconds = Mathf.Max(0.05f, duration);
            completionProgressFlag = progressFlag;

            _captured = false;
            CaptureWaterOrigin();
            EvaluatePrerequisites();
        }

        private void CaptureWaterOrigin()
        {
            if (_captured || waterSurface == null)
                return;
            _captured = true;
            _initialWaterLocalPos = waterSurface.localPosition;
        }

        private void FixedUpdate()
        {
            if (!IsDraining && !IsDrained)
                EvaluatePrerequisites();

            if (IsDraining)
                AdvanceDrain(Time.fixedDeltaTime);
        }

        public void EvaluatePrerequisites()
        {
            int total = 0;
            int satisfied = 0;

            if (clogPipe != null)
            {
                total++;
                if (clogPipe.IsCleared) satisfied++;
            }
            if (troughPipe != null)
            {
                total++;
                if (troughPipe.IsActivated) satisfied++;
            }
            if (primeTreadle != null)
            {
                total++;
                if (primeTreadle.IsPressed) satisfied++;
            }

            TotalRequiredCount = total;
            SatisfiedCount = satisfied;

            if (total > 0 && satisfied == total && !IsDraining && !IsDrained)
            {
                CaptureWaterOrigin();
                IsDraining = true;
                DrainProgress = 0f;
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PowerUp, transform.position, 0.72f);
                DrainStarted?.Invoke();
            }
        }

        private void AdvanceDrain(float dt)
        {
            DrainProgress = Mathf.Clamp01(DrainProgress + dt / Mathf.Max(0.05f, drainDurationSeconds));
            if (waterSurface != null)
                waterSurface.localPosition = _initialWaterLocalPos - Vector3.up * (drainDepth * DrainProgress);

            if (DrainProgress >= 1f)
            {
                IsDraining = false;
                IsDrained = true;

                if (waterHazardCollider != null)
                    waterHazardCollider.enabled = false;

                if (!string.IsNullOrWhiteSpace(completionProgressFlag) &&
                    GameBootstrapper.Instance != null &&
                    GameBootstrapper.Instance.Progress != null &&
                    GameBootstrapper.Instance.Progress.SetFlag(completionProgressFlag))
                {
                    GameBootstrapper.Instance.SaveProgress();
                }

                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.75f);
                DrainCompleted?.Invoke();
            }
        }

        public void CaptureInitialState()
        {
            CaptureWaterOrigin();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsDrained)
                return;

            IsDraining = false;
            IsDrained = false;
            DrainProgress = 0f;
            CaptureWaterOrigin();

            if (waterSurface != null)
                waterSurface.localPosition = _initialWaterLocalPos;

            if (waterHazardCollider != null)
                waterHazardCollider.enabled = true;

            EvaluatePrerequisites();
        }
    }
}
