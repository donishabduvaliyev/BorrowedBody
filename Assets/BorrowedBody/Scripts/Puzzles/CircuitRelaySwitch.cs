using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Physical wall-mounted circuit selector relay triggered by contact with a possessed body
    /// or dynamic prop (Spirit cannot flip it). Supports power gating and wrong-circuit feedback.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CircuitRelaySwitch : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private string circuitId = "circuit_b";
        [SerializeField] private string circuitLabel = "Circuit B";
        [SerializeField] private bool isTargetCircuit;
        [SerializeField] private bool requiresPower = true;
        [SerializeField] private Transform leverVisual;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private string wrongCircuitFeedback = "Circuit inactive — not linked to Boiler Bay Gate";
        [SerializeField] private string unpoweredFeedback = "Power unavailable — restore main supply junction";

        private MaterialPropertyBlock _mpb;
        private Quaternion _leverRestRot;
        private bool _leverCaptured;
        private bool _isPowered;
        private float _lastFeedbackTime = -10f;
        private float _wrongFlashUntil = -1f;

        public string CircuitId => circuitId;
        public string Label => circuitLabel;
        public bool IsTargetCircuit => isTargetCircuit;
        public bool IsPowered => !requiresPower || _isPowered;
        public bool IsActivated { get; private set; }
        public bool IsSolved => IsActivated;

        public event Action Activated;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _isPowered = !requiresPower;
            CaptureLever();
            UpdateVisual();
        }

        public void Configure(
            string id,
            string label,
            bool targetCircuit,
            bool powerGated,
            Transform lever,
            Renderer indicator,
            string wrongFeedback = "")
        {
            circuitId = id;
            circuitLabel = label;
            isTargetCircuit = targetCircuit;
            requiresPower = powerGated;
            _isPowered = !powerGated;
            leverVisual = lever;
            indicatorRenderer = indicator;
            if (!string.IsNullOrEmpty(wrongFeedback))
                wrongCircuitFeedback = wrongFeedback;
            _leverCaptured = false;
            CaptureLever();
            UpdateVisual();
        }

        public void SetPowered(bool powered)
        {
            _isPowered = powered;
            UpdateVisual();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null)
                TryActivate(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision != null && collision.gameObject != null)
                TryActivate(collision.gameObject);
        }

        public bool TryActivate(GameObject actor)
        {
            if (IsActivated || actor == null)
                return false;

            if (actor.layer == PhysicsLayers.Spirit)
                return false;

            if (!IsPowered)
            {
                if (Time.unscaledTime - _lastFeedbackTime >= 1.5f)
                {
                    _lastFeedbackTime = Time.unscaledTime;
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.3f);
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, unpoweredFeedback);
                }
                return false;
            }

            if (!isTargetCircuit)
            {
                _wrongFlashUntil = Time.unscaledTime + 0.6f;
                if (Time.unscaledTime - _lastFeedbackTime >= 1.5f)
                {
                    _lastFeedbackTime = Time.unscaledTime;
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PlateClick, transform.position, 0.45f);
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Info, wrongCircuitFeedback);
                }
                UpdateVisual();
                return false;
            }

            IsActivated = true;
            UpdateVisual();
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.UVLockComplete, transform.position, 0.65f);
            PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Completed, $"{circuitLabel} engaged — Boiler Bay Service Gate unlocked");
            Activated?.Invoke();
            return true;
        }

        private void Update()
        {
            if (leverVisual != null)
            {
                Quaternion target = IsActivated ? _leverRestRot * Quaternion.Euler(-48f, 0f, 0f) : _leverRestRot;
                leverVisual.localRotation = Quaternion.Slerp(leverVisual.localRotation, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            }
            if (_wrongFlashUntil > 0f && Time.unscaledTime >= _wrongFlashUntil)
            {
                _wrongFlashUntil = -1f;
                UpdateVisual();
            }
        }

        private void CaptureLever()
        {
            if (_leverCaptured || leverVisual == null)
                return;
            _leverCaptured = true;
            _leverRestRot = leverVisual.localRotation;
        }

        private void UpdateVisual()
        {
            if (indicatorRenderer == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col;
            float emission;
            if (IsActivated)
            {
                col = new Color(0.24f, 0.96f, 0.48f);
                emission = 2.0f;
            }
            else if (!IsPowered)
            {
                col = new Color(0.22f, 0.25f, 0.29f);
                emission = 0f;
            }
            else if (_wrongFlashUntil > Time.unscaledTime)
            {
                col = new Color(0.95f, 0.34f, 0.26f);
                emission = 1.6f;
            }
            else
            {
                col = new Color(0.92f, 0.66f, 0.20f);
                emission = 0.55f;
            }

            indicatorRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * emission);
            indicatorRenderer.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { CaptureLever(); }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsActivated)
                return;

            IsActivated = false;
            _wrongFlashUntil = -1f;
            if (forceResetSolved && requiresPower)
                _isPowered = false;
            if (leverVisual != null)
                leverVisual.localRotation = _leverRestRot;
            UpdateVisual();
        }
    }
}
