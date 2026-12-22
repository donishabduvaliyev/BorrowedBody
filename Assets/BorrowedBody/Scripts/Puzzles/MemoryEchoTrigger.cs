using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Non-blocking multi-sensory Memory Echo trigger anchored to a physical object or spot.
    /// Never locks input or hijacks the camera; persists collected echoId in WorldProgressState.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class MemoryEchoTrigger : MonoBehaviour
    {
        [SerializeField] private string echoId = "echo_1_sump";
        [SerializeField] private string echoLabel = "Echo #1";
        [SerializeField] private float echoDurationSeconds = 3.5f;
        [SerializeField] private bool allowReplay = true;
        [SerializeField] private DrainableWaterController requiredDrainedWater;
        [SerializeField] private DualRailDoorController requiredDualRailDoor;
        [SerializeField] private SunlightBeamReflector requiredSunlightReflector;
        [SerializeField] private Light echoAccentLight;
        [SerializeField] private Renderer shimmerRenderer;
        [SerializeField] private ParticleSystem shimmerParticles;
        [SerializeField] private Color shimmerColor = new Color(0.95f, 0.78f, 0.36f);

        private float _elapsed;
        private float _baseLightIntensity;
        private MaterialPropertyBlock _mpb;

        public string EchoId => echoId;
        public string EchoLabel => echoLabel;
        public bool HasTriggered { get; private set; }
        public bool IsPlaying { get; private set; }
        public float PlaybackProgress => echoDurationSeconds > 0f ? Mathf.Clamp01(_elapsed / echoDurationSeconds) : 1f;
        public bool IsUnlocked =>
            (requiredDrainedWater == null || requiredDrainedWater.IsDrained) &&
            (requiredDualRailDoor == null || requiredDualRailDoor.IsOpen) &&
            (requiredSunlightReflector == null || requiredSunlightReflector.IsAligned);

        public void SetPrerequisiteGates(DualRailDoorController railDoor, SunlightBeamReflector sunReflector)
        {
            requiredDualRailDoor = railDoor;
            requiredSunlightReflector = sunReflector;
        }

        public event Action<string> EchoTriggered;
        public event Action<string> EchoCompleted;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (echoAccentLight != null)
                _baseLightIntensity = echoAccentLight.intensity;
        }

        public void Configure(
            string id,
            string label,
            float duration = 3.5f,
            bool replay = true,
            DrainableWaterController drainedGate = null,
            Light accent = null,
            Renderer shimmer = null,
            ParticleSystem particles = null)
        {
            echoId = id;
            echoLabel = label;
            echoDurationSeconds = Mathf.Max(0.1f, duration);
            allowReplay = replay;
            requiredDrainedWater = drainedGate;
            echoAccentLight = accent;
            shimmerRenderer = shimmer;
            shimmerParticles = particles;
            if (echoAccentLight != null)
                _baseLightIntensity = echoAccentLight.intensity;
        }

        private void OnTriggerEnter(Collider other)
        {
            TryTrigger(other);
        }

        public bool TryTrigger(Collider other)
        {
            if (other == null || !IsUnlocked || IsPlaying)
                return false;

            if (HasTriggered && !allowReplay)
                return false;

            bool isSpirit = other.GetComponentInParent<SpiritController>() != null;
            var possessable = other.GetComponentInParent<PossessableObject>();
            bool isPossessedObj = possessable != null && possessable.Controller != null && possessable.Controller.IsPossessed;
            if (!isSpirit && !isPossessedObj)
                return false;

            HasTriggered = true;
            IsPlaying = true;
            _elapsed = 0f;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.UVLockComplete, transform.position, 0.65f);
            if (shimmerParticles != null)
                shimmerParticles.Play();

            if (!string.IsNullOrWhiteSpace(echoId) &&
                GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.CollectEcho(echoId))
            {
                GameBootstrapper.Instance.SaveProgress();
            }

            EchoTriggered?.Invoke(echoId);
            return true;
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            _elapsed += Time.deltaTime;
            float t = PlaybackProgress;
            float envelope = Mathf.Sin(t * Mathf.PI);

            if (echoAccentLight != null)
                echoAccentLight.intensity = _baseLightIntensity + envelope * 8f;

            if (shimmerRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                shimmerRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", shimmerColor * (0.25f + envelope * 2.2f));
                shimmerRenderer.SetPropertyBlock(_mpb);
            }

            if (_elapsed >= echoDurationSeconds)
            {
                IsPlaying = false;
                if (echoAccentLight != null)
                    echoAccentLight.intensity = _baseLightIntensity;
                EchoCompleted?.Invoke(echoId);
            }
        }
    }
}
