using System;
using System.Collections.Generic;
using UnityCoreKit.Runtime.Core.Interfaces;
using UnityEngine;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Core.DefaultServices
{
    /// <summary>
    /// Default <see cref="ISettingsService"/> that stores settings through <see cref="ISaveSystem"/>
    /// in the <see cref="SaveSlot"/> slot.
    /// </summary>
    /// <remarks>
    /// Changes are kept in memory until <see cref="Save"/> is called. Unless disabled in the constructor,
    /// unsaved changes are also saved when the app loses focus (which includes going to the background
    /// on mobile) and when it quits.
    /// </remarks>
    public sealed class DefaultSettingsService : ISettingsService, IDisposable
    {
        /// <summary>The save slot that settings are stored in.</summary>
        public const string SaveSlot = "settings";

        private readonly ISaveSystem _saveSystem;
        private readonly SettingsData _defaults;
        private readonly bool _savesOnFocusLoss;
        private SettingsData _data;
        private bool _disposed;

        /// <inheritdoc />
        public event Action<string> Changed;

        /// <inheritdoc />
        public bool HasUnsavedChanges { get; private set; }

        /// <summary>
        /// Loads the saved settings, or uses <paramref name="defaults"/> if none are saved yet.
        /// </summary>
        /// <param name="saveSystem">Where settings are loaded from and saved to.</param>
        /// <param name="defaults">
        /// Values for the first run and for <see cref="ResetToDefaults"/>. Uses <see cref="SettingsData"/>'s
        /// defaults if <c>null</c>. The object is copied, so later changes to it have no effect.
        /// </param>
        /// <param name="saveWhenAppLosesFocus">
        /// Whether to save unsaved changes automatically when the app loses focus or quits.
        /// Turn it off in tests.
        /// </param>
        public DefaultSettingsService(ISaveSystem saveSystem, SettingsData defaults = null, bool saveWhenAppLosesFocus = true)
        {
            _saveSystem = saveSystem ?? throw new ArgumentNullException(nameof(saveSystem));
            _defaults = Normalize(defaults != null ? defaults.Clone() : new SettingsData());

            var saved = _saveSystem.Load<SettingsData>(SaveSlot, null);
            _data = saved != null ? Normalize(saved) : _defaults.Clone();

            _savesOnFocusLoss = saveWhenAppLosesFocus;
            if (_savesOnFocusLoss)
            {
                Application.focusChanged += OnFocusChanged;
                Application.quitting += OnQuitting;
            }
        }

        /// <inheritdoc />
        public float MusicVolume
        {
            get => _data.MusicVolume;
            set => SetField(ref _data.MusicVolume, ClampVolume(value), SettingsKeys.MusicVolume);
        }

        /// <inheritdoc />
        public float SfxVolume
        {
            get => _data.SfxVolume;
            set => SetField(ref _data.SfxVolume, ClampVolume(value), SettingsKeys.SfxVolume);
        }

        /// <inheritdoc />
        public bool HapticsEnabled
        {
            get => _data.HapticsEnabled;
            set => SetField(ref _data.HapticsEnabled, value, SettingsKeys.HapticsEnabled);
        }

        /// <inheritdoc />
        public string Language
        {
            get => _data.Language;
            set => SetField(ref _data.Language, value ?? string.Empty, SettingsKeys.Language);
        }

        /// <inheritdoc />
        public bool GetBool(string key, bool defaultValue = false) => GetEntry(_data.Bools, key, defaultValue);

        /// <inheritdoc />
        public void SetBool(string key, bool value) => SetEntry(_data.Bools, key, value);

        /// <inheritdoc />
        public int GetInt(string key, int defaultValue = 0) => GetEntry(_data.Ints, key, defaultValue);

        /// <inheritdoc />
        public void SetInt(string key, int value) => SetEntry(_data.Ints, key, value);

        /// <inheritdoc />
        public float GetFloat(string key, float defaultValue = 0f) => GetEntry(_data.Floats, key, defaultValue);

        /// <inheritdoc />
        public void SetFloat(string key, float value) => SetEntry(_data.Floats, key, value);

        /// <inheritdoc />
        public string GetString(string key, string defaultValue = "") => GetEntry(_data.Strings, key, defaultValue);

        /// <inheritdoc />
        public void SetString(string key, string value) => SetEntry(_data.Strings, key, value ?? string.Empty);

        /// <inheritdoc />
        public void Save()
        {
            if (!HasUnsavedChanges)
                return;

            _saveSystem.Save(SaveSlot, _data);
            HasUnsavedChanges = false;
        }

        /// <inheritdoc />
        public void ResetToDefaults()
        {
            var previous = _data;
            _data = _defaults.Clone();

            var changedKeys = new List<string>();
            if (!previous.MusicVolume.Equals(_data.MusicVolume)) changedKeys.Add(SettingsKeys.MusicVolume);
            if (!previous.SfxVolume.Equals(_data.SfxVolume)) changedKeys.Add(SettingsKeys.SfxVolume);
            if (previous.HapticsEnabled != _data.HapticsEnabled) changedKeys.Add(SettingsKeys.HapticsEnabled);
            if (previous.Language != _data.Language) changedKeys.Add(SettingsKeys.Language);
            AddChangedKeys(previous.Bools, _data.Bools, changedKeys);
            AddChangedKeys(previous.Ints, _data.Ints, changedKeys);
            AddChangedKeys(previous.Floats, _data.Floats, changedKeys);
            AddChangedKeys(previous.Strings, _data.Strings, changedKeys);

            if (changedKeys.Count == 0)
                return;

            HasUnsavedChanges = true;
            foreach (var key in changedKeys)
                Changed?.Invoke(key);
        }

        /// <summary>
        /// Stops saving automatically when the app loses focus or quits.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            if (_savesOnFocusLoss)
            {
                Application.focusChanged -= OnFocusChanged;
                Application.quitting -= OnQuitting;
            }
        }

        private void OnFocusChanged(bool hasFocus)
        {
            if (!hasFocus)
                Save();
        }

        private void OnQuitting() => Save();

        private void SetField<T>(ref T field, T value, string key)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;
            MarkChanged(key);
        }

        private static T GetEntry<T>(Dictionary<string, T> entries, string key, T defaultValue)
        {
            if (string.IsNullOrEmpty(key))
                return defaultValue;

            return entries.TryGetValue(key, out var value) ? value : defaultValue;
        }

        private void SetEntry<T>(Dictionary<string, T> entries, string key, T value)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Setting key must not be null or empty.", nameof(key));

            if (entries.TryGetValue(key, out var existing) && EqualityComparer<T>.Default.Equals(existing, value))
                return;

            entries[key] = value;
            MarkChanged(key);
        }

        private void MarkChanged(string key)
        {
            HasUnsavedChanges = true;
            Changed?.Invoke(key);
        }

        private static void AddChangedKeys<T>(Dictionary<string, T> before, Dictionary<string, T> after, List<string> changedKeys)
        {
            foreach (var pair in before)
            {
                if (!after.TryGetValue(pair.Key, out var value) || !EqualityComparer<T>.Default.Equals(pair.Value, value))
                    changedKeys.Add(pair.Key);
            }

            foreach (var key in after.Keys)
            {
                if (!before.ContainsKey(key))
                    changedKeys.Add(key);
            }
        }

        private static float ClampVolume(float value)
        {
            if (float.IsNaN(value) || value < 0f)
                return 0f;
            return value > 1f ? 1f : value;
        }

        /// <summary>
        /// Repairs data that is missing fields or has out-of-range values, for example from an older version
        /// or a hand-edited file.
        /// </summary>
        private static SettingsData Normalize(SettingsData data)
        {
            if (data.Version > SettingsData.CurrentVersion)
            {
                Logger.LogWarning($"[{nameof(DefaultSettingsService)}] Settings were saved by a newer version " +
                                  $"({data.Version}, current {SettingsData.CurrentVersion}). Loading them as-is.");
            }

            else if (data.Version < SettingsData.CurrentVersion)
            {
                // Migrations from older versions go here, before Version is updated.
                data.Version = SettingsData.CurrentVersion;
            }

            data.MusicVolume = ClampVolume(data.MusicVolume);
            data.SfxVolume = ClampVolume(data.SfxVolume);
            data.Language ??= string.Empty;
            data.Bools ??= new Dictionary<string, bool>();
            data.Ints ??= new Dictionary<string, int>();
            data.Floats ??= new Dictionary<string, float>();
            data.Strings ??= new Dictionary<string, string>();
            return data;
        }
    }
}
