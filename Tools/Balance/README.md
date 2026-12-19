# Balance script

`myth_sim.js` is the Node.js port of the battle, run and meta rules from design C5 (target spread, caps, ranks, points). It has no dependencies.

Per-body numbers: the script uses the design table's HP, damage, armor, regen, poison and MinHit divided by 10 on both sides, which gives the same battle. Override any value of the `B` table with a JSON object in the `O` environment variable, for example `O='{"baseHp":300}' node Tools/Balance/myth_sim.js idle`.

Run from the repo root:

| Mode | Command | What it prints |
|---|---|---|
| `idle` | `node Tools/Balance/myth_sim.js idle` | Wave 1 with only the Guard and no answers: result, seconds, peak bodies. Expected: `Cleared`, about 37 s, about 210 bodies. |
| `runs` | `node Tools/Balance/myth_sim.js runs [policies] [accuracy] [runs]` | Consecutive free runs with ranks bought between them. `policies` is a comma list of `spreader`, `climber`, `wordsOnly` (default all three), `accuracy` the share of right answers (default 0.8), `runs` the number of runs per policy (default 4). One line per run: waves reached, minutes, answers, levels, points, peak bodies. |
| `wall` | `node Tools/Balance/myth_sim.js wall '<levels>' '<ranks>' <fromWave> <toWave>` | Fixed army (8 levels, 8 ranks as JSON arrays) against waves `fromWave` to `toWave`, uncapped: result, time, enemies left (still to come plus alive), units, enemies, peak. |
| `paid` | `node Tools/Balance/myth_sim.js paid [maxWave]` | One uncapped run with the spreader policy (default up to wave 45): waves, minutes, levels, points, peak bodies. |

Example: `node Tools/Balance/myth_sim.js runs spreader 0.8 3`.

Check of the defaults against design C5: `node Tools/Balance/myth_sim.js runs spreader 0.8 2` must print run 1 = waves 34, 247 points and run 2 = waves 37, 274 points. The numbers are the defaults of `MythArmyConfig` (wave `BaseCount 170`, `CountPerWave 80`, `HpGrowth 0.14`, Guard damage 4 = 0.4 here); `Docs/balance.md` has the measured tables and the C# harness that checks waves 1-15 on the real battle code.
