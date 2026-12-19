# Balance

How the numbers of Myth Army are built, what the defaults are, and what two simulators say about them. The rules live in `design.md` of the change `myth-army-mvp` (C5 stats and waves, C6 run and permanent progress, C7 paywall); this page is the measured side.

Two tools measure the same rules:

- The C# harness `Packages/com.kruchaang.mytharmy/Tests/Editor/Core/BalanceHarness.cs` runs the real `BattleWorld` headless with a simulated player. It is the authority for waves 1-15 (the result is what the game does).
- `Tools/Balance/myth_sim.js` is the Node port of the rules. It is fast and covers whole runs, ranks and the paid player, but it is a separate implementation: at a knife edge (a wave the army wins or loses by a few base HP) the two can disagree by one wave. Every number below says which tool it comes from.

## Formulas

Unit of level l (0 = locked), `stars = floor(l / StarEvery)`, permanent rank r (design C5):

- `rate = min(BaseRate x (1 + RateGrowth x (l - 1)), MaxRate)` units per second; only the level changes the rate.
- `damage = Damage x (1 + StarDamageGrowth x stars) x RankMultiplier^r`, `hp = Hp x (1 + StarHpGrowth x stars) x RankMultiplier^r`; units already on the road keep the stats they spawned with.

Enemy of wave n:

- `hp = Hp x (1 + HpGrowth)^(n - 1)`, `damage = Damage x (1 + DamageGrowth)^(n - 1)`.
- Horde bodies `BaseCount + CountPerWave x (n - 1)`, entries per second `min(BaseRate + RatePerWave x (n - 1), MaxRate)`, kinds interleaved by weight from their `FromWave`, a Yak last on every `BossEvery`-th wave.

Answers (C3): correct `BaseHp = min(MaxBaseHp, BaseHp + CorrectAnswerHeal)`, wrong `BaseHp -= WrongAnswerDamage` (can end the wave as Fell).

Run and permanent progress (C6):

- Start over gives `floor(PointsWaveFactor x W^PointsWaveExponent + PointsPerLevel x L)`, W the best wave cleared in the run, L the levels gained by answers (level sum - 1).
- Rank r to r + 1 costs `RankBaseCost + RankCostStep x r`, up to `MaxRank`.

Paywall (C7): the sum of the unit levels of a run cannot pass `RunLevelCap` (100) without the product `mytharmy.full`.

## Defaults

Written in `MythArmyConfig.Default...()` and in `Content/MythArmyConfig.asset` (kept equal by `ConfigAssetTests`).

| Group | Values |
|---|---|
| Battle | `LaneLength 100`, `BaseHp 200`, `WrongAnswerDamage 20`, `CorrectAnswerHeal 10`, `MinHit 1`, `TargetSpread 16`, `MaxUnits 1500`, `MaxUnitsPerKind 400`, `MaxEnemies 1500`, `MaxProjectiles 600`, `MaxPuffs 300`, `FixedStep 1/32`, `MaxStepsPerFrame 8`, `StarEvery 10`, `StarDamageGrowth 0.5`, `StarHpGrowth 0.5`, `RateGrowth 0.10`, `UnlockLevel 3`, `WaveBannerSeconds 1.5` |
| Waves | `BaseCount 170`, `CountPerWave 80`, `BaseRate 8`, `RatePerWave 0.6`, `MaxRate 30`, `HpGrowth 0.14`, `DamageGrowth 0.08`, `BossEvery 5` |
| Meta | `RunLevelCap 100`, `PointsWaveFactor 1`, `PointsWaveExponent 1.5`, `PointsPerLevel 0.5`, `RankBaseCost 10`, `RankCostStep 5`, `MaxRank 20`, `RankMultiplier 1.25` |

| Tier | Unit | Max rate /s | Damage | HP | Interval s | Range | Special |
|---|---|---|---|---|---|---|---|
| 1 | Guard | 20 | 4 | 40 | 1.0 | 2 | melee tank |
| 2 | Archer | 20 | 7 | 16 | 1.0 | 18 | |
| 3 | Twin Blades | 20 | 6 | 40 | 0.5 | 2 | melee |
| 4 | Spear Thrower | 15 | 18 | 24 | 1.2 | 14 | pierce 2 |
| 5 | Net Caster | 15 | 10 | 26 | 1.5 | 12 | splash 1.5, slow |
| 6 | Blowgun Hunter | 15 | 5 | 24 | 1.2 | 16 | poison 12 dps / 4 s |
| 7 | War Drummer | 10 | 0 | 80 | 1.0 | 15 | aura +40 % |
| 8 | Rocketeer | 10 | 32 | 26 | 2.5 | 22 | splash 2 |

