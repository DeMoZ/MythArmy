# Web site

Myth Army is a Unity WebGL release build served by its own Cloudflare Pages project, `mytharmy`: branch `dev` is `https://dev-mytharmy.kruchaang.win` (behind Cloudflare Access), branch `main` is `https://mytharmy.kruchaang.win` (public). One build serves both addresses; the environment comes from the page address or the host's launch message, not from the build.

## Site layout

The build folder is `Builds/WebGL/MythArmy` (git-ignored):

- `index.html` the page: full-viewport canvas, an HTML splash with the game icon and a progress bar, the Unity loader; no Service Worker.
- `_headers` Cloudflare Pages headers (below).
- `google-auth/index.html` the standalone Google OAuth popup callback page (copied from the SDK template).
- `TemplateData/icon.png` the game icon at 192 px.
- `Build/` the loader (`<hash>.loader.js`) and the Brotli files `<hash>.framework.js.br`, `<hash>.wasm.br`, `<hash>.data.br`. Names are content hashes, so unchanged files stay in the browser cache across deploys.

## Template

`Assets/WebGLTemplates/MythArmy/` holds `index.html`, `_headers`, `google-auth/index.html` and `TemplateData/icon.png`; `ProjectSettings/ProjectSettings.asset` selects it with `webGLTemplate: PROJECT:MythArmy`. The page has `<meta name="referrer" content="no-referrer">`.

## `_headers`

- `/*` `Referrer-Policy: no-referrer`: the game never leaks the address it was opened from.
- `/*` `Content-Security-Policy: frame-ancestors 'self' https://kruchaang.win https://www.kruchaang.win https://staging.kruchaang.win https://dev.kruchaang.win https://web.telegram.org`: only the site itself, the Chang hosts and Telegram Web (which embeds Chang) may put the game in a frame. There is no `X-Frame-Options`: it cannot list several origins.
- `/Build/*.js.br`, `/Build/*.wasm.br`, `/Build/*.data.br` `Content-Encoding: br` and the real content type (`application/javascript`, `application/wasm`, `application/octet-stream`): the files are stored compressed and the browser must decode them; the real type lets WebAssembly stream-compile.
- `/Build/*` `Cache-Control: public, max-age=31536000, immutable`: hashed names never change.
- `/` and `/index.html` `Cache-Control: no-cache`: a returning player fetches the page again and gets the new hashed files.

## Build

Unity 6000.3.12f1, the Editor closed, no `-nographics`:

```
/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath <project> -executeMethod MythArmy.Web.WebSiteBuild.BuildFromCommandLine -quit -logFile <log>
```

or the menu **MythArmy/Build/WebGL Site**. It builds `Assets/Web/Main.unity` (the only scene in the build settings; `AppBootstrap` starts the game on the local services for now), Brotli, no decompression fallback, hashed names, release, into `Builds/WebGL/MythArmy` (cleaned first). Unity's built-in splash screen and logo are disabled (`PlayerSettings.SplashScreen.show = false`, `PlayerSettings.SplashScreen.showUnityLogo = false`) so the HTML splash transitions directly to `Main.unity`. The scene is created by **MythArmy/Create Web Scene**.

## Check

```
bash Tools/Web/check-build.sh --with-login Builds/WebGL/MythArmy
```

Requires `index.html`, `_headers` with the referrer, `frame-ancestors` and Brotli lines, `google-auth/index.html` (with `--with-login`, which `deploy.sh` passes by default), and `Build/` with only hashed Brotli files plus the loader (no `.unityweb`, no uncompressed `.wasm`/`.data`). One line per problem, exit 1 on any.

## Serve locally

```
npx wrangler pages dev Builds/WebGL/MythArmy --port 8000
```

`curl -sI http://localhost:8000/` shows the referrer and `frame-ancestors` headers, and `curl -sI http://localhost:8000/Build/<hash>.wasm.br` shows `Content-Encoding: br` and `Content-Type: application/wasm`. Chrome does not decode `br` over plain `http://localhost` (it only accepts it over HTTPS), so the game does not start in a browser there; the checked game run is on the dev site. Opening the same files over a local HTTPS server (self-signed certificate) runs the game with no decompression warning.

Wrangler 4.175 needs a Node with `zlib.createZstdDecompress` (Node 22.19 or newer, 24); on Node 23.6.1 it stops at start with `Cannot read properties of undefined (reading 'bind')`. Wrangler 4.40.0 starts on that Node (`npx -y wrangler@4.40.0 pages dev ...`), but its local server alters the Brotli framework file, so the page fails with `SyntaxError: Invalid or unexpected token`; for a game run use a plain static HTTPS server that sends `Content-Encoding: br` and the real content type for the `.br` files, as the `_headers` file says.

