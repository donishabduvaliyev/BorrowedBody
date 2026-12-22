using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Inverse of KeySocket: marks an intake pipe grate as cleared once all tracked debris props
    /// have been pulled outside clearRadius (e.g., via VacuumCleaner).
    /// </summary>
    public sealed class ClogSocket : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private ResettableProp[] trackedClogs = Array.Empty<ResettableProp>();
        [SerializeField] private float clearRadius = 1.25f;
        [SerializeField] private Renderer statusLed;

        private MaterialPropertyBlock _mpb;

        public bool IsCleared { get; private set; }
        public bool IsSolved => IsCleared;
        public int TotalClogCount => trackedClogs != null ? trackedClogs.Length : 0;
        public int RemainingClogCount { get; private set; }

        public event Action Cleared;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            RemainingClogCount = CountRemainingClogs();
            UpdateVisual();
        }

        public void Configure(ResettableProp[] clogs, float radius = 1.25f, Renderer led = null)
        {
            trackedClogs = clogs ?? Array.Empty<ResettableProp>();
            clearRadius = Mathf.Max(0.1f, radius);
            statusLed = led;
            IsCleared = false;
            RemainingClogCount = CountRemainingClogs();
            UpdateVisual();
        }

        private void FixedUpdate()
        {
            if (IsCleared || trackedClogs == null || trackedClogs.Length == 0)
                return;

            RemainingClogCount = CountRemainingClogs();
            if (RemainingClogCount == 0)
            {
                IsCleared = true;
                UpdateVisual();
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.SocketLock, transform.position, 0.65f);
                Cleared?.Invoke();
            }
        }

        private int CountRemainingClogs()
        {
            if (trackedClogs == null)
                return 0;

            int remaining = 0;
            Vector3 center = transform.position;
            float rSq = clearRadius * clearRadius;

            for (int i = 0; i < trackedClogs.Length; i++)
            {
                ResettableProp prop = trackedClogs[i];
                if (prop == null)
                    continue;
                if ((prop.transform.position - center).sqrMagnitude <= rSq)
                    remaining++;
            }
            return remaining;
        }

        private void UpdateVisual()
        {
            if (statusLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsCleared ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.25f, 0.20f);
            statusLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (IsCleared ? 2.0f : 0.8f));
            statusLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsCleared)
                return;

            IsCleared = false;
            RemainingClogCount = CountRemainingClogs();
            UpdateVisual();
        }
    }
}
