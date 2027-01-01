using System;

namespace UnityCoreKit.Runtime.Core.Interfaces
{
    /// <summary>
    /// Stores player settings such as volumes, haptics and language, plus any per-game values.
    /// </summary>
    /// <remarks>
    /// Setting a value changes it in memory and raises <see cref="Changed"/> straight away, so
    /// other services (for example the audio manager) react while the player drags a slider.
    /// Call <see cref="Save"/> to persist the changes, for example when a settings screen closes.
    /// The default implementation also saves when the app loses focus or quits.
    /// </remarks>
    public interface ISettingsService
    {
        /// <summary>Music volume, from 0 to 1. Values outside that range are clamped.</summary>
        float MusicVolume { get; set; }

        /// <summary>Sound effects volume, from 0 to 1. Values outside that range are clamped.</summary>
        float SfxVolume { get; set; }

        /// <summary>Whether haptic feedback (vibration) is enabled.</summary>
        bool HapticsEnabled { get; set; }

        /// <summary>
        /// The language code the player picked, for example <c>"en"</c>.
        /// An empty string means the player hasn't picked one, so follow the device language.
        /// </summary>
        string Language { get; set; }

        /// <summary>Returns a per-game boolean setting, or <paramref name="defaultValue"/> if it was never set.</summary>
        bool GetBool(string key, bool defaultValue = false);

        /// <summary>Sets a per-game boolean setting.</summary>
        void SetBool(string key, bool value);

        /// <summary>Returns a per-game integer setting, or <paramref name="defaultValue"/> if it was never set.</summary>
        int GetInt(string key, int defaultValue = 0);

        /// <summary>Sets a per-game integer setting.</summary>
        void SetInt(string key, int value);

        /// <summary>Returns a per-game float setting, or <paramref name="defaultValue"/> if it was never set.</summary>
        float GetFloat(string key, float defaultValue = 0f);

        /// <summary>Sets a per-game float setting.</summary>
        void SetFloat(string key, float value);

        /// <summary>Returns a per-game string setting, or <paramref name="defaultValue"/> if it was never set.</summary>
        string GetString(string key, string defaultValue = "");

        /// <summary>Sets a per-game string setting.</summary>
        void SetString(string key, string value);

        /// <summary>
        /// Raised after a setting changes, with the key of the setting that changed.
        /// Built-in settings use the keys in <see cref="SettingsKeys"/>.
        /// Not raised when a value is set to what it already was.
        /// </summary>
        event Action<string> Changed;

        /// <summary>Whether there are changes that <see cref="Save"/> hasn't written yet.</summary>
        bool HasUnsavedChanges { get; }

        /// <summary>Writes the settings to storage. Does nothing if nothing changed since the last save.</summary>
        void Save();

        /// <summary>
        /// Restores every setting, including per-game ones, to its default value.
        /// Raises <see cref="Changed"/> for each setting that changes. Call <see cref="Save"/> to persist the reset.
        /// </summary>
        void ResetToDefaults();
    }
}
