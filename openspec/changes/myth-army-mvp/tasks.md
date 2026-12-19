# Tasks

Paths are from `Packages/com.kruchaang.mytharmy/` unless they start with `Assets/`, `Tools/` or `Docs/`; namespace `MythArmy`. Copied from Chang change `army-quiz-minigame` sections 10-18 and 20.2. Follow design.md for names, numbers and rules; no code comments or XML docs. Unit tiers 1-8: Guard, Archer, Twin Blades, Spear Thrower, Net Caster, Blowgun Hunter, War Drummer, Rocketeer.

EditMode tests: Window > General > Test Runner > EditMode > Run All, or with the Editor closed `/Applications/Unity/Hub/Editor/6000.3.12f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath <project path> -runTests -testPlatform EditMode -testResults <scratchpad>/editmode.xml -logFile -` (never `-nographics`).

## 10. MythArmy — repo setup

- [x] 10.1 In the MythArmy project: portrait reference resolution 1080×2160, WebGL/Android/iOS targets added, IL2CPP, color space and quality as in Chang; `Packages/manifest.json` with the SDK git URL `https://github.com/DeMoZ/ChangGamesSdk.git#v0.1.0`, `com.unity.ugui`, `com.unity.test-framework`, `com.unity.addressables`; verify it compiles
- [x] 10.2 Create the embedded package `Packages/com.kruchaang.mytharmy/` (`package.json` `0.1.0`, Unity `6000.3`, dependency `com.kruchaang.games.sdk` `0.1.0`) with `Runtime/Core/MythArmy.Core.asmdef` (no references), `Runtime/Game/MythArmy.Game.asmdef` (Core, SDK), `Editor/MythArmy.Editor.asmdef`, `Tests/Editor/MythArmy.Core.Tests.asmdef` and `MythArmy.Game.Tests.asmdef` (Game, SDK, SDK Testing, NUnit), and `"testables"` for the package in the project manifest; one trivial test per test assembly; verify the Test Runner passes them, then delete them when real tests land
- [x] 10.3 Copy the balance script to `Tools/Balance/myth_sim.js` (from `openspec/changes/army-quiz-minigame/tools/myth_sim.js` in Chang, the version that produced design C5) with a short `Tools/Balance/README.md` (how to run each mode); verify `node Tools/Balance/myth_sim.js idle` prints wave 1 cleared in ~30 s
- [x] 10.4 Add `Docs/README.md` (what the repo is, how it runs standalone, how Chang consumes it, tags) and `Docs/architecture.md` (assemblies, ECS world and systems, renderer, run/meta, SDK use); verify the pages read correctly

## 11. MythArmy — settings, stats, horde, map

- [x] 11.1 Add `Runtime/Core/Settings.cs` with `[Serializable]` `BattleSettings`, `UnitSettings`, `EnemySettings`, `WaveSettings`, `MetaSettings`, `MapSettings` (`Vector2[] Points`) and `AttackProfile` (pierce, splash radius, max targets, slow, poison, aura) holding every field of design C3, C5–C7 as public fields (0 = no effect); verify it compiles
- [x] 11.2 Add `Runtime/Game/MythArmyConfig.cs` (`ScriptableObject`) with static `Default…()` for battle, units, enemies, waves, meta, maps (A, B, C) and the 8 tier `QuestionPreset`s of design C8, used as field initializers; create `Content/MythArmyConfig.asset`; verify the inspector shows 8 units, 5 enemies, 8 presets, 3 maps and the defaults
- [x] 11.3 Add `Runtime/Core/Stats.cs` (unit stats from level and rank, enemy stats from wave, design C5); write `StatsTests`: level 0 → rate 0; level 1 → base values; level 5 rate by formula, damage/HP unchanged; level 10 → 1 star, × 1.5; level 25 → 2 stars, × 2.0; rate stops at `MaxRate`; rank 2 → damage and HP × 1.5625; enemy HP, damage and rate for waves 1 and 4; verify all pass
- [x] 11.4 Add `Runtime/Core/Horde.cs` (`Build(enemies, wave settings, wave)`: interleave by weight, groups, boss last every `BossEvery`); write `HordeTests` on the defaults: waves 1–2 only wisps; the body total is `BaseCount + CountPerWave × (n − 1)` (+1 on boss waves); groups never exceed the bodies left; wave 3 has Krasue, wave 8 Pret; waves 5 and 10 end with the Yak, wave 4 has none; same input → same sequence; verify all pass
- [x] 11.5 Add `Runtime/Core/LaneMap.cs` (`PointAt(t)`, `DirectionAt(t)`, t clamped); write `LaneMapTests`: ends, the corner of an equal L, the first segment's direction, the three default maps start at y = 1 and end at (0.5, 0.08); verify all pass

