using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Suspended brass workshop bell rung by physical impulse (e.g. Chair ramp stunt or Fan-boosted prop).
    /// Persists its completion flag once rung and ignores bodiless Spirit collisions.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PhysicsImpactBell : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private float minImpulse = 3.5f;
        [SerializeField] private string completionFlag = WorldProgressFlags.O01BellRung;
        [SerializeField] private Renderer trophyLed;
        [SerializeField] private Transform bellVisual;

        private MaterialPropertyBlock _mpb;
        private float _swingTimer;
        private Quaternion _restLocalRot;
        private bool _captured;

        public bool IsRung { get; private set; }
        public bool IsSolved => IsRung;
        public int RingCount { get; private set; }

        public event Action Rung;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            CaptureVisualOrigin();
            UpdateLed();
        }

        private void CaptureVisualOrigin()
        {
            if (_captured || bellVisual == null)
                return;
            _captured = true;
            _restLocalRot = bellVisual.localRotation;
        }

        public void Configure(float impulseThreshold, string flag, Renderer led = null, Transform visual = null)
        {
            minImpulse = Mathf.Max(0.25f, impulseThreshold);
            completionFlag = flag;
            trophyLed = led;
            bellVisual = visual;
            _captured = false;
            CaptureVisualOrigin();
            UpdateLed();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.gameObject == null)
                return;

            if (collision.gameObject.layer == PhysicsLayers.Spirit)
                return;

            if (collision.impulse.magnitude >= minImpulse)
                TriggerRing();
        }

        public void TriggerRing()
        {
            RingCount++;
            bool firstRing = !IsRung;
            IsRung = true;
            _swingTimer = 1.6f;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.8f);
            UpdateLed();

            if (firstRing &&
                !string.IsNullOrWhiteSpace(completionFlag) &&
                GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.SetFlag(completionFlag))
            {
                GameBootstrapper.Instance.SaveProgress();
            }

            Rung?.Invoke();
        }

        private void Update()
        {
            if (_swingTimer <= 0f || bellVisual == null)
                return;

            _swingTimer = Mathf.Max(0f, _swingTimer - Time.deltaTime);
            float angle = Mathf.Sin(_swingTimer * 16f) * 20f * (_swingTimer / 1.6f);
            bellVisual.localRotation = _restLocalRot * Quaternion.Euler(angle, 0f, 0f);
        }

        private void UpdateLed()
        {
            if (trophyLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsRung ? new Color(0.22f, 0.90f, 0.45f) : new Color(0.92f, 0.68f, 0.22f);
            trophyLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (IsRung ? 2.0f : 0.4f));
            trophyLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState()
        {
            CaptureVisualOrigin();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsRung)
                return;

            IsRung = false;
            RingCount = 0;
            _swingTimer = 0f;
            if (bellVisual != null)
                bellVisual.localRotation = _restLocalRot;
            UpdateLed();
        }
    }
}
