# UnityCoreKit

A lightweight, modular, production-ready foundation for starting new Unity games.

---

## 🚀 Getting Started

UnityCoreKit is designed to be used as a **Git submodule** inside your Unity projects.  
It is **not** a standalone Unity project – it only contains reusable core scripts and services.

---

### 1️⃣ Add UnityCoreKit as a submodule to your Unity project

From your Unity project root (the folder that contains `Assets/`, `ProjectSettings/`, etc.):

```bash
cd /path/to/YourUnityProject

git submodule add -b master https://github.com/BurnEmDown/UnityCoreKit.git Assets/UnityCoreKit
git commit -m "Add UnityCoreKit as submodule"
```
`-b master` makes the submodule track the stable `master` branch. Active development happens on `dev` (the repo's default branch), which may contain unfinished work.

This will create:
```
YourUnityProject/
  Assets/
    UnityCoreKit/   ← shared core code (submodule)
```
Unity will compile everything in Assets/UnityCoreKit like normal scripts.

To update to the latest stable version later:
```bash
git submodule update --remote Assets/UnityCoreKit
git add Assets/UnityCoreKit
git commit -m "Update UnityCoreKit"
```

### 2️⃣ Install required Unity packages

UnityCoreKit depends on a few Unity packages that your project must have:
  - Newtonsoft Json (com.unity.nuget.newtonsoft-json)
  - Addressables (com.unity.addressables)

You can install them via Package Manager:
1. Open Window → Package Manager
2. In the top-left dropdown, select Unity Registry
3. Search for:
  - Newtonsoft Json → Install
  - Addressables → Install

Or add them manually to Packages/manifest.json:
```
{
  "dependencies": {
    "com.unity.nuget.newtonsoft-json": "3.2.1",
    "com.unity.addressables": "1.21.21"
    // ...other dependencies...
  }
}
```
(Use versions that are verified/recommended for your Unity version.)

### 3️⃣ Open the project in Unity

1. Open your Unity project (or re-open it if it was already open).
2. Unity will import and compile the scripts in Assets/UnityCoreKit.
3. You should now be able to use namespaces like:
```
using Core.Interfaces;
using Core.Services;
using Core.Utils;
```
in your own game code.

### 4️⃣ Register services with installers
Services are registered by **service installers**: ScriptableObject assets that the `Loader` runs at startup.

1. Create a bootstrap scene and put it first in **Build Settings** (index 0).
2. Add an empty GameObject with the `Loader` component (`UnityCoreKit.Runtime.Bootstrap`).
3. Create a core installer: **Assets → Create → UnityCoreKit → Installers → Core Services**. Set its prefab entries, base URL, API endpoints, default settings and audio library in the Inspector.
4. Add the installer to the Loader's **Installers** list.

If the list is empty, the Loader uses a default `CoreServiceInstaller`, so services are available with no setup at all.

The Loader runs installers in list order. First it calls every installer's `Install()`, then it awaits every installer's `InitializeAsync()` one at a time, with a timeout so a slow SDK never blocks startup. **A later installer overrides services registered by an earlier one**, so put the core installer first.

To add or replace services, create your own installer:
```csharp
using UnityCoreKit.Runtime.Bootstrap;
using UnityCoreKit.Runtime.Core.Interfaces;
using UnityEngine;
using static UnityCoreKit.Runtime.Core.Services.CoreServices;

[CreateAssetMenu(menuName = "MyGame/Installers/Game Services")]
public class GameServiceInstaller : ServiceInstaller
{
    public override void Install()
    {
        // Replace the analytics stub registered by CoreServiceInstaller
        Register<IAnalyticsService>(new MyAnalyticsService());

        // Register game-specific services
        Register<IInventory>(new Inventory(Get<ISaveSystem>()));
    }
}
```
Then add its asset to the Loader's list after the core installer.

To continue startup once all installers are done (for example, to load the main menu), subclass `Loader` and override `OnInitComplete()`.

### 5️⃣ Use services in gameplay code
```csharp
using static UnityCoreKit.Runtime.Core.Services.CoreServices;

var audio = Get<IAudioManager>();
audio.PlaySfx("button_click");

var saves = Get<ISaveSystem>();
saves.Save("player", new PlayerData { Level = 3 });

var events = Get<IEventsManager>();
events.InvokeEvent(GameEventType.LevelCompleted, null);

var timeService = Get<ITimeService>();
if (pauseRequested)
{
    timeService.Pause();
}
```

---
## ✨ Features Overview

### 🧩 Modular Service Architecture

A central Services registry acts as a lightweight DI-style container.

Supports:

- Direct instance registration
- Lazy factory registration via Register(() => new MyService())
- Automatic caching and resolution
- Includes interfaces for:
  - IAnalyticsService
  - ICrashReportingService
  - IRemoteConfigService
  - IAudioManager
  - ISettingsService
  - ILocalizationService
  - ISaveSystem
  - ITimeService
  - ISceneLoader
  - IPoolManager
  - IEventsManager
  - IEventListenerManager
  - IObjectFactory
  - INetworkManager
-Each service has:
  - A default stub implementation for development
  - The ability to easily swap in real implementations (Firebase, Addressables, custom audio, etc.)

## ⚙️ Core Systems

### 🔧 Object Pooling

A flexible PoolManager with:
- Async object creation via IObjectFactory
- Main-thread-safe instantiation using a custom dispatcher
- Support for both Addressables and plain prefab instantiation
- Persistent root holder object (PoolsHolder)

General flow:
- Use IObjectFactory to create objects (Addressables or prefabs)
- PoolManager stores and reuses them
- GetFromPool / ReturnToPool handle lifecycle

### 🏭 Factory System

Out-of-the-box factories:
AddressablesFactory
- Loads and caches Addressable-prefab assets
- Instantiates them as needed
- Returns components of type T
PrefabFactory
- Uses a Dictionary<string, GameObject> as a prefab map
- Instantiates from the map with type safety checks
CompositeFactory
- Wraps both factories
- Decides which one to use (e.g., based on key conventions like "addr:" prefix)
- All are accessed via the IObjectFactory interface:
```
var factory = Services.Get<IObjectFactory>();
var enemy = await factory.CreateAsync<Enemy>("addr:EnemyBasic");
```

### 🔥 Events System

A lightweight, thread-safe event bus with:
- IEventsManager for registering and invoking events
- IEventListenerManager for tracking which object listens to which events
- Central dictionary of event types to action lists
- Concurrent queue for safe modifications while events are processed

Example usage:
```
var eventsManager = Services.Get<IEventsManager>();
eventsManager.AddListener(GameEventType.PlayerDied, data => {
    // React to player death
});

eventsManager.InvokeEvent(GameEventType.PlayerDied, null);
```

EventListenerManager helps automatically register/unregister listeners, preventing leaks.

### 🖱 User Interactions System (Presentation Layer)

UnityCoreKit includes a  UserInteractions module designed to standardize how user input
(clicks, taps, presses) is translated into semantic interaction events.

Why a dedicated UserInteractions module?
- Unity’s built-in input callbacks (OnMouseDown, IPointerClickHandler, etc.) are:
- Tightly coupled to MonoBehaviours
- Hard to reuse across different view types
- Difficult to route, filter, or compose cleanly

UserInteractions solves this by:
- Emitting typed interaction events (e.g. “User clicked a Tile”)
- Decoupling views from gameplay and presentation effects
- Allowing interaction logic to be reused across the project

#### Relationship to Core.Events

Core.Events
- Low-level, generic event bus
- Used for gameplay, systems, analytics, internal messaging

UserInteractions
- Built on top of Core.Events
- Converts raw input into user intent
- Intended for UI and presentation logic

Core does not depend on UserInteractions.
UserInteractions depends on Core.

## 📁 Save System (JSON + Newtonsoft)

A JSON-based save system built on ISaveSystem, backed by JsonFileSaveSystem.
Features:
- Save<T>(string slot, T data)
- Load<T>(string slot, T defaultValue = default)
- HasSave(string slot)
- Extended methods (if you choose to use them):
- Task SaveAsync<T>(...)
- Task<T> LoadAsync<T>(...)
- Delete(string slot)
- DeleteAll()
- IEnumerable<string> GetAllSlots()
- Version-aware containers

Implementation details:
- Uses Application.persistentDataPath
- One JSON file per “slot”
- Version field to support migrations later

Example:
```
var saveSystem = Services.Get<ISaveSystem>();
saveSystem.Save("player", new PlayerData { Level = 3 });
var loaded = saveSystem.Load("player", new PlayerData());
```

## ⚙️ Settings Service

`ISettingsService` stores the player's settings: music and sound effects volume, haptics, language, plus any per-game values (`GetBool`/`SetBool`, `GetInt`/`SetInt`, `GetFloat`/`SetFloat`, `GetString`/`SetString`).

```csharp
var settings = Get<ISettingsService>();

// A settings screen only changes values. The audio manager reacts right away.
musicSlider.onValueChanged.AddListener(v => settings.MusicVolume = v);
settings.SetBool("leftHanded", true);

// Persist when the screen closes.
settings.Save();

// React to any change.
settings.Changed += key =>
{
    if (key == SettingsKeys.Language) RefreshTexts();
};
```

- `DefaultSettingsService` stores the settings through `ISaveSystem` in the `settings` slot.
- Changes stay in memory until `Save()` is called. Unsaved changes are also saved when the app loses focus (including going to the background on mobile) and when it quits.
- Volumes are clamped between 0 and 1. Setting a value to what it already is doesn't raise `Changed`.
- `ResetToDefaults()` restores everything, including per-game values.
- First-run defaults for volume and haptics are set on the `CoreServiceInstaller`.
- An empty `Language` means the player hasn't picked one, so follow the device language.

## 🎵 Audio Manager

`AudioManager` is the default `IAudioManager`. It plays music on one audio source, and sound effects on a pool of audio sources.

**Setup:**
1. Create a library: **Assets → Create → UnityCoreKit → Audio → Audio Library**.
2. Add an entry for each sound: a key, and either a clip or an Addressable clip. Each entry also has a volume and an optional random pitch change.
3. Assign the library to the `CoreServiceInstaller`.

```csharp
var audio = Get<IAudioManager>();
audio.PlayMusic("menu_theme");
audio.PlaySfx("button_click");
```

- **Volumes follow the settings service.** Changing `ISettingsService.MusicVolume` or `SfxVolume` changes the volume immediately. `IAudioManager.SetMusicVolume` and `SetSfxVolume` change it for the current session only.
- **Optional mixer:** assign an `AudioMixer` with `Music` and `SFX` groups. To control volume through the mixer, expose the group volumes as `MusicVolume` and `SfxVolume`. Without a mixer, volumes are applied to the audio sources directly.
- **Addressable clips** load the first time they're played, so the first play starts a moment late. Use them for long music tracks, and direct clips for short sound effects.
- **Voices:** up to 16 sound effects play at once by default (set on the installer). When all are busy, the oldest is cut off.
- **App pause:** music pauses when the app goes to the background and resumes when it returns.
- Playing a missing key logs one warning for that key and does nothing.
- `PlayMusic` with the track that is already playing keeps it going instead of restarting it.

`StubAudioManager` is still available, for example for tests. It logs calls and plays nothing.

## 🌍 Localization Service (Stub)

ILocalizationService default implementation:
- Returns the key itself ("menu.play" → "menu.play")
- Logs calls in editor/dev
- Supports formatted strings via string.Format
- Allows overrides at runtime for UI prototyping

Example:
```
var loc = Services.Get<ILocalizationService>();
titleLabel.text = loc.Get("ui.title");
```

## ⏱️ Time Service

ITimeService offers:
- DeltaTime
- UnscaledDeltaTime
- TimeScale property
- Pause() / Resume()

Backed by a DefaultTimeService that wraps Unity’s Time API.
This centralizes time logic and makes it easier to pause or slow down gameplay systems consistently.

## 🔁 Update Managers

Three update managers:
- UpdateManager
- FixedUpdateManager
- LateUpdateManager

Each manages a list of observers:
```
public interface IUpdateObserver
{
    void ObservedUpdate();
}
```

```
public interface IFixedUpdateObserver
{
    void ObservedFixedUpdate();
}
```

```
public interface ILateUpdateObserver
{
    void ObservedLateUpdate();
}
```

Gameplay systems can implement these interfaces and register/unregister themselves:

```
UpdateManager.RegisterObserver(this);
UpdateManager.UnregisterObserver(this);
```

Advantages:

- Central place to manage update loops
- Easy to debug
- Can throttle or control update order if needed

## 📜 Logging System

A simple but flexible Logger:
- Wraps Debug.Log, Debug.LogWarning, Debug.LogError, Debug.LogException
- Uses [Conditional("LOGS")] to compile logs only when LOGS is defined
- Used consistently in core systems and Firebase integrations
- This keeps logging centralized and easy to disable in production builds.

## 🧵 Async & Main-Thread Utilities

MainThreadDispatcher:
- Auto-initialized singleton MonoBehaviour (via RuntimeInitializeOnLoadMethod)
- Holds a thread-safe queue (ConcurrentQueue<Action>)
- Executes all queued actions in Update()

TaskExtensions:
- ContinueWithOnMainThread(this Task<T>, Action<Task<T>> continuation)
- ContinueWithOnMainThread(this Task, Action<Task> continuation)

These extensions enqueue continuation callbacks via MainThreadDispatcher, allowing you to safely interact with Unity objects after async calls or background tasks.

# 🔥 Firebase Integration (Optional)

All Firebase-related default services are located in:

Core/DefaultServices/Firebase/

Included:

- FirebaseAnalyticsService (IAnalyticsService)
- FirebaseCrashReportingService (ICrashReportingService)
- FirebaseRemoteConfigService (IRemoteConfigService)
- FirebaseInitializer (central entry point)
- FirebaseServiceInstaller (adds Firebase to the Loader's startup)

Behavior

If Firebase is installed and the scripting define FIREBASE_INSTALLED is set, `FirebaseServiceInstaller` calls `FirebaseInitializer.InitializeAndOverrideServicesAsync()` during startup, which:
- Checks Firebase dependencies
- Registers Firebase-based Analytics, Crashlytics, and Remote Config services
- Initializes Remote Config (defaults + fetch + activate)

If Firebase is not installed:
- Stub services remain active
- No compile-time or runtime errors
- Logs indicate stub behavior

Setup Steps

1. Install Firebase packages (Analytics / Crashlytics / Remote Config).
2. If you installed Firebase through the Package Manager (`com.google.firebase.app`), `FIREBASE_INSTALLED` is defined for the Firebase assembly automatically. If you imported it as a `.unitypackage`, add `FIREBASE_INSTALLED` to **Project Settings → Player → Scripting Define Symbols**.
3. Create **Assets → Create → UnityCoreKit → Installers → Firebase Services** and add it to the Loader's Installers list, **after** the core installer.

Your gameplay code always uses the interfaces (IAnalyticsService, ICrashReportingService, IRemoteConfigService) and doesn’t need to care whether Firebase is present.

## 🧱 Architecture Principles

Service-Oriented Design
- All core systems are accessed via interfaces.
- Concrete implementations are registered by service installers that the Loader runs at startup.

Clean Assembly Definitions
- Core, Utils, Services, Editor utilities, etc. are split into .asmdef files.
- Every assembly name starts with `UnityCoreKit.` (for example `UnityCoreKit.Core`), so the kit's assemblies don't clash with your project's or other packages' assemblies.
- Faster compiles and clear separation of runtime vs editor code.
- Avoids accidental use of UnityEditor in runtime assemblies.

Reusable Across Projects
- Everything under /Core is project-agnostic.
- You can reuse this as a template for any new project.

Minimal External Dependencies
- Uses Newtonsoft.Json for the save system.
- Firebase is entirely optional and isolated in default services.
- No heavy DI frameworks (no Zenject required).

---


## 🗂 Folder Structure

Kit folder layout:

```
UnityCoreKit/
  Editor/
  Runtime/
    Bootstrap/
    Core/
      Interfaces/
      Services/
      StubServices/
      DefaultServices/
        Audio/
        Firebase/
      Events/
      UpdateManagers/
      Utils/
        Logs/
        Extensions/
    UserInteractions/
      Unity/
      Services/
  Tests/
    Editor/
```

Edit Mode tests live in `Tests/Editor`. Run them from **Window → General → Test Runner → EditMode**.

## 📜 License

UnityStarterKit is released under the MIT License.
You are free to use it in both commercial and non-commercial projects.

## 🤝 Contributing

Issues, feature requests, and PRs are welcome.

If you end up using UnityStarterKit in a released game, sharing a link back is always appreciated, but not required.