## 12. MythArmy — ECS battle world and systems

Battle tests use small settings built in the test (one unit kind, one enemy kind, round numbers) unless a task says "defaults".

- [x] 12.1 Add `Runtime/Core/BodyStore.cs` (struct-of-arrays sized to a cap, `Add`, swap-`Remove`, `Count`, ids from a shared counter) and `KindTable.cs`; write tests: add up to the cap, `Add` beyond the cap fails, swap-remove keeps every other body's data, ids never repeat; verify all pass
- [x] 12.2 Add `Runtime/Core/BattleWorld.cs` (stores, kind table, `BaseHp`, `Result`, `Wave`, `EnemiesLeft`, `TotalUnitsPerSecond`, event ring buffer, constructor from settings + wave + unit levels + ranks) and `Step(float frameDeltaTime)` with the fixed-step accumulator capped at `MaxStepsPerFrame × FixedStep`; tests: a new world has no bodies, full base HP, `EnemiesLeft` = the horde total; `Step(60f)` advances at most 0.25 s; many small steps equal one large one up to the cap; verify all pass
- [x] 12.3 Add `SpawnSystem` (design C3 step 1); tests: 10 s at 4/s → exactly 40 Guards; locked tiers spawn nothing; `MaxUnits` and `MaxUnitsPerKind` hold and spawning resumes after a death; a wisp group adds 3 bodies at once and never breaks `MaxEnemies`; spawned enemy bodies equal the horde total; verify all pass
- [x] 12.4 Add `OrderSystem` (sorted index arrays by insertion sort) and `EngageSystem`; tests: after random-order spawns the indices are sorted (enemies descending, units ascending); a body out of range is not engaged; a ranged unit (range 18) is engaged with an enemy 15 away while the enemy is not; verify all pass
- [x] 12.5 Add `AttackSystem` for single hits with cooldowns and target spread, and `DamageSystem` (pending damage, simultaneous deaths, `Death` events); tests: one melee unit vs one enemy with known numbers → the expected side dies at the expected step; two bodies that kill each other on the same step both disappear; 20 Guards engaged with 20 wisps in reach hit more than one wisp in one round; the target index is the same for the same ids (deterministic); verify all pass
- [x] 12.6 Add `MoveSystem` (blocking, units leave at 0, enemies reach the base) and `ResultSystem`; tests: a lone enemy reaches the base after `LaneLength / Speed` s (±1 step) and lowers `BaseHp` by its base damage; a unit never passes the front enemy; a ranged unit stops at its range while a melee unit walks to contact; a lone unit disappears at 0; `Fell` at base HP 0 (clamped); `Cleared` when the horde is empty and no enemy lives; nothing changes after a result; verify all pass
- [x] 12.7 Add pierce, area (`SplashRadius`, `MaxTargets`, nearest first) and slow to `AttackSystem`; tests: pierce hits the target and the next one only when in range; an area hits every enemy within the radius of the target up to `MaxTargets`; a slowed enemy covers half the distance per second until the slow ends, a new hit refreshes it; the Yak's area hit damages up to 10 units; verify all pass
- [x] 12.8 Add `EffectSystem` (poison, regeneration, timers) and armor with `MinHit`; tests: a poisoned enemy loses `PoisonDps × PoisonSeconds` (±1 step) with no other hit; a hit of 3 on armor 4 removes `MinHit`; poison on an armored enemy is not reduced; Phi Pop regenerates only while not poisoned and never above max; the stronger poison dps is kept; verify all pass
- [x] 12.9 Add the aura (drummers do not attack); tests: a Guard within 15 of a drummer deals × 1.4, out of range × 1.0; two drummers do not stack; a drummer alone never damages; verify all pass
- [x] 12.10 Add `ApplyAnswer(bool)`, `SetUnit(tier, level, rank)` and the `Attack` / `BossKilled` events; tests: correct heals up to max; wrong damages and at 20 HP gives `Fell` at once; no effect after a result; a new level changes the rate at once and only the next spawns' stats; level 0 → 1 starts spawning; one `Attack` event per ranged attack; `BossKilled` when a Yak dies; verify all pass
- [x] 12.11 Write `DeterminismTests` (two worlds, same inputs, 60 s → equal ids, positions, HP) and `BalanceSmokeTests` on the defaults: wave 1 with only the Guard at level 1 is `Cleared` within 120 s; wave 10 with every unit at level 10 is `Cleared`; wave 10 with only the Guard at level 1 is `Fell`; a world at full caps runs 10 s with no GC allocation after the first step (`GC.GetAllocatedBytesForCurrentThread`); verify all pass (if a smoke test fails, tune the defaults, re-run the balance script and record the change in `Docs/balance.md`)

