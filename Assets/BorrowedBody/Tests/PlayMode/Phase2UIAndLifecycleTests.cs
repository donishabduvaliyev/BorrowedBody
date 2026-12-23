using System;
using System.Collections;
using System.IO;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Puzzles;
using BorrowedBody.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase2UIAndLifecycleTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bb_p2_pm_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            GameSettingsService.ConfigureDirectoryForTests(_tempDir);
            UIManager.ResetIntroHistoryForTests();
            PuzzleFeedbackBus.ClearLast();
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioChannelRouter.SetChannelVolumes(1f, 0.75f, 0.9f, 0.85f);
            GameSettingsService.ConfigureDirectoryForTests(null);

            if (GameBootstrapper.Instance != null)
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);

            Scene blank = SceneManager.CreateScene("P2Cleanup_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(blank);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && s != blank)
                {
                    AsyncOperation op = SceneManager.UnloadSceneAsync(s);
                    if (op != null)
                        yield return op;
                }
            }

            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [UnityTest]
        public IEnumerator R00_MainMenu_SettingsControlsNewGameConfirmAndReturnToMenu()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;
            GameBootstrapper boot = GameBootstrapper.Instance;
            Assert.IsNotNull(boot);
            boot.ConfigureForTests(_tempDir, persistToDisk: true, autoLoad: false);
            boot.Progress.SetFlag(WorldProgressFlags.R00BasementDoorBreached);
            Assert.IsTrue(boot.SaveProgress());

            float initTimeout = 12f;
            while (boot.SceneFlow.IsLoading && initTimeout > 0f) { initTimeout -= Time.unscaledDeltaTime; yield return null; }

            Assert.IsTrue(boot.SceneFlow.TryLoadWorldScene("R00_GrandLobby", "Lobby_Awakening"));
            float timeout = 12f;
            while (boot.SceneFlow.IsLoading && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            yield return null;

            // Resolve components from the active world scene (Bootstrap also holds its own persistent InputRouter).
            Scene r00 = SceneManager.GetActiveScene();
            UIManager ui = FindInScene<UIManager>(r00);
            CameraDirector dir = FindInScene<CameraDirector>(r00);
            InputRouter router = FindInScene<InputRouter>(r00);
            Assert.IsNotNull(ui);
            Assert.IsNotNull(dir);
            Assert.IsNotNull(router);

            ui.OpenMainMenu();
            Assert.IsTrue(ui.IsMainMenuOpen);
            Assert.IsTrue(dir.IsMenuOrbitMode);
            Assert.AreEqual(InputMode.UI, router.CurrentMode,
                $"routers={UnityEngine.Object.FindObjectsByType<InputRouter>(FindObjectsInactive.Include).Length}, uis={UnityEngine.Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include).Length}, scene={SceneManager.GetActiveScene().name}");

            ui.OpenSettings("main");
            Assert.IsTrue(ui.IsSettingsOpen);
            ui.ApplySettingsUpdate(d => { d.musicVolume = 0.3f; d.cameraDistanceScale = 1.1f; });
            Assert.AreEqual(0.3f, AudioChannelRouter.GetChannelMultiplier(AudioChannel.Music), 0.001f);
            ui.CloseSettings();
            Assert.IsFalse(ui.IsSettingsOpen);

            ui.OpenControls("main");
            Assert.IsTrue(ui.IsControlsOpen);
            ui.CloseControls();
            Assert.IsFalse(ui.IsControlsOpen);

            // New Game prompts confirmation when a save file exists.
            ui.RequestNewGame();
            Assert.IsTrue(ui.IsConfirmOpen, "New Game must ask confirmation when save exists.");
            ui.ConfirmPendingAction();
            Assert.IsFalse(ui.IsMainMenuOpen);
            Assert.IsFalse(dir.IsMenuOrbitMode);
            Assert.AreEqual(InputMode.Spirit, router.CurrentMode);
            Assert.IsFalse(boot.HasExistingSave());

            ui.OpenPause();
            Assert.IsTrue(ui.IsPaused);
            ui.ReturnToMainMenu();
            Assert.IsTrue(ui.IsMainMenuOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator M01_RoomIntroObjectivesFeedbackAndRestartConfirmation()
        {
            yield return SceneManager.LoadSceneAsync("MaintenanceWing_VerticalSlice", LoadSceneMode.Single);
            yield return null;
            yield return null;

            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            Assert.IsNotNull(ui);
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<M01RoomObjectiveSource>());

            Assert.IsTrue(ui.IsRoomIntroVisible, "RoomIntroBanner must show on first room entry.");
            StringAssert.Contains("MAINTENANCE WORKSHOP", ui.LastRoomIntroTitle);
            Assert.AreEqual("Restore Electrical Supply", ui.LastObjectiveMain);

            PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, "Power unavailable — restore supply");
            Assert.AreEqual("Power unavailable — restore supply", ui.LastFeedbackMessage);

            var resetCtrl = UnityEngine.Object.FindAnyObjectByType<RoomResetController>();
            Assert.IsNotNull(resetCtrl);
            int beforeResets = resetCtrl.ResetCount;

            ui.OpenPause();
            ui.RequestRestartRoom();
            Assert.IsTrue(ui.IsConfirmOpen, "Restart Room must require confirmation.");
            Assert.AreEqual(beforeResets, resetCtrl.ResetCount);

            ui.CancelPendingConfirmation();
            Assert.AreEqual(beforeResets, resetCtrl.ResetCount);

            ui.RequestRestartRoom();
            ui.ConfirmPendingAction();
            Assert.IsFalse(ui.IsPaused);
            Assert.AreEqual(beforeResets + 1, resetCtrl.ResetCount);
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
