using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Tilting counterweight lever at the far end of a condensate pipe trough,
    /// tripped when a matching ResettableProp float enters the trigger volume.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PipeTroughSwitch : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private string requiredItemId = "brass_float";
        [SerializeField] private Transform leverVisual;
        [SerializeField] private Vector3 activatedLeverEulerOffset = new Vector3(0f, 0f, -40f);
        [SerializeField] private Renderer statusLed;
        [SerializeField] private float leverSpeed = 6f;

        private Quaternion _idleLocalRot;
        private Quaternion _activatedLocalRot;
        private bool _initialized;
        private MaterialPropertyBlock _mpb;

        public string RequiredItemId => requiredItemId;
        public bool IsActivated { get; private set; }
        public bool IsSolved => IsActivated;

        public event Action Activated;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            EnsureInitialized();
            UpdateVisual();
        }

        public void Configure(string itemId, Transform lever, Vector3 eulerOffset, Renderer led = null)
        {
            requiredItemId = itemId;
            leverVisual = lever;
            activatedLeverEulerOffset = eulerOffset;
            statusLed = led;
            _initialized = false;
            EnsureInitialized();
            UpdateVisual();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
                return;
            _initialized = true;
            if (leverVisual != null)
            {
                _idleLocalRot = leverVisual.localRotation;
                _activatedLocalRot = _idleLocalRot * Quaternion.Euler(activatedLeverEulerOffset);
            }
        }

        private void OnTriggerEnter(Collider other) => TryTrip(other);
        private void OnTriggerStay(Collider other) => TryTrip(other);

        private void TryTrip(Collider other)
        {
            if (IsActivated || other == null)
                return;

            var prop = other.GetComponentInParent<ResettableProp>();
            if (prop == null || prop.ItemId != requiredItemId)
                return;

            IsActivated = true;
            UpdateVisual();
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.7f);
            Activated?.Invoke();
        }

        private void Update()
        {
            if (leverVisual == null)
                return;

            Quaternion target = IsActivated ? _activatedLocalRot : _idleLocalRot;
            leverVisual.localRotation = Quaternion.Slerp(leverVisual.localRotation, target, 1f - Mathf.Exp(-leverSpeed * Time.deltaTime));
        }

        private void UpdateVisual()
        {
            if (statusLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsActivated ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.70f, 0.20f);
            statusLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (IsActivated ? 2.0f : 0.7f));
            statusLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState()
        {
            EnsureInitialized();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsActivated)
                return;

            IsActivated = false;
            EnsureInitialized();
            if (leverVisual != null)
                leverVisual.localRotation = _idleLocalRot;
            UpdateVisual();
        }
    }
}
