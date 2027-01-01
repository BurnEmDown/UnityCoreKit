using System.Collections.Generic;
using UnityCoreKit.Runtime.Core.DefaultServices;
using UnityCoreKit.Runtime.Core.Interfaces;
using UnityCoreKit.Runtime.Core.Services;
using UnityCoreKit.Runtime.Core.StubServices;
using UnityCoreKit.Runtime.Core.Utils;
using UnityCoreKit.Runtime.UserInteractions;
using UnityCoreKit.Runtime.UserInteractions.Services;
using UnityEngine;
using static UnityCoreKit.Runtime.Core.Services.CoreServices;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Bootstrap
{
    /// <summary>
    /// Registers UnityCoreKit's default services, with stubs for services that need
    /// a third-party SDK (audio, localization, analytics, remote config, crash reporting).
    /// </summary>
    /// <remarks>
    /// Put this installer first in the <see cref="Loader"/>'s list. Installers after it can
    /// replace any of these services by registering the same interface type again.
    /// If the <see cref="Loader"/> has no installers assigned, it uses this one with default settings.
    /// </remarks>
    [CreateAssetMenu(fileName = "CoreServiceInstaller", menuName = "UnityCoreKit/Installers/Core Services", order = 0)]
    public class CoreServiceInstaller : ServiceInstaller
    {
        [Tooltip("Non-addressable prefabs that the object factory can create by key.")]
        [SerializeField] private List<PrefabEntry> prefabEntries = new();

        [Tooltip("Base URL of your backend API, without a trailing slash.")]
        [SerializeField] private string baseUrl = "https://api.example.com";

        [Tooltip("Logical endpoint names mapped to paths relative to the base URL.")]
        [SerializeField] private List<ApiEndpointEntry> apiEndpoints = new();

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

            // Audio & localization (stubs by default)
            Register<IAudioManager>(new StubAudioManager());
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
