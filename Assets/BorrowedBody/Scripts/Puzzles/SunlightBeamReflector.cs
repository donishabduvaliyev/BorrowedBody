using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Discrete daylight beam solver using zero extra real-time shadow casters (Apple M1 60 FPS safe).
    /// Activated once all required skylight louvers reach their open rail end; locks once reflected
    /// beam dwells on receptorTarget inside the forgiving catch cone.
    /// </summary>
    public sealed class SunlightBeamReflector : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private MagneticRailBody[] requiredLouvers = Array.Empty<MagneticRailBody>();
        [SerializeField] private Transform skylightOrigin;
        [SerializeField] private Vector3 skylightDirection = new Vector3(-0.35f, -0.90f, 0.25f);
        [SerializeField] private MirrorPedestal mirrorPedestal;
        [SerializeField] private Transform receptorTarget;
        [SerializeField] private float maxBeamRange = 22f;
        [SerializeField] private float mirrorCatchRadius = 1.35f;
        [SerializeField] private float receptorCatchRadius = 1.15f;
        [SerializeField] private float maxAngleDeg = 12f;
        [SerializeField] private float dwellDurationSeconds = 0.8f;
        [SerializeField] private Transform primaryBeamVisual;
        [SerializeField] private Transform reflectedBeamVisual;
        [SerializeField] private Renderer receptorLed;

        private MaterialPropertyBlock _mpb;

        public bool IsBeamActive { get; private set; }
        public bool IsHittingMirror { get; private set; }
        public bool IsHittingReceptor { get; private set; }
        public float DwellProgress { get; private set; }
        public bool IsAligned { get; private set; }
        public bool IsSolved => IsAligned;

        public event Action Aligned;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            UpdateVisuals(Vector3.zero, Vector3.zero, false, false);
        }

        public void Configure(
            MagneticRailBody[] louvers,
            Transform origin,
            Vector3 direction,
            MirrorPedestal mirror,
            Transform receptor,
            Transform primaryVis = null,
            Transform reflectedVis = null,
            Renderer led = null,
            float dwellSeconds = 0.8f)
        {
            requiredLouvers = louvers ?? Array.Empty<MagneticRailBody>();
            skylightOrigin = origin;
            skylightDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.down;
            mirrorPedestal = mirror;
            receptorTarget = receptor;
            primaryBeamVisual = primaryVis;
            reflectedBeamVisual = reflectedVis;
            receptorLed = led;
            dwellDurationSeconds = Mathf.Max(0.05f, dwellSeconds);
            UpdateReceptorLed();
        }

        private void FixedUpdate()
        {
            bool louversOpen = AreLouversOpen();
            IsBeamActive = louversOpen;

            if (!louversOpen || skylightOrigin == null)
            {
                IsHittingMirror = false;
                IsHittingReceptor = false;
                if (!IsAligned) DwellProgress = 0f;
                UpdateVisuals(Vector3.zero, Vector3.zero, false, false);
                return;
            }

            Vector3 origin = skylightOrigin.position;
            Vector3 dir = skylightDirection.normalized;
            Vector3 primaryEnd = origin + dir * 10f;
            Vector3 reflectedDir = Vector3.zero;
            bool hitsMirror = false;
            bool hitsReceptor = false;

            if (mirrorPedestal != null)
            {
                Vector3 mirrorCenter = mirrorPedestal.MirrorCenter;
                Vector3 toMirror = mirrorCenter - origin;
                float proj = Vector3.Dot(toMirror, dir);
                if (proj > 0f && proj <= maxBeamRange)
                {
                    Vector3 closest = origin + dir * proj;
                    if (Vector3.Distance(closest, mirrorCenter) <= mirrorCatchRadius)
                    {
                        hitsMirror = true;
                        primaryEnd = mirrorCenter;
                        reflectedDir = SunlightBeamMath.ComputeReflectedDirection(dir, mirrorPedestal.MirrorNormal);

                        if (receptorTarget != null)
                        {
                            hitsReceptor = SunlightBeamMath.IsReceptorAligned(
                                mirrorCenter,
                                reflectedDir,
                                receptorTarget.position,
                                maxBeamRange,
                                receptorCatchRadius,
                                maxAngleDeg);
                        }
                    }
                }
            }

            IsHittingMirror = hitsMirror;
            IsHittingReceptor = hitsReceptor;

            if (!IsAligned)
            {
                if (hitsReceptor)
                {
                    DwellProgress = Mathf.Clamp01(DwellProgress + Time.fixedDeltaTime / Mathf.Max(0.05f, dwellDurationSeconds));
                    if (DwellProgress >= 1f)
                    {
                        IsAligned = true;
                        UpdateReceptorLed();
                        SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.UVLockComplete, receptorTarget != null ? receptorTarget.position : transform.position, 0.78f);
                        Aligned?.Invoke();
                    }
                }
                else
                {
                    DwellProgress = Mathf.Clamp01(DwellProgress - Time.fixedDeltaTime * 1.5f);
                }
            }

            Vector3 reflectedEnd = hitsReceptor && receptorTarget != null
                ? receptorTarget.position
                : (hitsMirror ? primaryEnd + reflectedDir * 12f : Vector3.zero);

            UpdateVisuals(origin, primaryEnd, true, hitsMirror, reflectedEnd);
        }

        private bool AreLouversOpen()
        {
            if (requiredLouvers == null || requiredLouvers.Length == 0)
                return true;

            for (int i = 0; i < requiredLouvers.Length; i++)
            {
                if (requiredLouvers[i] != null && !requiredLouvers[i].IsAtTargetEnd)
                    return false;
            }
            return true;
        }

        private void UpdateVisuals(Vector3 origin, Vector3 primaryEnd, bool showPrimary, bool showReflected, Vector3 reflectedEnd = default)
        {
            PositionCylinderBeam(primaryBeamVisual, origin, primaryEnd, showPrimary);
            PositionCylinderBeam(reflectedBeamVisual, primaryEnd, reflectedEnd, showReflected);
        }

        private static void PositionCylinderBeam(Transform beam, Vector3 a, Vector3 b, bool visible)
        {
            if (beam == null)
                return;

            beam.gameObject.SetActive(visible);
            if (!visible)
                return;

            Vector3 delta = b - a;
            float len = delta.magnitude;
            if (len < 0.05f)
            {
                beam.gameObject.SetActive(false);
                return;
            }

            beam.position = (a + b) * 0.5f;
            beam.up = delta / len;
            Vector3 s = beam.localScale;
            beam.localScale = new Vector3(s.x, len * 0.5f, s.z);
        }

        private void UpdateReceptorLed()
        {
            if (receptorLed == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = IsAligned ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.72f, 0.22f);
            receptorLed.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (IsAligned ? 2.2f : 0.45f));
            receptorLed.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsAligned)
                return;

            IsAligned = false;
            DwellProgress = 0f;
            IsHittingMirror = false;
            IsHittingReceptor = false;
            UpdateReceptorLed();
        }
    }
}
