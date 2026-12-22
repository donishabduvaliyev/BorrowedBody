using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Manages the persistent Bootstrap scene + exactly one active additive world scene.
    /// Guards against duplicate triggers, invalid destination scenes, and interrupted loads.
    /// </summary>
    public sealed class SceneFlowManager : MonoBehaviour
    {
        public string ActiveWorldSceneName { get; private set; }
        public string PendingSpawnPointId { get; private set; }
        public bool IsLoading { get; private set; }

        private string _bootstrapSceneName;

        public event Action<string> WorldSceneLoaded;
        public event Action<string> WorldSceneUnloading;
        public event Action<string, string> WorldSceneTransitionBlocked;

        private void Awake()
        {
            // Capture Bootstrap scene name BEFORE DontDestroyOnLoad moves this GameObject
            // into the synthetic "DontDestroyOnLoad" scene.
            Scene host = gameObject.scene;
            if (host.IsValid() && !string.IsNullOrEmpty(host.name) && host.name != "DontDestroyOnLoad")
                _bootstrapSceneName = host.name;
        }

        private bool IsPersistentScene(Scene scene)
        {
            if (!scene.IsValid())
                return true;
            if (scene.name == "DontDestroyOnLoad")
                return true;
            if (!string.IsNullOrEmpty(_bootstrapSceneName) && scene.name == _bootstrapSceneName)
                return true;
            return scene.name == "Bootstrap";
        }

        private void OnDisable()
        {
            // Recover safely if coroutine is interrupted by disable/teardown mid-load.
            if (IsLoading)
            {
                IsLoading = false;
                PendingSpawnPointId = null;
            }
        }

        public void LoadWorldScene(string sceneName)
        {
            TryLoadWorldScene(sceneName, null);
        }

        public bool TryLoadWorldScene(string sceneName, string spawnPointId = null)
        {
            if (IsLoading)
            {
                WorldSceneTransitionBlocked?.Invoke(sceneName, "Another scene transition is already in progress.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                WorldSceneTransitionBlocked?.Invoke(sceneName, "Target scene name is empty.");
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"[SceneFlowManager] Scene '{sceneName}' cannot be loaded (missing from Build Settings or invalid). Keeping current scene active.");
                WorldSceneTransitionBlocked?.Invoke(sceneName, "Scene is not in Build Settings.");
                return false;
            }

            StartCoroutine(LoadWorldSceneRoutine(sceneName, spawnPointId));
            return true;
        }

        public string ConsumePendingSpawnPointId()
        {
            string id = PendingSpawnPointId;
            PendingSpawnPointId = null;
            return id;
        }

        public void SyncActiveWorldSceneFromOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && !IsPersistentScene(s))
                {
                    ActiveWorldSceneName = s.name;
                    SceneManager.SetActiveScene(s);
                    return;
                }
            }
        }

        private IEnumerator LoadWorldSceneRoutine(string sceneName, string spawnPointId)
        {
            IsLoading = true;
            PendingSpawnPointId = spawnPointId;

            var scenesToUnload = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && !IsPersistentScene(s))
                    scenesToUnload.Add(s);
            }

            // Enforce the one-active-world-scene invariant (also cleanly reloads same scene if requested).
            for (int i = 0; i < scenesToUnload.Count; i++)
            {
                Scene oldScene = scenesToUnload[i];
                if (!oldScene.IsValid() || !oldScene.isLoaded)
                    continue;

                if (SceneManager.sceneCount <= 1)
                    break;

                WorldSceneUnloading?.Invoke(oldScene.name);
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
                if (unloadOp != null)
                    yield return unloadOp;
            }

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (loadOp == null)
            {
                Debug.LogError($"[SceneFlowManager] Failed to start additive load for scene '{sceneName}'.");
                PendingSpawnPointId = null;
                IsLoading = false;
                WorldSceneTransitionBlocked?.Invoke(sceneName, "LoadSceneAsync returned null.");
                yield break;
            }

            yield return loadOp;

            Scene targetScene = SceneManager.GetSceneByName(sceneName);
            if (targetScene.IsValid() && targetScene.isLoaded)
            {
                SceneManager.SetActiveScene(targetScene);
                ActiveWorldSceneName = sceneName;
                IsLoading = false;
                WorldSceneLoaded?.Invoke(sceneName);
            }
            else
            {
                Debug.LogError($"[SceneFlowManager] Scene '{sceneName}' finished loading but is not valid/loaded.");
                PendingSpawnPointId = null;
                IsLoading = false;
                WorldSceneTransitionBlocked?.Invoke(sceneName, "Loaded scene handle is invalid.");
            }
        }
    }
}
