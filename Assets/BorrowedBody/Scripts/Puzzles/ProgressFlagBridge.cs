using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Reusable persistence bridge connecting a stopper, drainable sump, or multi-socket
    /// completion condition to WorldProgressState flags and shortcuts.
    /// </summary>
    public sealed class ProgressFlagBridge : MonoBehaviour
    {
        [SerializeField] private SimpleBreakableStopper stopper;
        [SerializeField] private DrainableWaterController drainableWater;
        [SerializeField] private KeySocket[] requiredSockets = Array.Empty<KeySocket>();
        [SerializeField] private PressurePlate pressurePlate;
        [SerializeField] private SunlightBeamReflector sunlightReflector;
        [SerializeField] private string primaryFlag = string.Empty;
        [SerializeField] private string secondaryFlag = string.Empty;
        [SerializeField] private string shortcutId = string.Empty;
        [SerializeField] private Renderer completionLed;

        private bool _socketsCompleted;
        private MaterialPropertyBlock _mpb;

        public bool SocketsCompleted => _socketsCompleted;

        public event Action AllConditionsCompleted;

        public void ConfigureStopper(SimpleBreakableStopper targetStopper, string flag, string shortcut = "")
        {
            if (isActiveAndEnabled) Unsubscribe();
            stopper = targetStopper;
            drainableWater = null;
            requiredSockets = Array.Empty<KeySocket>();
            primaryFlag = flag ?? string.Empty;
            secondaryFlag = string.Empty;
            shortcutId = shortcut ?? string.Empty;
            if (isActiveAndEnabled) Subscribe();
        }

        public void ConfigureDrain(DrainableWaterController targetDrain, string flag, string extraFlag = "")
        {
            if (isActiveAndEnabled) Unsubscribe();
            stopper = null;
            drainableWater = targetDrain;
            requiredSockets = Array.Empty<KeySocket>();
            primaryFlag = flag ?? string.Empty;
            secondaryFlag = extraFlag ?? string.Empty;
            shortcutId = string.Empty;
            if (isActiveAndEnabled) Subscribe();
        }

        public void ConfigureSockets(KeySocket[] sockets, string flag, Renderer led = null)
        {
            if (isActiveAndEnabled) Unsubscribe();
            stopper = null;
            drainableWater = null;
            requiredSockets = sockets ?? Array.Empty<KeySocket>();
            primaryFlag = flag ?? string.Empty;
            secondaryFlag = string.Empty;
            shortcutId = string.Empty;
            completionLed = led;
            _socketsCompleted = false;
            UpdateCompletionLed(false);
            if (isActiveAndEnabled) Subscribe();
        }

        public void ConfigurePlate(PressurePlate plate, string flag, string shortcut = "")
        {
            if (isActiveAndEnabled) Unsubscribe();
            stopper = null;
            drainableWater = null;
            requiredSockets = Array.Empty<KeySocket>();
            sunlightReflector = null;
            pressurePlate = plate;
            primaryFlag = flag ?? string.Empty;
            secondaryFlag = string.Empty;
            shortcutId = shortcut ?? string.Empty;
            if (isActiveAndEnabled) Subscribe();
        }

        public void ConfigureSunlight(SunlightBeamReflector reflector, string flag, string extraFlag = "", string shortcut = "")
        {
            if (isActiveAndEnabled) Unsubscribe();
            stopper = null;
            drainableWater = null;
            requiredSockets = Array.Empty<KeySocket>();
            pressurePlate = null;
            sunlightReflector = reflector;
            primaryFlag = flag ?? string.Empty;
            secondaryFlag = extraFlag ?? string.Empty;
            shortcutId = shortcut ?? string.Empty;
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Start()
        {
            WorldProgressState progress = GameBootstrapper.Instance != null ? GameBootstrapper.Instance.Progress : null;
            if (progress == null)
                return;

            if (stopper != null && !string.IsNullOrWhiteSpace(primaryFlag) && progress.HasFlag(primaryFlag))
                stopper.ForceSetCleared(instant: true);

            if (requiredSockets != null && requiredSockets.Length > 0 && !string.IsNullOrWhiteSpace(primaryFlag) && progress.HasFlag(primaryFlag))
                UpdateCompletionLed(true);
        }

        private void Subscribe()
        {
            if (stopper != null)
                stopper.Cleared += OnStopperCleared;
            if (drainableWater != null)
                drainableWater.DrainCompleted += OnDrainCompleted;
            if (pressurePlate != null)
                pressurePlate.StateChanged += OnPlateStateChanged;
            if (sunlightReflector != null)
                sunlightReflector.Aligned += OnSunlightAligned;
            if (requiredSockets != null)
            {
                for (int i = 0; i < requiredSockets.Length; i++)
                {
                    if (requiredSockets[i] != null)
                        requiredSockets[i].Unlocked += EvaluateSockets;
                }
            }
        }

        private void Unsubscribe()
        {
            if (stopper != null)
                stopper.Cleared -= OnStopperCleared;
            if (drainableWater != null)
                drainableWater.DrainCompleted -= OnDrainCompleted;
            if (pressurePlate != null)
                pressurePlate.StateChanged -= OnPlateStateChanged;
            if (sunlightReflector != null)
                sunlightReflector.Aligned -= OnSunlightAligned;
            if (requiredSockets != null)
            {
                for (int i = 0; i < requiredSockets.Length; i++)
                {
                    if (requiredSockets[i] != null)
                        requiredSockets[i].Unlocked -= EvaluateSockets;
                }
            }
        }

        private void OnStopperCleared()
        {
            CommitFlags();
            AllConditionsCompleted?.Invoke();
        }

        private void OnDrainCompleted()
        {
            CommitFlags();
            AllConditionsCompleted?.Invoke();
        }

        private void OnPlateStateChanged(bool pressed)
        {
            if (!pressed) return;
            CommitFlags();
            AllConditionsCompleted?.Invoke();
        }

        private void OnSunlightAligned()
        {
            CommitFlags();
            AllConditionsCompleted?.Invoke();
        }

        public void EvaluateSockets()
        {
            if (_socketsCompleted || requiredSockets == null || requiredSockets.Length == 0)
                return;

            for (int i = 0; i < requiredSockets.Length; i++)
            {
                if (requiredSockets[i] == null || !requiredSockets[i].IsUnlocked)
                    return;
            }

            _socketsCompleted = true;
            UpdateCompletionLed(true);
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.78f);
            CommitFlags();
            AllConditionsCompleted?.Invoke();
        }

        private void CommitFlags()
        {
            if (GameBootstrapper.Instance == null || GameBootstrapper.Instance.Progress == null)
                return;

            WorldProgressState progress = GameBootstrapper.Instance.Progress;
            bool changed = false;
            if (!string.IsNullOrWhiteSpace(primaryFlag))
                changed |= progress.SetFlag(primaryFlag);
            if (!string.IsNullOrWhiteSpace(secondaryFlag))
                changed |= progress.SetFlag(secondaryFlag);
            if (!string.IsNullOrWhiteSpace(shortcutId))
                changed |= progress.UnlockShortcut(shortcutId);

            if (changed)
                GameBootstrapper.Instance.SaveProgress();
        }

        private void UpdateCompletionLed(bool lit)
        {
            if (completionLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = lit ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.92f, 0.65f, 0.22f);
            completionLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (lit ? 2.0f : 0.35f));
            completionLed.SetPropertyBlock(_mpb);
        }
    }
}
