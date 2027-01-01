using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityCoreKit.Runtime.Core.DefaultServices
{
    /// <summary>
    /// The saved form of the player's settings, used by <see cref="DefaultSettingsService"/>.
    /// Also used to pass default values to the service.
    /// </summary>
    [Serializable]
    public class SettingsData
    {
        /// <summary>The current format version. Increase it when the format changes, and migrate older data on load.</summary>
        public const int CurrentVersion = 1;

        /// <summary>The format version this data was saved with.</summary>
        [JsonProperty("version")] public int Version = CurrentVersion;

        /// <summary>Music volume, from 0 to 1.</summary>
        [JsonProperty("musicVolume")] public float MusicVolume = 1f;

        /// <summary>Sound effects volume, from 0 to 1.</summary>
        [JsonProperty("sfxVolume")] public float SfxVolume = 1f;

        /// <summary>Whether haptic feedback is enabled.</summary>
        [JsonProperty("hapticsEnabled")] public bool HapticsEnabled = true;

        /// <summary>The language the player picked, or an empty string to follow the device language.</summary>
        [JsonProperty("language")] public string Language = string.Empty;

        /// <summary>Per-game boolean settings.</summary>
        [JsonProperty("bools")] public Dictionary<string, bool> Bools = new();

        /// <summary>Per-game integer settings.</summary>
        [JsonProperty("ints")] public Dictionary<string, int> Ints = new();

        /// <summary>Per-game float settings.</summary>
        [JsonProperty("floats")] public Dictionary<string, float> Floats = new();

        /// <summary>Per-game string settings.</summary>
        [JsonProperty("strings")] public Dictionary<string, string> Strings = new();

        /// <summary>Returns a deep copy of this data.</summary>
        public SettingsData Clone()
        {
            return new SettingsData
            {
                Version = Version,
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                HapticsEnabled = HapticsEnabled,
                Language = Language,
                Bools = Bools != null ? new Dictionary<string, bool>(Bools) : new Dictionary<string, bool>(),
                Ints = Ints != null ? new Dictionary<string, int>(Ints) : new Dictionary<string, int>(),
                Floats = Floats != null ? new Dictionary<string, float>(Floats) : new Dictionary<string, float>(),
                Strings = Strings != null ? new Dictionary<string, string>(Strings) : new Dictionary<string, string>(),
            };
        }
    }
}
