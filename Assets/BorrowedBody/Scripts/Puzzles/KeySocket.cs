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
        [SerializeField] private ClogSocket requiredClearedDebris;
        [SerializeField] private bool requiresPower;
        [SerializeField] private string blockedDebrisMessage = "Junction obstructed — clear maintenance debris first";
        [SerializeField] private string unpoweredMessage = "Power unavailable — restore main supply junction";

        private ResettableProp _slottedKey;
        private MaterialPropertyBlock _mpb;
        private bool _isPowered = true;
        private float _lastBlockedFeedbackTime = -10f;

        public string RequiredItemId => requiredItemId;
        public bool IsPowered => !requiresPower || _isPowered;
        public bool IsBlockedByDebris => requiredClearedDebris != null && !requiredClearedDebris.IsCleared;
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
            _isPowered = !requiresPower;
            UpdateVisual();
        }

        public void Configure(string itemId, Transform mount, Renderer indicator)
        {
            requiredItemId = itemId;
            socketMount = mount;
            indicatorRenderer = indicator;
            UpdateVisual();
        }

        public void SetPrerequisites(ClogSocket debris, bool powerGated, string debrisMsg = null, string unpoweredMsg = null)
        {
            requiredClearedDebris = debris;
            requiresPower = powerGated;
            _isPowered = !powerGated;
            if (!string.IsNullOrEmpty(debrisMsg)) blockedDebrisMessage = debrisMsg;
            if (!string.IsNullOrEmpty(unpoweredMsg)) unpoweredMessage = unpoweredMsg;
            UpdateVisual();
        }

        public void SetPowered(bool powered)
        {
            _isPowered = powered;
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

            if (IsBlockedByDebris)
            {
                if (Time.unscaledTime - _lastBlockedFeedbackTime >= 2.0f)
                {
                    _lastBlockedFeedbackTime = Time.unscaledTime;
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, blockedDebrisMessage);
                }
                return;
            }

            if (!IsPowered)
            {
                if (Time.unscaledTime - _lastBlockedFeedbackTime >= 2.0f)
                {
                    _lastBlockedFeedbackTime = Time.unscaledTime;
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, unpoweredMessage);
                }
                return;
            }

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

            var coupler = prop.GetComponent<CableCouplerProp>();
            if (coupler != null)
                coupler.SetConnected(true);

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.SocketLock, mount.position, 0.65f);
            PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Completed, $"{FormatItemName(requiredItemId)} connected");
            UpdateVisual();
            Unlocked?.Invoke();
        }

        private static string FormatItemName(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "Component";
            return id.Replace('_', ' ').ToUpperInvariant();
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
                var coupler = _slottedKey.GetComponent<CableCouplerProp>();
                _slottedKey.transform.SetParent(null, true);
                if (coupler != null)
                    coupler.ResetToInitialState(true);
                _slottedKey.ResetToInitialState(true);
                _slottedKey = null;
            }
            if (requiresPower)
                _isPowered = false;
            UpdateVisual();
        }
    }
}
