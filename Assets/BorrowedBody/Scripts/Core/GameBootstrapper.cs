using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Persistent bootstrap root that configures physics collision rules and ensures
    /// a single active world scene is loaded atop Bootstrap.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private SceneFlowManager sceneFlowManager;
        [SerializeField] private string initialWorldSceneName = "Phase1_TestRoom";
        [SerializeField] private bool autoLoadInitialScene = true;

        public static GameBootstrapper Instance { get; private set; }
        public SceneFlowManager SceneFlow => sceneFlowManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (sceneFlowManager == null)
                sceneFlowManager = GetComponentInChildren<SceneFlowManager>();

            PhysicsLayers.ApplyCollisionMatrixDefaults();
        }

        private void Start()
        {
            if (!autoLoadInitialScene || sceneFlowManager == null || string.IsNullOrWhiteSpace(initialWorldSceneName))
                return;

            // Only auto-load if Bootstrap is the sole loaded scene (avoids duplicating a directly opened world scene).
            if (SceneManager.loadedSceneCount == 1)
                sceneFlowManager.LoadWorldScene(initialWorldSceneName);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
