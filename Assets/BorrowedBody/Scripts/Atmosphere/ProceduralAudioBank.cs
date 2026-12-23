using System.Collections.Generic;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    public enum FeedbackCueType
    {
        PlateClick,
        SocketLock,
        UVLockComplete,
        DoorSlide,
        RoomCompleteChime,
        ResetWhoosh,
        PowerUp
    }

    /// <summary>
    /// Zero-dependency runtime PCM synthesizer producing cached, crisp surface impact
    /// Foley, puzzle feedback cues, and seamless environmental ambience loops.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ProceduralAudioBank
    {
        private const int SampleRate = 22050;
        private static readonly Dictionary<SurfaceType, AudioClip> s_SurfaceClips = new Dictionary<SurfaceType, AudioClip>();
        private static readonly Dictionary<FeedbackCueType, AudioClip> s_CueClips = new Dictionary<FeedbackCueType, AudioClip>();
        private static AudioClip s_RoomAmbienceClip;
        private static AudioClip s_ElectricalHumClip;
        private static AudioClip s_HvacDroneClip;

        public static AudioClip GetSurfaceImpactClip(SurfaceType surface)
        {
            if (s_SurfaceClips.TryGetValue(surface, out AudioClip cached) && cached != null)
                return cached;

            AudioClip clip = surface switch
            {
                SurfaceType.Wood => SynthesizeKnock($"Impact_Wood", 0.14f, 195f, 110f, 18f, 0.35f),
                SurfaceType.Tile => SynthesizeKnock($"Impact_Tile", 0.09f, 520f, 260f, 34f, 0.45f),
                SurfaceType.Carpet => SynthesizeKnock($"Impact_Carpet", 0.16f, 95f, 55f, 22f, 0.25f),
                SurfaceType.Metal => SynthesizeMetalRing($"Impact_Metal", 0.28f, 680f, 1020f, 11f),
                _ => SynthesizeKnock($"Impact_Concrete", 0.12f, 150f, 90f, 28f, 0.50f)
            };

            s_SurfaceClips[surface] = clip;
            return clip;
        }

        public static AudioClip GetFeedbackCueClip(FeedbackCueType cue)
        {
            if (s_CueClips.TryGetValue(cue, out AudioClip cached) && cached != null)
                return cached;

            AudioClip clip = cue switch
            {
                FeedbackCueType.PlateClick => SynthesizeKnock("Cue_PlateClick", 0.10f, 340f, 210f, 32f, 0.2f),
                FeedbackCueType.SocketLock => SynthesizeChord("Cue_SocketLock", 0.30f, new[] { 440f, 660f }, 8f),
                FeedbackCueType.UVLockComplete => SynthesizeChord("Cue_UVLock", 0.38f, new[] { 523.25f, 783.99f, 1046.5f }, 6f),
                FeedbackCueType.DoorSlide => SynthesizeKnock("Cue_DoorSlide", 0.45f, 110f, 75f, 4.5f, 0.65f),
                FeedbackCueType.RoomCompleteChime => SynthesizeArpeggio("Cue_Complete", 0.65f, new[] { 392f, 493.88f, 587.33f, 783.99f }),
                FeedbackCueType.ResetWhoosh => SynthesizeKnock("Cue_Reset", 0.28f, 420f, 120f, 9f, 0.8f),
                FeedbackCueType.PowerUp => SynthesizeChord("Cue_PowerUp", 0.55f, new[] { 120f, 180f, 240f, 360f }, 3.2f),
                _ => SynthesizeKnock("Cue_Default", 0.10f, 300f, 150f, 25f, 0.3f)
            };

            s_CueClips[cue] = clip;
            return clip;
        }

        public static AudioClip GetRoomAmbienceClip()
        {
            if (s_RoomAmbienceClip != null)
                return s_RoomAmbienceClip;

            const float duration = 2.0f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(1013);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float tone = 0.22f * Mathf.Sin(2f * Mathf.PI * 55f * t);
                float raw = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.96f + raw * 0.04f;
                // Gentle edge crossfade keeps the 2s loop click-free.
                float fade = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.08f);
                data[i] = Mathf.Clamp((tone + lp * 0.75f) * 0.45f * fade, -1f, 1f);
            }

            s_RoomAmbienceClip = AudioClip.Create("Loop_RoomAmbience", samples, 1, SampleRate, false);
            s_RoomAmbienceClip.SetData(data, 0);
            return s_RoomAmbienceClip;
        }

        public static AudioClip GetElectricalHumClip()
        {
            if (s_ElectricalHumClip != null)
                return s_ElectricalHumClip;

            // Exact integer cycles over 2.0s (60 Hz = 120, 120 Hz = 240, 180 Hz = 360) for seamless looping.
            const float duration = 2.0f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float hum = 0.45f * Mathf.Sin(2f * Mathf.PI * 60f * t)
                          + 0.28f * Mathf.Sin(2f * Mathf.PI * 120f * t)
                          + 0.12f * Mathf.Sin(2f * Mathf.PI * 180f * t);
                data[i] = Mathf.Clamp(hum * 0.45f, -1f, 1f);
            }

            s_ElectricalHumClip = AudioClip.Create("Loop_ElectricalHum", samples, 1, SampleRate, false);
            s_ElectricalHumClip.SetData(data, 0);
            return s_ElectricalHumClip;
        }

        public static AudioClip GetHvacDroneClip()
        {
            if (s_HvacDroneClip != null)
                return s_HvacDroneClip;

            const float duration = 2.0f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(2027);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float raw = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.90f + raw * 0.10f;
                float drone = 0.18f * Mathf.Sin(2f * Mathf.PI * 90f * t);
                float fade = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.08f);
                data[i] = Mathf.Clamp((lp * 0.85f + drone) * 0.48f * fade, -1f, 1f);
            }

            s_HvacDroneClip = AudioClip.Create("Loop_HvacDrone", samples, 1, SampleRate, false);
            s_HvacDroneClip.SetData(data, 0);
            return s_HvacDroneClip;
        }

        public static void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume, float pitch)
        {
            if (clip == null || volume <= 0.001f)
                return;

            var go = new GameObject($"OneShot_{clip.name}");
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            AudioChannelRouter.ConfigureOneShot(src, AudioChannel.SFX, volume);
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.spatialBlend = 0.85f;
            src.minDistance = 2f;
            src.maxDistance = 28f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.5f, src.pitch) + 0.05f);
        }

        private static AudioClip SynthesizeKnock(string name, float duration, float startFreq, float endFreq, float decay, float noiseMix)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / samples;
                float env = Mathf.Exp(-decay * t);
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = ((float)rng.NextDouble() * 2f - 1f);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * 0.7f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeMetalRing(string name, float duration, float freqA, float freqB, float decay)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-decay * t);
                float s = 0.55f * Mathf.Sin(2f * Mathf.PI * freqA * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freqB * t);
                data[i] = Mathf.Clamp(s * env * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeChord(string name, float duration, float[] freqs, float decay)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float invCount = 1f / Mathf.Max(1, freqs.Length);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t * 60f) * Mathf.Exp(-decay * t);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                data[i] = Mathf.Clamp(sum * invCount * env * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeArpeggio(string name, float duration, float[] notes)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float noteDur = duration / Mathf.Max(1, notes.Length);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / noteDur));
                float localT = t - noteIdx * noteDur;
                float env = Mathf.Clamp01(localT * 50f) * Mathf.Exp(-6f * localT);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * notes[noteIdx] * t) * env * 0.55f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