All units: base rate 4 /s, speed 8 (Twin Blades 10, Drummer 8). Enemies: Will-o'-wisp (wave 1, weight 1.0, HP 12, damage 2, groups of 3), Krasue (wave 3, 0.6, 20, 3, fast), Phi Pop (wave 5, 0.4, 45, 4, regen 4/s), Pret (wave 8, 0.25, 120, 6, base damage 3), Yak (boss, 4000, 20, armor 4, area hit).

### What changed in task 18.3

The measurement showed three misfits of the first numbers (`BaseCount 240`, `CountPerWave 40`, `HpGrowth 0.15`, Guard damage 5):

1. Wave 1 was cleared by the Guard alone with 1 of 200 base HP left, a coin flip for the "wave 1 needs no answer" promise.
2. Wave 3 was cleared by the Guard alone at level 1, so the third wave needed no answer at all.
3. Waves 2 and 3 sat on the knife edge between clear and fell, so the result flipped with every small change.

The tuned set moves the start down and the slope up: `BaseCount 240 -> 170`, `CountPerWave 40 -> 80`, `HpGrowth 0.15 -> 0.14` (so the late waves stay where design C5 had them) and Guard damage `5 -> 4` (the Guard alone is just short of wave 2). Near this set the result holds for `BaseCount` 160-170, `CountPerWave` 80-84, `HpGrowth` 0.135-0.145 and Guard damage 3.8-4.2 (waves 2 and up fall to the Guard alone, every wave is clearable by the lean player); one step further (`BaseCount 180` or `CountPerWave 76`) lets the Guard alone clear wave 2 again, so the set sits at the edge on that side and should be re-checked with the harness after any change of the Guard, the wisp or the wave numbers. Run figures moved by less than a wave (below).

## Waves 1-15 (C# harness)

Run: `MYTHARMY_BALANCE_OUT=<file> Unity -batchmode -projectPath <project> -runTests -testPlatform EditMode -testFilter MythArmy.Core.Tests.BalanceHarness` (no `-quit`, no `-nographics`). The test prints the three tables below and asserts the targets: wave 1 is cleared by the Guard alone with at least 20 % base HP left, every later wave up to 15 needs at least 1 and at most 40 correct answers, and the simulated player clears waves 1-15.

The simulated player is the one of `myth_sim.js`: answering continuously, 5, 6, 6, 9, 11, 12, 14, 16 s per question by tier, 1 s less after a correct answer (the next question comes at once), every 5th answer wrong, the "spreader" policy (the easiest free row first, tier N available when tier N-1 is at level 3). A fell wave is retried (levels kept), at most 6 times.

**Guard at level 1 alone, no answers**

| Wave | Result | Time s | Base HP left | Enemies left |
|---|---|---|---|---|
| 1 | Cleared | 42 | 77 | 0 |
| 2 | Fell | 25 | 0 | 34 |
| 3 | Fell | 37 | 0 | 63 |
| 4 | Fell | 30 | 0 | 186 |
| 5 | Fell | 29 | 0 | 264 |
| 6 | Fell | 28 | 0 | 349 |
| 7 | Fell | 26 | 0 | 423 |
| 8 | Fell | 26 | 0 | 518 |
| 9 | Fell | 25 | 0 | 604 |
| 10 | Fell | 25 | 0 | 689 |
| 11 | Fell | 25 | 0 | 767 |
| 12 | Fell | 24 | 0 | 849 |
| 13 | Fell | 24 | 0 | 930 |
| 14 | Fell | 23 | 0 | 1010 |
| 15 | Fell | 23 | 0 | 1091 |

**Answers needed per wave.** "Army needed" is the number of correct answers (given in spreader order, no time cost) an army must already have to clear the wave without any further answer. "Extra with kept levels" is how many more correct answers the lean player needs while the wave runs, starting from the levels it kept from the earlier waves (0 = the earlier answers already carry the wave).