## 13. MythArmy — run, permanent progress, achievements, save

- [x] 13.1 Add `Runtime/Core/RunState.cs` and `MetaState.cs` (design C6 fields) with `RunRules`: `Upgrade(tier)`, `LevelSum`, `IsCapped(cap, unlocked)`, `PointsFor(run, meta settings)`, `StartOver(run, meta)` (adds points, `LifetimePoints`, `Restarts`, resets the run); write tests: defaults (wave 1, Guard 1, others 0); points for (W 25, L 99) = 174, (W 4, L 6) = 11, (W 0, L 0) = 0; start over resets the run and keeps ranks and points; capped at a sum of 100 unless unlocked; verify all pass
- [x] 13.2 Add `MetaRules`: `RankCost(rank)`, `CanBuy`, `BuyRank(meta, tier)` (max 20); tests: costs 10, 15, 20; buying with too few points fails and changes nothing; rank 20 cannot be bought; a buy lowers points and raises only that tier; verify all pass
- [x] 13.3 Add `Runtime/Core/Achievements.cs` (the 12 ids and points of design C6, `Evaluate(run, meta, event)` returning newly granted ids, each once); tests: each achievement is granted by its trigger exactly once and adds its points; `streak_20` resets on a wrong answer; `full_army` needs all 8 unlocked in the same run; verify all pass
- [x] 13.4 Add `Runtime/Core/MythArmySave.cs` (run + meta, `Version 1`, `ToJson`/`FromJson` with `JsonUtility`, `MergeRank = LifetimePoints × 1000 + LevelSum`, a missing or broken text → a new save); tests: round trip keeps every field; an empty text gives defaults; merge rank grows with lifetime points; verify all pass

## 14. MythArmy — renderer

