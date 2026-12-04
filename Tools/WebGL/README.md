# Local WebGL server

Serves a local WebGL build (built with **MythArmy → Build WebGL Stress** / **Build WebGL Dev**, compression off) on the LAN, so a phone on the same Wi-Fi can open it.

```bash
node Tools/WebGL/serve.js Builds/WebGL-Stress 8765
```

Open `http://<this Mac's LAN IP>:8765/` on the phone. Files outside the build folder are refused.
