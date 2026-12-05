# Spec Delta

## MODIFIED Requirements

### Requirement: Runs in Chang and standalone
Myth Army SHALL be a Unity WebGL site that Chang opens over protocol 1 and that a player can also open directly. It SHALL talk to Chang only through protocol 1 and to the backend and the content only through the games SDK. In its own project it SHALL also run in the development scene on local sample content without Chang or a backend.

#### Scenario: Standalone
- **WHEN** the development scene of the MythArmy project is played
- **THEN** the game runs on the local sample content, and questions, saves and the unlock work

#### Scenario: Opened from Chang
- **WHEN** Chang opens the game site in an iframe or WebView
- **THEN** the game runs with Chang's player and no login of its own

### Requirement: Question tier per unit
Each unit row SHALL ask questions of its own tier through the game's own question panel, getting harder down the list, and the row SHALL say what kind of question it asks. Tiers 1–3 SHALL be Select Word questions and tiers 4–8 Build Sentence questions.

#### Scenario: Row label
- **WHEN** the Army list is shown
- **THEN** every row shows the kind of question its Answer button asks

### Requirement: Tier availability
The Guard row SHALL be available whenever the question panel can ask its preset from the player's played items. A row of tier N > 1 SHALL be available only when the unit of tier N−1 has at least the unlock level and the panel can ask the tier's preset. An unavailable row SHALL show why, and its button SHALL do nothing.

#### Scenario: Previous unit too weak
- **WHEN** the Guard is level 2 and the unlock level is 3
- **THEN** the Archer row is unavailable and says to reach level 3 with the Guard

#### Scenario: No long sentence
- **WHEN** the War Drummer row would be unlocked by level but the player has no played sentence of at least 4 words
- **THEN** the War Drummer row is unavailable and says to learn sentences of 4 or more words

### Requirement: Answering while the battle runs
Tapping an available Answer button SHALL open the game's question panel over the Army area. The battle SHALL keep running while it is open. The panel's close button SHALL let the player go back to the rows and pick another row at any time. There SHALL be no cooldown.

#### Scenario: Thinking costs time
- **WHEN** the player keeps a question open for 20 seconds before Check
- **THEN** the battle has run those 20 seconds at the old unit levels, and the upgrade applies only from Check on

#### Scenario: Switch rows
- **WHEN** the player closes the panel after any number of answers
- **THEN** the Army list is shown again and every available Answer button can be tapped at once

### Requirement: Paywall
When a run reaches the free cap, the game SHALL close the question panel and show a paywall once, with the one-time unlock of the full version, Start over with the points it gives, and Keep fighting. The unlock SHALL be offered only while hosted by a host that can sell it; standalone, the unlock button SHALL be disabled with a "coming soon" text.

#### Scenario: Reaching the cap
- **WHEN** a free player's unit levels add up to 99 and the player answers a question correctly
- **THEN** that unit gains its level, the question panel closes and the paywall is shown with the unlock, Start over and Keep fighting

#### Scenario: Coming soon
- **WHEN** the game runs standalone and the paywall opens
- **THEN** the paywall's unlock button is disabled and says "coming soon", while Start over and Keep fighting work

#### Scenario: Hosted unlock
- **WHEN** a signed-in hosted player taps the unlock button
- **THEN** the game asks the host to buy `mytharmy.full` and shows the result

### Requirement: Sign in before unlocking
When a hosted player is a guest, the paywall's unlock button SHALL say that sign-in comes first and SHALL ask the host for sign-in instead of a purchase, after the game data is saved.

#### Scenario: Guest unlock
- **WHEN** a hosted guest taps the unlock button on the paywall
- **THEN** the game saves, asks the host for sign-in and starts no purchase; after signing in and opening the game again the run and permanent progress are there and the unlock can be bought

### Requirement: Full version unlock
The full version SHALL count as unlocked only when the backend lists `mytharmy.full` among the player's entitlements, read at start and again after a successful purchase. Once unlocked, the cap SHALL be removed at once and for good, on every platform the player opens the game on.

#### Scenario: Unlock
- **WHEN** a capped player buys the full version in Chang and the purchase succeeds
- **THEN** the game reads the entitlements, the paywall closes, the rows are available again, and later answers raise levels past 100

#### Scenario: Success without the entitlement
- **WHEN** the host reports success but the backend does not list `mytharmy.full`
- **THEN** the cap stays and the paywall shows that the purchase failed

#### Scenario: Owned elsewhere
- **WHEN** a player who bought the full version in Chang opens the standalone site signed in with the same account
- **THEN** the cap is removed there too

### Requirement: Saved game data
The run (wave, unit levels, run counters) and the permanent progress (points, ranks, achievements, totals) SHALL be stored as the player's backend game save after every answer and every cleared wave, and written at once after Start over, a rank upgrade and a purchase. A battle in progress SHALL NOT be saved: opening the game starts the saved wave from its beginning. The save's merge rank SHALL grow with the permanent points earned.

#### Scenario: Next session
- **WHEN** a player with the Guard at level 17 (one star), wave 4 and Archer rank 2 closes the app and opens the game again
- **THEN** the Guard is level 17 with one star, the Archer is rank 2, and wave 4 starts from the beginning

### Requirement: Leaving the game
While hosted, the header's exit control SHALL save the game data and ask the host to close the game. The battle in progress SHALL be dropped without any penalty; the saved run and permanent progress stay.

#### Scenario: Back
- **WHEN** a hosted player taps the exit control during a battle
- **THEN** the host returns to its Games tab, and opening the game again starts the saved wave from its beginning

### Requirement: Localized texts
Every text of the game SHALL come from Myth Army's own localization sheet, shipped in the build as a CSV, in the UI language the host sends (standalone: the browser's language), with English and then an English fallback in the game's code when a text is missing. No Myth Army text SHALL be in the host's sheets.

#### Scenario: Missing key
- **WHEN** a Myth Army key is not in the game's localization sheet yet
- **THEN** its English text is shown

#### Scenario: Standalone texts
- **WHEN** the game runs in the development scene with its downloaded localization CSV
- **THEN** it shows the texts of the CSV in the language picked in the scene
</content>
</invoke>
