# Web site

Myth Army is a Unity WebGL release build served by its own Cloudflare Pages project, `mytharmy`: branch `dev` is `https://dev-mytharmy.kruchaang.win` (behind Cloudflare Access), branch `main` is `https://mytharmy.kruchaang.win` (public). One build serves both addresses; the environment comes from the page address or the host's launch message, not from the build.

## Site layout

The build folder is `Builds/WebGL/MythArmy` (git-ignored):

- `index.html` the page: full-viewport canvas, an HTML splash with the game icon and a progress bar, the Unity loader; no Service Worker.
- `_headers` Cloudflare Pages headers (below).
- `TemplateData/icon.png` the game icon at 192 px.
- `Build/` the loader (`<hash>.loader.js`) and the Brotli files `<hash>.framework.js.br`, `<hash>.wasm.br`, `<hash>.data.br`. Names are content hashes, so unchanged files stay in the browser cache across deploys.

## Template

`Assets/WebGLTemplates/MythArmy/` holds `index.html`, `_headers` and `TemplateData/icon.png`; `ProjectSettings/ProjectSettings.asset` selects it with `webGLTemplate: PROJECT:MythArmy`. The page has `<meta name="referrer" content="no-referrer">`.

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

or the menu **MythArmy/Build/WebGL Site**. It builds `Assets/Web/Main.unity` (the only scene in the build settings; `AppBootstrap` starts the game on the local services for now), Brotli, no decompression fallback, hashed names, release, into `Builds/WebGL/MythArmy` (cleaned first). The scene is created by **MythArmy/Create Web Scene**.

## Check

```
bash Tools/Web/check-build.sh Builds/WebGL/MythArmy
```

Requires `index.html`, `_headers` with the referrer, `frame-ancestors` and Brotli lines, and `Build/` with only hashed Brotli files plus the loader (no `.unityweb`, no uncompressed `.wasm`/`.data`). `--with-login` also requires `google-auth/index.html` (added in section 8). One line per problem, exit 1 on any.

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

runs the check, then `npx wrangler pages deploy <folder> --project-name mytharmy --branch dev --commit-hash <HEAD sha>`; `--dry-run` prints the command instead. A folder that fails the check stops the script before wrangler. `WRANGLER_VERSION=4.40.0 bash Tools/Web/deploy.sh dev` runs `npx wrangler@4.40.0` instead of the latest wrangler, for a Node that the latest one does not start on (see Serve locally); wrangler must already be logged in (`npx wrangler whoami`), the script never logs in. The 2026-12-17 deploy printed `Deployment complete`, the alias `https://dev.mytharmy.pages.dev` and `https://e541382f.mytharmy.pages.dev`; `curl -s -o /dev/null -w '%{redirect_url}\n' https://dev-mytharmy.kruchaang.win/` prints a `kruchaang.cloudflareaccess.com` login address. Deploying to production is Roman's step, always the same checked folder that ran on `dev`:

```bash
bash Tools/Web/deploy.sh main
```

## Access hostnames

Every Pages deployment also gets `<hash>.mytharmy.pages.dev` and the alias `dev.mytharmy.pages.dev`, which Cloudflare Access does not cover by default. The Access application "KruChaang dev & staging" covers `dev.mytharmy.pages.dev` and `dev-mytharmy.kruchaang.win`; `*.mytharmy.pages.dev` is protected by the separate Access application "mytharmy - Cloudflare Pages" (the Pages preview protection). Checked 2026-12-17: `dev-mytharmy.kruchaang.win`, `dev.mytharmy.pages.dev` and a deployment address all answer 302 to `kruchaang.cloudflareaccess.com`.

## Start-up

`AppBootstrap` drives `MythArmyAppView` (`Content/MythArmyApp.prefab`) through `AppFlow` over `SdkHostLink` (`HostBridge`):

- `Splash` → `WaitingForHost` when the page fragment has `#host=chang&v=1` (`HostMode.Unknown`), waiting up to 5 s of real time for a valid `launch` message from an allowed host origin (`http://localhost:8001` is added to `ExtraHostOrigins` only when the page hostname is `localhost`).
- If a valid `launch` arrives within 5 s, `AppFlow` enters `Loading` → `Run`, skips the login panel, sets `IsHosted = true` (showing the header Back button), applies UI language through `LanguageMap`, sets `IGameAudio.Muted`, and on `env == "dev"` runs `DevProbe` (`GetMeAsync`, `GetProgressAsync("Thai")`, `RequestTokenAsync`) to populate the bottom-left debug label (`player ... · env dev · words ... · refresh ... · heap ... MB`, never printing tokens). Production hides the debug label and runs no probe.
- If 5 s pass without a host launch, `AppFlow` enters `NoHost`. Without the `#host=chang&v=1` fragment, `AppFlow` enters `Login` immediately.
- On dev hosts (`AppFlow.IsDev`: `dev-*`, `localhost`, `127.0.0.1`), `NoHost` and `Login` offer **Preview (dev)** (`AppFlow.StartPreview()`), which starts `MythArmyGame` on `LocalGameServices` (`LocalSave` in `PlayerPrefs` and the game's own `QuestionPanelView` over `LocalQuestionContent` / `SampleContent.asset`). Production hosts never offer Preview.

## Memory

`MythArmyMemory` reads the WebAssembly heap size (`HEAPU8.length`, through `Runtime/Game/App/Plugins/WebGL/MythArmyMemory.jslib`); `AppBootstrap` logs `MYTHARMY heap <n> MB` to the browser console every 10 s on a dev host, as `AppFlow.IsDev` decides it (the hostname starts with `dev-`, or is `localhost` or `127.0.0.1`). The local services' dev toggle `FillCaps` (page address `?fillcaps`, honored on dev hosts only) tops the battle up to the body caps (1,500 units, 1,500 enemies, base hp very large), like `StressScene`.

Desktop Chrome 158 (headless, this Mac), site build with 32 MB initial memory, `?fillcaps`, 150 s: heap 46.1 MB after load, 55.4 MB from the first minute on and unchanged to the end (15 readings), no out-of-memory error. Following W13: `initialMemorySize` 64 MB (55.4 rounded up to 16), `maximumMemorySize` 128 MB (twice 64, rounded up to 64); geometric growth is kept. Rebuilt with those sizes: the heap reads 64.0 MB from the start (no growth needed) and stays there for 150 s at full caps, no out-of-memory error. Rebuilt from HEAD on 2026-12-17 and run again in headless Chrome 159 over local HTTPS with `?fillcaps` for 150 s: 15 readings, all `64.0 MB`, no out-of-memory error or alert, so the sizes stay. On 2026-12-19 the same build ran on a Galaxy S10e (`SM-G970F`, Android Chrome 159.0.8154.107, `http://localhost:8787/?fillcaps` via `adb reverse`) for 145+ s at full caps: 18 readings (3 startup + 15 live over 141.7 s), all `64.0 MB`, 0 console errors and no out-of-memory error, so 64/128 MB hold on Android as well. The iPhone check after Chang's spike (Chang 5.1) can still revise these.
