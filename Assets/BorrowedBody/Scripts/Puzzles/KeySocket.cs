using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Alignment/velocity-validated socket that snaps a matching ResettableProp key item
    /// into place and preserves solved state across Unsolved-Only Room Resets.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class KeySocket : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private string requiredItemId = "archive_key";
        [SerializeField] private Transform socketMount;
        [SerializeField] private float maxSnapSpeed = 22.0f;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color idleColor = new Color(0.85f, 0.65f, 0.20f);
        [SerializeField] private Color unlockedColor = new Color(0.24f, 0.90f, 0.45f);

        private ResettableProp _slottedKey;
        private MaterialPropertyBlock _mpb;

        public string RequiredItemId => requiredItemId;
        public bool IsUnlocked => _slottedKey != null;
        public bool IsSolved => _slottedKey != null;

        public event Action Unlocked;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            UpdateVisual();
        }

        public void Configure(string itemId, Transform mount, Renderer indicator)
        {
            requiredItemId = itemId;
            socketMount = mount;
            indicatorRenderer = indicator;
            UpdateVisual();
        }

        private void OnTriggerEnter(Collider other) => TryAcceptKey(other);
        private void OnTriggerStay(Collider other) => TryAcceptKey(other);

        private void TryAcceptKey(Collider other)
        {
            if (_slottedKey != null || other == null)
                return;

            var prop = other.GetComponentInParent<ResettableProp>();
            VacuumController vac = null;
            if (prop == null)
            {
                vac = other.GetComponentInParent<VacuumController>();
                if (vac != null && vac.HasHeldItem && vac.HeldBody != null)
                    prop = vac.HeldBody.GetComponent<ResettableProp>();
            }

            if (prop == null || prop.IsSolved || prop.ItemId != requiredItemId)
                return;

            Rigidbody rb = prop.GetComponent<Rigidbody>();
            if (vac != null)
            {
                rb = vac.ReleaseHeldForSocket();
                if (rb == null)
                    return;
            }
            else
            {
                if (rb == null || rb.isKinematic)
                    return;

                if (rb.linearVelocity.magnitude > maxSnapSpeed)
                    return;
            }

            _slottedKey = prop;
            prop.MarkSolved(true);

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;

            Transform mount = socketMount != null ? socketMount : transform;
            prop.transform.SetParent(mount, false);
            prop.transform.localPosition = Vector3.zero;
            prop.transform.localRotation = Quaternion.identity;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.SocketLock, mount.position, 0.65f);
            UpdateVisual();
            Unlocked?.Invoke();
        }

        private void UpdateVisual()
        {
            if (indicatorRenderer == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color c = IsUnlocked ? unlockedColor : idleColor;
            indicatorRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_EmissionColor", c * (IsUnlocked ? 2.0f : 0.4f));
            indicatorRenderer.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved)
                return;

            if (_slottedKey != null)
            {
                _slottedKey.ResetToInitialState(true);
                _slottedKey = null;
            }
            UpdateVisual();
        }
    }
}
