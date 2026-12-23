using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Persistent bootstrap root that configures physics collision rules, owns cross-scene
    /// WorldProgressState + SaveSystem, and ensures exactly one active world scene is loaded.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private SceneFlowManager sceneFlowManager;
        [SerializeField] private string initialWorldSceneName = "R00_GrandLobby";
        [SerializeField] private string initialSpawnId = "Lobby_Awakening";
        [SerializeField] private bool autoLoadInitialScene = true;
        [SerializeField] private bool showMainMenuOnBoot = true;
        [SerializeField] private bool enableDiskPersistence = true;
        [SerializeField] private string saveSlotName = SaveSystem.DefaultSlotName;

        public static GameBootstrapper Instance { get; private set; }
        public SceneFlowManager SceneFlow => sceneFlowManager;
        public WorldProgressState Progress { get; private set; }
        public SaveSystem SaveService { get; private set; }
        public SaveLoadStatus LastLoadStatus { get; private set; } = SaveLoadStatus.MissingCreatedDefault;
        public string SaveSlotName => saveSlotName;
        public bool ShowMainMenuOnBoot => showMainMenuOnBoot;
        public bool HasStartedGameplay { get; private set; }

        public void MarkGameplayStarted() => HasStartedGameplay = true;
        public void ReturnToMainMenuState() => HasStartedGameplay = false;
        public bool HasExistingSave() => SaveService != null && SaveService.SlotExists(saveSlotName);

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
            GameSettingsService.EnsureLoaded();
            GameSettingsService.ApplyAll();

            SaveService = new SaveSystem(Path.Combine(Application.persistentDataPath, "Saves"));
            Progress = WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId);

            if (enableDiskPersistence)
                LoadSavedProgress();
        }

        private void Start()
        {
            if (sceneFlowManager == null)
                return;

            // Only auto-load if Bootstrap is the sole loaded scene (avoids duplicating a directly opened world scene).
            if (autoLoadInitialScene && SceneManager.loadedSceneCount == 1 && !string.IsNullOrWhiteSpace(initialWorldSceneName))
            {
                string targetScene = initialWorldSceneName;
                string targetSpawn = initialSpawnId;

                if (Progress != null &&
                    !string.IsNullOrWhiteSpace(Progress.LastSceneName) &&
                    Application.CanStreamedLevelBeLoaded(Progress.LastSceneName))
                {
                    targetScene = Progress.LastSceneName;
                    targetSpawn = Progress.LastSpawnId;
                }

                sceneFlowManager.TryLoadWorldScene(targetScene, targetSpawn);
            }
            else if (SceneManager.loadedSceneCount > 1)
            {
                sceneFlowManager.SyncActiveWorldSceneFromOpenScenes();
            }
        }

        public bool SaveProgress()
        {
            if (!enableDiskPersistence || SaveService == null || Progress == null)
                return true;

            return SaveService.TrySave(Progress, saveSlotName, out _);
        }

        public SaveLoadResult LoadSavedProgress()
        {
            if (SaveService == null)
                SaveService = new SaveSystem(Path.Combine(Application.persistentDataPath, "Saves"));
            if (Progress == null)
                Progress = WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId);

            SaveLoadResult result = SaveService.Load(saveSlotName);
            LastLoadStatus = result.Status;

            if (result.Status == SaveLoadStatus.MissingCreatedDefault)
                Progress.LoadFromData(WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId).ToDataCopy());
            else
                Progress.LoadFromData(result.Data);

            return result;
        }

        public void ResetProgress(bool deleteSaveFile = true)
        {
            if (deleteSaveFile)
                SaveService?.DeleteSlot(saveSlotName);

            Progress ??= WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId);
            Progress.LoadFromData(WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId).ToDataCopy());
            LastLoadStatus = SaveLoadStatus.MissingCreatedDefault;
        }

        public void ConfigureForTests(string tempSaveDir, bool persistToDisk, bool autoLoad = false)
        {
            enableDiskPersistence = persistToDisk;
            autoLoadInitialScene = autoLoad;
            showMainMenuOnBoot = false;
            HasStartedGameplay = true;
            SaveService = new SaveSystem(tempSaveDir);
            Progress = WorldProgressState.CreateDefault(initialWorldSceneName, initialSpawnId);
            if (persistToDisk)
                LoadSavedProgress();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
