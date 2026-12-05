# Proposal

## Why

Chang's change `web-minigames` (repo `DeMoZ/Chang`, design D1 and Part D) dropped the plan of loading games into Chang as UPM packages: every game is now its own web site that Chang opens full screen (an iframe on WebGL and in Telegram, an Android WebView, or a full-page navigation) or that a player opens directly, and one backend holds the player's identity, learning progress, game saves and purchases. Myth Army stays a Unity project (finished in `myth-army-mvp`: ECS battle, art, Penpot screens, balance, localization) but today it only runs inside a v0 host (`IMinigame` / `IGameHost`) that no longer exists. It has to become a standalone Unity WebGL site speaking protocol 1 through the games SDK v1, with its own question panel, so Chang's spike (Chang task 2.3) and the full release (Chang task 11.3) can go ahead.

## What Changes

- **Unity WebGL site.** A boot scene and the game's own WebGL template (splash, `_headers` with `Referrer-Policy: no-referrer` and `Content-Security-Policy: frame-ancestors` for the Chang hosts, long caching of hashed files), a Brotli build with hashed file names, memory settings measured on the game and revised from Chang's spike results, a build-check script and a deploy script for Cloudflare Pages project `mytharmy` (branch `dev` → `https://dev-mytharmy.kruchaang.win` behind Access, branch `main` → `https://mytharmy.kruchaang.win`; deploys to `main` are Roman's command blocks).
- **BREAKING (inside the repo):** the game no longer implements `IMinigame` and no longer takes an `IGameHost`. It owns small game-side seams (questions, save, entitlements, player, texts, theme, exit and sign-in), with a local implementation for `DevScene`, a dev "preview" on the dev site, and tests, and an SDK v1 implementation for the web. `MythArmyDefinition.asset` and the v0 fakes go away.
- **Hosted and standalone start (SDK v1).** With `#host=chang&v=1` the game shows a splash, sends `ready` and waits up to 5 s for `launch`; hosted it uses the host token (`auth.refresh` through the host), the launch languages, `muted`, `pause`/`resume`, `back` and a visible exit control that sends `exit`. With the marker and no `launch` in 5 s it shows a "no host" state. Without the marker it shows its own login (Google, guest) — never while hosted. Navigate mode returns to Chang for a new token.
- **Own question panel.** Ports `QuestionPanelView`, `QuestionSession`, `BlurSnapshot`, `SentenceQuestionPreparer` and `SentenceAnswerChecker` from Chang branch `origin/army-quiz-minigame` into the game, re-drawn in Myth Army's Penpot file; first on a local sample content and progress, then on the published content base (`ContentClient`) and the player's own progress; answers update the logs with the SDK's `LearningRules` and are written through `BackendClient` so Chang sees them.
- **Save on the backend.** The run and permanent progress (`MythArmySave`) become the backend game save of `mytharmy` with a revision; a conflict keeps the save with the higher merge rank.
- **Paywall on entitlements.** `mytharmy.full` is read from the backend entitlements; hosted, the unlock sends `purchase.request` (a hosted guest sends `signin.request`); standalone shows "coming soon" until `games-purchases-web`.
- **Spike slice first** (Chang task 2.3): a dev-only debug label with the player id and the number of Thai word logs read from the backend, one `auth.refresh`, the exit control, deployed to `dev`.
- **Owner steps:** link the MythArmy Unity project to Chang's Unity Cloud project, add the two game origins and their `/google-auth/` redirect URIs to the Google OAuth client "KruChaang Web", approve the new Penpot screens, add the new localization rows to the `MythArmy` sheet, deploy to `main`.
- **Docs:** `Docs/web.md` (site, build, deploy, headers, memory, hosted and standalone start), `Docs/architecture.md`, `Docs/README.md`.

Out of scope: Chang's host side (Chang tasks 3.x, 9.x), the backend and its endpoints (KruChaangPlatform), the SDK itself (`games-sdk-v1`), payments and a standalone checkout, Android/iOS builds of the game, merging a standalone guest's progress into an existing account, teaching new words inside the game.

## Capabilities

### New Capabilities
- `web-site`: the game as a Unity WebGL site: build settings, template and splash, response headers, memory settings, build check, deploy to `dev` and `main`.
- `host-session`: how the game starts and who the player is: hosted start over protocol 1, the "no host" state, the exit control, pause/resume/back, navigate-mode token return, standalone login, the dev debug label and the dev preview.
- `learning-questions`: the game's own question panel: which word or sentence is asked from the content base and the player's progress, the Select Word and Build Sentence flows, sounds, the answer check, and writing the answer to the player's progress.
- `game-save`: the run and permanent progress stored as the backend game save with a revision, when it is written, and conflicts.

### Modified Capabilities
- `myth-army` (from change `myth-army-mvp`; its main spec exists once that change is archived): "Runs in Chang and standalone", "Question tier per unit", "Tier availability", "Answering while the battle runs", "Paywall", "Sign in before unlocking", "Full version unlock", "Saved game data", "Leaving the game" and "Localized texts" move from the v0 host's services to the web site, the SDK v1 and the game's own panel.

## Impact

- **Code:** `Packages/com.kruchaang.mytharmy/Runtime/Game` (`MythArmyGame`, `RunController`, `GameUi`, views; new `Services/`, `Questions/`, `App/`, `Web/` folders), `Content/` (question panel and app prefabs, fonts and theme moved in from `Assets/Dev`, sample content), `Editor/` (site build), `Tests/Editor/Game` (own fakes instead of the SDK v0 `FakeGameHost`), `Assets/Dev` (`DevBootstrap`, `DevPlayCheck` on the local services), new `Assets/Web/Main.unity`, new `Assets/WebGLTemplates/MythArmy/`, `ProjectSettings` (WebGL memory, template, scenes, cloud project link), new `Tools/Web/` (build check, deploy).
- **Dependencies:** `com.kruchaang.games.sdk` moves `#v0.1.0` → `#v1.0.0-spike` → `#v1.0.0` (brings `com.unity.nuget.newtonsoft-json` and `com.unity.services.authentication`); Node `npx wrangler` for deploys.
- **Waits on other repos:** SDK tags `v1.0.0-spike` and `v1.0.0` (ChangGamesSdk), the dev backend `dev-api.kruchaang.win` and its writes, saves and entitlements (KruChaangPlatform, Chang tasks 1.3, 6.1, 9.1), the content base on R2 (Chang task 4.3), Chang's host for the spike matrix and gate (Chang tasks 3.4–3.8, 5.1–5.3).
- **Archive order:** archive after `myth-army-mvp`, so its `myth-army` spec is in `openspec/specs/` for the modified requirements.

## Open Questions for Roman

1. **Review of the inherited code.** Sections 12–18 of `myth-army-mvp` (battle, run/meta, renderer, game layer, art, prefabs, checks) never got a full OpsX review, and the OpsX hook allows one full review per change. Should this change start with a review of that inherited code (task 0.2), or should the single review at the end of this change also cover the inherited files it rewrites (`RunController`, `MythArmyGame`, views), or should it be done in the `myth-army-mvp` session before that change is archived?
2. **New standalone players have no words.** Questions come only from words and sentences the player has already played in Chang. A player who opens `mytharmy.kruchaang.win` with a new account can clear wave 1 but every Answer button says "Learn a few words in KruChaang first". Is that acceptable for this change, or should the game also ask about the first lesson's words (a teaching step the game does not have)?
3. **Price on the unlock button.** Protocol 1 carries no product price, so the hosted button reads "Unlock forever" and Chang's store dialog shows the price. Keep it that way, or show a fixed price text from the game config?
</content>
</invoke>
