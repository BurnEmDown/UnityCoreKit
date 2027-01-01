using System;
using System.Collections.Generic;
using UnityCoreKit.Runtime.Core.Interfaces;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using UnityEngine.ResourceManagement.AsyncOperations;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Core.DefaultServices.Audio
{
    /// <summary>
    /// Default <see cref="IAudioManager"/>: one music source plus a pool of sound effect sources,
    /// with clips looked up by key in an <see cref="AudioLibrary"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Create it with <see cref="Create"/>. It lives on its own GameObject that survives scene loads.
    /// </para>
    /// <para>
    /// Volumes follow <see cref="ISettingsService.MusicVolume"/> and <see cref="ISettingsService.SfxVolume"/>
    /// when a settings service is given. <see cref="SetMusicVolume"/> and <see cref="SetSfxVolume"/> change the
    /// volume for this session only. To change the player's setting, set it on the settings service.
    /// </para>
    /// <para>
    /// If an <see cref="AudioMixer"/> is given, music plays through its <c>Music</c> group and sound effects
    /// through its <c>SFX</c> group, and the volumes are applied to the exposed parameters
    /// <see cref="MusicVolumeParameter"/> and <see cref="SfxVolumeParameter"/>. Without a mixer, or if a
    /// parameter isn't exposed, volumes are applied to the audio sources directly.
    /// </para>
    /// <para>
    /// Music pauses while the app is in the background and resumes when it returns.
    /// </para>
    /// </remarks>
    public sealed class AudioManager : MonoBehaviour, IAudioManager
    {
        /// <summary>The mixer group music plays through.</summary>
        public const string MusicGroupName = "Music";

        /// <summary>The mixer group sound effects play through.</summary>
        public const string SfxGroupName = "SFX";

        /// <summary>The exposed mixer parameter that controls music volume, in decibels.</summary>
        public const string MusicVolumeParameter = "MusicVolume";

        /// <summary>The exposed mixer parameter that controls sound effects volume, in decibels.</summary>
        public const string SfxVolumeParameter = "SfxVolume";

        /// <summary>The decibel value used for silence.</summary>
        public const float MinDecibels = -80f;

        private AudioLibrary _library;
        private ISettingsService _settings;
        private AudioMixer _mixer;
        private AudioMixerGroup _sfxGroup;
        private int _maxSfxVoices;

        private AudioSource _musicSource;
        private readonly List<SfxVoice> _sfxVoices = new();
        private readonly Dictionary<string, AsyncOperationHandle<AudioClip>> _addressableClips = new();
        private readonly HashSet<string> _reportedMissingKeys = new();

        private float _musicVolume = 1f;
        private float _sfxVolume = 1f;
        private float _musicEntryVolume = 1f;
        private bool _muted;
        private bool _musicPaused;
        private bool _musicPausedByApp;
        private string _currentMusicKey;
        private string _requestedMusicKey;

        /// <summary>The music volume in use, from 0 to 1.</summary>
        public float MusicVolume => _musicVolume;

        /// <summary>The sound effects volume in use, from 0 to 1.</summary>
        public float SfxVolume => _sfxVolume;

        /// <summary>The key of the music track that is playing or paused, or <c>null</c>.</summary>
        public string CurrentMusicKey => _currentMusicKey;

        /// <summary>
        /// Creates an audio manager on a new GameObject.
        /// </summary>
        /// <param name="library">The clips to play. If <c>null</c>, every play request logs a warning.</param>
        /// <param name="settings">If given, volumes follow the player's settings.</param>
        /// <param name="mixer">Optional mixer with <c>Music</c> and <c>SFX</c> groups.</param>
        /// <param name="maxSfxVoices">
        /// How many sound effects can play at once. When all are busy, the oldest one is cut off.
        /// </param>
        public static AudioManager Create(AudioLibrary library, ISettingsService settings = null,
            AudioMixer mixer = null, int maxSfxVoices = 16)
        {
            var go = new GameObject(nameof(AudioManager));
            if (Application.isPlaying)
                DontDestroyOnLoad(go);

            var manager = go.AddComponent<AudioManager>();
            manager.Initialize(library, settings, mixer, maxSfxVoices);
            return manager;
        }

        /// <summary>
        /// Converts a volume from 0 to 1 into decibels for an <see cref="AudioMixer"/> parameter.
        /// </summary>
        public static float ToDecibels(float volume)
        {
            if (float.IsNaN(volume) || volume <= 0.0001f)
                return MinDecibels;
            return Mathf.Max(MinDecibels, 20f * Mathf.Log10(Mathf.Min(volume, 1f)));
        }

        private void Initialize(AudioLibrary library, ISettingsService settings, AudioMixer mixer, int maxSfxVoices)
        {
            _library = library;
            _settings = settings;
            _mixer = mixer;
            _maxSfxVoices = Mathf.Max(1, maxSfxVoices);

            if (_library == null)
                Logger.LogWarning($"[{nameof(AudioManager)}] No AudioLibrary assigned, so no sounds can play.");

            _musicSource = CreateSource("Music", FindGroup(MusicGroupName));
            _musicSource.loop = true;
            _sfxGroup = FindGroup(SfxGroupName);

            if (_settings != null)
            {
                _musicVolume = Mathf.Clamp01(_settings.MusicVolume);
                _sfxVolume = Mathf.Clamp01(_settings.SfxVolume);
                _settings.Changed += OnSettingChanged;
            }

            ApplyMusicVolume();
            ApplySfxVolume();
        }

        /// <inheritdoc />
        public void PlaySfx(string key)
        {
            if (!TryGetEntry(key, out var entry))
                return;

            ResolveClip(key, entry, clip => PlaySfxClip(key, entry, clip));
        }

        /// <inheritdoc />
        public void PlayMusic(string key, bool loop = true)
        {
            if (!TryGetEntry(key, out var entry))
                return;

            // Asking for the track that is already playing (or paused) keeps it going instead of restarting it.
            if (key == _currentMusicKey && (_musicSource.isPlaying || _musicPaused || _musicPausedByApp))
            {
                _musicSource.loop = loop;
                _requestedMusicKey = key;
                return;
            }

            _requestedMusicKey = key;
            ResolveClip(key, entry, clip =>
            {
                // A different track may have been requested while this one was loading.
                if (_requestedMusicKey != key)
                    return;

                _musicSource.Stop();
                _musicSource.clip = clip;
                _musicSource.loop = loop;
                _musicSource.mute = _muted;
                _musicEntryVolume = entry.volume;
                _currentMusicKey = key;
                _musicPaused = false;
                _musicPausedByApp = false;
                ApplyMusicVolume();
                _musicSource.Play();
            });
        }

        /// <inheritdoc />
        public void StopMusic()
        {
            _requestedMusicKey = null;
            _currentMusicKey = null;
            _musicPaused = false;
            _musicPausedByApp = false;
            _musicSource.Stop();
            _musicSource.clip = null;
        }

        /// <inheritdoc />
        public void PauseMusic()
        {
            if (!_musicSource.isPlaying)
                return;

            _musicSource.Pause();
            _musicPaused = true;
        }

        /// <inheritdoc />
        public void ResumeMusic()
        {
            if (!_musicPaused)
                return;

            _musicPaused = false;
            if (!_musicPausedByApp)
                _musicSource.UnPause();
        }

        /// <inheritdoc />
        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            ApplyMusicVolume();
        }

        /// <inheritdoc />
        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            ApplySfxVolume();
        }

        /// <inheritdoc />
        public void StopSfx(string key)
        {
            foreach (var voice in _sfxVoices)
            {
                if (voice.Key != key)
                    continue;

                voice.Source.Stop();
                voice.Paused = false;
                voice.Key = null;
            }
        }

        /// <inheritdoc />
        public void PauseAllSounds()
        {
            PauseMusic();
            foreach (var voice in _sfxVoices)
            {
                if (!voice.Source.isPlaying)
                    continue;

                voice.Source.Pause();
                voice.Paused = true;
            }
        }

        /// <inheritdoc />
        public void ResumeAllSounds()
        {
            ResumeMusic();
            foreach (var voice in _sfxVoices)
            {
                if (!voice.Paused)
                    continue;

                voice.Source.UnPause();
                voice.Paused = false;
            }
        }

        /// <inheritdoc />
        public void MuteAll(bool mute)
        {
            _muted = mute;
            _musicSource.mute = mute;
            foreach (var voice in _sfxVoices)
                voice.Source.mute = mute;
        }

        /// <inheritdoc />
        public bool IsMusicPlaying() => _musicSource != null && _musicSource.isPlaying;

        /// <inheritdoc />
        public bool IsSfxPlaying(string key)
        {
            foreach (var voice in _sfxVoices)
            {
                if (voice.Key == key && voice.Source.isPlaying)
                    return true;
            }

            return false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (_musicSource == null)
                return;

            if (paused)
            {
                if (!_musicSource.isPlaying)
                    return;

                _musicSource.Pause();
                _musicPausedByApp = true;
            }
            else if (_musicPausedByApp)
            {
                _musicPausedByApp = false;
                if (!_musicPaused)
                    _musicSource.UnPause();
            }
        }

        private void OnDestroy()
        {
            if (_settings != null)
                _settings.Changed -= OnSettingChanged;

            foreach (var handle in _addressableClips.Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }

            _addressableClips.Clear();
        }

        private void OnSettingChanged(string key)
        {
            switch (key)
            {
                case SettingsKeys.MusicVolume:
                    SetMusicVolume(_settings.MusicVolume);
                    break;
                case SettingsKeys.SfxVolume:
                    SetSfxVolume(_settings.SfxVolume);
                    break;
            }
        }

        private bool TryGetEntry(string key, out AudioEntry entry)
        {
            entry = null;
            if (_library != null && _library.TryGet(key, out entry))
                return true;

            // Warn once per key, so a missing sound in a hot path doesn't flood the console.
            if (_reportedMissingKeys.Add(key ?? string.Empty))
                Logger.LogWarning($"[{nameof(AudioManager)}] No clip for key '{key}' in the audio library.");
            return false;
        }

        private void ResolveClip(string key, AudioEntry entry, Action<AudioClip> onReady)
        {
            if (entry.clip != null)
            {
                onReady(entry.clip);
                return;
            }

            if (!_addressableClips.TryGetValue(key, out var handle))
            {
                handle = Addressables.LoadAssetAsync<AudioClip>(entry.addressableClip.RuntimeKey);
                _addressableClips[key] = handle;
            }

            if (handle.IsDone)
            {
                DeliverClip(key, handle, onReady);
                return;
            }

            handle.Completed += completed =>
            {
                // The manager may have been destroyed while the clip was loading.
                if (this == null)
                    return;
                DeliverClip(key, completed, onReady);
            };
        }

        private void DeliverClip(string key, AsyncOperationHandle<AudioClip> handle, Action<AudioClip> onReady)
        {
            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
            {
                onReady(handle.Result);
                return;
            }

            Logger.LogError($"[{nameof(AudioManager)}] Failed to load the Addressable clip for key '{key}': {handle.OperationException}");

            // Forget the failed load so the next request tries again.
            if (_addressableClips.TryGetValue(key, out var cached) && cached.Equals(handle))
            {
                _addressableClips.Remove(key);
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        private void PlaySfxClip(string key, AudioEntry entry, AudioClip clip)
        {
            var voice = GetVoice();
            voice.Key = key;
            voice.EntryVolume = entry.volume;
            voice.Paused = false;
            voice.StartTime = Time.realtimeSinceStartup;

            var source = voice.Source;
            source.Stop();
            source.clip = clip;
            source.mute = _muted;
            source.volume = entry.volume * SfxSourceVolumeFactor();
            source.pitch = entry.pitchVariance > 0f
                ? 1f + UnityEngine.Random.Range(-entry.pitchVariance, entry.pitchVariance)
                : 1f;
            source.Play();
        }

        private SfxVoice GetVoice()
        {
            SfxVoice oldest = null;
            foreach (var voice in _sfxVoices)
            {
                if (!voice.Source.isPlaying && !voice.Paused)
                    return voice;

                if (oldest == null || voice.StartTime < oldest.StartTime)
                    oldest = voice;
            }

            if (_sfxVoices.Count < _maxSfxVoices || oldest == null)
            {
                var created = new SfxVoice(CreateSource($"SFX {_sfxVoices.Count + 1}", _sfxGroup));
                _sfxVoices.Add(created);
                return created;
            }

            // Every voice is busy: cut off the one that started first.
            return oldest;
        }

        private AudioSource CreateSource(string sourceName, AudioMixerGroup group)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);

            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            source.mute = _muted;
            return source;
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            if (_mixer == null)
                return null;

            var groups = _mixer.FindMatchingGroups(groupName);
            if (groups != null && groups.Length > 0)
                return groups[0];

            Logger.LogWarning($"[{nameof(AudioManager)}] Mixer '{_mixer.name}' has no '{groupName}' group.");
            return null;
        }

        private void ApplyMusicVolume()
        {
            var factor = TrySetMixerVolume(MusicVolumeParameter, _musicVolume) ? 1f : _musicVolume;
            if (_musicSource != null)
                _musicSource.volume = _musicEntryVolume * factor;
        }

        private void ApplySfxVolume()
        {
            var factor = SfxSourceVolumeFactor();
            foreach (var voice in _sfxVoices)
                voice.Source.volume = voice.EntryVolume * factor;
        }

        private float SfxSourceVolumeFactor() => TrySetMixerVolume(SfxVolumeParameter, _sfxVolume) ? 1f : _sfxVolume;

        private bool TrySetMixerVolume(string parameter, float volume)
        {
            return _mixer != null && _mixer.SetFloat(parameter, ToDecibels(volume));
        }

        private sealed class SfxVoice
        {
            public readonly AudioSource Source;
            public string Key;
            public float EntryVolume = 1f;
            public float StartTime;
            public bool Paused;

            public SfxVoice(AudioSource source) => Source = source;
        }
    }
}
