# Spec Delta

## Purpose

Defines Myth Army as a Unity WebGL site on its own Cloudflare Pages project: how it is built, which headers it sends, how much memory it asks for, and how a build reaches the dev and production addresses.

## ADDED Requirements

### Requirement: One build for both addresses
The site SHALL be one Unity WebGL release build that runs unchanged on `https://dev-mytharmy.kruchaang.win` and `https://mytharmy.kruchaang.win`; the environment SHALL come from the page address or the host's launch message, not from the build.

#### Scenario: Same files promoted
- **WHEN** the build checked on the dev address is deployed to production
- **THEN** the production deploy uses the same folder, and the game there talks to the production backend

### Requirement: Compressed, hashed build files
The build SHALL be Brotli-compressed with no decompression fallback and SHALL name its build files by content hash. Build files SHALL be served with their Brotli encoding and their real content type, and cached for a year as immutable; the page itself SHALL be served with `no-cache`.

#### Scenario: Loading the site
- **WHEN** a browser opens the site
- **THEN** the loader, framework, code and data files arrive with `Content-Encoding: br`, the WebAssembly file as `application/wasm`, and the game starts with no decompression warning in the console

#### Scenario: New deploy
- **WHEN** a new build is deployed and a returning player opens the site
- **THEN** the page is fetched again and loads the new hashed files, while unchanged files come from the browser cache

### Requirement: No referrer and allowed embedders
Every response of the site SHALL carry `Referrer-Policy: no-referrer` and `Content-Security-Policy: frame-ancestors` listing only the site itself, the Chang hosts (`https://kruchaang.win`, `https://www.kruchaang.win`, `https://staging.kruchaang.win`, `https://dev.kruchaang.win`) and Telegram Web (`https://web.telegram.org`), which embeds Chang.

#### Scenario: Chang embeds the game
- **WHEN** Chang on `dev.kruchaang.win` opens the dev game site in an iframe
- **THEN** the browser shows the game

#### Scenario: Foreign site embeds the game
- **WHEN** a page on any other origin puts the game site in an iframe
- **THEN** the browser refuses to show the game in that frame

### Requirement: Memory fits next to Chang
The build SHALL ask for an initial and a maximum WebAssembly memory size taken from measurements of the game at its body caps, revised after Chang's spike measured both engines in one tab, and the chosen values with their measurements SHALL be written down.

#### Scenario: Full battle
- **WHEN** a battle runs at the full body caps in the site build on a phone
- **THEN** the game keeps running without an out-of-memory error and the memory used stays under the configured maximum

### Requirement: Deploying the site
A script SHALL deploy a checked build folder to the Pages project `mytharmy`: branch `dev` to the dev address, branch `main` to production. It SHALL refuse a folder that fails the build check. A deploy to `main` SHALL be run by the owner only.

#### Scenario: Deploy to dev
- **WHEN** the deploy script runs for `dev` with a checked build
- **THEN** `https://dev-mytharmy.kruchaang.win` serves the new build directly (`HTTP 200`, relying on dev-only tokens) while `https://dev.mytharmy.pages.dev` stays behind Cloudflare Access

#### Scenario: Broken folder
- **WHEN** the deploy script is given a folder without the headers file or with uncompressed build files
- **THEN** it stops before uploading and names what is missing

### Requirement: Dev Pages addresses stay behind Access
Per the spike gate decision, `https://dev-mytharmy.kruchaang.win` SHALL serve without Cloudflare Access so cross-origin host iframes and Android WebViews load without Access cookies (relying on dev-only backend tokens and hostname-gated dev UI), while the Pages preview addresses (`dev.mytharmy.pages.dev` and `*.mytharmy.pages.dev`) SHALL stay behind Cloudflare Access; `https://mytharmy.kruchaang.win` SHALL be public.

#### Scenario: Stranger on dev Pages alias
- **WHEN** someone who is not a tester opens `https://dev.mytharmy.pages.dev`
- **THEN** Cloudflare Access asks for an email code and the game is not shown

### Requirement: No Unity engine splash screen
The WebGL site build SHALL disable Unity's built-in engine splash screen and Unity logo so that launch transitions directly from the template's HTML splash (game icon and progress bar on `#15122e`) to `Main.unity`.

#### Scenario: Launching the site
- **WHEN** a browser loads the WebGL build and starts the Unity runtime
- **THEN** no "Made with Unity" logo or dark engine splash screen is shown before the game's first scene
</content>
</invoke>
