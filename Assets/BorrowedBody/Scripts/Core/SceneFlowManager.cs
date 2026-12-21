using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Manages the persistent Bootstrap scene + exactly one active additive world scene.
    /// </summary>
    public sealed class SceneFlowManager : MonoBehaviour
    {
        public string ActiveWorldSceneName { get; private set; }
        public bool IsLoading { get; private set; }

        public event Action<string> WorldSceneLoaded;
        public event Action<string> WorldSceneUnloading;

        public void LoadWorldScene(string sceneName)
        {
            if (IsLoading || string.IsNullOrWhiteSpace(sceneName))
                return;

            StartCoroutine(LoadWorldSceneRoutine(sceneName));
        }

        private IEnumerator LoadWorldSceneRoutine(string sceneName)
        {
            IsLoading = true;

            if (!string.IsNullOrEmpty(ActiveWorldSceneName) && ActiveWorldSceneName != sceneName)
            {
                Scene oldScene = SceneManager.GetSceneByName(ActiveWorldSceneName);
                if (oldScene.IsValid() && oldScene.isLoaded)
                {
                    WorldSceneUnloading?.Invoke(ActiveWorldSceneName);
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
                    if (unloadOp != null)
                        yield return unloadOp;
                }
            }

            Scene targetScene = SceneManager.GetSceneByName(sceneName);
            if (!targetScene.IsValid() || !targetScene.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (loadOp == null)
                {
                    Debug.LogError($"[SceneFlowManager] Failed to start additive load for scene '{sceneName}'. Is it in Build Settings?");
                    IsLoading = false;
                    yield break;
                }
                yield return loadOp;
                targetScene = SceneManager.GetSceneByName(sceneName);
            }

            if (targetScene.IsValid() && targetScene.isLoaded)
            {
                SceneManager.SetActiveScene(targetScene);
                ActiveWorldSceneName = sceneName;
                WorldSceneLoaded?.Invoke(sceneName);
            }

            IsLoading = false;
        }
    }
}
