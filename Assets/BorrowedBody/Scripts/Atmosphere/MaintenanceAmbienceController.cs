using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    /// <summary>
    /// Manages persistent, zero-allocation ambient audio loops for the Maintenance Wing:
    /// subtle base utility room tone, spatialized electrical transformer hum, and HVAC air drone.
    /// </summary>
    public sealed class MaintenanceAmbienceController : MonoBehaviour
    {
        [SerializeField] private Transform breakerAudioAnchor;
        [SerializeField] private Transform hvacAudioAnchor;
        [Range(0f, 0.5f)] [SerializeField] private float baseRoomVolume = 0.07f;
        [Range(0f, 0.5f)] [SerializeField] private float electricalHumVolume = 0.16f;
        [Range(0f, 0.5f)] [SerializeField] private float hvacDroneVolume = 0.14f;
        [SerializeField] private float fadeSpeed = 1.6f;

        private AudioSource _baseRoomSource;
        private AudioSource _electricalHumSource;
        private AudioSource _hvacDroneSource;
        private bool _powerRestored;

        public bool IsPowerRestored => _powerRestored;
        public float ElectricalHumTargetVolume => _powerRestored ? electricalHumVolume : 0f;
        public float HvacDroneTargetVolume => _powerRestored ? hvacDroneVolume : 0f;

        private void Awake()
        {
            BuildSources();
        }

        public void Configure(Transform breakerAnchor, Transform hvacAnchor)
        {
            breakerAudioAnchor = breakerAnchor;
            hvacAudioAnchor = hvacAnchor;
            if (_electricalHumSource != null && breakerAudioAnchor != null)
                _electricalHumSource.transform.position = breakerAudioAnchor.position;
            if (_hvacDroneSource != null && hvacAudioAnchor != null)
                _hvacDroneSource.transform.position = hvacAudioAnchor.position;
        }

        public void SetPowerRestored(bool restored)
        {
            _powerRestored = restored;
            if (_electricalHumSource != null && restored && !_electricalHumSource.isPlaying)
                _electricalHumSource.Play();
            if (_hvacDroneSource != null && restored && !_hvacDroneSource.isPlaying)
                _hvacDroneSource.Play();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float ambMult = AudioChannelRouter.GetChannelMultiplier(AudioChannel.Ambient);
            if (_baseRoomSource != null)
            {
                var grp = AudioChannelRouter.GetGroup(AudioChannel.Ambient);
                if (grp != null) _baseRoomSource.outputAudioMixerGroup = grp;
                _baseRoomSource.volume = grp != null ? baseRoomVolume : baseRoomVolume * ambMult;
            }
            if (_electricalHumSource != null)
            {
                var grp = AudioChannelRouter.GetGroup(AudioChannel.Ambient);
                if (grp != null) _electricalHumSource.outputAudioMixerGroup = grp;
                float target = grp != null ? ElectricalHumTargetVolume : ElectricalHumTargetVolume * ambMult;
                _electricalHumSource.volume = Mathf.MoveTowards(_electricalHumSource.volume, target, fadeSpeed * electricalHumVolume * dt);
            }
            if (_hvacDroneSource != null)
            {
                var grp = AudioChannelRouter.GetGroup(AudioChannel.Ambient);
                if (grp != null) _hvacDroneSource.outputAudioMixerGroup = grp;
                float target = grp != null ? HvacDroneTargetVolume : HvacDroneTargetVolume * ambMult;
                _hvacDroneSource.volume = Mathf.MoveTowards(_hvacDroneSource.volume, target, fadeSpeed * hvacDroneVolume * dt);
            }
        }

        private void BuildSources()
        {
            _baseRoomSource = CreateLoopSource("Loop_BaseRoomTone", transform, ProceduralAudioBank.GetRoomAmbienceClip(), spatial: false, startVolume: baseRoomVolume);
            _baseRoomSource.Play();

            Transform breakerTarget = breakerAudioAnchor != null ? breakerAudioAnchor : transform;
            _electricalHumSource = CreateLoopSource("Loop_ElectricalHum", breakerTarget, ProceduralAudioBank.GetElectricalHumClip(), spatial: true, startVolume: 0f);

            Transform hvacTarget = hvacAudioAnchor != null ? hvacAudioAnchor : transform;
            _hvacDroneSource = CreateLoopSource("Loop_HvacDrone", hvacTarget, ProceduralAudioBank.GetHvacDroneClip(), spatial: true, startVolume: 0f);
        }

        private AudioSource CreateLoopSource(string name, Transform anchor, AudioClip clip, bool spatial, float startVolume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = anchor.position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = startVolume;
            src.spatialBlend = spatial ? 0.9f : 0f;
            src.minDistance = 2.5f;
            src.maxDistance = 18f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            return src;
        }
    }
}
