using System.Collections.Generic;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Possession
{
    /// <summary>
    /// Evaluates nearby possessables using OverlapSphereNonAlloc with saturation fallback,
    /// dual line-of-sight checks (body + camera), aim/distance utility scoring, and anti-flicker hysteresis.
    /// </summary>
    public sealed class TargetSelector : MonoBehaviour
    {
        [Header("Query & Scoring")]
        [Min(1f)] [SerializeField] private float resonanceRadius = 10f;
        [Range(0f, 1f)] [SerializeField] private float aimWeight = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float distWeight = 0.35f;
        [Range(10f, 90f)] [SerializeField] private float maxAimHalfAngleDeg = 45f;
        [Range(0f, 0.5f)] [SerializeField] private float hysteresisBonus = 0.05f;

        [Header("NonAlloc Buffer Safeguard")]
        [Min(1)] [SerializeField] private int primaryBufferCapacity = 32;
        [Min(8)] [SerializeField] private int fallbackBufferCapacity = 256;

        private Collider[] _primaryBuffer;
        private Collider[] _fallbackBuffer;
        private readonly HashSet<PossessableObject> _seenThisTick = new HashSet<PossessableObject>();
        private readonly HashSet<PossessableObject> _highlightedPreviously = new HashSet<PossessableObject>();
        private readonly List<PossessableObject> _inRangeCandidates = new List<PossessableObject>();
        private readonly RaycastHit[] _losBuffer = new RaycastHit[16];
        private float _lastSaturationWarnTime = float.NegativeInfinity;

        public PossessableObject BestTarget { get; private set; }
        public float BestTargetScore { get; private set; }
        public int CandidateCount => _inRangeCandidates.Count;
        public bool BufferSaturated { get; private set; }
        public int LastRawHitCount { get; private set; }
        public float ResonanceRadius => resonanceRadius;

        private void Awake()
        {
            AllocateBuffers();
        }

        public void ConfigureBufferSizesForTest(int primaryCapacity, int fallbackCapacity)
        {
            primaryBufferCapacity = Mathf.Max(1, primaryCapacity);
            fallbackBufferCapacity = Mathf.Max(primaryBufferCapacity, fallbackCapacity);
            AllocateBuffers();
        }

        public void ConfigureScoring(float radius, float aimHalfAngle = 40f)
        {
            resonanceRadius = Mathf.Max(1f, radius);
            maxAimHalfAngleDeg = Mathf.Clamp(aimHalfAngle, 10f, 90f);
        }

        public void ClearHighlights()
        {
            foreach (PossessableObject prev in _highlightedPreviously)
            {
                if (prev != null)
                    prev.SetHighlightState(false, false);
            }
            _highlightedPreviously.Clear();
            _inRangeCandidates.Clear();
            BestTarget = null;
            BestTargetScore = -1f;
        }

        public PossessableObject RefreshSelection(
            Vector3 bodyOrigin,
            Vector3 cameraOrigin,
            Vector3 cameraForward,
            PossessableObject excludedObject,
            bool showResonanceOutlines,
            bool requireAimCone = true,
            PossessableObject recentlyReleased = null)
        {
            if (_primaryBuffer == null || _fallbackBuffer == null)
                AllocateBuffers();

            _seenThisTick.Clear();
            _inRangeCandidates.Clear();

            int hitCount = QueryColliders(bodyOrigin);
            PossessableObject previousBest = BestTarget;
            PossessableObject best = null;
            float bestScore = -1f;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = (BufferSaturated ? _fallbackBuffer : _primaryBuffer)[i];
                if (col == null)
                    continue;

                var candidate = col.GetComponentInParent<PossessableObject>();
                if (candidate == null || candidate == excludedObject || !_seenThisTick.Add(candidate))
                    continue;

                if (!candidate.CanBePossessed || candidate.IsReserved)
                    continue;

                Bounds targetBounds = candidate.WorldBounds;
                Vector3 targetCenter = targetBounds.center;
                float effectiveRange = Mathf.Min(resonanceRadius, candidate.PossessionRange);
                float dist = Vector3.Distance(bodyOrigin, targetCenter);
                if (dist > effectiveRange)
                    continue;

                if (!HasDualLineOfSight(bodyOrigin, cameraOrigin, targetBounds, candidate, excludedObject))
                    continue;

                _inRangeCandidates.Add(candidate);

                float score = TargetScoringMath.ComputeBodyAwareUtilityScore(
                    bodyOrigin,
                    cameraOrigin,
                    cameraForward,
                    targetCenter,
                    effectiveRange,
                    maxAimHalfAngleDeg,
                    aimWeight,
                    distWeight,
                    candidate == previousBest,
                    hysteresisBonus,
                    candidate == recentlyReleased,
                    out bool insideCone);

                if (requireAimCone && !insideCone)
                    continue;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            BestTarget = best;
            BestTargetScore = bestScore;
            UpdateHighlightMasks(showResonanceOutlines, best);
            return best;
        }

        private int QueryColliders(Vector3 origin)
        {
            int mask = 1 << PhysicsLayers.Possessable;
            int count = Physics.OverlapSphereNonAlloc(origin, resonanceRadius, _primaryBuffer, mask, QueryTriggerInteraction.Ignore);

            if (count >= _primaryBuffer.Length)
            {
                BufferSaturated = true;
                if (Time.unscaledTime - _lastSaturationWarnTime > 2f)
                {
                    Debug.LogWarning($"[TargetSelector] Primary buffer saturated ({count}/{_primaryBuffer.Length}); switching to fallback buffer ({_fallbackBuffer.Length}).");
                    _lastSaturationWarnTime = Time.unscaledTime;
                }
                count = Physics.OverlapSphereNonAlloc(origin, resonanceRadius, _fallbackBuffer, mask, QueryTriggerInteraction.Ignore);
            }
            else
            {
                BufferSaturated = false;
            }

            LastRawHitCount = count;
            return count;
        }

        private bool HasDualLineOfSight(
            Vector3 bodyOrigin,
            Vector3 cameraOrigin,
            Bounds targetBounds,
            PossessableObject target,
            PossessableObject excludedOrigin)
        {
            Vector3 targetCenter = targetBounds.center;
            if (HasSingleLineOfSight(bodyOrigin, targetCenter, target, excludedOrigin) &&
                HasSingleLineOfSight(cameraOrigin, targetCenter, target, excludedOrigin))
            {
                return true;
            }

            Vector3 targetTop = targetCenter + Vector3.up * (targetBounds.extents.y * 0.7f);
            return HasSingleLineOfSight(bodyOrigin, targetTop, target, excludedOrigin) &&
                   HasSingleLineOfSight(cameraOrigin, targetTop, target, excludedOrigin);
        }

        private bool HasSingleLineOfSight(
            Vector3 from,
            Vector3 to,
            PossessableObject target,
            PossessableObject excludedOrigin)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
                return true;

            int mask = PhysicsLayers.SpiritLineOfSightObstacleMask;
            int hitCount = Physics.RaycastNonAlloc(from, delta / dist, _losBuffer, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider c = _losBuffer[i].collider;
                if (c == null)
                    continue;
                if (target.ContainsCollider(c))
                    continue;
                if (excludedOrigin != null && excludedOrigin.ContainsCollider(c))
                    continue;

                return false;
            }
            return true;
        }

        private void UpdateHighlightMasks(bool showResonanceOutlines, PossessableObject best)
        {
            foreach (PossessableObject prev in _highlightedPreviously)
            {
                if (prev != null)
                    prev.SetHighlightState(false, false);
            }
            _highlightedPreviously.Clear();

            for (int i = 0; i < _inRangeCandidates.Count; i++)
            {
                PossessableObject c = _inRangeCandidates[i];
                bool isBest = c == best;
                if (showResonanceOutlines || isBest)
                {
                    c.SetHighlightState(showResonanceOutlines, isBest);
                    _highlightedPreviously.Add(c);
                }
            }
        }

        private void AllocateBuffers()
        {
            _primaryBuffer = new Collider[primaryBufferCapacity];
            _fallbackBuffer = new Collider[fallbackBufferCapacity];
        }
    }
}
