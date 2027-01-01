using UnityCoreKit.Runtime.Core.Interfaces;
using UnityEngine;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Core.StubServices
{
    /// <summary>
    /// A placeholder implementation of <see cref="IAudioManager"/> used for development,
    /// prototyping, and as a reference example for creating a real audio manager.
    /// </summary>
    /// <remarks>
    /// This stub does **not** play real audio.  
    /// Instead, it prints log messages using <see cref="Logger"/> to simulate audio behavior.
    ///
    /// The purpose of this class is to:
    /// <list type="bullet">
    ///   <item><description>Allow the project to run without a real audio backend</description></item>
    ///   <item><description>Provide an example of how a proper audio manager might be structured</description></item>
    ///   <item><description>Prevent null-reference errors during early development</description></item>
    /// </list>
    ///
    /// **Do not** ship this in production.  
    /// Replace it with an actual implementation using Unity AudioSources, a mixer system,
    /// FMOD, Wwise, or any other audio framework.
    /// </remarks>
    public class StubAudioManager : IAudioManager
    {
        private float _sfxVolume = 1f;
        private float _musicVolume = 1f;

        /// <summary>
        /// Logs a simulated sound effect play request.
        /// </summary>
        public void PlaySfx(string key)
        {
            Logger.Log($"[Audio Stub] PlaySFX: {key} (vol={_sfxVolume})");
        }

        /// <summary>
        /// Logs a simulated music playback request.
        /// </summary>
        public void PlayMusic(string key, bool loop = true)
        {
            Logger.Log($"[Audio Stub] PlayMusic: {key} (loop={loop}, vol={_musicVolume})");
        }

        /// <summary>
        /// Logs a simulated music stop request.
        /// </summary>
        public void StopMusic()
        {
            Logger.Log("[Audio Stub] StopMusic()");
        }

        /// <summary>
        /// Sets SFX volume locally and logs the change.
        /// </summary>
        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            Logger.Log($"[Audio Stub] SfxVolume = {_sfxVolume}");
        }

        /// <summary>
        /// Sets music volume locally and logs the change.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            Logger.Log($"[Audio Stub] MusicVolume = {_musicVolume}");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void PauseMusic()
        {
            Logger.Log("[Audio Stub] PauseMusic()");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void ResumeMusic()
        {
            Logger.Log("[Audio Stub] ResumeMusic()");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void StopSfx(string key)
        {
            Logger.Log($"[Audio Stub] StopSfx: {key}");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void PauseAllSounds()
        {
            Logger.Log("[Audio Stub] PauseAllSounds()");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void ResumeAllSounds()
        {
            Logger.Log("[Audio Stub] ResumeAllSounds()");
        }

        /// <summary>
        /// Logs the call. The stub plays nothing, so there is nothing to change.
        /// </summary>
        public void MuteAll(bool mute)
        {
            Logger.Log($"[Audio Stub] MuteAll: {mute}");
        }

        /// <summary>
        /// Always returns <c>false</c>, because the stub never plays anything.
        /// </summary>
        public bool IsMusicPlaying()
        {
            return false;
        }

        /// <summary>
        /// Always returns <c>false</c>, because the stub never plays anything.
        /// </summary>
        public bool IsSfxPlaying(string key)
        {
            return false;
        }
    }
}