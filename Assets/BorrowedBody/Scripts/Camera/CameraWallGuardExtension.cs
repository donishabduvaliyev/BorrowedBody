using BorrowedBody.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace BorrowedBody.CameraRig
{
    /// <summary>
    /// Post-Body Cinemachine extension that eliminates CinemachineDeoccluder's near-wall blind zone
    /// via a zero-radius raycast from the exact orbit pivot, an oblique sphere sweep, and overlap depenetration.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraWallGuardExtension : CinemachineExtension
    {
        [SerializeField] private LayerMask collideAgainst = 0;
        [Min(0.05f)] [SerializeField] private float cameraRadius = 0.30f;
        [Min(0.05f)] [SerializeField] private float minDistanceFromPivot = 0.14f;

        private readonly Collider[] _overlapBuffer = new Collider[12];

        public void Configure(LayerMask mask, float radius = 0.30f, float minDist = 0.14f)
        {
            collideAgainst = mask;
            cameraRadius = Mathf.Max(0.05f, radius);
            minDistanceFromPivot = Mathf.Max(0.05f, minDist);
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
            float dist = delta.magnitude;
            if (dist <= 1e-4f)
                return;

            Vector3 dir = delta / dist;

            // Pass 1: Zero-radius raycast from the exact pivot (eliminates near-wall SphereCast blind zone).
            if (Physics.Raycast(pivot, dir, out RaycastHit rayHit, dist + cameraRadius, mask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Min(dist, Mathf.Max(minDistanceFromPivot, rayHit.distance - cameraRadius));

            // Pass 2: SphereCast for oblique walls, corners, and floor grazing.
            if (Physics.SphereCast(pivot, cameraRadius * 0.72f, dir, out RaycastHit sphereHit, dist, mask, QueryTriggerInteraction.Ignore) &&
                sphereHit.distance > 0f)
            {
                dist = Mathf.Min(dist, Mathf.Max(minDistanceFromPivot, sphereHit.distance - 0.04f));
            }

            Vector3 safePos = pivot + dir * dist;

            // Pass 3: Overlap depenetration via Collider.ClosestPoint (up to 2 iterations).
            for (int iter = 0; iter < 2; iter++)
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
                if (!pushed)
                    break;
            }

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
