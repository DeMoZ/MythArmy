# Spec Delta

## Purpose

Defines how Myth Army starts as a web site: opened by Chang over protocol 1 with Chang's player, or opened directly with its own login, and how a hosted game pauses, goes back and exits.

## ADDED Requirements

### Requirement: Hosted start without login
When the page address carries the host marker (`#host=chang&v=1`), the game SHALL show its splash, tell the host it is ready, and wait up to 5 seconds for the launch message without showing any login. With a valid launch it SHALL play as the host's player, in the launch's environment and UI language.

#### Scenario: Opened from Chang
- **WHEN** Chang opens the game with the marker and sends the launch message within 5 seconds
- **THEN** the player never sees Myth Army's login and the game reads and writes the same player's data as Chang

#### Scenario: UI language from the host
- **WHEN** the launch message names Russian as the UI language
- **THEN** the game's texts are Russian

### Requirement: No host state
When the marker is present and no valid launch message arrives within 5 seconds, the game SHALL show a "no host" state that says KruChaang did not answer and, once standalone login exists, offers that login.

#### Scenario: Marker without a host
- **WHEN** `https://dev-mytharmy.kruchaang.win/#host=chang&v=1` is opened directly in a browser tab
- **THEN** after 5 seconds the "no host" state is shown, and nothing of the game's login was shown before that

### Requirement: Visible exit control when hosted
While hosted, the game SHALL always show an exit control. Tapping it SHALL save the game data and tell the host to close the game. While standalone, the exit control SHALL be hidden.

#### Scenario: Exit inside Telegram
- **WHEN** the game runs inside Chang in Telegram and the player taps the exit control
- **THEN** the game data is saved and Chang comes back

#### Scenario: Standalone
- **WHEN** the game is opened directly by its address
- **THEN** no exit control is shown

### Requirement: Back from the host
When the host reports the system Back, the game SHALL save and tell the host to close it at once, so the host's 2-second fallback is never needed.

#### Scenario: Android Back
- **WHEN** the player presses Back on Android while the game is open in Chang
- **THEN** the game saves and exits, and Chang shows its Games tab

### Requirement: Pause and resume from the host
On the host's pause the game SHALL stop the battle, its sounds and its timers; on resume it SHALL continue from where it stopped, without fast-forwarding the paused time.

#### Scenario: App in the background
- **WHEN** Chang sends pause, waits a minute, then sends resume
- **THEN** no enemies moved during that minute and the battle continues from the same state

### Requirement: Muted by the host
When the launch message says sound is muted, the game SHALL play no sound.

#### Scenario: Muted Chang
- **WHEN** Chang launches the game with sound muted
- **THEN** a question's word sound does not play

### Requirement: Token kept fresh through the host
While hosted, the game SHALL get a new token from the host when its token is about to expire or the backend rejects it; in navigate mode it SHALL save and return to Chang to be reopened with a new token. If the host's token is rejected again, the game SHALL fall back to its own login.

#### Scenario: Long session in an iframe
- **WHEN** a hosted player keeps playing for more than an hour
- **THEN** the game keeps saving to the backend without asking the player to sign in

#### Scenario: Navigate mode token ends
- **WHEN** the game was opened by navigation and its token has less than 5 minutes left
- **THEN** the game saves and returns to Chang, which opens it again with a new token

### Requirement: Standalone login
When opened without the marker, or after the "no host" state, the game SHALL offer sign-in with Google and play as a guest, and SHALL remember the signed-in player on the next visit. Signing in with the same Google account as in Chang SHALL give the same player.

#### Scenario: Opened by URL
- **WHEN** a player opens `https://mytharmy.kruchaang.win` in a private window and signs in with the Google account used in Chang
- **THEN** the game uses the same player id as Chang and its questions come from that player's Chang progress

#### Scenario: Returning guest
- **WHEN** a standalone guest closes the tab and opens the site again in the same browser
- **THEN** the game starts as the same guest without showing the login

### Requirement: Guest continues with Google
A standalone guest SHALL be able to continue with Google from the game. When that Google account already has a player, the game SHALL switch to that player without merging the guest's data.

#### Scenario: Existing account
- **WHEN** a standalone guest continues with a Google account that already plays in Chang
- **THEN** the game reloads as that account's player and the guest's own run is not copied over

### Requirement: Dev debug label
On the dev address and on a local build, the game SHALL show a small debug label with the player id, the environment, the number of Thai word logs read from the backend, and whether the one token refresh through the host succeeded. On the production address the label SHALL NOT exist.

#### Scenario: Spike check
- **WHEN** Chang dev opens the dev game site
- **THEN** the label shows the same player id as Chang, the player's number of Thai word logs, and "refresh ok"

#### Scenario: Production
- **WHEN** the game runs on `https://mytharmy.kruchaang.win`
- **THEN** no debug label is shown

### Requirement: Dev preview without a backend
On the dev address and in a local build, the "no host" state and the login SHALL offer a preview that plays the whole game on built-in sample content with a save kept only in the browser. The preview SHALL NOT exist on the production address.

#### Scenario: Preview on dev
- **WHEN** a tester opens the dev site without a host and chooses the preview
- **THEN** the game runs with sample questions and its progress survives a reload of the tab

### Requirement: Tokens stay in memory
The game SHALL keep the host's token only in memory, SHALL never log a token or a message payload, and SHALL remove a token from the page address before the first frame of the game.

#### Scenario: Navigate fragment
- **WHEN** the game is opened by navigation with a token in the address
- **THEN** the address bar and the history entry no longer show the token once the game's first scene is shown
</content>
</invoke>
