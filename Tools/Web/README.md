# Web site tools

Scripts for the Myth Army WebGL site (Cloudflare Pages project `mytharmy`). Details and the reasons behind each header are in `Docs/web.md`.

- `check-build.sh <folder> [--with-login]` checks a build folder: `index.html` and `_headers` present, `_headers` with the referrer, `frame-ancestors` and Brotli lines, `Build/` with only hashed Brotli framework, wasm and data files plus the hashed loader, no `.unityweb` or uncompressed `.wasm`/`.data`; `--with-login` also requires `google-auth/index.html`. One line per problem, exit 1 on any.
- `deploy.sh <dev|main> [folder] [--dry-run]` runs `check-build.sh --with-login`, then `npx wrangler pages deploy <folder> --project-name mytharmy --branch <dev|main> --commit-hash <HEAD sha>`. The default folder is `Builds/WebGL/MythArmy`. `--dry-run` prints the command instead of running it. A deploy to `main` is the owner's step.
- `host-test/index.html` is a local host harness for protocol 1: serve the built game on `http://localhost:8000` (with Brotli headers) and run `python3 -m http.server 8001 -d Tools/Web/host-test`, then open `http://localhost:8001/`. It iframes `http://localhost:8000/#host=chang&v=1`, answers `ready` with a `launch` message holding an unsigned fake JWT and dev URLs, answers `auth.refresh`, provides `Pause`, `Resume` and `Back` buttons, and logs received message types only (never tokens).

Build the folder first: Unity menu `MythArmy/Build/WebGL Site`, or `Unity -batchmode -projectPath <project> -executeMethod MythArmy.Web.WebSiteBuild.BuildFromCommandLine -quit -logFile <log>` (no `-nographics`).
