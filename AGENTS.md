# AGENTS.md

## Project type and state
- CatBalls 0.1.0: Unity 6 project (`ProjectSettings/ProjectVersion.txt`: `6000.7.1f1`) for iOS and Android. Bundle ID `com.cats.balls`, company `SatisfyStudio`.
- The game is a cat drop-merge in `Assets/Scripts/CatMerge/`: 11 merge tiers, one endless mode and 7 companions. The old name `SatisfyRings` survives in namespaces, `SatisfyRingsSetup.cs` and `SatisfyRings.slnx`; there is no ring game.
- No `.asmdef` files: all runtime scripts compile into `Assembly-CSharp`, editor scripts into `Assembly-CSharp-Editor` (`Assets/Scripts/Editor/`, wrapped in `#if UNITY_EDITOR`). Root `.csproj`/`.slnx` are Unity-generated; don't edit by hand.
- `.github/workflows/unity-build.yml` runs the self-test on every pull request and push to `main`. A manual run then also builds an unsigned iOS IPA; a failed check stops the build.

## How the game is wired
- `Assets/Scenes/Main.unity` is minimal. `GameBootstrap` uses `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` to load the save, then spawns `GameManager`, `ProceduralAudio`, `CatMergeGame`, `GameUI` and the camera backdrop, and calls `gm.OpenMainMenu()`.
- Do not expect prefabs or hand-authored UI in the scene. UI is built in code with legacy `UnityEngine.UI` (`com.unity.ugui` 2.7.0), the Rubik font and sprites from `Assets/Resources/Art/UI/`. `GameUI.cs` switches screens, each screen has its own `GameUI.*.cs` file, and `GameUI.Kit.cs` holds the colours and shared building blocks.
- Merge-tier cats are pictures: `ProceduralSprites` loads `Resources/Art/MemeCats/tier_0..10.png` and falls back to the procedural `CatArt`. The tier pictures therefore have no facial expressions. Companions are drawn by `CatArt` and `KittenPuppet`; the menu also uses the 3D model in `Art/MenuKitten/`.
- Despite its name, `ProceduralAudio` plays recorded clips from `Resources/Audio/Memes/`, and synthesizes only most fallbacks.
- `GameManager` owns state (`GameState`), score, paw coins and skill charges. `SaveService` owns persistence. `CatMergeGame` runs the arena, physics and merges; `CatOrb` is the cat component.
- Catalogs: `CatData.cs` holds the tiers, radii and companions; `CompanionProgress.cs` unlock and upgrade costs and bonuses; `Localization.cs` all text in EN, DE, FR, ES, IT, PT and RU.
- `TelemetryService` keeps the last 50 errors and events in memory and sends nothing. Its two TODOs (crash reporting, analytics) need the owner's decision; do not add an SDK without asking. `PrivacyPolicyUrl` opens `docs/PRIVACY_POLICY.md` on GitHub, so do not move or rename that file or `docs/SUPPORT.md`: the stores link to both.

## Critical quirks
- Enter Play Mode Options is enabled with domain reload disabled (`ProjectSettings/EditorSettings.asset`). Static state persists between play sessions. Any new static singleton/cache must be reset in `GameBootstrap.ResetStatics()`.
- Legacy Input Manager is active (`activeInputHandler: 0`); input is read via `UnityEngine.Input`, not the new Input System.
- iOS haptics: native functions `_SR_TriggerImpact` / `_SR_TriggerNotification` in `Assets/Plugins/iOS/HapticsBridge.mm`, called under `UNITY_IOS && !UNITY_EDITOR` in `HapticService.cs`. Android uses `VibrationEffect` via `AndroidJavaObject` and swallows errors. Unity adds the `VIBRATE` permission only because the script also references `Handheld.Vibrate`, so keep that call; editor is a no-op.
- There is no visible jar: the arena fills the screen width and ends at the danger line.
- Every player-facing string needs all 7 languages through `Localization.L(...)`, in sentence case. Rubik has no ✓, ★, ♪ or ✕: use an icon sprite instead.
- The UI looks like a meme sticker sheet: real cat photos cut out as stickers (`Art/Stickers/`), thick black outlines, hard shadows and big captions. No cartoon cats: the owner rejected them as childish. Use the palette and factories in `GameUI.Kit.cs`: `Title` for headings and numbers, `Caption` for outlined text on the backdrop, `Panel` for cards. Amber marks the one main action of a screen, Coral is for danger and Remove, Mint for Shake. UI art is drawn at twice the canvas size.
- `Rubik-Medium.ttf` and `Rubik-Bold.ttf` are static cuts on purpose: Unity shows a variable font at its lightest weight with a fake bold. `SofiaSansExtraCondensed-Black.ttf` is the caption font. `Title` and `Caption` make capitals once: use `ToUpperInvariant()` when you change their text later.
- `TopHudCanvasHeight` and `BottomPanelCanvasHeight` in `CatMergeGame` also set the size of the play area. Changing them changes how hard endless mode is, so it needs a new `LeaderboardService.ScoreRulesVersion`. The same goes for `CatCatalog.EndlessDropPercents`, `MergeTierRadii` and the cat physics.
- Call `CatOrb.MarkMerged()` before destroying a cat: it leaves the physics at once, while `Destroy` waits until after the physics step.
- Never scale a `CatOrb` object: its collider would be rebuilt, which repeats collisions and pushes other cats. Animate its `Visual` child instead. A merged cat grows its collider over a few physics steps.
- `CatBalls → Setup Mobile Settings (iOS & Android)` rewrites version, build number, Bundle ID, icons and the scene list from constants in `SatisfyRingsSetup.cs`. When you bump the version or build number, change it there as well as in `ProjectSettings.asset`. The build number must grow with every store upload.