| Wave | Army needed | Extra with kept levels | Time s (lean) | Total correct so far | Levels after (tiers 1-8) |
|---|---|---|---|---|---|
| 1 | 0 | 0 | 42 | 0 | 1,0,0,0,0,0,0,0 |
| 2 | 3 | 3 | 31 | 3 | 3,1,0,0,0,0,0,0 |
| 3 | 3 | 0 | 24 | 3 | 3,1,0,0,0,0,0,0 |
| 4 | 3 | 0 | 27 | 3 | 3,1,0,0,0,0,0,0 |
| 5 | 3 | 0 | 51 | 3 | 3,1,0,0,0,0,0,0 |
| 6 | 3 | 0 | 57 | 3 | 3,1,0,0,0,0,0,0 |
| 7 | 4 | 1 | 55 | 4 | 3,2,0,0,0,0,0,0 |
| 8 | 6 | 2 | 85 | 6 | 3,3,1,0,0,0,0,0 |
| 9 | 6 | 0 | 110 | 6 | 3,3,1,0,0,0,0,0 |
| 10 | 9 | 3 | 68 | 9 | 3,3,3,1,0,0,0,0 |
| 11 | 9 | 0 | 42 | 9 | 3,3,3,1,0,0,0,0 |
| 12 | 9 | 0 | 44 | 9 | 3,3,3,1,0,0,0,0 |
| 13 | 9 | 0 | 49 | 9 | 3,3,3,1,0,0,0,0 |
| 14 | 9 | 0 | 71 | 9 | 3,3,3,1,0,0,0,0 |
| 15 | 12 | 3 | 100 | 12 | 3,3,3,3,1,0,0,0 |

Reading: wave 1 needs no answer; wave 2 is the first gate (the Guard to level 3, three answers); waves 3-6 are carried by that army; from wave 7 on a few new answers (1-3) open every second or third wave. By wave 15 the player has given 12 correct answers in the whole run, which is the "a few correct answers for each later wave" of the task, counted as total need (the "Army needed" column grows from 3 to 12 and never stops at 0).

**Continuous player** (answers all the time; 80 % right; the pace of the simulator)

| Wave | Horde bodies | Result | Time s | Tries | Answers | Correct | Level sum after |
|---|---|---|---|---|---|---|---|
| 1 | 170 | Cleared | 28 | 1 | 5 | 4 | 5 |
| 2 | 250 | Cleared | 19 | 1 | 3 | 3 | 8 |
| 3 | 330 | Cleared | 20 | 1 | 2 | 1 | 9 |
| 4 | 410 | Cleared | 22 | 1 | 2 | 2 | 11 |
| 5 | 490 | Cleared | 29 | 1 | 3 | 2 | 13 |
| 6 | 570 | Cleared | 26 | 1 | 2 | 2 | 15 |
| 7 | 650 | Cleared | 28 | 1 | 2 | 2 | 17 |
| 8 | 730 | Cleared | 32 | 1 | 2 | 1 | 18 |
| 9 | 810 | Cleared | 34 | 1 | 2 | 2 | 20 |
| 10 | 890 | Cleared | 42 | 1 | 2 | 1 | 21 |
| 11 | 970 | Cleared | 37 | 1 | 2 | 2 | 23 |
| 12 | 1050 | Cleared | 38 | 1 | 3 | 2 | 25 |
| 13 | 1130 | Cleared | 39 | 1 | 5 | 4 | 29 |
| 14 | 1210 | Cleared | 41 | 1 | 3 | 3 | 32 |
| 15 | 1290 | Cleared | 47 | 1 | 6 | 5 | 37 |

A player who answers all the time clears waves 1-15 at the first try in 19-47 s each, 1-5 correct answers per wave.

### Optional sweep

`SweepsTheOverridesOfTheSweepFile` (ignored unless `MYTHARMY_BALANCE_SWEEP=<file>` is set) reads one line per candidate, for example `BaseCount=170,CountPerWave=80,HpGrowth=0.14,GuardDamage=4`, and writes the Guard-alone results of waves 1-6, the army needed for waves 1-15 and the lean player's extra answers to `<file>.out`. Keys: `BaseHp`, `WrongAnswerDamage`, `CorrectAnswerHeal`, `BaseCount`, `CountPerWave`, `BaseRate`, `RatePerWave`, `HpGrowth`, `DamageGrowth`, `GuardHp`, `GuardDamage`, `ArcherDamage`. It is how the tuned set above was found.

