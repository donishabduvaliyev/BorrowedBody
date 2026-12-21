using System.Collections.Generic;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Possession
{
    public readonly struct ExitCandidateResult
    {
        public readonly int PriorityIndex;
        public readonly Vector3 Position;
        public readonly bool Passed;
        public readonly string FailReason;

        public ExitCandidateResult(int priorityIndex, Vector3 position, bool passed, string failReason)
        {
            PriorityIndex = priorityIndex;
            Position = position;
            Passed = passed;
            FailReason = failReason;
        }
    }

    /// <summary>
    /// Validates candidate Spirit exit positions using all 7 blueprint gates:
    /// 1) Capsule clearance, 2) Path sweep, 3) Ground support, 4) Walkable slope,
    /// 5) Hazard exclusion, 6) Playable bounds, 7) Ledge margin.
    /// </summary>
    public sealed class SafeExitSolver : MonoBehaviour
    {
        [Header("Spirit Capsule Dimensions")]
        [SerializeField] private float spiritRadius = 0.35f;
        [SerializeField] private float spiritHeight = 1.0f;
        [SerializeField] private float targetHoverHeight = 1.15f;
        [SerializeField] private float clearanceMargin = 0.18f;

        [Header("Terrain & Safety Rules")]
        [Range(5f, 75f)] [SerializeField] private float maxWalkableSlopeDeg = 42f;
        [SerializeField] private float maxGroundCheckDistance = 2.6f;
        [SerializeField] private float ledgeSampleRadius = 0.32f;
        [SerializeField] private bool usePlayableBounds;
        [SerializeField] private Bounds playableBounds = new Bounds(Vector3.zero, new Vector3(100f, 40f, 100f));

        private readonly List<ExitCandidateResult> _lastResults = new List<ExitCandidateResult>(10);
        private readonly Collider[] _overlapBuffer = new Collider[16];
        private readonly RaycastHit[] _sweepBuffer = new RaycastHit[16];

        public IReadOnlyList<ExitCandidateResult> LastResults => _lastResults;
        public string LastSummary { get; private set; } = "No exit query yet.";

        public void SetPlayableBounds(Bounds bounds, bool enabled)
        {
            playableBounds = bounds;
            usePlayableBounds = enabled;
        }

        public bool TryFindSafeExit(
            PossessableObject source,
            Vector3 cameraForward,
            out Vector3 safePosition)
        {
            _lastResults.Clear();
            safePosition = Vector3.zero;

            if (source == null)
            {
                LastSummary = "Source object is null.";
                return false;
            }

            Bounds bounds = source.WorldBounds;
            Vector3 center = bounds.center;
            float horizRadius = Mathf.Max(bounds.extents.x, bounds.extents.z) + spiritRadius + clearanceMargin;
            Vector3 camFlat = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            if (camFlat.sqrMagnitude < 1e-4f)
                camFlat = Vector3.forward;
            camFlat.Normalize();

            // 0: Preferred horizontal offset (camera-relative back/left preference or profile offset)
            Vector3 pref = -camFlat * horizRadius;
            float baseExitY = bounds.min.y + targetHoverHeight;

            Vector3[] candidates = new Vector3[10];
            candidates[0] = new Vector3(center.x + pref.x, baseExitY, center.z + pref.z);

            // 1..8: 8 evenly spaced radial ring positions
            for (int i = 0; i < 8; i++)
            {
                float angle = i * (Mathf.PI * 2f / 8f);
                Vector3 dir = Quaternion.LookRotation(-camFlat, Vector3.up) * new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                candidates[1 + i] = new Vector3(center.x + dir.x * horizRadius, baseExitY, center.z + dir.z * horizRadius);
            }

            // 9: Overhead exit
            candidates[9] = new Vector3(center.x, bounds.max.y + (spiritHeight * 0.5f) + clearanceMargin + 0.15f, center.z);

            int passedCount = 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                bool ok = ValidateCandidate(candidates[i], center, source, i == 9, out Vector3 finalPos, out string failReason);
                _lastResults.Add(new ExitCandidateResult(i, finalPos, ok, failReason));
                if (ok)
                {
                    passedCount++;
                    if (safePosition == Vector3.zero)
                        safePosition = finalPos;
                }
            }

            if (passedCount > 0)
            {
                LastSummary = $"PASSED ({passedCount}/{candidates.Length} valid)";
                return true;
            }

            LastSummary = "BLOCKED (0/10 valid candidates)";
            return false;
        }

        private bool ValidateCandidate(
            Vector3 rawCandidate,
            Vector3 originCenter,
            PossessableObject source,
            bool isOverhead,
            out Vector3 resolvedPos,
            out string failReason)
        {
            resolvedPos = rawCandidate;

            // 1. Playable bounds check
            if (usePlayableBounds && !playableBounds.Contains(rawCandidate))
            {
                failReason = "OutOfBounds";
                return false;
            }

            // 2. Ground support & 3. Walkable slope
            Vector3 rayOrigin = rawCandidate + Vector3.up * 0.35f;
            float maxRay = isOverhead ? (maxGroundCheckDistance + 2.5f) : maxGroundCheckDistance;
            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit groundHit, maxRay, PhysicsLayers.WalkableMask, QueryTriggerInteraction.Ignore))
            {
                failReason = "NoGroundSupport";
                return false;
            }

            float slopeDeg = Vector3.Angle(groundHit.normal, Vector3.up);
            if (slopeDeg > maxWalkableSlopeDeg)
            {
                failReason = $"SlopeTooSteep({slopeDeg:F0})";
                return false;
            }

            // Snap candidate height cleanly to hover above ground for non-overhead exits.
            if (!isOverhead)
                resolvedPos = new Vector3(rawCandidate.x, groundHit.point.y + targetHoverHeight, rawCandidate.z);

            if (usePlayableBounds && !playableBounds.Contains(resolvedPos))
            {
                failReason = "OutOfBounds";
                return false;
            }

            // Compute capsule endpoints
            GetCapsulePoints(resolvedPos, out Vector3 capBottom, out Vector3 capTop);

            // 4. Hazard / restricted volume exclusion
            if (Physics.CheckCapsule(capBottom, capTop, spiritRadius, PhysicsLayers.HazardMask, QueryTriggerInteraction.Collide))
            {
                failReason = "HazardOverlap";
                return false;
            }

            // 5. Capsule clearance (excluding possessed object's own colliders)
            int overlapCount = Physics.OverlapCapsuleNonAlloc(capBottom, capTop, spiritRadius, _overlapBuffer, PhysicsLayers.ObstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider c = _overlapBuffer[i];
                if (c != null && !source.ContainsCollider(c))
                {
                    failReason = $"CapsuleBlocked({c.name})";
                    return false;
                }
            }

            // 6. Path sweep (prevents exiting across a thin wall)
            // Keep sweep origin safely above the ground plane so the lower capsule hemisphere never grazes the floor.
            Vector3 sweepOrigin = new Vector3(
                originCenter.x,
                Mathf.Max(originCenter.y, groundHit.point.y + (spiritHeight * 0.5f) + 0.08f),
                originCenter.z);
            Vector3 sweepDir = resolvedPos - sweepOrigin;
            float sweepDist = sweepDir.magnitude;
            if (sweepDist > 0.05f)
            {
                GetCapsulePoints(sweepOrigin, out Vector3 origBottom, out Vector3 origTop);
                int hitCount = Physics.CapsuleCastNonAlloc(
                    origBottom, origTop, spiritRadius * 0.85f,
                    sweepDir / sweepDist, _sweepBuffer, sweepDist,
                    PhysicsLayers.ObstacleMask, QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hitCount; i++)
                {
                    Collider c = _sweepBuffer[i].collider;
                    if (c != null && !source.ContainsCollider(c))
                    {
                        failReason = $"PathBlocked({c.name})";
                        return false;
                    }
                }
            }

            // 7. Ledge margin (require >= 2 of 4 perimeter points supported near ground height)
            int supportedPerimeter = 0;
            Vector3[] offsets =
            {
                new Vector3(ledgeSampleRadius, 0f, 0f),
                new Vector3(-ledgeSampleRadius, 0f, 0f),
                new Vector3(0f, 0f, ledgeSampleRadius),
                new Vector3(0f, 0f, -ledgeSampleRadius)
            };
            float maxLedgeDrop = 0.65f;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 sampleTop = new Vector3(resolvedPos.x + offsets[i].x, groundHit.point.y + 0.5f, resolvedPos.z + offsets[i].z);
                if (Physics.Raycast(sampleTop, Vector3.down, out RaycastHit ledgeHit, 0.5f + maxLedgeDrop, PhysicsLayers.WalkableMask, QueryTriggerInteraction.Ignore))
                {
                    if (Vector3.Angle(ledgeHit.normal, Vector3.up) <= maxWalkableSlopeDeg)
                        supportedPerimeter++;
                }
            }

            if (supportedPerimeter < 2)
            {
                failReason = "UnsupportedLedge";
                return false;
            }

            failReason = "OK";
            return true;
        }

        private void GetCapsulePoints(Vector3 center, out Vector3 bottom, out Vector3 top)
        {
            float halfSegment = Mathf.Max(0f, (spiritHeight * 0.5f) - spiritRadius);
            bottom = center - Vector3.up * halfSegment;
            top = center + Vector3.up * halfSegment;
        }
    }
}
