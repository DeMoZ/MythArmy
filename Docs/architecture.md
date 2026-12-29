# Architecture

## Assemblies

| Assembly | Folder | References | Content |
|---|---|---|---|
| `MythArmy.Core` | `Packages/com.kruchaang.mytharmy/Runtime/Core` | none (plain C#) | battle world, systems, stats, horde, map, run and meta rules, achievements, save model |
| `MythArmy.Game` | `Packages/com.kruchaang.mytharmy/Runtime/Game` | Core, `KruChaang.Games.Sdk` (host bridge, player session, backend/content clients, learning rules, localization table), Newtonsoft JSON, uGUI, TextMeshPro | `MythArmyGame`, `RunController`, service seams, local services, questions, web adapters, app startup/session flow, views, renderer, paywall, camp |
| `MythArmy.Editor` | `Packages/com.kruchaang.mytharmy/Editor` | Core, Game, SDK, uGUI, TMP | prefab builder, atlas packing, config validation, localization sheet download |
| `MythArmy.Core.Tests` | `Packages/com.kruchaang.mytharmy/Tests/Editor/Core` | Core, Game, SDK, NUnit | rules and systems |
| `MythArmy.Game.Tests` | `Packages/com.kruchaang.mytharmy/Tests/Editor/Game` | Core, Game, SDK, `KruChaang.Games.Sdk.Testing`, uGUI, TMP, Newtonsoft JSON, NUnit | run controller (`FakeGameServices`), questions, app/session flow, web adapters |
| `MythArmy.Dev` | `Assets/Dev` | Core, Game, SDK, uGUI, TMP | `DevBootstrap`, `DevPlayCheck`, `DevLayoutCheck`, `DevRenderCheck` (`UNITY_EDITOR \|\| KRUCHAANG_GAMES_FAKE_HOST`) |
| `MythArmy.Dev.Editor` | `Assets/Dev/Editor` | Core, Game, Editor, Dev, SDK, uGUI, TMP | `DevSceneTools`, `DevPlayCheckTools` |
| `MythArmy.Dev.Tests` | `Assets/Dev/Tests/Editor` | Core, Game, Dev, SDK, NUnit | dev bootstrap and scene setup tests |
| `MythArmy.Benchmarks` / `MythArmy.Benchmarks.Editor` | `Assets/Benchmarks` | Core, Game / Benchmarks | `StressBench`, `StressSceneTools`, `WebGLBuildTools` |
| `MythArmy.Web.Editor` | `Assets/Web/Editor` | Core, Game, TMP, uGUI | `WebSceneTools`, `WebSiteBuild` |

Core never depends on Unity rendering or the SDK, so its tests run without a scene.

## Battle world (ECS)

A custom data-oriented ECS: no Entities package. `BattleWorld` owns two struct-of-arrays stores, Units and Enemies, sized to their caps at creation (no allocations afterwards). A body is a distance along a 1D lane (0 the gate, 100 the school); per-kind constants live in a `KindTable`. There is no randomness: offsets and target spread come from an id hash, so a battle is deterministic.

Systems run every fixed step (1/32 s, at most 8 steps per frame) in this order: Spawn, Order (position-sorted index arrays), Engage, Attack (target spread, pierce, area, slow, poison, drummer aura), Effect, Damage (simultaneous, swap-remove, death events), Move, Result (Fell or Cleared). Events (projectile, death, boss killed) go to a ring buffer read by the renderer and run logic.

Why not Unity Entities: no Web support for Entities Graphics, it needs a scriptable render pipeline, and Burst gives no worker threads on a single-threaded WebGL build. See `openspec/changes/archive/2026-12-19-myth-army-mvp/design.md` C2.

## Renderer

`BattleRenderer` (behind `IBattleRenderer`) fills one dynamic quad mesh per frame from preallocated arrays and draws the field in four `DrawMesh` calls into a `RenderTexture` through a `CommandBuffer`: the grass quad (`grass_tile`, repeat wrap, own material), the road quads (`road_tile`, repeat wrap, UVs in world units along each segment, own material), then road joints, props, gate, hut and bodies in one mesh with the atlas material (static decor first, then bodies), then projectiles and puffs. The two tiles stay outside the atlas because they repeat, so the field needs one more call than a single-material atlas would, shown by a `RawImage` in the game's uGUI. No camera or layers. Bodies are bucketed by screen y so lower bodies draw on top.

## Run and meta

`RunState` (wave, best wave in the run, eight unit levels, correct count, streak) and `MetaState` (points, ranks, achievements, lifetime counters) form `MythArmySave` (version 1, JSON in `PlayerPrefs` locally or the backend game save on the web). A correct answer raises a unit level and heals the base; a wrong one damages it. Start over converts the run into points, which buy permanent unit ranks in the Camp. The free version caps the sum of run levels at 100; the product `mytharmy.full` removes it.

## Services

The game owns the seams it needs, in `Runtime/Game/Services/`, and `MythArmyGame.Launch(IGameServices, RectTransform)` receives them. `IGameServices` groups `IPlayerInfo` (guest flag, UI and learn language), `IQuestionService` / `IQuestionSession` (availability per preset, the question panel and its answers), `ISaveStore` (load, `MarkChanged`, `Flush`, `Reloaded`), `IEntitlementStore` (`UnlockOffer`, purchases with a `PurchaseOutcome`), `IGameTexts`, `IGameAudio`, plus `IsHosted`, `HasStandaloneAccount`, `Exit(string reason)`, `RequestSignIn()`, `ContinueWithGoogle()` and `SignOut()`. The question value types (`QuestionPreset`, `QuestionKind`, `PromptMode`, `QuestionAvailability`, `AnswerResult`) live in `Runtime/Game/Questions/Model/`. Colors and fonts come from the `GameTheme` asset `Content/MythArmyTheme.asset`; the Thai fonts are in `Content/Fonts/`.

`LocalGameServices` (`Runtime/Game/Local/`) is the local implementation used by `DevScene`, the dev checks and the dev preview (standalone web play uses `SdkGameServices` over `PlayerSession`): `LocalSave` over `PlayerPrefs` (key `MythArmy.LocalSave`), `LocalEntitlements` (grant, revoke, can-purchase, guest, a scripted outcome), `LocalTexts` over the shipped CSV, `LocalAudio`, `LocalQuestionContent` + `LocalProgress` over `SampleContent`, and `ScriptedQuestionService` (with a runtime toggle between scripted answers and the real `QuestionPanelView`). The web implementations over the SDK live in `Runtime/Game/Web/` (`SdkGameServices`, `ContentQuestionSource`, `ProgressStore`, `BackendSaveStore`, `BackendEntitlements`) and are the only code there that uses SDK v1 types besides `SdkHostLink`, `AppSessionController` and `DevProbe` in `Runtime/Game/App/`. `RunController` and the views never see the SDK.

`LanguageMap` turns a host language (a sheet column name or a code such as `ru` or `zh-CN`) or a `SystemLanguage` into the CSV column, English when unknown.

## Questions

`Runtime/Game/Questions/` owns the question flow, panel and builder:

| File | Role |
|---|---|
| `QuestionPanelView` + `Content/QuestionPanel.prefab` | Plain uGUI + TMP implementation of `IQuestionPanel`, styled with `GameTheme` (header with kind/sound/close, loading, Select Word with 4–6 options, Build Sentence with display/mix chips, Check, feedback with Continue) |
| `QuestionSession` | Async question flow over `IQuestionPanel`, `IQuestionContent`, `IGameAudio` and `IProgressRecorder`; sentence answers checked with SDK `LearningRules.CheckSentence`; word and sentence sounds played in order |
| `BlurSnapshot` | Background blur capture using `Awaitable.EndOfFrameAsync` |
| `QuestionBuilder` + `PresetRules` | Preset validation, availability, candidate selection and Select Word distractor generation |
| `SentenceQuestionPreparer` | Hidden word selection (`PresetRules.SelectHiddenIndices`) and mix chip preparation |
| `QuestionService` | Implements `IQuestionService` over one `IQuestionPanel` and `IQuestionContentSource` (retrying missing content on `Open`) |

**Pick rule:** Select Word candidates are the player's played words present in the content base, filled up to `MythArmyConfig.StarterWords` (50) with the first unplayed words in vocabulary book order (sections → lessons → keys); unplayed words count as mark 0 and never answered. Sentence tiers use only played sentences with at least `WordsToPlace` words (and for `SoundOnly`, every word having a sound). Candidates are ordered by mark ascending, then oldest answer time ascending, skipping the previous key when another exists. Select Word distractors come from the same vocabulary section first, then any, with unique translation text and unique Thai spelling.

## Measurements

Editor numbers come from `Assets/Benchmarks/StressScene.unity` (task 14.4); on-device phone measurements are in the Galaxy S10e table below. Batch run: `Unity -batchmode -projectPath <project> -executeMethod MythArmy.Benchmarks.StressSceneTools.RunBatch -stressOut <file> -stressFrames 600` (no `-quit`, no `-nographics`); the scene exits the Editor when done.

| Measurement | Budget | Result |
|---|---|---|
| Simulation per frame at full caps (WebGL, mid phone) | 3 ms | Editor, batch, this Mac: avg 0.21 ms, p95 0.28 ms, max 0.40 ms per fixed step (600 frames, 1,500 units + 1,500 enemies, wave 30); phone: see S10e table below |
| Mesh fill per frame at full caps | 2 ms | Editor, batch, this Mac: avg 1.44 ms, p95 1.47 ms, max 1.61 ms (about 3,000 body quads, effects, upload); phone: see S10e table below |
| GC allocations per frame | 0 | Editor, batch, this Mac: 0 bytes over 600 frames (simulation and render) |
| Peak bodies on screen | about 3000 | Editor, batch, this Mac: 2,999; phone: 3,000 (see S10e table below) |

WebGL, desktop Chrome, this Mac (task 18.2): local IL2CPP builds from the menu `MythArmy/Build WebGL Stress` and `MythArmy/Build WebGL Dev` (or `-executeMethod MythArmy.Benchmarks.WebGLBuildTools.BuildAll`) go to the git-ignored `Builds/WebGL-Stress` and `Builds/WebGL-Dev`. The build script switches compression to Disabled for the local build only (so any static server works) and restores the committed Brotli settings afterwards. `StressBench` logs a `STRESS ...` readout to the browser console every 3 s.

| Measurement (headless Chrome, StressScene, 1,500 units + 1,500 enemies, wave 30, about 60 fps) | Budget | Result |
|---|---|---|
| Simulation per fixed step | 3 ms | avg 0.17 ms, p95 0.30 ms, max 0.40 ms (600 frames) |
| Mesh fill per frame | 2 ms | avg 0.55 ms, p95 0.80 ms, max 0.90 ms |
| Frames over 50 ms | 0 | 0 in 1,400+ frames after warmup (the 60 s stall below aside) |
| Main thread stalled 60 s (hidden tab stand-in) | no fast-forward | one 60,023 ms frame; a probe world stepped with the real elapsed time advanced at most 0.25 s (the accumulator cap) in that frame, then 1/32 s per step again |

| Measurement (Samsung Galaxy S10e SM-G970F, Chrome 158.0.8127.42, local IL2CPP StressScene build over Wi-Fi, 1,500 units + 1,500 enemies, about 60 fps, 4 draw calls) | Budget | Result |
|---|---|---|
| Simulation per fixed step | 3 ms | avg 0.44 ms, p95 0.60 ms, max 2.5 ms (rolling window of the readout) |
| Mesh fill per frame | 2 ms | avg 1.25 ms, p95 1.6 ms, max 6.0 ms (single spike) |
| Frame time | about 16.7 ms | 16-18 ms steady (about 60 fps), about 10,400 frames over about 230 s |
| Frames over 50 ms while visible | 0 | 1 (123 ms, right after load); none in the remaining visible time |
| Peak bodies on screen | about 3000 | 3,000 |
| Chrome sent to the background for about 65 s (home button), then brought back | no fast-forward | Chrome throttled the page to 0.5 fps (one frame every 2 s, 33 long frames); the probe world advanced at most 0.25 s per frame (probeMaxAdvance 0.250 in every readout); normal 17 ms frames resumed on return |

Phone run: 4 draw calls, bodies 2,995-3,000, no caps changed. The C3 budget is met on the phone (sim 0.44 ms vs 3 ms, fill 1.25 ms vs 2 ms on average); the isolated 6 ms fill spike is a single frame. Raw log: not kept in the repository.

The tab-hide check used a 60 s main-thread pause through the debugger, because headless Chrome does not throttle hidden tabs; the in-browser check with a really hidden tab and the mid-range phone numbers are for the owner. Caps were not changed: the budget is met on desktop with a wide margin.

