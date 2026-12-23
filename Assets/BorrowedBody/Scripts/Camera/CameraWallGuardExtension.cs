using BorrowedBody.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace BorrowedBody.CameraRig
{
    /// <summary>
    /// Post-Body Cinemachine extension handling collision-first containment across walls, floors,
    /// pillars, doorways, and ceilings. Enforces possessed-object mesh clearance, smooth asymmetric
    /// pull-in/pull-out distance recovery, and overlap depenetration without rigid room clamping.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraWallGuardExtension : CinemachineExtension
    {
        [SerializeField] private LayerMask collideAgainst = 0;
        [Min(0.05f)] [SerializeField] private float cameraRadius = 0.30f;
        [Min(0.05f)] [SerializeField] private float minDistanceFromPivot = 0.14f;
        [Min(0.20f)] [SerializeField] private float objectMinSafeDistance = 0.70f;
        [Min(1f)] [SerializeField] private float collisionPullInSpeed = 28f;
        [Min(0.5f)] [SerializeField] private float collisionPullOutSpeed = 5.5f;
        [Range(0f, 1.2f)] [SerializeField] private float tightSpacePitchLift = 0.45f;

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private float _smoothedDist;
        private bool _hasSmoothedDist;
        private float _smoothingScale = 1f;

        public float LastResolvedDistance { get; private set; }
        public bool WasObstructedLastFrame { get; private set; }
        public bool WasCeilingClampedLastFrame { get; private set; }
        public Vector3 LastSafePosition { get; private set; }
        public float ObjectMinSafeDistance => objectMinSafeDistance;

        public void Configure(LayerMask mask, float radius = 0.30f, float minDist = 0.14f)
        {
            collideAgainst = mask;
            cameraRadius = Mathf.Max(0.05f, radius);
            minDistanceFromPivot = Mathf.Max(0.05f, minDist);
        }

        public void ConfigureFraming(
            float minSafeDist,
            float radius,
            float pullInSpeed,
            float pullOutSpeed,
            float pitchLift)
        {
            objectMinSafeDistance = Mathf.Max(minDistanceFromPivot, minSafeDist);
            cameraRadius = Mathf.Max(0.05f, radius);
            collisionPullInSpeed = Mathf.Max(1f, pullInSpeed);
            collisionPullOutSpeed = Mathf.Max(0.5f, pullOutSpeed);
            tightSpacePitchLift = Mathf.Clamp(pitchLift, 0f, 1.2f);
        }

        public void SetSmoothingScale(float scale)
        {
            _smoothingScale = Mathf.Clamp(scale, 0.4f, 2.0f);
        }

        public void ResetSmoothing()
        {
            _hasSmoothedDist = false;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
                return;

            int mask = collideAgainst.value != 0 ? collideAgainst.value : PhysicsLayers.CameraObstacleMask;
            Vector3 pivot = vcam.Follow != null
                ? vcam.Follow.position
                : (state.HasLookAt() ? state.ReferenceLookAt : state.GetCorrectedPosition());

            Vector3 camPos = state.GetCorrectedPosition();
            Vector3 delta = camPos - pivot;
            float desiredDist = delta.magnitude;
            if (desiredDist <= 1e-4f)
                return;

            Vector3 dir = delta / desiredDist;
            float dt = deltaTime > 0f ? deltaTime : Time.unscaledDeltaTime;

            // Pass 1: Zero-radius raycast from the exact orbit pivot (no near-wall blind zone).
            float hitDist = desiredDist;
            bool obstructed = false;
            if (Physics.Raycast(pivot, dir, out RaycastHit rayHit, desiredDist + cameraRadius, mask, QueryTriggerInteraction.Ignore))
            {
                hitDist = Mathf.Min(hitDist, Mathf.Max(minDistanceFromPivot, rayHit.distance - cameraRadius));
                obstructed = true;
            }

            // Pass 2: Oblique SphereCast for walls, corners, floors, doorways, and ceilings.
            if (Physics.SphereCast(pivot, cameraRadius * 0.75f, dir, out RaycastHit sphereHit, hitDist, mask, QueryTriggerInteraction.Ignore) &&
                sphereHit.distance > 0f)
            {
                hitDist = Mathf.Min(hitDist, Mathf.Max(minDistanceFromPivot, sphereHit.distance - 0.04f));
                obstructed = true;
            }

            // Pass 3: Asymmetric distance smoothing (zero prolonged clipping on obstruction; smooth pull-out on clearance).
            if (!_hasSmoothedDist || dt <= 0f)
            {
                _smoothedDist = hitDist;
                _hasSmoothedDist = true;
            }
            else if (hitDist < _smoothedDist)
            {
                // Snap inward immediately when blocked by geometry so the camera never lingers clipped.
                _smoothedDist = obstructed
                    ? hitDist
                    : Mathf.MoveTowards(_smoothedDist, hitDist, collisionPullInSpeed * _smoothingScale * dt);
            }
            else
            {
                _smoothedDist = Mathf.MoveTowards(_smoothedDist, hitDist, collisionPullOutSpeed * _smoothingScale * dt);
            }

            Vector3 safePos = pivot + dir * _smoothedDist;

            // Pass 4: Vertical ceiling probe (caps height beneath ceilings & low overhangs).
            bool ceilingClamped = false;
            float maxAllowedY = float.PositiveInfinity;
            if (Physics.SphereCast(pivot, cameraRadius * 0.65f, Vector3.up, out RaycastHit pivotCeil, 14f, mask, QueryTriggerInteraction.Ignore))
                maxAllowedY = Mathf.Min(maxAllowedY, pivotCeil.point.y - cameraRadius - 0.05f);

            Vector3 horizProbe = new Vector3(safePos.x, pivot.y, safePos.z);
            if (!Physics.Linecast(pivot, horizProbe, mask, QueryTriggerInteraction.Ignore) &&
                Physics.SphereCast(horizProbe, cameraRadius * 0.55f, Vector3.up, out RaycastHit overhangCeil, 14f, mask, QueryTriggerInteraction.Ignore))
            {
                maxAllowedY = Mathf.Min(maxAllowedY, overhangCeil.point.y - cameraRadius - 0.05f);
            }

            if (safePos.y > maxAllowedY)
            {
                safePos.y = Mathf.Max(pivot.y - 0.25f, maxAllowedY);
                ceilingClamped = true;
                obstructed = true;

                // Re-verify line-of-sight from pivot after lowering Y so clamping never pushes through a wall.
                Vector3 toClamped = safePos - pivot;
                float clampedDist = toClamped.magnitude;
                if (clampedDist > 1e-4f &&
                    Physics.Raycast(pivot, toClamped / clampedDist, out RaycastHit postClampHit, clampedDist + cameraRadius, mask, QueryTriggerInteraction.Ignore))
                {
                    float safeLen = Mathf.Max(minDistanceFromPivot, postClampHit.distance - cameraRadius);
                    safePos = pivot + (toClamped / clampedDist) * safeLen;
                }
            }

            // Pass 5: Object-mesh exclusion (gently lift or sidestep if wall compresses camera inside target body).
            float effectiveMin = Mathf.Max(minDistanceFromPivot, objectMinSafeDistance);
            float currentDist = Vector3.Distance(safePos, pivot);
            if (obstructed && currentDist < effectiveMin)
            {
                Vector3 lifted = safePos;
                float desiredLiftY = Mathf.Min(maxAllowedY, pivot.y + tightSpacePitchLift);
                if (desiredLiftY > safePos.y + 0.05f)
                {
                    Vector3 candidate = new Vector3(safePos.x, desiredLiftY, safePos.z);
                    if (!Physics.Linecast(pivot, candidate, mask, QueryTriggerInteraction.Ignore))
                    {
                        lifted = candidate;
                        safePos = lifted;
                    }
                }

                // If still too close to target mesh, try a small lateral shift perpendicular to view direction.
                currentDist = Vector3.Distance(safePos, pivot);
                if (currentDist < effectiveMin)
                {
                    Vector3 horizDir = Vector3.ProjectOnPlane(dir, Vector3.up);
                    if (horizDir.sqrMagnitude > 1e-4f)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, horizDir.normalized);
                        float sideStep = Mathf.Min(0.65f, effectiveMin - currentDist + 0.25f);
                        Vector3 rightCand = safePos + side * sideStep;
                        Vector3 leftCand = safePos - side * sideStep;

                        bool rightClear = !Physics.Linecast(pivot, rightCand, mask, QueryTriggerInteraction.Ignore) &&
                                          !Physics.CheckSphere(rightCand, cameraRadius * 0.7f, mask, QueryTriggerInteraction.Ignore);
                        bool leftClear = !Physics.Linecast(pivot, leftCand, mask, QueryTriggerInteraction.Ignore) &&
                                         !Physics.CheckSphere(leftCand, cameraRadius * 0.7f, mask, QueryTriggerInteraction.Ignore);

                        if (rightClear && Vector3.Distance(rightCand, pivot) > currentDist)
                            safePos = rightCand;
                        else if (leftClear && Vector3.Distance(leftCand, pivot) > currentDist)
                            safePos = leftCand;
                    }
                }
            }

            // Pass 6: Overlap depenetration via Collider.ClosestPoint (up to 3 iterations).
            for (int iter = 0; iter < 3; iter++)
            {
                int count = Physics.OverlapSphereNonAlloc(safePos, cameraRadius, _overlapBuffer, mask, QueryTriggerInteraction.Ignore);
                bool pushed = false;
                for (int i = 0; i < count; i++)
                {
                    Collider c = _overlapBuffer[i];
                    if (c == null)
                        continue;

                    if (c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mc && mc.convex))
                    {
                        Vector3 closest = c.ClosestPoint(safePos);
                        Vector3 push = safePos - closest;
                        float d = push.magnitude;
                        if (d < cameraRadius && d > 1e-5f)
                        {
                            safePos += (push / d) * (cameraRadius - d);
                            pushed = true;
                        }
                    }
                }

                if (safePos.y > maxAllowedY)
                    safePos.y = maxAllowedY;

                if (!pushed)
                    break;
            }

            LastSafePosition = safePos;
            LastResolvedDistance = Vector3.Distance(safePos, pivot);
            WasObstructedLastFrame = obstructed;
            WasCeilingClampedLastFrame = ceilingClamped;

            Vector3 correction = safePos - camPos;
            if (correction.sqrMagnitude > 1e-8f)
            {
                state.PositionCorrection += correction;
                Vector3 toPivot = pivot - safePos;
                if (toPivot.sqrMagnitude > 1e-5f)
                    state.RawOrientation = Quaternion.LookRotation(toPivot.normalized, state.ReferenceUp);
            }
        }
    }
}
