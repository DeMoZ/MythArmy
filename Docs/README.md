# Myth Army

Myth Army is a survivor-style tower-defence minigame for the KruChaang (Chang) language-learning app. The player's army of eight Thai-folk units holds a road against waves of folk-tale ghosts; the only way to grow the army is to answer Thai learning questions. It is a Unity package, `com.kruchaang.mytharmy`, plus a small dev project around it.

## Layout

- `Packages/com.kruchaang.mytharmy/` the game: `Runtime/Core`, `Runtime/Game`, `Editor`, `Tests/Editor`, `Content` and `Runtime/Shaders`.
- `Assets/Dev/` `DevScene` and `DevBootstrap` for local play and checks, `Assets/Benchmarks/` the stress scene, `Assets/Web/` (`Main.unity`, `Editor/WebSiteBuild.cs`), and `Assets/WebGLTemplates/MythArmy/` (HTML template, `_headers`, `google-auth/index.html`).
- `Tools/Balance/` the balance script (see its README), `Tools/Web/` (`check-build.sh`, `deploy.sh`, `host-test/`).
- `Docs/` this page, `architecture.md`, `web.md` (the WebGL site), `balance.md` (formulas, defaults, per-wave and run figures), `art-style.md`.
- `openspec/` the active change `myth-army-web` and the archived `myth-army-mvp` under `openspec/changes/archive/` (proposal, design, specs, tasks).

Unity 6000.3.12f1, Built-in render pipeline, portrait; the uGUI CanvasScaler uses the 1080x2160 portrait reference (set in the run screen prefab, tasks 15.3/17.2). The project depends on the SDK `com.kruchaang.games.sdk` (git tag `v1.0.0` of `DeMoZ/ChangGamesSdk`: host bridge, player session, backend/content clients, learning rules and localization table), uGUI, Newtonsoft JSON (`com.unity.nuget.newtonsoft-json`), Addressables and the Test Framework.

## Run standalone

Open the project in Unity 6000.3.12f1, open `Assets/Dev/DevScene.unity` and press Play. `DevBootstrap` creates `LocalGameServices` (scripted questions, a `PlayerPrefs` save, local entitlements, texts from the shipped CSV), instantiates the game entry and calls `Launch`, so the whole game is playable without Chang. The game tests run from Window > General > Test Runner (EditMode); the package is listed in `testables`.

## How Chang uses it

Chang opens the Myth Army web site (a WebGL build) in its game window and talks to it over the host protocol; the game is no longer loaded as a package. The game's own services, texts and theme are described in `architecture.md` under Services. The web site, its build, headers, deploy and memory sizes are described in `web.md` in this folder.

## Versions

The package version in `package.json` follows the game's releases. Chang does not consume the package: it opens the deployed web site, so a release is a deploy of the checked build folder (`web.md`).