- [x] 14.1 Add `Runtime/Shaders/MythArmyBatch.shader` (Built-in RP, unlit, one atlas texture, vertex color, alpha blend) and its material in `Content/`; verify it compiles for WebGL, Android and iOS in the shader inspector
- [x] 14.2 Add `Runtime/Game/Rendering/QuadBatch.cs` (preallocated vertex and index arrays for N quads, `Begin`, `Add(position, size, uvRect, color)`, `Upload(Mesh)` via `SetVertexBufferData` with no bounds recalculation); write an EditMode test that 3,600 quads fill and upload without GC allocation after the first frame; verify it passes
- [x] 14.3 Add `Runtime/Game/Rendering/BattleRenderer.cs` (`IBattleRenderer`: render texture sized to the field rect, `CommandBuffer` with clear + 4 `DrawMesh` (grass tile, road tile, atlas decor and bodies, effects); road mesh rebuilt on map change; bodies with map position, sideways offset from the id hash, slow/poison tint, walk bob; y-bucket order; projectiles from `Attack` events (cap 600) and puffs from `Death` events (cap 300)); verify in `DevScene` with a scripted battle that bodies follow the road, ranged units shoot visible projectiles, deaths puff, and the Profiler shows 4 draw calls for the field and no per-frame GC
- [x] 14.4 Add `Assets/Benchmarks/StressScene.unity` with a world forced to full caps and an on-screen frame-time readout (simulation ms, mesh fill ms); verify it runs in the Editor and record the numbers in `Docs/architecture.md`

## 15. MythArmy — game layer

