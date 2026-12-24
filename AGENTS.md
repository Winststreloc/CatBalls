# AGENTS.md

## Project type and state
- Unity 6 project (`ProjectSettings/ProjectVersion.txt`: `6000.7.1f1`), target mobile iOS/Android, no git repo.
- The README is partially stale: there is no `RingBreaker/` folder and levels are not ring-breaking. The playable game is a Suika-style cat drop-merge in `Assets/Scripts/CatMerge/`; the project name `SatisfyRings` and some comments/editor menu labels still say "Rings".
- No `.asmdef` files: all runtime scripts compile into `Assembly-CSharp`, editor scripts into `Assembly-CSharp-Editor` (`Assets/Scripts/Editor/`, wrapped in `#if UNITY_EDITOR`). Root `.csproj`/`.slnx` are Unity-generated; don't edit by hand.

## How the game is wired
- `Assets/Scenes/Main.unity` is minimal. Everything is created at runtime: `GameBootstrap` uses `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` to spawn `GameManager`, `ProceduralAudio`, `CatMergeGame`, `GameUI`, camera backdrop, and calls `gm.OpenMainMenu()`.
- Do not expect prefabs, materials, or hand-authored UI in the scene. UI is built in code in `Assets/Scripts/UI/GameUI.cs` with legacy `UnityEngine.UI` (`Text`, `Image`, `Button`, `com.unity.ugui` 2.7.0) and the Rubik font from `Assets/Resources/Fonts/Rubik.ttf`.
- Art/audio are procedural: `ProceduralSprites` generates/caches textures, sprites, and cat sprites; `ProceduralAudio` synthesizes clips; `Assets/Resources/Art/*.png` supplies backdrop/mascot art via `Resources.Load`.
- Game flow: `GameManager` owns state (`GameState`), fish currency, upgrades, cat selection, and `PlayerPrefs` keys (`CatMerge_*`). `CatMergeGame` runs the arena/physics/merges, `CatOrb` is the orb component, `MergeLevelConfig.cs` holds the 10-level `MergeLevelCatalog`. `CatData.cs` is the single source for cat skins, 8 merge tiers, and upgrade/stat curves.

## Critical quirks
- Enter Play Mode Options is enabled with domain reload disabled (`ProjectSettings/EditorSettings.asset`). Static state persists between play sessions. Any new static singleton/cache must be reset in `GameBootstrap.ResetStatics()` (see existing resets in `GameBootstrap.cs`, `GameManager.ResetStatic`, `ProceduralAudio.ResetStatic`, `ProceduralSprites.ResetCache`, `CatOrb.ResetIds`).
- Legacy Input Manager is active (`activeInputHandler: 0`); input is read via `UnityEngine.Input` touch/mouse/keyboard, not the new Input System.
- iOS haptics: native Obj-C functions `_SR_TriggerImpact` / `_SR_TriggerNotification` in `Assets/Plugins/iOS/HapticsBridge.mm`, called with `DllImport("__Internal")` under `UNITY_IOS && !UNITY_EDITOR` in `HapticService.cs`. Android uses `VibrationEffect` via `AndroidJavaObject`; editor is a no-op.
- `EditorBuildSettings.asset` has an empty scene list; `Main.unity` is not registered for builds. Add it if you need a player build.
- UI strings, level titles, and cat names are Russian. Preserve the warm cream/coral storybook palette in `GameUI.cs` (explicitly avoids dark dashboard styling).
- `ProjectSettings/ProjectSettings.asset` still has default `companyName: DefaultCompany` and empty `applicationIdentifier`; the in-editor menu `SatisfyRings → Setup Mobile Settings (iOS & Android)` in `SatisfyRingsSetup.cs` applies portrait orientation, Bundle ID, etc., without persisting automatically.

