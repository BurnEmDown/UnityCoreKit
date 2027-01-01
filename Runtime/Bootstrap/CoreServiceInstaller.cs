using System.Collections.Generic;
using UnityCoreKit.Runtime.Core.DefaultServices;
using UnityCoreKit.Runtime.Core.DefaultServices.Audio;
using UnityCoreKit.Runtime.Core.Interfaces;
using UnityCoreKit.Runtime.Core.Services;
using UnityCoreKit.Runtime.Core.StubServices;
using UnityCoreKit.Runtime.Core.Utils;
using UnityCoreKit.Runtime.UserInteractions;
using UnityCoreKit.Runtime.UserInteractions.Services;
using UnityEngine;
using UnityEngine.Audio;
using static UnityCoreKit.Runtime.Core.Services.CoreServices;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Bootstrap
{
    /// <summary>
    /// Registers UnityCoreKit's default services, with stubs for services that need
    /// a third-party SDK (localization, analytics, remote config, crash reporting).
    /// </summary>
    /// <remarks>
    /// Put this installer first in the <see cref="Loader"/>'s list. Installers after it can
    /// replace any of these services by registering the same interface type again.
    /// If the <see cref="Loader"/> has no installers assigned, it uses this one with default settings.
    /// </remarks>
    [CreateAssetMenu(fileName = "CoreServiceInstaller", menuName = "UnityCoreKit/Installers/Core Services", order = 0)]
    public class CoreServiceInstaller : ServiceInstaller
    {
        [Header("Object factory")]
        [Tooltip("Non-addressable prefabs that the object factory can create by key.")]
        [SerializeField] private List<PrefabEntry> prefabEntries = new();

        [Header("Networking")]
        [Tooltip("Base URL of your backend API, without a trailing slash.")]
        [SerializeField] private string baseUrl = "https://api.example.com";

        [Tooltip("Logical endpoint names mapped to paths relative to the base URL.")]
        [SerializeField] private List<ApiEndpointEntry> apiEndpoints = new();

        [Header("Settings defaults (first run and reset)")]
        [SerializeField, Range(0f, 1f)] private float defaultMusicVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float defaultSfxVolume = 1f;
        [SerializeField] private bool defaultHapticsEnabled = true;

        [Header("Audio")]
        [Tooltip("Maps sound keys to clips. Without one, the audio manager logs a warning for every sound.")]
        [SerializeField] private AudioLibrary audioLibrary;

        [Tooltip("Optional. Needs 'Music' and 'SFX' groups, and exposed 'MusicVolume' and 'SfxVolume' parameters.")]
        [SerializeField] private AudioMixer audioMixer;

        [Tooltip("How many sound effects can play at once.")]
        [SerializeField, Min(1)] private int maxSfxVoices = 16;

        /// <inheritdoc />
        public override void Install()
        {
            // Core event system
            Register<IEventsManager>(new EventsManager());
            Register<IEventListenerManager>(new EventListenerManager(Get<IEventsManager>()));

            // User Interactions Events Sub-system
            Register<IUserInteractions>(new UserInteractionsService(Get<IEventsManager>(), Get<IEventListenerManager>()));

            // Object creation (Addressables + non-addressable prefabs)
            var prefabMap = BuildPrefabMap();
            Register<IObjectFactory>(() =>
            {
                var addressablesFactory = new AddressablesFactory();
                var prefabFactory = new PrefabFactory(prefabMap);
                return new CompositeFactory(addressablesFactory, prefabFactory);
            });

            // Pooling depends on IObjectFactory
            Register<IPoolManager>(new PoolManager(Get<IObjectFactory>()));

            // Persistence / save system
            Register<ISaveSystem>(new JsonFileSaveSystem());

            // Settings and audio are created on first use, so they pick up a save system or settings
            // service that a later installer registers instead of these.
            var settingsDefaults = new SettingsData
            {
                MusicVolume = defaultMusicVolume,
                SfxVolume = defaultSfxVolume,
                HapticsEnabled = defaultHapticsEnabled,
            };
            Register<ISettingsService>(() => new DefaultSettingsService(Get<ISaveSystem>(), settingsDefaults));
            Register<IAudioManager>(() => AudioManager.Create(audioLibrary, Get<ISettingsService>(), audioMixer, maxSfxVoices));

            // Localization (stub by default)
            Register<ILocalizationService>(new StubLocalizationService());

            // Scene loading & time service
            Register<ISceneLoader>(new DefaultSceneLoader());
            Register<ITimeService>(new DefaultTimeService());

            // Networking
            Register<INetworkManager>(new DefaultNetworkManager(baseUrl, BuildApiMap()));

            // Analytics / remote config / crash reporting (stubs by default)
            Register<IAnalyticsService>(new StubAnalyticsService());
            Register<IRemoteConfigService>(new StubRemoteConfigService());
            Register<ICrashReportingService>(new StubCrashReportingService());
        }

        private Dictionary<string, GameObject> BuildPrefabMap()
        {
            var map = new Dictionary<string, GameObject>();
            if (prefabEntries == null)
                return map;

            foreach (var entry in prefabEntries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key) || entry.prefab == null)
                {
                    Logger.LogWarning($"[{nameof(CoreServiceInstaller)}] Skipping prefab entry with a missing key or prefab.");
                    continue;
                }

                if (map.ContainsKey(entry.key))
                    Logger.LogWarning($"[{nameof(CoreServiceInstaller)}] Duplicate prefab key '{entry.key}'. The last entry wins.");

                map[entry.key] = entry.prefab;
            }

            return map;
        }

        private Dictionary<string, string> BuildApiMap()
        {
            var map = new Dictionary<string, string>();
            if (apiEndpoints == null)
                return map;

            foreach (var entry in apiEndpoints)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key))
                {
                    Logger.LogWarning($"[{nameof(CoreServiceInstaller)}] Skipping API endpoint entry with a missing key.");
                    continue;
                }

                if (map.ContainsKey(entry.key))
                    Logger.LogWarning($"[{nameof(CoreServiceInstaller)}] Duplicate API endpoint key '{entry.key}'. The last entry wins.");

                map[entry.key] = entry.path ?? string.Empty;
            }

            return map;
        }
    }
}
