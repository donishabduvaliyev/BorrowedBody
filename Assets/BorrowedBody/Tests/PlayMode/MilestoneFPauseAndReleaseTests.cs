using System.Collections;
using System.IO;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneFPauseAndReleaseTests
    {
        private static readonly string[] AllWorldScenes =
        {
            "R00_GrandLobby",
            "MaintenanceWing_VerticalSlice",
            "M02_ServicePassage",
            "M03_SumpPumpRoom",
            "O01_TestingBay",
            "O02_LostAndFoundVault",
            "L01_ResidentialHallway",
            "L02_Apartment204",
            "L03_HousekeepingSuite",
            "L04_Conservatory",
            "A01_CatalogHall",
            "A02_RestrictedVault",
            "A03_AtticOffice",
            "O03_FreightSortingLoft"
        };

        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "bb_milestonef_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.volume = 1f;

            if (GameBootstrapper.Instance != null)
                Object.Destroy(GameBootstrapper.Instance.gameObject);

            Scene blank = SceneManager.CreateScene("BlankCleanup_MilestoneF");
            SceneManager.SetActiveScene(blank);

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != blank && s.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(s);
            }

            if (Directory.Exists(_tempSaveDir))
                Directory.Delete(_tempSaveDir, true);
        }

        [UnityTest]
        public IEnumerator PauseMenu_OpensAppliesSettingsAndResumesCleanly()
        {
            yield return SceneManager.LoadSceneAsync("R00_GrandLobby", LoadSceneMode.Single);
            yield return null;
            yield return null;

            PossessionHudController hud = Object.FindAnyObjectByType<PossessionHudController>();
            Assert.IsNotNull(hud, "R00_GrandLobby must contain PossessionHudController.");

            PauseMenuController pause = hud.GetComponent<PauseMenuController>();
            Assert.IsNotNull(pause, "PossessionHudController must auto-attach PauseMenuController.");

            InputRouter router = Object.FindAnyObjectByType<InputRouter>();
            Assert.IsNotNull(router, "R00_GrandLobby must contain InputRouter.");
            Assert.AreEqual(InputMode.Spirit, router.CurrentMode);

            pause.OpenPause();
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual(InputMode.UI, router.CurrentMode);

            pause.SetMouseSensitivity(0.42f);
            pause.SetInvertY(true);
            pause.SetCameraShake(0.35f);
            pause.SetMasterVolume(0.6f);

            Assert.AreEqual(0.42f, pause.ActiveSettings.mouseSensitivity, 0.001f);
            Assert.IsTrue(pause.ActiveSettings.invertY);
            Assert.AreEqual(0.35f, pause.ActiveSettings.cameraShakeIntensity, 0.001f);
            Assert.AreEqual(0.6f, AudioListener.volume, 0.001f);

            pause.ClosePause();
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(InputMode.Spirit, router.CurrentMode);
        }

        [UnityTest]
        public IEnumerator All14AlderHouseScenes_LoadViaBootstrapWithSingleActiveWorldScene()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;

            GameBootstrapper boot = GameBootstrapper.Instance;
            Assert.IsNotNull(boot, "Bootstrap scene must initialize GameBootstrapper.");
            boot.ConfigureForTests(_tempSaveDir, persistToDisk: false, autoLoad: false);
            SceneFlowManager flow = boot.SceneFlow;
            Assert.IsNotNull(flow, "GameBootstrapper must own SceneFlowManager.");

            // Bootstrap.Start() auto-loads the initial world scene before ConfigureForTests runs.
            float initTimeout = 15f;
            while (flow.IsLoading && initTimeout > 0f)
            {
                initTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(flow.IsLoading, "Initial Bootstrap auto-load timed out.");

            foreach (string sceneName in AllWorldScenes)
            {
                Assert.IsTrue(flow.TryLoadWorldScene(sceneName, "Default"),
                    $"TryLoadWorldScene failed to start loading '{sceneName}'.");

                float timeout = 15f;
                while (flow.IsLoading && timeout > 0f)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                Assert.IsFalse(flow.IsLoading, $"Loading '{sceneName}' timed out.");
                yield return null;
                yield return null;

                Assert.AreEqual(2, SceneManager.sceneCount,
                    $"Expected Bootstrap + '{sceneName}' (2 scenes), found {SceneManager.sceneCount}.");
                Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name,
                    $"Active world scene mismatch after loading '{sceneName}'.");

                PossessionHudController hud = Object.FindAnyObjectByType<PossessionHudController>();
                Assert.IsNotNull(hud, $"'{sceneName}' missing PossessionHudController.");
                Assert.IsNotNull(hud.GetComponent<PauseMenuController>(),
                    $"'{sceneName}' missing auto-attached PauseMenuController.");
            }
        }
    }
}
