# Design

Seeded from Part D of Chang change `web-minigames` (repo `DeMoZ/Chang`, `openspec/changes/web-minigames/design.md`, "Chang design" below): D1 (games are web builds), D2 (identity), D3 (data on the backend, API v1), D4 (protocol 1, launch flow, transports), D5 (token handoff), D9 (purchases), R1 (two WASM heaps on iPhone), Part C (SDK v1). The SDK plan is `DeMoZ/ChangGamesSdk` change `games-sdk-v1` ("SDK design" below, sections S1–S15). See proposal.md for the why; the behavior is in `specs/`.

## Context

- **Game today** (`myth-army-mvp`, design C1–C10): embedded package `Packages/com.kruchaang.mytharmy` with `MythArmy.Core` (plain C# battle, run/meta, save model), `MythArmy.Game` (`MythArmyGame : IMinigame`, `RunController`, views, renderer), `MythArmy.Editor`, tests; `Assets/Dev/DevScene.unity` + `DevBootstrap` on the SDK v0 `FakeGameHost`; `Assets/Dev/DevPlayCheck.cs` automates play checks; `Assets/Benchmarks/` (stress scene, `WebGLBuildTools` for local uncompressed builds). Manifest pins `com.kruchaang.games.sdk#v0.1.0`.
- **What the game uses from v0** (all removed in SDK `1.0.0`, kept in `1.0.0-spike`): `IMinigame.Launch(IGameHost, RectTransform)`, `SetPaused`, `End`; `IGameHost.Player` (`IsGuest`), `Save` (`Load`/`Store`/`Flush` of `GameSaveSlot {Version, MergeRank, Json}`), `Questions` (`GetAvailability(QuestionPreset)`, `Open(preset, area)` → `IQuestionSession` with `Answered(AnswerResult)`, `Closed`, `IsOpen`, `Close`), `Entitlements` (`Has`, `GetProduct` → `ProductInfo {CanPurchase, NeedsSignIn, PriceText}`, `Purchase(id, Action<PurchaseResult>)`, `Changed`), `Localization` (`Get`, `Changed`), `Theme` (fonts, five colors), `RequestExit`, `RequestSignIn`; types `QuestionPreset`, `QuestionKind`, `PromptMode`, `QuestionAvailability(State)`, `AnswerResult`. `LocalizationTable` stays in v1.
- **WebGL settings now:** Brotli (`webGLCompressionFormat: 0`), `webGLNameFilesAsHashes: 1`, data caching on, initial memory 32 MB, maximum 2048 MB, geometric growth, template `APPLICATION:Default`, no threads. Measured in 18.2: full caps run at about 60 fps in desktop Chrome and on a Galaxy S10e.
- **Code to port** (Chang branch `origin/army-quiz-minigame`): `Game/Games/Questions/QuestionPanelView.cs` (295 lines, on Chang's design-system widgets `DesignStates`, `CToggle`, `ChangText`, `PlayStopButton`), `QuestionSession.cs` (621 lines, UniTask, Zenject services, `ProfileService`, Addressables through `PagesContentProvider`, `PopupManager`), `BlurSnapshot.cs` (114), `QuestionPresetBuilder.cs` (picks from `RepetitionService`), `Games/Core/PresetRules.cs` (preset validation, `SelectHiddenIndices`), `Services/SentenceQuestionPreparer.cs` (255, hidden words and mix words from the profile), `Game/Core/SentenceAnswerChecker.cs` (34, compares by spelling). Myth Army has none of Chang's frameworks (no UniTask, Zenject, Addressables content, design-system widgets), so the port keeps the flow and rules and rewrites the dependencies.
- **SDK v1 surface used here** (SDK design S3–S13): `HostBridge.Create(HostBridgeOptions)`, `Started` → mode `Standalone | Bridge | Navigate` and `LaunchInfo` (`env`, `apiUrl`, `contentUrl`, `uiLang`, `learnLang`, `platform`, `safeArea`, `muted`, `isGuest`), events `Paused`, `Resumed`, `BackRequested`, `Protocol.Exit(reason)`, `Protocol.RequestTokenAsync()`; spike `HostTokenSource` + `BackendClient.GetMeAsync`/`GetProgressAsync`; v1 `PlayerSession` (hosted/standalone, `SignInWithGoogleAsync`, `SignInAsGuestAsync`, `ContinueWithGoogleAsync`, `SignOut`, `TokenExpiring`, `ReturnForNewToken`, `PurchaseAsync` → `PurchaseOutcome`, `RequestSignIn`, `Backend`, `Content`), `BackendClient` (`PostChangedLogsAsync`, `GetSaveAsync`, `PutSaveAsync` → `Saved | Conflict`, `GetEntitlementsAsync`), `ContentClient` (`GetBaseAsync`, `LoadSoundAsync`), `LearningRules`, `FakeHost`, `FakeBackend` (Testing assembly, `UNITY_EDITOR || KRUCHAANG_GAMES_FAKE_HOST`). Exact names are checked against the tag when each section starts.
- **Not there yet:** SDK tag `v1.0.0-spike` (SDK §3–§6 open), SDK `v1.0.0` (its §11 `LearningRules` waits for the platform's `vectors-v1.0.0`), `dev-api.kruchaang.win` (Chang 1.2/1.3), backend writes, saves, entitlements (Chang 6.1, 9.1), content on R2 (Chang 4.1–4.3). Done: Pages project `mytharmy` with `dev-mytharmy.kruchaang.win` behind Access (Chang 2.2).

## Goals / Non-Goals

**Goals:**
- Everything that needs neither an SDK tag nor the dev backend lands first and is deployed to `dev` (site, headers, no-host state, exit control, question panel on sample content), so the spike only adds the bridge and the backend reads.
- The game logic (`RunController`, question flow, save policy, progress queue) stays plain C# behind small seams and is tested in EditMode with fakes; the SDK is touched only in one folder of adapters.
- One build serves dev and production.

**Non-Goals:**
- Android/iOS builds of the game, a PWA/Service Worker, offline play beyond retrying writes, a local pending-save copy across page loads.
- A teaching step (demonstration) for new words; pictures in questions; hints.
- A standalone checkout; Telegram Stars; store-specific prices.

## Decisions

### W1. The game owns its seams; the SDK is an adapter

`MythArmy.Game` gets `Runtime/Game/Services/` with the interfaces the game needs, shaped after what `RunController` already calls so its rules do not change:

| Seam | Members | Replaces |
|---|---|---|
| `IGameServices` | `Player`, `Questions`, `Save`, `Entitlements`, `Texts`, `Audio`, `bool IsHosted`, `void Exit()`, `void RequestSignIn()` | `IGameHost` |
| `IPlayerInfo` | `IsGuest`, `UiLanguage`, `LearnLanguage` | `IPlayerContext` |
| `IQuestionService` / `IQuestionSession` | `GetAvailability(QuestionPreset)`, `Open(preset, area)`; session `Answered`, `Closed`, `IsOpen`, `Close` | same names from v0 |
| `ISaveStore` | `MythArmySave Load()` (after the start-up read), `MarkChanged(MythArmySave)`, `Flush()`, `event Reloaded(MythArmySave)` | `IGameSave` + `GameSaveSlot` |
| `IEntitlementStore` | `Has(id)`, `GetUnlock(id)` → `UnlockOffer {CanPurchase, NeedsSignIn}`, `Purchase(id, Action<PurchaseOutcome>)`, `Changed` | `IEntitlements` + `ProductInfo` |
| `IGameTexts` | `Get(key, fallback)`, `Changed` | `IGameLocalization` |
| `IGameAudio` | `Muted`, `PlayOneShot(clip)` | `IGameAudio` |

The v0 value types move into the game unchanged in shape (`QuestionPreset`, `QuestionKind`, `PromptMode`, `QuestionAvailability`, `AnswerResult`) under `Runtime/Game/Questions/Model/`, plus the game's own `PurchaseOutcome` enum (`Success`, `Cancelled`, `Failed`, `NotAvailable`, `SignInNeeded`). `MythArmyConfig.Presets` keeps its serialized values (field names unchanged, so the asset does not change). Theme: `GameTheme` ScriptableObject (`Content/MythArmyTheme.asset`: regular and bold `TMP_FontAsset`, accent, surface, text, positive, negative — the values `DevBootstrap`'s fake theme uses today) with the Noto Sans Thai Looped fonts moved from `Assets/Dev/Fonts` to `Content/Fonts`.

Implementations:
- `Runtime/Game/Local/LocalGameServices` (+ `LocalSave` over `PlayerPrefs`, `LocalEntitlements` with dev toggles, `LocalTexts` over `LocalizationTable`, `LocalQuestionContent` over `Content/Dev/sample-base.json` and `sample-progress.json`): `DevScene`, the dev preview, play checks.
- `Runtime/Game/Web/` (`SdkGameServices`, `BackendSaveStore`, `BackendEntitlements`, `ProgressStore`, `ContentQuestionSource`): the only folder that uses SDK v1 types besides `HostBridge` start-up in `App/`.
- `Tests/Editor/Game/Fakes/` (`FakeGameServices` and parts): replaces `FakeGameHost` in `RunControllerTests`.

`MythArmyGame.Launch(IGameServices, RectTransform)` keeps its job; `IMinigame`, `MythArmyDefinition.asset` and the entry prefab's definition reference go away.

- Alternative: let `RunController` call SDK v1 types directly — rejected: SDK v1 has no question service, no save debounce and no local mode; the game would need a fake backend in `DevScene` and its tests would depend on SDK internals.
- Alternative: a new assembly for the web adapters — rejected: one more asmdef to reference with no test benefit (same reasoning as SDK design S1).

### W2. Start-up flow and scene

`Assets/Web/Main.unity` holds `AppBootstrap` (`Runtime/Game/App/`) with references to the app prefab (`Content/MythArmyApp.prefab`: splash, no-host/login panel, loading, debug label) and the game entry prefab. Flow, as a small state machine in plain C# (`AppFlow`, tested) driven by the MonoBehaviour:

```
Splash ──host marker──> WaitingForHost ──launch──> Hosted ──┐
   │                         └──5 s, no launch──> NoHost ──┤ (login, or preview on dev)
   └──no marker──> Login (or saved session) ───────────────┤
                                                           v
                     Loading: me, save, entitlements, content base, progress  ──> Run
                                └── failure: save/me → retry panel; content → rows "not available"
```

The HTML splash of the template shows while Unity loads; Unity's built-in engine splash screen is disabled, so the in-game `Splash` panel (`MythArmyApp.prefab`) takes over directly until `Run`. `Run` launches `MythArmyGame` with the services.

### W3. Host link before and after the SDK spike

`IHostLink` (in `App/`): `Mode` (`Unknown`, `Standalone`, `Hosted`, `Navigate`, `NoHost`), `Started` event with `HostLaunch` (`env`, `uiLang`, `learnLang`, `muted`, `isGuest`), `Paused`, `Resumed`, `BackRequested`, `Exit(reason)`.
- **Before the spike tag:** `FragmentHostLink` reads `Application.absoluteURL`'s fragment (`host=chang` and `v=1`), and with the marker reports `NoHost` after 5 s of real time (nothing can answer without the bridge); `Exit` only logs. This makes the no-host state and the exit control testable and deployable now.
- **With `v1.0.0-spike`:** `SdkHostLink` over `HostBridge` replaces it (same tests, driven through the SDK `FakeHost` once it exists, else a fake `IHostTransport`), and `FragmentHostLink` is deleted.
- **With `v1.0.0`:** `PlayerSession` takes over token and standalone login; `IHostLink` stays as the game's view of the host.

`ExtraHostOrigins` = `http://localhost:8001` only when the page hostname is `localhost` (the local host test page, W12).

### W4. Hosted behavior

| Host event | Game |
|---|---|
| `launch` | environment, UI language → `IGameTexts`, `muted` → `IGameAudio.Muted`, `isGuest` → `IPlayerInfo`; `learnLang` is the content language (only Thai exists; others → Thai) |
| `pause` | `MythArmyGame.SetPaused(true)`, `AudioListener.pause = true`, open question timer stops, save `Flush()` |
| `resume` | unpause; the battle uses `Time.unscaledDeltaTime`, whose first frame after a long pause is capped by the world's accumulator (0.25 s, measured in 18.2), so nothing fast-forwards |
| `back` | `Flush()`, then `Exit("back")` |
| exit control | header Back button, shown only when hosted; `Flush()` then `Exit("player")` |
| navigate `TokenExpiring` | `Flush()` then `ReturnForNewToken()` |

`Flush()` before exit waits for the save write at most 1.5 s, then exits anyway (Chang closes after 2 s on `back`).

- Alternative: on `back`, close an open panel first — rejected: Chang's 2-second fallback closes the game anyway when no `exit` comes (Chang design D4, protocol spec "Back from the host").

### W5. Question panel port

| Chang file | Myth Army file | What changes |
|---|---|---|
| `QuestionPanelView` | `Runtime/Game/Questions/QuestionPanelView.cs` + `Content/QuestionPanel.prefab` | plain uGUI `Toggle`/`Button` + TMP instead of Chang's design-system widgets; colors and fonts from `GameTheme`; same areas: header (kind, sound, close), loading, Select Word options, sentence display/mix chips, Check, feedback with Continue |
| `QuestionSession` | `Runtime/Game/Questions/QuestionSession.cs` | `async` with Unity `Awaitable` and `CancellationToken` instead of UniTask; no Zenject; items from `IQuestionContent` and `IProgressLog` instead of `GameBus`/`ProfileService`; sounds from `IQuestionContent.LoadSoundAsync`; no popups (errors close the session with a short toast); preparing the next question while feedback shows is kept |
| `BlurSnapshot` | `Runtime/Game/Questions/BlurSnapshot.cs` | UniTask → `Awaitable.EndOfFrameAsync`; Chang's logger → `Debug` |
| `QuestionPresetBuilder` + `PresetRules` | `Runtime/Game/Questions/QuestionBuilder.cs`, `PresetRules.cs` | candidates from the game's progress view (W6) instead of `RepetitionService` |
| `SentenceQuestionPreparer` | `Runtime/Game/Questions/SentenceQuestionPreparer.cs` | hidden positions = `PresetRules.SelectHiddenIndices(displayIndices, WordsToPlace)` (the preset path; the tier fixes the count, so the mark-based hidden-words rule is not used); mix words = hidden words + `ExtraWords` other words of the word pool (same vocabulary section first, then any); gender-specific word forms follow Chang's default (female) |
| `SentenceAnswerChecker` | `Runtime/Game/Questions/SentenceAnswerChecker.cs` | on the game's word model; replaced by `LearningRules`' sentence check once SDK `v1.0.0` is in (§10), then deleted |

**Word pool** (Roman's decision 2026-12-06): the Select Word pool is the player's played words present in the content base, filled up to `StarterWords` = 50 (`MythArmyConfig`) with the first unplayed words of the vocabulary book in book order (sections → lessons → keys). An unplayed word counts as mark 0 and never answered; its first answer creates its log through `LearningRules`, so it becomes a played word for Chang too. Sentences are not filled: sentence tiers need played sentences.

**Pick rule** (decided here; Chang's `RepetitionService` interval table is a Chang config the game does not have): candidates = the word pool (sentences: played keys present in the content base) (and, for sentences, with at least `WordsToPlace` words; for `SoundOnly`, with a sound file); order by mark ascending, then last answer time ascending; skip the previous key when another exists. Select Word distractors: other content words of the same vocabulary section first, then any, never a word with the same translation text. Translations in `IPlayerInfo.UiLanguage`, falling back to English.

The session talks to the view through `IQuestionPanel` (implemented by `QuestionPanelView`), so its flow is tested with a fake view. A sentence's sound is its words' sounds in display order (Chang's session does the same; the content base has no sentence media).

**Game-side content model** (`Questions/Model/`): `QuestionWord {Key, Section, LearnWord, Phonetics, Translations, SoundPath}`, `QuestionSentence {Key, Translations, Words [{WordKey, DisplayIndex, Modifiers}]}`, `ProgressEntry {Key, Mark, SuccessSequence, UtcTime, Answers}` behind `IQuestionContent` (`Words`, `Sentences`, `LoadSoundAsync(path)`) and `IProgressLog`. The sample content is `Content/Dev/SampleContent.asset` (a ScriptableObject holding `sample-base.json` and `sample-progress.json` as `TextAsset`s in the content-base shape of SDK S10, and a few Thai word `AudioClip`s copied from Chang's `Resources_Bundled` keyed by their media path), used by `DevScene`, the preview and tests. JSON is read with Newtonsoft (`com.unity.nuget.newtonsoft-json` 3.2.2, the SDK's version, added in §5 because `translations` are dictionaries that `JsonUtility` cannot read). From §9 an adapter maps the SDK's `ContentBase` to the same model.

`QuestionService` (game's `IQuestionService`) owns one panel instance, places it over the Army area, and reports availability: `NeedsPlayedWords` with no candidate words (only when the content base has no words for the sound-only filter or at all), `NeedsPlayedSentences` (with `MinWords`) with no candidate sentences, `Unsupported` for an invalid preset or when the content is not loaded (the load is retried on the next `Open`).

- Alternative: copy Chang's design-system widgets into the game — rejected: they pull in Chang's theme system; the game already builds plain uGUI prefabs from Penpot (17.2).

### W6. Progress and answers

`ProgressStore` (Web) / `LocalProgress` (Local) implement `IProgressLog`: word and sentence logs of the learn language (key → mark, success sequence, last time, recent answers). Loaded once at start (`GetProgressAsync("Thai")` or the sample file). On an answer: `LearningRules` mark update and log append for the asked item and, for a sentence, for each misplaced word (SDK S11); changed keys go to a pending set; one `PostChangedLogsAsync` in flight at a time, the next one carries everything changed meanwhile; the merged logs returned replace the local ones. A failed post keeps the keys pending (retried with the next answer, and on `Flush`). Before SDK `v1.0.0` the local progress is static (the sample file); answers only drive the battle.

### W7. Save

`BackendSaveStore`: start-up `GetSaveAsync("mytharmy")` → `MythArmySave.FromJson` (revision 0/empty → new run); `MarkChanged` sets a dirty flag; a timer writes at most every 10 s while dirty; `Flush()` writes at once (Start over, rank, unlock, pause, sign-in request, exit). `PutSaveAsync(gameId, baseRevision, json)`: `Saved` → new revision; `Conflict` → compare `MergeRank` (existing field: lifetime points × 1000 + run levels): the other ranks higher → raise `Reloaded`, `RunController` rebuilds from it (the battle restarts its wave, like a new session); ours ranks higher or equal → write again with the current revision. Network/5xx errors keep the dirty flag. `RunController.Store()` calls `MarkChanged`; its current `Flush` calls stay where they are. The game id is the catalog entry id (`mytharmy` expected; checked against `GET /v1/games` in §11).

- Alternative: a PlayerPrefs copy of unsent saves across page loads — rejected for now (Non-Goals): loses at most 10 s of progress on a crash, and stale local copies would need their own conflict rules.

### W8. Paywall and purchases

| State | `UnlockOffer` | Button |
|---|---|---|
| Hosted (bridge), signed in | `CanPurchase` true | **Unlock forever** → `PlayerSession.PurchaseAsync("mytharmy.full")` |
| Hosted (bridge), guest | `CanPurchase`, `NeedsSignIn` | **Sign in to unlock** → `Flush()`, `RequestSignIn()` (Chang closes the game) |
| Navigate mode, standalone, local preview | `CanPurchase` false | **Coming soon** (disabled) |

`PurchaseOutcome` from the SDK: `Success` + owned → unlock; `Success` not owned → shown as failed; `Cancelled`, `Failed`, `NotAvailable` → the paywall message; `SignInNeeded` → the button switches to sign-in. Entitlements are read at start and after a purchase; the local preview keeps its dev toggles. The price is not shown (protocol 1 has none; Roman's decision: Chang's store window shows it): new key `MythArmy.Paywall.UnlockPlain` "Unlock forever" replaces the priced key on the button.

### W9. Texts

`LocalizationTable` (SDK, kept in v1) over the shipped `Content/Localization/MythArmy.csv`. Language: hosted → `launch.uiLang`; standalone → `Application.systemLanguage`; DevScene → its picker. Mapping to the CSV column: a column name as is (`English`, `Russian`, …), or a code (`en`, `ru`, `th`, `de`, `fr`, `zh-CN`, `zh-TW`, `ms`, `id`, `ko`, `ja`, `lo`, `vi`) to Chang's column names; unknown → English. New keys (W8, W11, §2 of tasks) go to the `MythArmy` sheet through Roman, then **Download Sheet**; the CSV is never edited by hand.

### W10. Standalone login

Only standalone or after `NoHost`; never while waiting for a host. Buttons: **Continue with Google** (`SignInWithGoogleAsync`, popup through the template's `google-auth/` page from SDK `WebGLTemplates~/google-auth/`), **Play as guest** (`SignInAsGuestAsync`); a saved session skips the panel. Camp screen footer when standalone: guest → **Continue with Google** (`ContinueWithGoogleAsync`; an existing account → reload as that player, no merge, SDK S8); signed in → **Sign out**. Owner steps: the MythArmy Unity project linked to Chang's Unity Cloud project (same project id, so player ids match); the two game origins and `<origin>/google-auth/` redirect URIs in the Google OAuth client "KruChaang Web".

### W11. Dev-only parts

"Dev" = environment `dev` (hosted: `launch.env`; standalone: hostname `dev-*` or `localhost`, SDK S7). Only then: the **debug label** (bottom-left, small: `player <id> · env <env> · words <n> · refresh <ok|failed|->`, plus `heap <MB>` for the memory checks), and the **Preview** button on the no-host/login panel (runs `LocalGameServices`; save in `PlayerPrefs`, which the browser keeps in IndexedDB). The spike reads `GET /v1/me` and `GET /v1/me/progress/Thai` once after launch and calls `auth.refresh` once (`Protocol.RequestTokenAsync()`), filling the label; that probe stays in dev builds for later checks.

### W12. Site build, headers, deploy

- **Template** `Assets/WebGLTemplates/MythArmy/`: `index.html` (full-viewport canvas, HTML splash with the game icon and a progress bar, Unity loader, no Service Worker, `<meta name="referrer" content="no-referrer">`), `_headers`, `google-auth/index.html` (added in §8), `TemplateData/` (icon). `PlayerSettings.WebGL.template = PROJECT:MythArmy`.
- **`_headers`** (Chang's file as the model):
  ```
  /*
    Referrer-Policy: no-referrer
    Content-Security-Policy: frame-ancestors 'self' https://kruchaang.win https://www.kruchaang.win https://staging.kruchaang.win https://dev.kruchaang.win https://web.telegram.org
  /Build/*.js.br    Content-Encoding: br, Content-Type: application/javascript
  /Build/*.wasm.br  Content-Encoding: br, Content-Type: application/wasm
  /Build/*.data.br  Content-Encoding: br, Content-Type: application/octet-stream
  /Build/*          Cache-Control: public, max-age=31536000, immutable
  /, /index.html    Cache-Control: no-cache
  ```
  `frame-ancestors` is checked against every ancestor, so Chang inside Telegram Web needs `https://web.telegram.org` too; Telegram's native clients and Chang's Android WebView open the game with no frame ancestor. No `X-Frame-Options`: it cannot list several allowed origins.
- **Build:** `Assets/Web/Editor/WebSiteBuild.cs` (asmdef `MythArmy.Web.Editor`), menu **MythArmy/Build/WebGL Site** and `-executeMethod MythArmy.Web.WebSiteBuild.BuildFromCommandLine`: scene `Assets/Web/Main.unity`, Brotli, no decompression fallback, hashed names, release (not Development), output `Builds/WebGL/MythArmy`. Unity's built-in splash screen and Unity logo are disabled (`PlayerSettings.SplashScreen.show = false`, `PlayerSettings.SplashScreen.showUnityLogo = false`, supported on Unity 6 Personal, with `m_SplashScreenBackgroundColor` matching `#15122e` in `ProjectSettings/ProjectSettings.asset`, and enforced in `WebSiteBuild.cs`). Batch runs never use `-nographics`. The existing local uncompressed builds of `WebGLBuildTools` stay for `StressScene`/`DevScene`.
- **Check:** `Tools/Web/check-build.sh <folder>`: `index.html` and `_headers` present, `_headers` has the referrer and `frame-ancestors` lines, `Build/` holds only `*.br` loader/framework/wasm/data files with hash names, no `*.unityweb` or uncompressed `.wasm`, `google-auth/index.html` present once §8 adds it (flag `--with-login`).
- **Access for Pages addresses:** every Pages deployment also gets `<hash>.mytharmy.pages.dev` and the branch alias `dev.mytharmy.pages.dev`, which the Access app does not cover today (Chang 2.2 added only `dev-mytharmy.kruchaang.win`). Roman adds `dev.mytharmy.pages.dev` and `*.mytharmy.pages.dev` to the Access app "KruChaang dev & staging" before the first deploy, as Chang did for `dev.kruchaang.pages.dev`.
- **Deploy:** `Tools/Web/deploy.sh <dev|main> [folder]` runs the check, then `npx wrangler pages deploy <folder> --project-name mytharmy --branch <dev|main> --commit-hash <git HEAD sha>`. `main` is always Roman's command block; promotion = deploying the same folder that was checked on `dev`.
- **Local hosted check:** `npx wrangler pages dev Builds/WebGL/MythArmy --port 8000` serves the build with `_headers`; `Tools/Web/host-test/index.html` (served on 8001) iframes `http://localhost:8000/#host=chang&v=1`, answers `ready` with a `launch` holding an unsigned fake JWT (env `dev`, the dev API and content URLs), and has buttons for `pause`, `resume`, `back` and a log of received types (never payloads).

### W13. Memory

Measure the game's WebAssembly heap (label `heap`, `HEAPU8.length` through a tiny `.jslib` in `Runtime/Game/App/Plugins/WebGL/MythArmyMemory.jslib`) on the site build: after load, and after 2 minutes at full caps (the 18.2 stress setup reached from the preview with a dev "fill caps" toggle) in desktop Chrome and on the S10e. Set `initialMemorySize` to the steady heap rounded up to 16 MB, `maximumMemorySize` to twice that, rounded up to 64 MB (geometric growth kept); record in `Docs/web.md`. After Chang's spike (Chang 5.1) measures both engines in one tab on the iPhone, revise (lower maximum, caps in `MythArmyConfig.asset`) if Safari reloads the tab, and record the decision with the gate's launch mode (Chang 5.3).

### W14. SDK versions

Manifest: `#v0.1.0` (now) → `#v1.0.0-spike` (§6; v0 types still in it, so the game compiles while the spike adds the bridge) → `#v1.0.0` (§8; v0 removed — the game no longer uses it after §2). The package's `package.json` dependency moves with it. Each bump opens the project once and runs all EditMode tests.

### W15. Tests

- EditMode, `MythArmy.Game.Tests`: `AppFlow` states and timeouts (driven by a time value), `FragmentHostLink`/`SdkHostLink` parsing and 5 s, language mapping, `QuestionBuilder` pick rule and distractors, `SentenceQuestionPreparer` with fixed random seeds, `SentenceAnswerChecker`, `QuestionService` availability, `BackendSaveStore` debounce/flush/conflict/error on a fake clock and fake backend, `ProgressStore` queue and retry, `BackendEntitlements` outcomes, `RunController` on `FakeGameServices` (all of today's cases kept). From §6/§8 the SDK `FakeHost`/`FakeBackend` drive the web adapters.
- Play checks: `DevPlayCheck` moved to `LocalGameServices`; the question panel flows added.
- Browser: local hosted check (W12), the dev site, and Chang's own matrix (Chang 5.1–5.2), which this change supports but does not run.
- Unity batch test command (never `-nographics`): `/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath <worktree> -runTests -testPlatform EditMode -testResults <scratchpad>/editmode.xml -logFile -`.

## Risks / Trade-offs

- [SDK `v1.0.0` waits for the platform's `vectors-v1.0.0` (SDK §11), and with it this change's §8–§12] → §1–§7 do not need it; if `v1.0.0` is late, §8 may start on an SDK branch commit for local work only, but nothing is deployed or ticked until the tag exists.
- [SDK names differ from the SDK design when tagged] → the adapters are one folder; each SDK section starts by reading the tag's README.
- [Two Unity heaps in one iPhone tab (Chang R1)] → W13 measurements, lower maximum, `navigate` mode decided at Chang's gate; the game supports navigate mode from §6.
- [Cloudflare Access inside the iframe (Chang R2)] → measured in Chang's matrix; the game needs no change; if Access is dropped for the dev site, the debug label and preview are still dev-only by hostname.
- [Brotli over plain `http://localhost`] → browsers may refuse `br` on a non-secure origin; the local check uses `wrangler pages dev` on `localhost` (a secure context); if it still fails, the hosted check runs on the dev site.
- [Google popup blocked or storage partitioned inside iframes] → login exists only standalone (top-level page), never hosted.
- [Losing up to 10 s of progress on a crash] → accepted (W7); every big event flushes at once.
- [`frame-ancestors` too strict for an unknown Telegram client] → native clients have no frame ancestor; the matrix (Chang 5.1) shows any other case, fixed by one line in `_headers`.

## Migration Plan

1. §1–§5 on this branch, deployed to `dev` (the old v0 build was never deployed; nothing to migrate).
2. §6 spike with `v1.0.0-spike` on `dev`; Chang's matrix and gate (Chang 5.1–5.3).
3. §7–§12 as their dependencies arrive, each deployed to `dev`.
4. §13 production: Roman deploys the checked folder to `main`; rollback = Cloudflare Pages "Rollback to this deployment" on the previous production deployment, or deploying the previous folder again. The backend save format is `MythArmySave` version 1 (unchanged), so rolling back the site keeps the data readable.

## Decisions from Review (2026-12-06)

- Inherited code of `myth-army-mvp` sections 12–18 is reviewed in this change (task 0.2), its findings fixed along the way.
- New players play a pool of 50 words (W5 "Word pool").
- The unlock button shows no price; Chang's store window does (W8).

## Open Questions

- Which `uiLang` form Chang sends (column name or language code): W9 accepts both.
- How many played sentences have a sound for every word: the content base has no sentence media, so a sentence's sound is its words' sounds in order (as Chang's session plays it), and tier 8 asks only sentences whose words all have a sound; availability shows it if none do.
</content>
</invoke>