## Deploy

```
bash Tools/Web/deploy.sh dev
```

runs `check-build.sh --with-login`, then `npx wrangler pages deploy <folder> --project-name mytharmy --branch dev --commit-hash <HEAD sha>`; `--dry-run` prints the command instead. A folder that fails the check stops the script before wrangler. `WRANGLER_VERSION=4.40.0 bash Tools/Web/deploy.sh dev` runs `npx wrangler@4.40.0` instead of the latest wrangler, for a Node that the latest one does not start on (see Serve locally); wrangler must already be logged in (`npx wrangler whoami`), the script never logs in. The 2026-12-17 deploy printed `Deployment complete`, the alias `https://dev.mytharmy.pages.dev` and `https://e541382f.mytharmy.pages.dev`; `curl -s -o /dev/null -w '%{redirect_url}\n' https://dev-mytharmy.kruchaang.win/` prints a `kruchaang.cloudflareaccess.com` login address. Deploying to production is Roman's step, always the same checked folder that ran on `dev`:

```bash
bash Tools/Web/deploy.sh main
```

## Access hostnames

Every Pages deployment also gets `<hash>.mytharmy.pages.dev` and the alias `dev.mytharmy.pages.dev`, which Cloudflare Access does not cover by default. The Access application "KruChaang dev & staging" covers `dev.mytharmy.pages.dev` and `dev-mytharmy.kruchaang.win`; `*.mytharmy.pages.dev` is protected by the separate Access application "mytharmy - Cloudflare Pages" (the Pages preview protection). Checked 2026-12-17: `dev-mytharmy.kruchaang.win`, `dev.mytharmy.pages.dev` and a deployment address all answer 302 to `kruchaang.cloudflareaccess.com`.

## Hosted and standalone start

`AppBootstrap` drives `MythArmyAppView` (`Content/MythArmyApp.prefab`) through `AppSessionController` over `SdkHostLink` (`HostBridge`) and `PlayerSession`:

- **States:** `Splash` → `WaitingForHost` (up to 5 s of real time on `#host=chang&v=1`; `http://localhost:8001` is added to `ExtraHostOrigins` only on `localhost`) → `Loading` → `Run` (or `LoadFailed` with Retry), or `NoHost` (5 s without a host launch) / `Login` (no host marker).
- **Hosted:** `Bridge` or `Navigate` launches go straight to `Loading` → `Run` using the host token, environment, URLs, UI language (`LanguageMap`), `IGameAudio.Muted`, and `IsGuest`. If the backend rejects the host token with `401` twice, `PlayerSession` switches to `NeedsSignIn` and `AppSessionController` falls back to `Login`. In `Navigate` mode, `TokenExpiring` stores and flushes the save and progress (waiting at most 1.5 s) and calls `ReturnForNewToken()`.
- **Standalone:** a cached Unity Authentication session restores straight to `Loading` → `Run`. Otherwise `Login` / `NoHost` offer **Continue with Google** (popup via `google-auth/index.html`) and **Play as guest** (kept in the browser). In `CampView`, standalone players get a footer button: **Continue with Google** for a guest (linking in-place or reloading an existing Google account without merging guest data) and **Sign out** for a signed-in account (flushing before sign-out and returning to `Login`). The footer is hidden when hosted or in local preview.
- **Dev-only parts:** on dev hosts (`AppFlow.IsDev`: `dev-*`, `localhost`, `127.0.0.1`), `NoHost` and `Login` also offer **Preview (dev)** (`LocalGameServices` with `LocalSave` in `PlayerPrefs` and `QuestionPanelView` over `SampleContent.asset`). On `env == "dev"`, `DevProbe` reads `GetMeAsync` and `GetProgressAsync("Thai")` through `PlayerSession.Backend` (and calls `RequestTokenAsync` once in bridge mode) to show the bottom-left debug label (`player ... · env dev · words ... · refresh ... · content ... · heap ... MB`, never printing tokens). Production hides the debug label and runs no probe.
- **Owner project links:** `ProjectSettings/ProjectSettings.asset` links to Chang's Unity Cloud project (`cloudProjectId: af9f5c41-645b-4a4c-9513-cefdb2d2b5a5`, `organizationId: demozbox`) so standalone and hosted player IDs match. Google OAuth client `"KruChaang Web"` (`461225971806-k8i5gv2rl3nn4f4nq9imqgem09j8nn5k.apps.googleusercontent.com`) authorizes JavaScript origins `https://dev-mytharmy.kruchaang.win` and `https://mytharmy.kruchaang.win` and redirect URIs `https://dev-mytharmy.kruchaang.win/google-auth/` and `https://mytharmy.kruchaang.win/google-auth/`.

