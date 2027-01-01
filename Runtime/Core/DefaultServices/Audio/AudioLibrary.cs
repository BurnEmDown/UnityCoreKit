using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Core.DefaultServices.Audio
{
    /// <summary>
    /// One sound or music track in an <see cref="AudioLibrary"/>.
    /// </summary>
    [Serializable]
    public class AudioEntry
    {
        [Tooltip("The key that game code passes to PlaySfx or PlayMusic.")]
        public string key;

        [Tooltip("The clip to play. Leave empty to load an Addressable clip instead.")]
        public AudioClip clip;

        [Tooltip("Loaded when first played, if Clip is empty. Use this for large music tracks.")]
        public AssetReferenceT<AudioClip> addressableClip;

        [Tooltip("Volume of this clip, multiplied by the music or sound effects volume.")]
        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Random pitch change for each play, up or down. 0.05 gives subtle variety to repeated sounds.")]
        [Range(0f, 0.5f)] public float pitchVariance;

        /// <summary>Whether this entry has an Addressable clip assigned.</summary>
        public bool HasAddressableClip => addressableClip != null && addressableClip.RuntimeKeyIsValid();
    }

    /// <summary>
    /// Maps the keys used in game code to audio clips, for <see cref="AudioManager"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "UnityCoreKit/Audio/Audio Library", order = 0)]
    public class AudioLibrary : ScriptableObject
    {
        [SerializeField] private List<AudioEntry> entries = new();

        private Dictionary<string, AudioEntry> _lookup;

        /// <summary>All entries, in the order they appear in the Inspector.</summary>
        public IReadOnlyList<AudioEntry> Entries => entries;

        /// <summary>
        /// Finds the entry for <paramref name="key"/>. Keys are case-sensitive.
        /// </summary>
        /// <returns><c>true</c> if the key exists and has a clip or Addressable clip assigned.</returns>
        public bool TryGet(string key, out AudioEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(key))
                return false;

            _lookup ??= BuildLookup();
            return _lookup.TryGetValue(key, out entry);
        }

        /// <summary>
        /// Replaces all entries. Useful for building a library from code, for example in tests.
        /// </summary>
        public void SetEntries(IEnumerable<AudioEntry> newEntries)
        {
            entries = newEntries != null ? new List<AudioEntry>(newEntries) : new List<AudioEntry>();
            _lookup = null;
        }

        private void OnValidate()
        {
            // Rebuild the lookup after edits in the Inspector.
            _lookup = null;
        }

        private Dictionary<string, AudioEntry> BuildLookup()
        {
            var lookup = new Dictionary<string, AudioEntry>();
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key))
                {
                    Logger.LogWarning($"[{nameof(AudioLibrary)}] '{name}': skipping an entry with no key.");
                    continue;
                }

                if (entry.clip == null && !entry.HasAddressableClip)
                {
                    Logger.LogWarning($"[{nameof(AudioLibrary)}] '{name}': entry '{entry.key}' has no clip. Skipping it.");
                    continue;
                }

                if (lookup.ContainsKey(entry.key))
                    Logger.LogWarning($"[{nameof(AudioLibrary)}] '{name}': duplicate key '{entry.key}'. The last entry wins.");

                lookup[entry.key] = entry;
            }

            return lookup;
        }
    }
}
