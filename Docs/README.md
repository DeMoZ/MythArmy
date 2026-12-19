# Myth Army

Myth Army is a survivor-style tower-defence minigame for the KruChaang (Chang) language-learning app. The player's army of eight Thai-folk units holds a road against waves of folk-tale ghosts; the only way to grow the army is to answer the host's Thai learning questions. It is a Unity package, `com.kruchaang.mytharmy`, plus a small dev project around it.

## Layout

- `Packages/com.kruchaang.mytharmy/` the game: `Runtime/Core`, `Runtime/Game`, `Editor`, `Tests/Editor`, later `Content` and `Runtime/Shaders`.
- `Assets/Dev/` `DevScene` and `DevBootstrap` for standalone play (added with the game), `Assets/Benchmarks/` the stress scene.
- `Tools/Balance/` the balance script, see its README.
- `Docs/` this page, `architecture.md`, `balance.md` (formulas, defaults, per-wave and run figures), `art-style.md`.
- `openspec/` the change `myth-army-mvp` (proposal, design, specs, tasks).

Unity 6000.3.12f1, Built-in render pipeline, portrait; the uGUI CanvasScaler uses the 1080x2160 portrait reference (set in the run screen prefab, tasks 15.3/17.2). The project depends on the SDK `com.kruchaang.games.sdk` (git tag `v0.1.0` of `DeMoZ/ChangGamesSdk`), uGUI, Addressables and the Test Framework.

## Run standalone

Open the project in Unity 6000.3.12f1, open `Assets/Dev/DevScene.unity` and press Play. `DevBootstrap` creates a `FakeGameHost` from the SDK testing assembly (fake questions, save, entitlements, localization and theme), instantiates the game entry and calls `Launch`, so the whole game is playable without Chang. The game tests run from Window > General > Test Runner (EditMode); the package is listed in `testables`.

## How Chang uses it

Chang adds the package by git URL with a tag, for example `https://github.com/DeMoZ/MythArmy.git?path=Packages/com.kruchaang.mytharmy#v0.1.0`, next to the SDK package. The package carries a minigame definition asset that Chang's Games tab lists; the host implements the SDK interfaces (questions, save, purchases, localization, audio, theme) and the game uses nothing else of Chang. The game's texts are the CSV shipped inside the package, so new texts reach Chang with a new tag.

## Tags and versions

The package version in `package.json` and the git tag move together (`v0.1.0`, `v0.1.1`, ...). The package's SDK dependency is pinned to an exact SDK version; raising it is a package change and a new tag. Chang pins the tag it consumes, so a tag is immutable once Chang uses it.
