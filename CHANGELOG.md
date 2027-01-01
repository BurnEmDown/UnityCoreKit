# Changelog

All notable changes to UnityCoreKit are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).
Breaking changes bump the major version.

## [Unreleased]

## [2.0.0] - 2027-01-01

### Added
- **Service installers.** `ServiceInstaller` is a ScriptableObject base class that the `Loader` runs at startup. Installers run in list order, and later installers override services registered by earlier ones.
- `CoreServiceInstaller` registers the default services and stubs that `Loader` used to register itself.
- `FirebaseServiceInstaller` adds Firebase analytics, remote config and crash reporting to startup.
- `ApiEndpointEntry`, an Inspector-friendly endpoint-name-to-path mapping for the network manager.
- `FIREBASE_INSTALLED` is now defined automatically for the Firebase assembly when the `com.google.firebase.app` package is installed.
- `FirebaseRemoteConfigService` accepts optional in-app default values in its constructor.
- The `Loader` waits for each installer's `InitializeAsync` with a configurable timeout, so a slow SDK never blocks startup.

### Changed
- **Breaking:** `Loader` no longer registers services itself. Its prefab entries, base URL and API map moved to `CoreServiceInstaller`. If no installers are assigned, the `Loader` uses a default `CoreServiceInstaller`.
- **Breaking:** Every assembly name now starts with `UnityCoreKit.` (`Core` is now `UnityCoreKit.Core`, `Utils` is now `UnityCoreKit.Utils`, and so on). Names like `Core`, `Utils` and `Editor` clashed with other assemblies that used the same name, and Unity requires assembly names to be unique. Your `.asmdef` references keep working if they use GUIDs, which is Unity's default. References by name must be updated. Namespaces are unchanged.
- **Breaking:** `INetworkManager.GetApiStatus` takes a Newtonsoft `JToken` instead of `JSONObject`.
- README setup instructions now describe service installers, and recommend tracking the stable `master` branch when adding the submodule.

### Fixed
- The API endpoint map was a `Dictionary` field that Unity can't serialize, so it was always empty. It's now a list of `ApiEndpointEntry` on `CoreServiceInstaller`.
- The Firebase code path did not compile with `FIREBASE_INSTALLED` defined: `FirebaseInitializer` used a nonexistent `Services` class and was missing a reference to the service container, `FirebaseRemoteConfigService` used an undeclared `defaults` variable, and `Loader` called a nonexistent `FirebaseInitializer.InitializeAsync`.

### Removed
- `JSONObject` (LGPL-licensed). Use Newtonsoft.Json instead.

[Unreleased]: https://github.com/BurnEmDown/UnityCoreKit/compare/v2.0.0...dev
[2.0.0]: https://github.com/BurnEmDown/UnityCoreKit/releases/tag/v2.0.0
