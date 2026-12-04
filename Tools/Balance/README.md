# Balance script

`myth_sim.js` is the Node.js port of the battle, run and meta rules from design C5 (target spread, caps, ranks, points). It has no dependencies.

Per-body numbers are the "per body" values of the design table: HP and damage are divided by 10 against the 10x crowd counts, and `minHit` is 0.1. Override any value of the `B` table with a JSON object in the `O` environment variable, for example `O='{"baseHp":300}' node Tools/Balance/myth_sim.js idle`.

Run from the repo root:

| Mode | Command | What it prints |
|---|---|---|
| `idle` | `node Tools/Balance/myth_sim.js idle` | Wave 1 with only the Guard and no answers: result, seconds, peak bodies. Expected: `Cleared`, about 30 s, about 280 bodies. |
| `runs` | `node Tools/Balance/myth_sim.js runs [policies] [accuracy] [runs]` | Consecutive free runs with ranks bought between them. `policies` is a comma list of `spreader`, `climber`, `wordsOnly` (default all three), `accuracy` the share of right answers (default 0.8), `runs` the number of runs per policy (default 4). One line per run: waves reached, minutes, answers, levels, points, peak bodies. |
| `wall` | `node Tools/Balance/myth_sim.js wall '<levels>' '<ranks>' <fromWave> <toWave>` | Fixed army (8 levels, 8 ranks as JSON arrays) against waves `fromWave` to `toWave`, uncapped: result, time, base HP left, units, enemies, peak. |
| `paid` | `node Tools/Balance/myth_sim.js paid [maxWave]` | One uncapped run with the spreader policy (default up to wave 45): waves, minutes, levels, points, peak bodies. |

Example: `node Tools/Balance/myth_sim.js runs spreader 0.8 3`.
