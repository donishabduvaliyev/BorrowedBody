using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Physical insulated power cable coupler (1.4 kg) tethered to a wall conduit via an
    /// 8-point catenary LineRenderer. Can be carried/launched by Vacuum or pushed by Chair.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(ResettableProp))]
    public sealed class CableCouplerProp : MonoBehaviour, IPuzzleReset
    {
        private const int CableSegments = 8;

        [SerializeField] private Transform cableOrigin;
        [SerializeField] private Transform cableTerminal;
        [SerializeField] private LineRenderer cableRenderer;
        [SerializeField] private float disconnectedSag = 0.48f;
        [SerializeField] private float connectedSag = 0.14f;
        [SerializeField] private float cableWidth = 0.08f;

        private Rigidbody _rb;
        private ResettableProp _resettable;

        public bool IsConnected { get; private set; }
        public bool IsSolved => IsConnected;
        public Transform CableOrigin => cableOrigin;
        public int PointCount => cableRenderer != null ? cableRenderer.positionCount : 0;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _resettable = GetComponent<ResettableProp>();
            EnsureLineRenderer();
            UpdateCableCurve();
        }

        public void Configure(Transform origin, Transform terminal, Material cableMat, float sag = 0.48f)
        {
            cableOrigin = origin;
            cableTerminal = terminal;
            disconnectedSag = Mathf.Max(0.05f, sag);
            EnsureLineRenderer();
            if (cableMat != null && cableRenderer != null)
                cableRenderer.sharedMaterial = cableMat;
            UpdateCableCurve();
        }

        public void SetConnected(bool connected)
        {
            IsConnected = connected;
            UpdateCableCurve();
        }

        private void LateUpdate()
        {
            UpdateCableCurve();
        }

        private void EnsureLineRenderer()
        {
            if (cableRenderer == null)
            {
                cableRenderer = GetComponent<LineRenderer>();
                if (cableRenderer == null)
                    cableRenderer = gameObject.AddComponent<LineRenderer>();
            }

            cableRenderer.positionCount = CableSegments;
            cableRenderer.startWidth = cableWidth;
            cableRenderer.endWidth = cableWidth;
            cableRenderer.useWorldSpace = true;
            cableRenderer.numCapVertices = 4;
            cableRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cableRenderer.receiveShadows = false;
        }

        public void UpdateCableCurve()
        {
            if (cableRenderer == null || cableOrigin == null)
                return;

            Vector3 start = cableOrigin.position;
            Vector3 end = cableTerminal != null ? cableTerminal.position : transform.position;
            float sag = IsConnected ? connectedSag : disconnectedSag;

            for (int i = 0; i < CableSegments; i++)
            {
                float t = i / (float)(CableSegments - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                // Smooth parabolic catenary droop peaking at midpoint.
                float drop = 4f * t * (1f - t) * sag;
                p.y -= drop;
                cableRenderer.SetPosition(i, p);
            }
        }

        public void CaptureInitialState()
        {
            _resettable?.CaptureInitialState();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsConnected)
                return;

            IsConnected = false;
            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            UpdateCableCurve();
        }
    }
}
