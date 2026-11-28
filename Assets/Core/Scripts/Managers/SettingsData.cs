using System;

namespace PowerPulse.Core
{
    /// <summary>
    /// Serializable player settings, persisted as JSON by the SaveManager.
    /// </summary>
    [Serializable]
    public class SettingsData
    {
        /// <summary>Master volume, normalized between 0 and 1.</summary>
        public float MasterVolume = 0.5f;

        /// <summary>Music volume, normalized between 0 and 1.</summary>
        public float MusicVolume = 0.5f;

        /// <summary>SFX volume, normalized between 0 and 1.</summary>
        public float SfxVolume = 0.5f;

        /// <summary>Whether the audio output is muted.</summary>
        public bool IsMuted;
    }
}