- [x] 15.1 Add `Runtime/Game/RunController.cs` (plain C#: owns the world, the save, row states from `RunRules` + `IQuestionService.GetAvailability`, `OnAnswer` → upgrade, heal/damage, achievements, `Store`; cap → close the session and raise `PaywallRequested` once; `Entitlements.Changed` removes the cap; wave cleared → next wave after the banner; fell → close the session and raise `Fell`; `StartOver`, `BuyRank`, `Flush` rules of design C6–C7); verify it compiles
- [x] 15.2 Write `RunControllerTests` with `FakeGameHost`: a correct fake answer on tier 2 raises its level and heals; a wrong one damages; a locked row's reason follows availability; at a level sum of 99 a correct answer reaches 100, closes the session and requests the paywall once; capped rows open the paywall; granting `mytharmy.full` removes the cap and answers go past 100; `CanPurchase = false` reports "coming soon"; a guest's unlock flushes the slot and calls `RequestSignIn` without a purchase; start over adds the points and resets the run; fell closes an open session; every answer stores the slot; verify all pass
- [x] 15.3 Add the views in `Runtime/Game/Views/`: `RunScreenView` (header, field `RawImage`, base HP bar, Army list, banner), `UnitRowView` (icon, level badge, names, task line, `★ N`, progress bar, units/s, damage, rank pips, Answer / lock / reason), `FellPanelView`, `PaywallPanelView`, `StartOverConfirmView`, `CampView` (ranks with cost and Upgrade, achievements list), `ToastView`; fonts and colors from `IGameTheme`; texts from `IGameLocalization` with English fallbacks; verify it compiles
- [x] 15.4 Add `Runtime/Game/MythArmyGame.cs` (`IMinigame` on the entry prefab: `Launch` builds `RunController` and views, ticks with `Time.unscaledDeltaTime`, `SetPaused` stops ticking, `End` flushes and disposes; Back → `RequestExit`; an Answer button opens `IQuestionService.Open(preset, armyArea)`), `Content/MythArmyEntry.prefab` and `Content/MythArmyDefinition.asset` (id `myth-army`, keys `MythArmy.Title` / `MythArmy.Card.Description` with fallbacks, `Localization` = `Content/Localization/MythArmy.csv`, icon, `EntryAddress` `MythArmy/Entry`, `RequiresPlayedWords` true; the SDK has no `SdkMajor` field); verify it compiles
- [x] 15.5 Add `Assets/Dev/DevScene.unity` + `DevBootstrap.cs` (creates `FakeGameHost` with `FakeLocalization` over `MythArmy.csv`, instantiates the entry prefab, a dev panel to grant/revoke the unlock, toggle `CanPurchase`, toggle guest, pick the language, set availability per preset and reset the save); verify the game plays standalone: answer with the fake panel, units grow, waves advance, the cap shows the paywall, a guest gets Sign in to unlock, the unlock removes the cap, start over gives points, ranks can be bought
- [x] 15.6 Add `Editor/MythArmyLocalizationSettings.cs` + `.asset` (spreadsheet id, sheet name `MythArmy`) and `Editor/LocalizationDownloader.cs` with the menu **MythArmy → Localization → Download Sheet** (downloads the sheet's CSV export into `Content/Localization/MythArmy.csv`, overwrites it, reimports; an error dialog and no change on a failed download); create an empty `MythArmy.csv` with only the header row until the sheet exists; verify the menu downloads the sheet once Roman has created it (20.2) and the file has the `Key,English,Russian,…` header

## 16. MythArmy — art

- [x] 16.1 Write `Docs/art-style.md` (top-down, cartoony, bold outlines, team rims, readable at 16–24 px, no guts, no blood, no splatter, no corpses, death = puff or fading wisp, no religious objects, Thai old-soldier clothes without insignia); verify the page reads correctly
- [x] 16.2 Draw the 8 unit sprites top-down (design C8) as SVG into `Content/Art/Units/` and import at 64 px; verify each reads at 16–24 px in a phone-size Game view and melee and ranged units are told apart by silhouette
- [x] 16.3 Draw the 5 enemies, the school hut, the bamboo-grove gate, the road tiles and props, 5 projectiles (32 px), the puff, a star, rank pips and the game icon into `Content/Art/`; verify each reads at its size and nothing looks bloody
- [x] 16.4 Pack everything into one atlas (`Editor` atlas packer writing `Content/MythArmyAtlas.png` + a rect table asset) used by the renderer; verify the renderer shows every kind with the right sprite

## 17. MythArmy — Penpot screens and prefabs

- [x] 17.1 In the separate Penpot project and file `Myth Army` (owner decision 2026-12-05; Chang's file is connected as a shared library), https://design.penpot.app/?screen=workspace&team-id=19c47d73-0a5d-8067-8008-ba097a5c9b12&file-id=7d5e2cb5-c062-80eb-8009-0c084ab7de34: screens `Myth Army · Run` (header, field placeholder, base HP bar, Army list with 8 rows), `Myth Army · Run — Question` (the host panel over the Army area), `Myth Army · Fell`, `Myth Army · Paywall` (unlock, coming soon, start over, keep fighting, with the button states), `Myth Army · Start over`, `Myth Army · Camp`; components `MythArmy/UnitRow` (Available, Locked, Capped) and `MythArmy/Toast`; unit emblems and the field are placeholders; library colors and fonts only, nothing like the reference game; verified by exported previews and approved by Roman
- [x] 17.2 Build the prefabs of 15.3 by hand to match the previews (portrait, 375 px phone and desktop column), wire them into `MythArmyEntry.prefab`; verify in `DevScene` on 375×667 and a wide window that the field, the HP bar and three rows are visible, the rest scrolls, and nothing overlaps

## 18. MythArmy — checks and release v0.1.0

- [x] 18.1 Play `DevScene` against every scenario of `specs/myth-army/spec.md` that does not need Chang (first entry, wave 1 without answers, texts from the downloaded CSV, mechanics visible, spawn and spread, waves and maps, fell and retry, tiers and availability with the fake table, answering while the battle runs, cap and paywall, guest unlock leads to sign-in, unlock, coming soon, start over points, camp ranks, achievements toasts, save across Play mode restarts, Back); verify every scenario and add a fix task for each failure. Owner decision (2026-12-19): the scripted `DevPlayCheck` (phases 1 and 2, 0 failures) replaces the manual run
- [x] 18.2 Local WebGL build of the MythArmy project with `StressScene` and `DevScene`: on a mid-range phone and a desktop browser record simulation and fill ms at full caps, check no long frames and that hiding the tab for a minute does not fast-forward; tune caps in `MythArmyConfig.asset` if the budget of design C3 is not met; verify and record the numbers in `Docs/architecture.md`
- [x] 18.3 Play waves 1–15 with the defaults and tune `MythArmyConfig.asset` so wave 1 needs no answers and each later wave needs a few correct answers; re-run `Tools/Balance/myth_sim.js` with the final numbers and write `Docs/balance.md` (formulas, defaults, the run results of design C5 updated); verify the EditMode tests still pass
- [x] 18.4 Check that `Content/Localization/MythArmy.csv` is freshly downloaded (20.2); open a PR into `main`, merge (owner), tag `v0.1.0` on `main` (owner); verify the tag is on `main`. The check that `https://github.com/DeMoZ/MythArmy.git?path=Packages/com.kruchaang.mytharmy#v0.1.0` resolves as a package is dropped: Chang no longer loads games as packages (Chang change `web-minigames`, design.md D1 and Part D); Myth Army ships as a Unity WebGL site in the next change `myth-army-web`. Done: PR #2 merged (0e70222), tag `v0.1.0` pushed and verified on `main`
## 20. Localization

- [x] 20.2 MythArmy (repo MythArmy, its own `MythArmy` sheet, before 18.4): Roman creates the sheet `MythArmy` with the columns of Chang's sheets (`Key,English,Russian,German,…` in the same order), shared "anyone with the link can view", and gives the spreadsheet id for `MythArmyLocalizationSettings.asset` (15.6); give Roman these rows (Key, English, Russian; other columns empty); none of them goes to Chang's sheets; after Roman adds them, run **MythArmy → Localization → Download Sheet** and commit `Content/Localization/MythArmy.csv` (never edited by hand); verify `DevScene` shows the English fallbacks before the download and the Russian texts after it with Russian picked (the check inside Chang moves to change `myth-army-web`, since Chang no longer loads the package — Chang `web-minigames` D1):
  - `MythArmy.Title` — Myth Army — Армия мифов
  - `MythArmy.Card.Description` — Answer questions, grow your army — Отвечай на вопросы, расти армию
  - `MythArmy.Wave` — Wave {0} — Волна {0}
  - `MythArmy.EnemiesLeft` — {0} left — Осталось {0}
  - `MythArmy.Army` — Army — Армия
  - `MythArmy.UnitsPerSecond` — {0} units/s — {0} в сек.
  - `MythArmy.Damage` — Dmg {0} — Урон {0}
  - `MythArmy.UnitLevel` — Lv. {0} — Ур. {0}
  - `MythArmy.Button.Answer` — Answer — Ответить
  - `MythArmy.Task.T1` — Translate the word — Переведи слово
  - `MythArmy.Task.T2` — Find the Thai word — Найди тайское слово
  - `MythArmy.Task.T3` — Listen and choose — Послушай и выбери
  - `MythArmy.Task.T4` — Place 2 words — Вставь 2 слова
  - `MythArmy.Task.T5` — Place 3 words — Вставь 3 слова
  - `MythArmy.Task.T6` — 3 words, Thai script only — 3 слова, только тайское письмо
  - `MythArmy.Task.T7` — 4 words, Thai script only — 4 слова, только тайское письмо
  - `MythArmy.Task.T8` — Listen and place 4 words — Послушай и вставь 4 слова
  - `MythArmy.Locked.PreviousLevel` — Reach level {0} with the {1} — Подними «{1}» до уровня {0}
  - `MythArmy.Locked.Cap` — Unlock the full version to grow further — Открой полную версию, чтобы расти дальше
  - `MythArmy.WaveCleared` — Wave {0} cleared! — Волна {0} пройдена!
  - `MythArmy.Fell.Title` — The school fell — Школа пала
  - `MythArmy.Fell.Retry` — Try again — Ещё раз
  - `MythArmy.StartOver` — Start over — Начать заново
  - `MythArmy.StartOver.Points` — Start over (+{0} points) — Начать заново (+{0} очков)
  - `MythArmy.StartOver.Confirm` — Start a new run? Your units go back to the start; you get {0} points and keep all ranks. — Начать новый забег? Отряды вернутся к началу; ты получишь {0} очков и сохранишь все ранги.
  - `MythArmy.Paywall.Title` — Your army reached 100 levels — Твоя армия достигла 100 уровней
  - `MythArmy.Paywall.Text` — Unlock the full version once to grow without a limit, or start over and come back stronger. — Открой полную версию один раз, чтобы расти без ограничений, или начни заново и вернись сильнее.
  - `MythArmy.Paywall.Unlock` — Unlock forever — {0} — Открыть навсегда — {0}
  - `MythArmy.Paywall.ComingSoon` — Coming soon — Скоро
  - `MythArmy.Paywall.SignIn` — Sign in to unlock — {0} — Войди, чтобы открыть — {0}
  - `MythArmy.Paywall.SignInHint` — The purchase is kept on your account on every device — Покупка сохранится в аккаунте на всех устройствах
  - `MythArmy.Paywall.Keep` — Keep fighting — Сражаться дальше
  - `MythArmy.Unlocked` — Full version unlocked! — Полная версия открыта!
  - `MythArmy.Camp.Title` — Camp — Лагерь
  - `MythArmy.Camp.Points` — {0} points — Очки: {0}
  - `MythArmy.Camp.Rank` — Rank {0} — Ранг {0}
  - `MythArmy.Camp.Upgrade` — Upgrade ({0}) — Улучшить ({0})
  - `MythArmy.Camp.Max` — Max — Макс.
  - `MythArmy.Achievements` — Achievements — Достижения
  - `MythArmy.Achievement.Toast` — {0}: +{1} points — {0}: +{1} очков
  - `MythArmy.Ach.wave_1` — First wave — Первая волна
  - `MythArmy.Ach.wave_10` — Ten waves — Десять волн
  - `MythArmy.Ach.wave_25` — Wave 25 — Волна 25
  - `MythArmy.Ach.wave_50` — Wave 50 — Волна 50
  - `MythArmy.Ach.first_boss` — Yak defeated — Як повержен
  - `MythArmy.Ach.first_star` — First star — Первая звезда
  - `MythArmy.Ach.full_army` — Full army — Вся армия
  - `MythArmy.Ach.streak_20` — 20 in a row — 20 подряд
  - `MythArmy.Ach.answers_100` — 100 right answers — 100 верных ответов
  - `MythArmy.Ach.answers_500` — 500 right answers — 500 верных ответов
  - `MythArmy.Ach.sentences_50` — 50 sentences — 50 предложений
  - `MythArmy.Ach.first_restart` — A new beginning — Новое начало
  - `MythArmy.Unit.Guard` — Guard — Страж
  - `MythArmy.Unit.Archer` — Archer — Лучник
  - `MythArmy.Unit.TwinBlades` — Twin Blades — Два меча
  - `MythArmy.Unit.SpearThrower` — Spear Thrower — Метатель копья
  - `MythArmy.Unit.NetCaster` — Net Caster — Ловец с сетью
  - `MythArmy.Unit.BlowgunHunter` — Blowgun Hunter — Охотник с трубкой
  - `MythArmy.Unit.WarDrummer` — War Drummer — Барабанщик
  - `MythArmy.Unit.Rocketeer` — Rocketeer — Ракетчик
  - `MythArmy.Locked.NeedsWords` — Learn a few words first — Сначала выучи несколько слов
  - `MythArmy.Locked.NeedsSentences` — Learn sentences of {0} or more words — Выучи предложения из {0} слов и более
  - `MythArmy.Locked.Unsupported` — Not available yet — Пока недоступно
  - `MythArmy.Paywall.Cancelled` — Purchase cancelled — Покупка отменена
  - `MythArmy.Paywall.Failed` — Purchase failed, try again later — Не удалось купить, попробуй позже
  - `MythArmy.Button.Cancel` — Cancel — Отмена
  - `MythArmy.Button.Back` — Back — Назад
  - `MythArmy.Achievement.Done` — Done — Получено

