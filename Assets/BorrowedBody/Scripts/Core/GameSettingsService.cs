using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Versioned JSON settings service persisting Audio, Graphics, Camera, and Accessibility
    /// preferences independently of gameplay save slots.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameSettingsService
    {
        public const int CurrentSchemaVersion = 1;
        public const string FileName = "settings.json";

        private static string s_DirectoryOverride;
        private static GameSettingsData s_Current;
        private static bool s_Loaded;

        public static GameSettingsData Current
        {
            get
            {
                EnsureLoaded();
                return s_Current;
            }
        }

        public static string SettingsPath
        {
            get
            {
                string dir = !string.IsNullOrWhiteSpace(s_DirectoryOverride)
                    ? s_DirectoryOverride
                    : Path.Combine(Application.persistentDataPath, "Saves");
                return Path.Combine(dir, FileName);
            }
        }

        public static event Action<GameSettingsData> SettingsChanged;

        public static void ConfigureDirectoryForTests(string directory)
        {
            s_DirectoryOverride = directory;
            s_Loaded = false;
            s_Current = new GameSettingsData();
        }

        public static void EnsureLoaded()
        {
            if (s_Loaded && s_Current != null)
                return;

            Load();
        }

        public static GameSettingsData Load()
        {
            s_Loaded = true;
            string path = SettingsPath;

            if (!File.Exists(path))
            {
                s_Current = new GameSettingsData();
                return s_Current;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    s_Current = new GameSettingsData();
                    return s_Current;
                }

                GameSettingsData parsed = JsonUtility.FromJson<GameSettingsData>(json);
                if (parsed == null || parsed.schemaVersion > CurrentSchemaVersion)
                {
                    s_Current = new GameSettingsData();
                    return s_Current;
                }

                Clamp(parsed);
                s_Current = parsed;
            }
            catch
            {
                s_Current = new GameSettingsData();
            }

            return s_Current;
        }

        public static bool Save()
        {
            EnsureLoaded();
            Clamp(s_Current);
            s_Current.schemaVersion = CurrentSchemaVersion;

            string path = SettingsPath;
            string tmp = path + ".tmp";
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(tmp, JsonUtility.ToJson(s_Current, true));
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSettingsService] Failed to save settings: {ex.Message}");
                if (File.Exists(tmp))
                {
                    try { File.Delete(tmp); } catch { }
                }
                return false;
            }
        }

        public static void ResetToDefaults()
        {
            s_Current = new GameSettingsData();
            s_Loaded = true;
            ApplyAll();
            Save();
        }

        public static void ApplyAll(AccessibilitySettings accessibility = null, PanelSettings panelSettings = null)
        {
            EnsureLoaded();
            Clamp(s_Current);

            AudioChannelRouter.SetChannelVolumes(
                s_Current.masterVolume,
                s_Current.musicVolume,
                s_Current.sfxVolume,
                s_Current.ambientVolume);

            if (QualitySettings.names != null && QualitySettings.names.Length > 0 &&
                s_Current.qualityLevel >= 0 && s_Current.qualityLevel < QualitySettings.names.Length)
            {
                QualitySettings.SetQualityLevel(s_Current.qualityLevel, applyExpensiveChanges: false);
            }

            QualitySettings.vSyncCount = Mathf.Clamp(s_Current.vSyncCount, 0, 2);

            if (!Application.isBatchMode && Application.isPlaying &&
                s_Current.resolutionWidth >= 640 && s_Current.resolutionHeight >= 480)
            {
                Screen.SetResolution(
                    s_Current.resolutionWidth,
                    s_Current.resolutionHeight,
                    s_Current.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            }
            else if (!Application.isBatchMode && Application.isPlaying)
            {
                Screen.fullScreenMode = s_Current.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            }

            if (accessibility != null)
            {
                accessibility.mouseSensitivity = s_Current.mouseSensitivity;
                accessibility.controllerSensitivity = s_Current.controllerSensitivity;
                accessibility.invertY = s_Current.invertY;
                accessibility.cameraShakeIntensity = s_Current.cameraShakeIntensity;
                accessibility.motionEffectIntensity = s_Current.motionEffectIntensity;
            }

            if (panelSettings != null)
                panelSettings.scale = Mathf.Clamp(s_Current.uiScale, 0.85f, 1.30f);

            SettingsChanged?.Invoke(s_Current);
        }

        private static void Clamp(GameSettingsData d)
        {
            d.masterVolume = Mathf.Clamp01(d.masterVolume);
            d.musicVolume = Mathf.Clamp01(d.musicVolume);
            d.sfxVolume = Mathf.Clamp01(d.sfxVolume);
            d.ambientVolume = Mathf.Clamp01(d.ambientVolume);
            d.vSyncCount = Mathf.Clamp(d.vSyncCount, 0, 2);
            d.mouseSensitivity = Mathf.Clamp(d.mouseSensitivity, 0.05f, 3.0f);
            d.controllerSensitivity = Mathf.Clamp(d.controllerSensitivity, 20f, 360f);
            d.cameraDistanceScale = Mathf.Clamp(d.cameraDistanceScale, 0.75f, 1.25f);
            d.cameraSmoothing = Mathf.Clamp(d.cameraSmoothing, 0.50f, 1.50f);
            d.uiScale = Mathf.Clamp(d.uiScale, 0.85f, 1.30f);
            d.cameraShakeIntensity = Mathf.Clamp01(d.cameraShakeIntensity);
            d.motionEffectIntensity = Mathf.Clamp01(d.motionEffectIntensity);
        }
    }
}
