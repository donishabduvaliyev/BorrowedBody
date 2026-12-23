using System;

namespace BorrowedBody.Core
{
    public enum AudioChannel
    {
        Music,
        SFX,
        Ambient
    }

    [Serializable]
    public sealed class GameSettingsData
    {
        public int schemaVersion = 1;

        // Audio (independent channels; Master drives AudioListener.volume / mixer master)
        public float masterVolume = 1.0f;
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.90f;
        public float ambientVolume = 0.85f;

        // Graphics
        public int qualityLevel = -1;
        public int resolutionWidth = 0;
        public int resolutionHeight = 0;
        public bool fullscreen = true;
        public int vSyncCount = 1;

        // Camera
        public float mouseSensitivity = 0.18f;
        public float controllerSensitivity = 140f;
        public bool invertY = false;
        public float cameraDistanceScale = 1.0f;
        public float cameraSmoothing = 1.0f;

        // Accessibility
        public bool subtitlesEnabled = true;
        public float uiScale = 1.0f;
        public float cameraShakeIntensity = 1.0f;
        public float motionEffectIntensity = 1.0f;

        public GameSettingsData Clone()
        {
            return (GameSettingsData)MemberwiseClone();
        }
    }
}
