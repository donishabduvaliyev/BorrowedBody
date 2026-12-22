using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Player;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Orchestrates the quiet post-reveal Tether-Break in A03 Attic Office:
    /// after lingering beside Claire's stylized silhouette in silence, the subconscious
    /// supernatural tether breaks, Spirit shifts to white-gold, and the Attic skylight
    /// becomes spiritually passable for the dive into R00 Grand Lobby.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class EndingDiveDirector : MonoBehaviour
    {
        [SerializeField] private AtticFalseWallSequence falseWallSequence;
        [SerializeField] private float silenceDwellSeconds = 2.0f;
        [SerializeField] private Collider skylightCollider;
        [SerializeField] private Renderer spiritGlowRenderer;
        [SerializeField] private Color tetherBrokenColor = new Color(1.0f, 0.94f, 0.72f);

        private bool _spiritInside;
        private MaterialPropertyBlock _mpb;

        public bool IsBodyInspected { get; private set; }
        public bool IsTetherBroken { get; private set; }
        public float SilenceElapsed { get; private set; }

        public event Action TetherBroken;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void Start()
        {
            if (GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A03TetherBroken))
            {
                ApplyTetherBrokenState(save: false);
            }
        }

        public void Configure(AtticFalseWallSequence seq, float dwellSeconds, Collider skylightCol)
        {
            falseWallSequence = seq;
            silenceDwellSeconds = Mathf.Max(0.1f, dwellSeconds);
            skylightCollider = skylightCol;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null && other.GetComponentInParent<SpiritController>() != null)
            {
                _spiritInside = true;
                if (falseWallSequence != null && falseWallSequence.IsWallOpened)
                    IsBodyInspected = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other != null && other.GetComponentInParent<SpiritController>() != null)
                _spiritInside = false;
        }

        private void Update()
        {
            if (IsTetherBroken || !_spiritInside || falseWallSequence == null || !falseWallSequence.IsWallOpened)
                return;

            IsBodyInspected = true;
            SilenceElapsed += Time.deltaTime;
            if (SilenceElapsed >= silenceDwellSeconds)
                ApplyTetherBrokenState(save: true);
        }

        public void CompleteTetherBreakImmediate()
        {
            IsBodyInspected = true;
            SilenceElapsed = silenceDwellSeconds;
            ApplyTetherBrokenState(save: true);
        }

        private void ApplyTetherBrokenState(bool save)
        {
            if (IsTetherBroken)
                return;

            IsTetherBroken = true;
            if (skylightCollider != null)
                skylightCollider.gameObject.layer = PhysicsLayers.ThinBarrier;

            var spirit = FindAnyObjectByType<SpiritController>();
            Renderer glow = spiritGlowRenderer != null ? spiritGlowRenderer : (spirit != null ? spirit.GetComponentInChildren<Renderer>() : null);
            if (glow != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                glow.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", tetherBrokenColor);
                _mpb.SetColor("_EmissionColor", tetherBrokenColor * 2.2f);
                glow.SetPropertyBlock(_mpb);
            }

            if (save &&
                GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.SetFlag(WorldProgressFlags.A03TetherBroken))
            {
                GameBootstrapper.Instance.SaveProgress();
            }

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.55f);
            TetherBroken?.Invoke();
        }
    }
}
