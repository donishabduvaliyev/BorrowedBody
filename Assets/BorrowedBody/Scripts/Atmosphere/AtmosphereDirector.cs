using System;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    public readonly struct BuildingReactionEvent
    {
        public readonly string EventType;
        public readonly Vector3 WorldPosition;
        public readonly int TensionTier;

        public BuildingReactionEvent(string eventType, Vector3 worldPosition, int tensionTier)
        {
            EventType = eventType;
            WorldPosition = worldPosition;
            TensionTier = tensionTier;
        }
    }

    /// <summary>
    /// Reactive Building Director driving Release 1 psychological unease without humanoid AI.
    /// Exposes BuildingReactionFired as an abstract hook for future Release 2 Caretaker AI,
    /// plus a Silence Override mode for A03's quiet discovery beat.
    /// </summary>
    public sealed class AtmosphereDirector : MonoBehaviour
    {
        [SerializeField] private ObjectDisplacementTracker displacementTracker;
        [SerializeField] private float reactionCooldownSeconds = 12f;
        [SerializeField] private Light[] subtleFlickerLights = Array.Empty<Light>();

        private float _lastReactionTime = float.NegativeInfinity;
        private float[] _baseLightIntensities = Array.Empty<float>();

        public int TensionTier { get; private set; }
        public bool IsSilenceOverrideActive { get; private set; }
        public int ReactionEventCount { get; private set; }

        public event Action<BuildingReactionEvent> BuildingReactionFired;

        public static int ComputeTensionTier(int hubRevisits, int echoCount, int displacedCount)
        {
            if (echoCount >= 3)
                return 3;
            if (echoCount >= 2 || hubRevisits >= 2)
                return 2;
            if (echoCount >= 1 || hubRevisits >= 1 || displacedCount >= 2)
                return 1;
            return 0;
        }

        public void Configure(ObjectDisplacementTracker tracker, float cooldownSeconds = 12f, Light[] flickerLights = null)
        {
            if (isActiveAndEnabled && displacementTracker != null)
                displacementTracker.ObjectDisplaced -= OnObjectDisplaced;

            displacementTracker = tracker;
            reactionCooldownSeconds = Mathf.Max(0f, cooldownSeconds);
            subtleFlickerLights = flickerLights ?? Array.Empty<Light>();
            CacheBaseLightIntensities();

            if (isActiveAndEnabled && displacementTracker != null)
                displacementTracker.ObjectDisplaced += OnObjectDisplaced;
        }

        private void Awake()
        {
            CacheBaseLightIntensities();
            RefreshTensionTier();
        }

        private void OnEnable()
        {
            if (displacementTracker != null)
                displacementTracker.ObjectDisplaced += OnObjectDisplaced;
        }

        private void OnDisable()
        {
            if (displacementTracker != null)
                displacementTracker.ObjectDisplaced -= OnObjectDisplaced;
        }

        public void SetSilenceOverride(bool silent)
        {
            IsSilenceOverrideActive = silent;
            if (silent)
            {
                for (int i = 0; i < subtleFlickerLights.Length; i++)
                {
                    if (subtleFlickerLights[i] != null && i < _baseLightIntensities.Length)
                        subtleFlickerLights[i].intensity = _baseLightIntensities[i] * 0.25f;
                }
            }
            else
            {
                for (int i = 0; i < subtleFlickerLights.Length; i++)
                {
                    if (subtleFlickerLights[i] != null && i < _baseLightIntensities.Length)
                        subtleFlickerLights[i].intensity = _baseLightIntensities[i];
                }
            }
        }

        public void RefreshTensionTier()
        {
            int revisits = 0;
            int echoes = 0;
            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.Progress != null)
            {
                revisits = GameBootstrapper.Instance.Progress.HubRevisitCount;
                echoes = GameBootstrapper.Instance.Progress.CollectedEchoIds.Count;
            }
            int displaced = displacementTracker != null ? displacementTracker.DisplacedCount : 0;
            TensionTier = ComputeTensionTier(revisits, echoes, displaced);
        }

        public bool TriggerReaction(string eventType, Vector3 worldPos, bool ignoreCooldown = false)
        {
            if (IsSilenceOverrideActive)
                return false;

            if (!ignoreCooldown && Time.unscaledTime - _lastReactionTime < reactionCooldownSeconds)
                return false;

            _lastReactionTime = Time.unscaledTime;
            RefreshTensionTier();
            ReactionEventCount++;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, worldPos, 0.28f);
            BuildingReactionFired?.Invoke(new BuildingReactionEvent(eventType, worldPos, TensionTier));
            return true;
        }

        private void OnObjectDisplaced(string label, Vector3 pos, float distance)
        {
            TriggerReaction($"ObjectDisturbed:{label}", pos);
        }

        private void CacheBaseLightIntensities()
        {
            _baseLightIntensities = new float[subtleFlickerLights.Length];
            for (int i = 0; i < subtleFlickerLights.Length; i++)
                _baseLightIntensities[i] = subtleFlickerLights[i] != null ? subtleFlickerLights[i].intensity : 1f;
        }
    }
}
