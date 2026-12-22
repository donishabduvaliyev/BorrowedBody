using BorrowedBody.Core;
using BorrowedBody.Player;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Places the Spirit at the requested SceneSpawnPoint in this scene upon entry
    /// and marks the scene as visited in WorldProgressState.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class SceneEntrySpawnApplier : MonoBehaviour
    {
        [SerializeField] private SpiritController spiritController;
        [SerializeField] private Transform cameraAnchorProxy;

        public void Configure(SpiritController spirit, Transform camProxy)
        {
            spiritController = spirit;
            cameraAnchorProxy = camProxy;
        }

        private void Start()
        {
            if (spiritController == null)
                spiritController = FindAnyObjectByType<SpiritController>();

            string requestedSpawnId = GameBootstrapper.Instance != null && GameBootstrapper.Instance.SceneFlow != null
                ? GameBootstrapper.Instance.SceneFlow.ConsumePendingSpawnPointId()
                : null;

            SceneSpawnPoint target = FindSpawnPointInScene(requestedSpawnId);
            if (target != null && spiritController != null)
            {
                Vector3 pos = target.SpawnPosition;
                Quaternion rot = target.SpawnRotation;

                spiritController.transform.SetPositionAndRotation(pos, rot);
                if (spiritController.Body != null)
                {
                    spiritController.Body.position = pos;
                    spiritController.Body.rotation = rot;
                    spiritController.Body.linearVelocity = Vector3.zero;
                    spiritController.Body.angularVelocity = Vector3.zero;
                }

                if (spiritController.Breadcrumbs != null)
                    spiritController.Breadcrumbs.SetInitialSafePosition(pos);

                if (cameraAnchorProxy != null)
                    cameraAnchorProxy.position = spiritController.CameraAnchor.position;
            }

            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.Progress != null)
                GameBootstrapper.Instance.Progress.MarkSceneVisited(gameObject.scene.name);
        }

        private SceneSpawnPoint FindSpawnPointInScene(string requestedId)
        {
            SceneSpawnPoint[] points = FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Exclude);
            SceneSpawnPoint defaultPoint = null;

            for (int i = 0; i < points.Length; i++)
            {
                SceneSpawnPoint p = points[i];
                if (p == null || p.gameObject.scene != gameObject.scene)
                    continue;

                if (!string.IsNullOrWhiteSpace(requestedId) &&
                    string.Equals(p.SpawnId, requestedId, System.StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }

                if (p.IsDefault && defaultPoint == null)
                    defaultPoint = p;
            }

            return defaultPoint;
        }
    }
}