## Game-dev rules to enforce (game-dev analogue of DDD: data-driven rules + simulation separated from presentation)
- Direction: `Core/` is shared data/services; `CatMerge/` is gameplay; `UI/` is presentation. `CatMerge` and `UI` may depend on `Core`, never the reverse. Only `GameBootstrap` wires objects together; do not add `FindObjectOfType`, scene lookups, or new global singletons outside the composition root.
- Single source of truth: `GameManager` owns state, economy, progression, and persistence; `CatMergeGame` owns active session entities; `CatData.cs`/`MergeLevelConfig.cs` are the only homes for tunables (costs, rewards, radii, timings, level goals). Never duplicate balance numbers in UI/gameplay or scatter new `PlayerPrefs` keys outside `GameManager` (prefix `CatMerge_`).
- Presentation is read-only: UI calls public `GameManager`/`CatMergeGame` methods and renders from events/catalogs. UI must not mutate gameplay fields or compute rewards/rules itself. Event subscriptions must be paired in `OnDestroy`.
- Physics/rules: sample input and animate in `Update`; keep physics simulation in fixed-step; collision callbacks (`OnCollisionEnter2D`) may only validate/queue an action — never `Destroy`, `AddComponent`, rescale, or mutate game state synchronously inside physics callbacks; process queued merges/removals afterwards and guard with `OrbId`/`IsMerged`. Share one static `PhysicsMaterial2D` instead of allocating per orb.
- Mobile performance: no per-frame allocations or lookups (`Camera.main`, `GetComponent`, `new`, LINQ, string concat) in `Update`/collision paths; cache references. Pool frequently spawned objects/effects (orbs, preview cat, merge stars, rebuilt UI rows) instead of create/destroy per event. Never call `PlayerPrefs.Save()` per transaction — mark data dirty and save on state transitions/app pause. No per-instance materials.
- Lifecycle and mobile UX: handle `OnApplicationPause`/`OnApplicationFocus` (save, pause audio/simulation); persist mute/haptic preferences; UI layout must respect `Screen.safeArea`; keep portrait orientation. `GameManager` load methods must clamp stored values (e.g. fish never negative, upgrade levels within `MaxUpgradeLevel`).
- Save compatibility: before changing stored keys/formats, add a save schema version and migration path; never silently reinterpret old `PlayerPrefs` values. Reward/cost math lives in catalog formulas and is granted in one place to avoid double rewards.
- Content and testing: every catalog addition/change must keep `AutoVisualSelfTest` invariants green (currently 7 skins, 11 tiers, 12 levels, monotonic upgrades, sensible merge/level goals) and keep pure rules callable without scene objects. A feature is not done until the project compiles in Unity, `CatBalls → Run Self-Test` passes, and the affected flow is checked in Play mode.

### Known debt (fix when touching that code; do not add more of it)
- `GameManager` mixes state machine, economy, progression, persistence, audio, and haptics. Extract pure profile/economy/save code before adding more systems; do not grow it further.
- `CatOrb.Initialize` creates a `PhysicsMaterial2D` per orb; `CatMergeGame` recreates the preview object on each drop, allocates a `GameObject` per merge star, calls `Camera.main` in input handlers, and grants rewards via hardcoded formulas in `GenerateNextLiveOrder` instead of a catalog.
- `GameUI.cs` is a single ~874-line builder for all screens; split by screen when editing heavily. No `OnApplicationPause`, no `safeArea`, and mute state is not persisted yet.

## Verification
- No test framework (`com.unity.test-framework` is not installed) and no CLI test/lint config. Verify by opening the project in Unity, checking compilation, and using the editor menu `CatBalls → Run Self-Test` (`AutoVisualSelfTest.cs`). It asserts sprite/catalog counts and upgrade curves and logs `[SelfTest PASS/FAIL]`. CI runs the same method headless on every pull request and push to `main` (`.github/workflows/unity-build.yml`).
- If you add or remove cat skins, merge tiers, upgrades, or levels, update `AutoVisualSelfTest.cs` assertions and the related catalogs (`CatData.cs`, `MergeLevelConfig.cs`) together, since the self-test asserts lengths 7 skins, 11 tiers, 12 levels.
- `SatisfyRings → Open Main Scene` opens `Assets/Scenes/Main.unity`.