## Whole runs (`myth_sim.js`)

`myth_sim.js` carries the same numbers as the defaults (`baseCount 170`, `countPerWave 80`, `hpG 0.14`, Guard damage `0.4` = 4 / 10). All commands from the repo root, 80 % right answers.

**Idle** (`node Tools/Balance/myth_sim.js idle`): wave 1 with only the Guard and no answer: `Cleared`, 37 s, peak 208 bodies (C# harness: 42 s, 77 base HP left).

**Cross-check of waves 1-15** (`wall` mode, no answers): with the Guard at level 1 alone the script clears waves 1 and 2 and falls from wave 3 (C#: clears wave 1, falls from wave 2: the knife-edge disagreement named above). With the army 3,3,3,1,0,0,0,0 it clears waves 2-14 and falls at wave 15 (`wall '[3,3,3,1,0,0,0,0]' '[0,0,0,0,0,0,0,0]' 2 15`), the same wall as the C# lean player (12 correct answers needed at wave 15).

**Runs** (`runs spreader,climber,wordsOnly 0.8 4`; later runs spend all points on the cheapest ranks):

| Policy | Run | Waves | Minutes | Cap reached | Points | Peak bodies |
|---|---|---|---|---|---|---|
| spreader | 1 | 34 | 25.8 | wave 31, 21.4 min | 247 | 2168 |
| spreader | 2 | 37 | 28.2 | wave 32, 21.7 min | 274 | 2339 |
| spreader | 3 | 39 | 30.3 | wave 32, 21.6 min | 293 | 2331 |
| spreader | 4 | 42 | 33.4 | wave 32, 21.5 min | 321 | 2360 |
| climber (hardest free row only) | 1 | 39 | 34.3 | wave 40, 34.3 min | 293 | 1945 |
| climber | 2 | 42 | 35.8 | wave 43, 35.8 min | 321 | 2048 |
| climber | 3 | 45 | 35.8 | wave 45, 34.6 min | 351 | 2014 |
| climber | 4 | 47 | 37.8 | wave 46, 35.4 min | 371 | 2035 |
| wordsOnly (tiers 1-3 only) | 1 | 25 | 27.4 | wave 19, 11.2 min | 174 | 1763 |
| wordsOnly | 2 | 29 | 22.2 | wave 20, 11.6 min | 205 | 2026 |
| wordsOnly | 3 | 33 | 26.1 | wave 20, 11.4 min | 239 | 2056 |
| wordsOnly | 4 | 36 | 29.5 | wave 20, 11.3 min | 265 | 2107 |

Every run: 123 answers, 99 correct. Spreader runs 5 and 6 (`runs spreader 0.8 6`): waves 44 and 46 (341 and 361 points), ranks 7 on every unit after about 2.5 h of play. At 60 % right the first spreader run reaches the cap after 26.7 min and 148 answers and ends at wave 34 with 247 points.

**Paid** (`node Tools/Balance/myth_sim.js paid 60`, no cap, spreader): wave 44 after 87.4 min and 447 correct answers, levels 56 on every unit, 515 points, ~3,000 bodies at peak (all caps hit).

### Against design C5

| Figure of C5 | Before | Now |
|---|---|---|
| First free run (spreader, 80 %) | wave 33-34, 239 points, cap after ~22 min | wave 34, 247 points, cap after ~21 min, run ends ~26 min |
| Run 2 / 3 / 4 | wave 36 / 38 / 40, 265 points in run 2 | wave 37 / 39 / 42, 274 points in run 2 |
| Words only | wave 26, 182 points | wave 25, 174 points |
| Climber | never reaches the cap, wall at wave 36 | reaches the cap late, at wave 40 after ~34 min |
| Paid | wave 49, 98 min, 502 correct answers | wave 44, 87 min, 447 correct answers |
| Peak bodies, free runs | 1,800-2,200 | 2,200-2,450 |

The free-run figures stay within about a wave and 4 % of points. Two figures moved more and are called out: the climber now reaches the 100-level cap (late, at wave 40), and the paid wall is five waves earlier (wave 44; the paid run is knife-edge sensitive: `HpGrowth 0.135` gives wave 48 and `0.137` wave 42 for the same rules). Peaks of 2,200-2,450 bodies stay inside the 3,000 caps. `Tools/Balance/README.md` lists the check values for the defaults.
