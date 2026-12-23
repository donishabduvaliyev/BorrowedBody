using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Routes Music, SFX, and Ambient audio through independent channel multipliers
    /// and optionally binds AudioMixer groups/exposed attenuation parameters.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AudioChannelRouter
    {
        private struct LoopEntry
        {
            public AudioSource Source;
            public AudioChannel Channel;
            public float BaseVolume;
        }

        private static AudioMixer s_Mixer;
        private static AudioMixerGroup s_MusicGroup;
        private static AudioMixerGroup s_SfxGroup;
        private static AudioMixerGroup s_AmbientGroup;

        private static float s_MusicVolume = 0.75f;
        private static float s_SfxVolume = 0.90f;
        private static float s_AmbientVolume = 0.85f;

        private static readonly List<LoopEntry> s_Loops = new List<LoopEntry>();

        public static AudioMixer ActiveMixer => s_Mixer;

        public static void RegisterMixer(AudioMixer mixer)
        {
            s_Mixer = mixer;
            if (mixer == null)
            {
                s_MusicGroup = null;
                s_SfxGroup = null;
                s_AmbientGroup = null;
                return;
            }

            s_MusicGroup = FindGroup(mixer, "Music");
            s_SfxGroup = FindGroup(mixer, "SFX");
            s_AmbientGroup = FindGroup(mixer, "Ambient");
            ApplyMixerParams(AudioListener.volume);
        }

        public static void SetChannelVolumes(float master, float music, float sfx, float ambient)
        {
            s_MusicVolume = Mathf.Clamp01(music);
            s_SfxVolume = Mathf.Clamp01(sfx);
            s_AmbientVolume = Mathf.Clamp01(ambient);

            AudioListener.volume = Mathf.Clamp01(master);
            ApplyMixerParams(AudioListener.volume);
            RefreshLoops();
        }

        public static float GetChannelMultiplier(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Music => s_MusicVolume,
                AudioChannel.SFX => s_SfxVolume,
                AudioChannel.Ambient => s_AmbientVolume,
                _ => 1f
            };
        }

        public static AudioMixerGroup GetGroup(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Music => s_MusicGroup,
                AudioChannel.SFX => s_SfxGroup,
                AudioChannel.Ambient => s_AmbientGroup,
                _ => null
            };
        }

        public static void ConfigureOneShot(AudioSource src, AudioChannel channel, float baseVolume)
        {
            if (src == null)
                return;

            AudioMixerGroup group = GetGroup(channel);
            if (group != null)
            {
                src.outputAudioMixerGroup = group;
                src.volume = Mathf.Clamp01(baseVolume);
            }
            else
            {
                src.volume = Mathf.Clamp01(baseVolume * GetChannelMultiplier(channel));
            }
        }

        public static void RegisterLoop(AudioSource src, AudioChannel channel, float baseVolume)
        {
            if (src == null)
                return;

            for (int i = s_Loops.Count - 1; i >= 0; i--)
            {
                if (s_Loops[i].Source == null)
                    s_Loops.RemoveAt(i);
                else if (s_Loops[i].Source == src)
                {
                    s_Loops[i] = new LoopEntry { Source = src, Channel = channel, BaseVolume = baseVolume };
                    ApplyLoopVolume(s_Loops[i]);
                    return;
                }
            }

            var entry = new LoopEntry { Source = src, Channel = channel, BaseVolume = baseVolume };
            s_Loops.Add(entry);
            ApplyLoopVolume(entry);
        }

        public static void RefreshLoops()
        {
            for (int i = s_Loops.Count - 1; i >= 0; i--)
            {
                if (s_Loops[i].Source == null)
                {
                    s_Loops.RemoveAt(i);
                    continue;
                }
                ApplyLoopVolume(s_Loops[i]);
            }
        }

        private static void ApplyLoopVolume(LoopEntry entry)
        {
            if (entry.Source == null)
                return;
            AudioMixerGroup group = GetGroup(entry.Channel);
            if (group != null)
            {
                entry.Source.outputAudioMixerGroup = group;
                entry.Source.volume = Mathf.Clamp01(entry.BaseVolume);
            }
            else
            {
                entry.Source.volume = Mathf.Clamp01(entry.BaseVolume * GetChannelMultiplier(entry.Channel));
            }
        }

        private static void ApplyMixerParams(float master)
        {
            if (s_Mixer == null)
                return;
            s_Mixer.SetFloat("MasterVol", LinearToDecibels(master));
            s_Mixer.SetFloat("MusicVol", LinearToDecibels(s_MusicVolume));
            s_Mixer.SetFloat("SFXVol", LinearToDecibels(s_SfxVolume));
            s_Mixer.SetFloat("AmbientVol", LinearToDecibels(s_AmbientVolume));
        }

        private static float LinearToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(Mathf.Clamp01(linear)) * 20f;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }
    }
}
