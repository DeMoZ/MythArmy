# Proposal

## Why

Myth Army is the first minigame of the Chang (KruChaang) app: a lane-defense battle in which the player's Thai troops grow only from correct answers to learning questions, asked through the host while the battle keeps running. It lives in its own repository and Unity project so it can be developed, tested and released without Chang, and plugs into Chang through the minigame SDK (`DeMoZ/ChangGamesSdk`). It was planned in Chang's change `army-quiz-minigame` (issue https://github.com/DeMoZ/Chang/issues/132).

## What Changes

- Unity project (6000.3.12f1, Built-in RP, portrait 1080x2160 reference) with the embedded UPM package `com.kruchaang.mytharmy`.
- Battle on a winding road with thousands of bodies, on a custom data-oriented ECS and one batched mesh per frame; eight Thai-styled units, five folk-tale enemies, endless waves.
- Run and permanent progression, achievements, a free level cap with a one-time unlock (paywall), the game's own localization sheet `MythArmy`.
- A development scene that runs the whole game with the SDK's fake host.

Out of scope: real payment providers, runtime code download, other games, in-game currency, ads, offline progress, battle sounds and music, leaderboards.