## Questions and shared progress

`SdkGameServices` uses `ContentQuestionSource` over `PlayerSession.Content` to fetch R2 `manifest.json` and `<contentVersion>/base.json` and stream word `.mp3` clips through `ContentClient.LoadSoundAsync`. When content fails to load, rows stay locked with `MythArmy.Locked.NoContent` and tapping Answer retries the fetch. `ProgressStore` loads Thai progress logs at start, updates marks and answer history with SDK `LearningRules` (including misplaced words in sentence questions), and posts only changed keys through `BackendClient.PostChangedLogsAsync` (one post in flight, failed posts kept and retried on the next answer or flush).

## Saves and paywall

`BackendSaveStore` loads `mytharmy` (`GET /v1/me/games/mytharmy/save`), debounces writes to at most every 10 s while dirty, flushes immediately on Start over, rank upgrades, pause, sign-in, sign-out and exit, and resolves `409` revision conflicts by `MythArmySave.MergeRank` (reloading when the remote save ranks higher, or writing over the remote revision when local ranks higher or equal). `BackendEntitlements` reads `mytharmy.full` at start and after purchases: bridge-hosted signed-in players can purchase, bridge-hosted guests flush and request host sign-in, and navigate/standalone sessions show disabled `Coming soon`.

## Spike

Verified live on 2026-12-27 with `https://dev-mytharmy.kruchaang.win/#host=chang&v=1` hosted inside `https://dev.kruchaang.win/`:

- **Desktop Chrome / Orca Chromium (`481×767`, iframe):** opened with no Cloudflare Access block or ready timeout; debug label matched Chang's `PlayerId` (`QtXTI6akvjTV24a2hnXxTfpiXHGN`), `env dev`, `words 0`, `refresh ok`, `content 0d2ffd44d72c`; header `Back` closed the iframe and returned to Chang's Games tab with 0 console errors and no logged tokens.
- **Galaxy S10e (`SM-G970F`, Android 12 Chrome, `360×650`, iframe):** cold `ready` in 4.6 s and `auth.token` in 8.0 s; debug label matched Chang's `PlayerId` (`mccsTGqK8dWIvubE4YgTlCKNhhV9`), `env dev`, `words 0`, `refresh ok`; header `Back` returned cleanly to Chang's Games tab; Chrome active PSS went `894 → 1,135 MB` (`+241 MB`) with Myth Army WASM heap at `64.0 MB`.

## Memory

`MythArmyMemory` reads the WebAssembly heap size (`HEAPU8.length`, through `Runtime/Game/App/Plugins/WebGL/MythArmyMemory.jslib`); `AppBootstrap` logs `MYTHARMY heap <n> MB` to the browser console every 10 s on a dev host, as `AppFlow.IsDev` decides it (the hostname starts with `dev-`, or is `localhost` or `127.0.0.1`). The local services' dev toggle `FillCaps` (page address `?fillcaps`, honored on dev hosts only) tops the battle up to the body caps (1,500 units, 1,500 enemies, base hp very large), like `StressScene`.

Desktop Chrome 158 (headless, this Mac), site build with 32 MB initial memory, `?fillcaps`, 150 s: heap 46.1 MB after load, 55.4 MB from the first minute on and unchanged to the end (15 readings), no out-of-memory error. Following W13: `initialMemorySize` 64 MB (55.4 rounded up to 16), `maximumMemorySize` 128 MB (twice 64, rounded up to 64); geometric growth is kept. Rebuilt with those sizes: the heap reads 64.0 MB from the start (no growth needed) and stays there for 150 s at full caps, no out-of-memory error. Rebuilt from HEAD on 2026-12-17 and run again in headless Chrome 159 over local HTTPS with `?fillcaps` for 150 s: 15 readings, all `64.0 MB`, no out-of-memory error or alert, so the sizes stay. On 2026-12-19 the same build ran on a Galaxy S10e (`SM-G970F`, Android Chrome 159.0.8154.107, `http://localhost:8787/?fillcaps` via `adb reverse`) for 145+ s at full caps: 18 readings (3 startup + 15 live over 141.7 s), all `64.0 MB`, 0 console errors and no out-of-memory error, so 64/128 MB hold on Android as well. On the full SDK v1 build (`5d29a69f`, 2026-12-27) with Unity Gaming Services and the published R2 Thai content base (`0d2ffd44d72c`), the WASM heap starts at `64.0 MB` and grows geometrically to `76.8 MB` steady (within the `128 MB` maximum, 0 errors); Chang's iPhone spike gate (Chang 5.3) can still revise these.
