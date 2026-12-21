using System;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Debounced UV light-sensitive lock/sensor. Requires sustained illumination
    /// (default 0.6s) to activate; decays smoothly when unlit.
    /// </summary>
    public sealed class UVLightSensor : MonoBehaviour, ILightSensitive, IPuzzleReset
    {
        [SerializeField] private float requiredDwellSeconds = 0.6f;
        [SerializeField] private float decayRate = 1.5f;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color idleColor = new Color(0.22f, 0.25f, 0.30f);
        [SerializeField] private Color activeColor = new Color(0.35f, 0.95f, 1.0f);

        private float _charge;
        private bool _litThisTick;
        private bool _isActivated;
        private MaterialPropertyBlock _mpb;

        public bool IsIlluminated => _litThisTick;
        public float ChargeProgress => _charge;
        public bool IsActivated => _isActivated;
        public bool IsSolved => _isActivated;
        public Transform LightTargetTransform => transform;

        public event Action Activated;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (indicatorRenderer == null)
                indicatorRenderer = GetComponent<Renderer>();
            UpdateVisual();
        }

        private void FixedUpdate()
        {
            if (!_litThisTick && !_isActivated && _charge > 0f)
            {
                _charge = Mathf.Max(0f, _charge - decayRate * Time.fixedDeltaTime);
                UpdateVisual();
            }
            _litThisTick = false;
        }

        public void OnLightExposureTick(float deltaTime, float intensity, Vector3 lightOrigin)
        {
            if (intensity <= 0f)
                return;

            _litThisTick = true;
            if (_isActivated)
                return;

            float rate = 1f / Mathf.Max(0.05f, requiredDwellSeconds);
            _charge = Mathf.Clamp01(_charge + deltaTime * rate * Mathf.Clamp(intensity, 0.35f, 1.25f));

            if (_charge >= 1f)
            {
                _isActivated = true;
                Activated?.Invoke();
            }

            UpdateVisual();
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (_isActivated && !forceResetSolved)
                return;

            _charge = 0f;
            _litThisTick = false;
            _isActivated = false;
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (indicatorRenderer == null)
                return;
            if (_mpb == null)
                _mpb = new MaterialPropertyBlock();

            Color c = Color.Lerp(idleColor, activeColor, _isActivated ? 1f : _charge);
            indicatorRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_EmissionColor", c * (_isActivated ? 2.0f : _charge * 1.2f));
            indicatorRenderer.SetPropertyBlock(_mpb);
        }
    }
}
