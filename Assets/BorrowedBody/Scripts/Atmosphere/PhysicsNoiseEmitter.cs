using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    /// <summary>
    /// Publishes impulse-scaled, surface-tagged NoiseEvents to SoundBus on collision
    /// and plays synthesized spatial Foley audio.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PhysicsNoiseEmitter : MonoBehaviour
    {
        [SerializeField] private SoundBus soundBus;
        [SerializeField] private float impulseThreshold = 1.6f;
        [SerializeField] private float maxImpulse = 22f;
        [SerializeField] private float cooldownSeconds = 0.08f;
        [SerializeField] private SurfaceType fallbackSurface = SurfaceType.Concrete;
        [SerializeField] private bool playSpatialAudio = true;

        private float _lastEmitTime = float.NegativeInfinity;

        public SoundBus Bus => soundBus;

        public void Configure(SoundBus bus, SurfaceType fallback = SurfaceType.Concrete, bool spatialAudio = true)
        {
            soundBus = bus;
            fallbackSurface = fallback;
            playSpatialAudio = spatialAudio;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.unscaledTime - _lastEmitTime < cooldownSeconds)
                return;

            float impulse = collision.impulse.magnitude;
            if (impulse < impulseThreshold)
                return;

            _lastEmitTime = Time.unscaledTime;

            var tag = collision.collider != null ? collision.collider.GetComponentInParent<SurfaceTag>() : null;
            SurfaceType surface = tag != null ? tag.Surface : fallbackSurface;
            float intensity = Mathf.Clamp01((impulse - impulseThreshold) / Mathf.Max(0.1f, maxImpulse - impulseThreshold));
            Vector3 pos = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;

            soundBus?.Publish(new NoiseEvent(pos, intensity, surface));

            if (playSpatialAudio)
            {
                AudioClip clip = ProceduralAudioBank.GetSurfaceImpactClip(surface);
                float pitch = Random.Range(0.90f, 1.12f);
                ProceduralAudioBank.PlayClipAtPoint(clip, pos, Mathf.Lerp(0.18f, 0.72f, intensity), pitch);
            }
        }
    }
}