## Game-dev rules to enforce (game-dev analogue of DDD: data-driven rules + simulation separated from presentation)
- Direction: `Core/` is shared data/services; `CatMerge/` is gameplay; `UI/` is presentation. `CatMerge` and `UI` may depend on `Core`, never the reverse. Only `GameBootstrap` wires objects together; do not add `FindObjectOfType`, scene lookups, or new global singletons outside the composition root.
- Single source of truth: `GameManager` owns state and economy; `SaveService` owns persistence; `CatMergeGame` owns active session entities; `CatData.cs` and `CompanionProgress.cs` are the homes for tunables (costs, bonuses, radii). Never duplicate balance numbers in UI/gameplay or use `PlayerPrefs` outside `SaveService` (key prefix `CatMerge_`).
- Presentation is read-only: UI calls public `GameManager`/`CatMergeGame` methods and renders from events/catalogs. UI must not mutate gameplay fields or compute rewards/rules itself. Event subscriptions must be paired in `OnDestroy`.
- Physics/rules: sample input and animate in `Update`; keep physics simulation in fixed-step; collision callbacks (`OnCollisionEnter2D`) may only validate/queue an action — never `Destroy`, `AddComponent`, rescale, or mutate game state synchronously inside physics callbacks; process queued merges/removals afterwards and guard with `OrbId`/`IsMerged`. Share one static `PhysicsMaterial2D` instead of allocating per orb.
- Mobile performance: no per-frame allocations or lookups (`Camera.main`, `GetComponent`, `new`, LINQ, string concat) in `Update`/collision paths; cache references. Pool frequently spawned objects/effects (orbs, preview cat, merge stars, rebuilt UI rows) instead of create/destroy per event. Never call `PlayerPrefs.Save()` per transaction — mark data dirty and save on state transitions/app pause. No per-instance materials.
- Lifecycle and mobile UX: handle `OnApplicationPause`/`OnApplicationFocus` (save, pause audio/simulation); persist mute/haptic preferences; UI layout must respect `Screen.safeArea`; keep portrait orientation. `SaveService.Normalize` must clamp stored values (e.g. paw coins never negative, companion levels within `CompanionProgress.MaxLevel`).
- Paid boosts: `BoostCatalog` lists what is sold, `BoostWallet` holds the pure rules, and `BoostStore` is the only class that talks to Unity IAP. `GameManager.DeliverPurchase` must save a paid order before `BoostStore` confirms it. Never hardcode a price. See `docs/IN_APP_PURCHASES.md`.
- Game Center and Google Play Games: `PlatformGames.cs` decides what is sent, `PlatformGamesBackends.cs` calls `GameCenterBridge.mm` and `PlayGames.androidlib`. `AchievementCatalog` and `store/achievements.json` must list the same achievements. A new `LeaderboardService.ScoreRulesVersion` also needs a new board in both services. See `docs/PLATFORM_GAMES.md`.
- Save compatibility: the save is versioned JSON (`CatMerge_SaveV6`, `SchemaVersion` 8, migrating from V3-V5). Before changing stored keys/formats, bump the version and add a migration path; never silently reinterpret old `PlayerPrefs` values. Reward/cost math lives in catalog formulas and is granted in one place to avoid double rewards.
- Content and testing: every catalog addition/change must keep `AutoVisualSelfTest` invariants green (currently 7 companions, 11 tiers, increasing radii, complete translations) and keep pure rules callable without scene objects. A feature is not done until the project compiles in Unity, `CatBalls → Run Self-Test` passes, and the affected flow is checked in Play mode.

### Known debt (fix when touching that code; do not add more of it)
- `ProceduralAudio.PlayCatMeme` and `PlayMergeChime` call each other when a tier clip is missing; without `tier_10.wav` this never ends and crashes the game.
- Some reward numbers are hardcoded: the endless coin reward in `GameManager.TriggerGameOver` and the Supernova bonus in `CatMergeGame`.
- `CatMergeGame` creates and destroys a `GameObject` per cat instead of pooling them (merge stars are pooled), and logs to the console on skill use.
- Unused code: order and upgrade strings in `Localization.cs`, `CatMergeGame.BuildMascotCat`, `GameBootstrap.SetupStudio3DLighting`.

## Verification
- No test framework (`com.unity.test-framework` is not installed) and no CLI test/lint config. Verify by opening the project in Unity, checking compilation, and using `CatBalls → Run Self-Test` (`AutoVisualSelfTest.cs`), which logs `[SelfTest PASS/FAIL]`. CI runs the same method headless. Each merge tier needs its own portrait and name; tiers may share a `CatBreed`.
- If you add or remove companions or merge tiers, update the `AutoVisualSelfTest.cs` assertions and the related catalogs together. Also update the hints in `Localization.cs` and the store text that name the number of cats.
- `CatBalls → Open Main Scene` opens `Assets/Scenes/Main.unity`.

## Release
- Open release questions: `docs/RELEASE_CHECKLIST.md`. Asset sources: `docs/ASSET_RIGHTS.md`; add a source and licence there for every new sound or picture.
- `store/app-store.json` and `store/google-play.json` are what the store data workflows send to Apple and Google. Keep them in step with `docs/STORE_LISTING.md` and `docs/IN_APP_PURCHASES.md`.
- Keep `docs/STORE_LISTING.md` and `docs/PRIVACY_POLICY.md` in step with the game and with any SDK you add.
