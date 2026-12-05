# Spec Delta

## Purpose

Defines how Myth Army keeps a player's run and permanent progress on the shared backend as its game save, so the same player continues on any platform, hosted or standalone.

## ADDED Requirements

### Requirement: Save on the backend
The run and permanent progress SHALL be stored as the player's backend save of game `mytharmy` (a JSON value with a revision), read once at start before the run screen is shown. A player with no save SHALL start a new run.

#### Scenario: Another platform
- **WHEN** a player reaches wave 6 in Chang on Android and then opens `https://mytharmy.kruchaang.win` signed in with the same Google account
- **THEN** wave 6 starts with the same unit levels, ranks and points

#### Scenario: First start
- **WHEN** a player with no Myth Army save opens the game
- **THEN** wave 1 of a new run starts

### Requirement: When the save is written
The game SHALL mark the save changed after every answer and every cleared wave and write it at most every 10 seconds while it is changed, and SHALL write it at once after Start over, a rank upgrade, an unlock, on the host's pause, before a sign-in request and before exit.

#### Scenario: Rank bought then tab closed
- **WHEN** the player buys a rank and closes the tab one second later
- **THEN** the next start shows the bought rank

### Requirement: Revision conflicts
Every write SHALL name the revision it replaces. When the backend refuses a write because another device saved in between, the game SHALL keep the save with the higher merge rank: it loads the newer save into the game when that one ranks higher, otherwise writes its own again over the current revision.

#### Scenario: Two devices
- **WHEN** a player earns points on the phone, and a tab left open on the computer, still holding the older save, writes next
- **THEN** the computer's write is refused, the phone's save ranks higher, and the computer's game reloads it

### Requirement: Failed writes are retried
When a write fails for a network or server error, the game SHALL keep playing, keep the save marked changed and try again at the next write time.

#### Scenario: Short outage
- **WHEN** the backend does not answer for 30 seconds during a battle
- **THEN** the battle continues and the save reaches the backend once it answers again
</content>
</invoke>
