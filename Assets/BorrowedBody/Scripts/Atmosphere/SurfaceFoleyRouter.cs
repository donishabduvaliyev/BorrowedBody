using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    /// <summary>
    /// Subscribes to SoundBus for live diagnostics and plays synthesized puzzle feedback cues.
    /// </summary>
    public sealed class SurfaceFoleyRouter : MonoBehaviour
    {
        [SerializeField] private SoundBus soundBus;

        public string LastNoiseSummary { get; private set; } = "None";

        private void OnEnable()
        {
            if (soundBus != null)
                soundBus.NoiseEmitted += OnNoiseEmitted;
        }

        private void OnDisable()
        {
            if (soundBus != null)
                soundBus.NoiseEmitted -= OnNoiseEmitted;
        }

        public void Configure(SoundBus bus)
        {
            if (soundBus != null && isActiveAndEnabled)
                soundBus.NoiseEmitted -= OnNoiseEmitted;
            soundBus = bus;
            if (soundBus != null && isActiveAndEnabled)
                soundBus.NoiseEmitted += OnNoiseEmitted;
        }

        public static void PlayFeedbackCue(FeedbackCueType cue, Vector3 position, float volume = 0.55f)
        {
            AudioClip clip = ProceduralAudioBank.GetFeedbackCueClip(cue);
            ProceduralAudioBank.PlayClipAtPoint(clip, position, volume, 1.0f);
        }

        private void OnNoiseEmitted(NoiseEvent evt)
        {
            LastNoiseSummary = $"{evt.Surface} ({evt.Intensity:F2})";
        }
    }
}
