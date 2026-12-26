using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using KruChaang.Games;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy.Dev
{
    public class DevPlayCheck : MonoBehaviour
    {
        const string Standalone = "Runs standalone with the local services";
        const string FirstEntry = "First entry";
        const string WaveOne = "Wave 1 needs no answer";
        const string Texts = "Localized texts";
        const string Mechanics = "Mechanics visible";
        const string Spawn = "Spawn and spread";
        const string Waves = "Waves and maps";
        const string Fell = "School fell and retry";
        const string Tiers = "Tiers and availability";
        const string Running = "Answering while the battle runs";
        const string Answers = "Correct and wrong answers";
        const string Cap = "Free cap and paywall";
        const string Soon = "Coming soon";
        const string SignIn = "Guest unlock leads to sign-in";
        const string Unlock = "Full version unlock";
        const string Points = "Start over points";
        const string Camp = "Camp ranks";
        const string Toasts = "Achievement toasts";
        const string SaveRelaunch = "Saved game across a relaunch";
        const string Back = "Back";
        const string Panel = "Question panel";
        const string SaveRestart = "Saved game across Play-mode restarts";

        static readonly string[] Order =
        {
            Standalone, FirstEntry, WaveOne, Texts, Mechanics, Spawn, Waves, Fell, Tiers, Running, Answers, Cap, Soon,
            SignIn, Unlock, Points, Camp, Toasts, SaveRelaunch, Panel, Back, SaveRestart, "Exceptions"
        };

        const float Dt = 0.125f;
        const int SavedGuardLevel = 17;
        const int SavedWave = 4;
        const int SavedArcherRank = 2;
        const string Rows = "ArmyArea/Scroll/Viewport/Content";

        readonly List<string> lines = new List<string>();
        readonly Dictionary<string, int> passed = new Dictionary<string, int>();
        readonly Dictionary<string, int> failed = new Dictionary<string, int>();
        readonly List<string> granted = new List<string>();
        int failures;
        bool finished;
        string outPath;
        int phase = 1;
        DevBootstrap bootstrap;
        RunController hooked;
        int bodyQuadsMax;
        int projectileQuadsMax;
        int puffQuadsMax;
        int damagedMax;
        float baseMin;

        MythArmyGame G
        {
            get { return bootstrap.Game; }
        }

        RunController C
        {
            get { return bootstrap.Game.Controller; }
        }

        ScriptedQuestionService Fake
        {
            get { return bootstrap.Services.Questions; }
        }

        bool SessionOpen
        {
            get { return Fake.LastSession != null && Fake.LastSession.IsOpen; }
        }

        Transform LastPanel()
        {
            Transform found = null;
            var area = G.RunScreen.ArmyArea;
            for (var i = 0; i < area.childCount; i++)
            {
                if (area.GetChild(i).name == "FakeQuestionPanel")
                {
                    found = area.GetChild(i);
                }
            }

            return found;
        }

        string Label()
        {
            var panel = LastPanel();
            return panel == null ? string.Empty : panel.GetComponentInChildren<Text>().text;
        }

        static Transform Deep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }

        static Transform Rel(Transform root, string path)
        {
            var current = root;
            var parts = path.Split('/');
            for (var i = 0; i < parts.Length && current != null; i++)
            {
                var next = current.Find(parts[i]);
                current = next != null ? next : Deep(current, parts[i]);
            }

            return current;
        }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-checkOut")
                {
                    outPath = args[i + 1];
                }
                else if (args[i] == "-checkPhase")
                {
                    int.TryParse(args[i + 1], out phase);
                }
            }

            Application.logMessageReceived += OnLog;
            bootstrap = FindFirstObjectByType<DevBootstrap>();
            StartCoroutine(phase == 2 ? RunRestart() : Run());
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception || finished || !stack.Contains("MythArmy"))
            {
                return;
            }

            Check("Exceptions", $"exception {message}", false, stack);
            Finish();
        }

        void Check(string scenario, string name, bool ok, string detail = "")
        {
            lines.Add($"{(ok ? "PASS" : "FAIL")} [{scenario}] {name} {detail}");
            var counts = ok ? passed : failed;
            counts[scenario] = counts.TryGetValue(scenario, out var n) ? n + 1 : 1;
            if (!ok)
            {
                failures++;
            }
        }

        string TextAt(string path)
        {
            var found = Rel(G.transform, path);
            return found == null ? "<missing>" : found.GetComponent<TMP_Text>().text;
        }

        Button ButtonAt(string path)
        {
            return Rel(G.transform, path).GetComponent<Button>();
        }

        void Press(string path)
        {
            ButtonAt(path).onClick.Invoke();
        }

        void PressFake(string buttonName)
        {
            LastPanel().Find(buttonName).GetComponent<Button>().onClick.Invoke();
        }

        string Row(int tier, string child)
        {
            return $"{Rows}/UnitRow{tier + 1}/{child}";
        }

        string StarsText(int tier)
        {
            return Deep(G.RunScreen.Rows[tier].transform, "Stars").GetComponent<TMP_Text>().text;
        }

        string ToastText()
        {
            return G.Toast.GetComponentInChildren<TMP_Text>().text;
        }

        float ToastAlpha()
        {
            return G.Toast.GetComponentInChildren<CanvasGroup>(true).alpha;
        }

        string PaywallUnlockText()
        {
            return Rel(G.PaywallPanel.transform, "Card/UnlockButton/Label").GetComponent<TMP_Text>().text;
        }

        void Hook()
        {
            if (hooked != null)
            {
                hooked.AchievementGranted -= OnGranted;
            }

            hooked = C;
            hooked.AchievementGranted += OnGranted;
        }

        void OnGranted(string id, int points)
        {
            granted.Add(id);
        }

        void Snap(string name)
        {
            if (outPath == null)
            {
                return;
            }

            var canvas = FindFirstObjectByType<Canvas>();
            var cam = Camera.main;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var rt = new RenderTexture(540, 1080, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(540, 1080, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 540, 1080), 0, 0);
            texture.Apply();
            File.WriteAllBytes($"{outPath}.{name}.png", texture.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Destroy(texture);
            rt.Release();
        }

        IEnumerator Frames(int count = 3)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        void Step(bool keepAlive = false)
        {
            var c = C;
            if (keepAlive && c.Phase == RunPhase.Playing)
            {
                c.World.BaseHp = c.World.MaxBaseHp;
            }

            c.Tick(Dt);
            var renderer = G.Renderer;
            renderer.Render(c.World, Dt);
            bodyQuadsMax = Mathf.Max(bodyQuadsMax, renderer.BodyQuads);
            projectileQuadsMax = Mathf.Max(projectileQuadsMax, renderer.ProjectileQuads);
            puffQuadsMax = Mathf.Max(puffQuadsMax, renderer.PuffQuads);
            var world = c.World;
            var damaged = 0;
            for (var i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies.Hp[i] < world.Enemies.MaxHp[i])
                {
                    damaged++;
                }
            }

            damagedMax = Mathf.Max(damagedMax, damaged);
            baseMin = Mathf.Min(baseMin, world.BaseHp);
        }

        void Advance(float seconds, bool keepAlive = false)
        {
            var steps = Mathf.RoundToInt(seconds / Dt);
            for (var i = 0; i < steps && C.Phase == RunPhase.Playing; i++)
            {
                Step(keepAlive);
            }
        }

        void FinishBanner()
        {
            for (var i = 0; i < 40 && C.Phase == RunPhase.Banner; i++)
            {
                C.Tick(0.25f);
            }
        }

        bool ClearWave(bool keepAlive, int maxSteps = 8000)
        {
            var c = C;
            for (var i = 0; i < maxSteps && c.Phase == RunPhase.Playing; i++)
            {
                Step(keepAlive);
            }

            return c.Phase == RunPhase.Banner;
        }

        void SetLevel(int tier, int level)
        {
            var c = C;
            c.Save.Run.UnitLevels[tier] = level;
            c.World.SetUnit(tier, level, c.Save.Meta.Ranks[tier]);
        }

        IEnumerator Run()
        {
            yield return Frames(30);
            Snap("start");
            var host = bootstrap.Services;
            var game = G;
            var c = C;
            Hook();
            var run = c.Save.Run;
            var meta = c.Save.Meta;
            var config = c.Config;

            var services = (IGameServices)host;
            Check(Standalone, "launched with the local services", game.Controller != null && !services.IsHosted);
            Check(Standalone, "questions, saves and the unlock are the local services'",
                services.Questions == host.Questions && services.Save == host.Save &&
                services.Entitlements == host.Entitlements);

            Check(FirstEntry, "starts at wave 1 with the Guard at level 1", c.Wave == 1 && run.UnitLevels[0] == 1);
            var othersLocked = true;
            for (var t = 1; t < 8; t++)
            {
                othersLocked &= run.UnitLevels[t] == 0 && c.GetRow(t).Status == RowStatus.Locked;
            }

            Check(FirstEntry, "the other seven units are locked at level 0", othersLocked);
            var noRanks = true;
            for (var t = 0; t < 8; t++)
            {
                noRanks &= meta.Ranks[t] == 0;
            }

            Check(FirstEntry, "no permanent points and no ranks", meta.Points == 0 && noRanks && meta.Achievements.Count == 0);
            Check(FirstEntry, "rows are 8", game.RunScreen.Rows.Length == 8);
            Check(FirstEntry, "field texture exists", game.RunScreen.FieldRect.GetComponent<RawImage>().texture != null);
            Check(FirstEntry, "base HP full", c.World.BaseHp == c.World.MaxBaseHp);

            Check(Texts, "header shows the English text", TextAt("Header/Wave") == "Wave 1",
                TextAt("Header/Wave"));
            Check(Texts, "task line from the key fallbacks", TextAt(Row(0, "Task")) == "Translate the word", TextAt(Row(0, "Task")));
            Check(Texts, "unit name fallback and Thai name", TextAt(Row(1, "Name")) == "Archer" &&
                TextAt(Row(1, "Thai")) == config.Units[1].Thai, TextAt(Row(1, "Name")));
            Check(Texts, "Archer row locked with the previous-level reason",
                TextAt(Row(1, "Reason")) == "Reach level 3 with the Guard", TextAt(Row(1, "Reason")));
            var csv = LocalizationTable.Parse(bootstrap.LocalizationCsv);
            var csvKeys = 0;
            foreach (var key in csv.Keys)
            {
                csvKeys++;
            }

            var csvMatches = true;
            foreach (var key in csv.Keys)
            {
                if (csv.TryGet(key, "English", out var english) && english.Length > 0)
                {
                    csvMatches &= MythArmyTexts.Get(host.Texts, key) == english;
                }
            }

            Check(Texts, $"the downloaded CSV has {csvKeys} rows; its English rows show, every other key shows its fallback",
                csvMatches);

            ButtonAt(Row(1, "AnswerButton")).onClick.Invoke();
            Check(Tiers, "locked Answer button does nothing", Fake.LastSession == null);

            var startLeft1 = c.World.EnemiesLeft;
            Check(Waves, "wave 1 horde size from the config", startLeft1 == Stats.HordeBodies(config.Waves, 1), $"{startLeft1}");
            Check(Waves, "waves 1 and 2 have only will-o'-wisps", OnlyWisps(1) && OnlyWisps(2));
            var mapNames = new List<string> { c.CurrentMap.Name };
            var leftAtStart = new List<int> { startLeft1 };

            bodyQuadsMax = 0;
            projectileQuadsMax = 0;
            puffQuadsMax = 0;
            damagedMax = 0;
            baseMin = c.World.MaxBaseHp;
            Advance(5f);
            var unitsAt5 = c.World.Units.Count;
            var expectedUnits = 4f * c.World.Time;
            Check(Spawn, "Guards appear at 4 units/s", Mathf.Abs(unitsAt5 - expectedUnits) <= 2f,
                $"{unitsAt5} units after {c.World.Time}s");
            Check(FirstEntry, "the Guard is spawning at level 1", c.World.UnitKinds.Rows[0].Rate == 4f &&
                c.World.UnitKinds.Rows[1].Rate == 0f);

            var simSeconds = 5f;
            var askedQuestion = false;
            while (c.Phase == RunPhase.Playing && simSeconds < 150f)
            {
                Step();
                simSeconds += Dt;
                askedQuestion |= Fake.LastSession != null;
            }

            Check(WaveOne, "wave 1 is cleared with no answer", c.Phase == RunPhase.Banner && !askedQuestion &&
                run.UnitLevels[0] == 1, $"{c.Phase} after {simSeconds}s");
            Check(WaveOne, "within two minutes of play", simSeconds <= 120f, $"{simSeconds}s");
            Check(WaveOne, "the school survived", c.World.BaseHp > 0f, $"base {c.World.BaseHp}");
            Check(Spawn, "hits of the crowd land on more than one body", damagedMax >= 2, $"{damagedMax}");
            Check(Spawn, "enemies reached the school and cost base HP", baseMin < c.World.MaxBaseHp, $"min {baseMin}");
            Check(Mechanics, "the renderer draws the bodies", bodyQuadsMax > 100, $"{bodyQuadsMax} quads");
            Check(Mechanics, "the renderer draws death puffs", puffQuadsMax > 0, $"{puffQuadsMax} quads");
            Snap("wave1");
            yield return Frames();
            var banner = TextAt("Banner/BannerText");
            Check(Waves, "banner says the wave is cleared", banner == "Wave 1 cleared!" &&
                Rel(game.transform, "Banner").gameObject.activeSelf, banner);
            Check(Toasts, "wave_1 granted", meta.Achievements.Contains(Achievements.Wave1) && granted.Contains(Achievements.Wave1));
            Check(Toasts, "toast shows the achievement and its points", ToastText() == "First wave: +5 points" &&
                ToastAlpha() > 0f, $"{ToastText()} alpha {ToastAlpha()}");
            Check(Toasts, "points added to the permanent points", meta.Points == 5, $"{meta.Points}");

            FinishBanner();
            mapNames.Add(c.CurrentMap.Name);
            leftAtStart.Add(c.World.EnemiesLeft);
            Check(Waves, "wave 2 starts by itself with full base HP", c.Phase == RunPhase.Playing && c.Wave == 2 &&
                c.World.BaseHp == c.World.MaxBaseHp);
            Check(Waves, "a different road", mapNames[1] != mapNames[0], $"{mapNames[0]} -> {mapNames[1]}");
            Check(Waves, "more enemies than wave 1 at the start", leftAtStart[1] > leftAtStart[0], $"{leftAtStart[0]} -> {leftAtStart[1]}");

            
            Press(Row(0, "AnswerButton"));
            var panelOk = SessionOpen && game.RunScreen.ArmyArea.Find("FakeQuestionPanel") != null;
            Check(Running, "Answer button opens the host panel over the Army area", panelOk);
            Check(Tiers, "Guard preset: Select Word, 4 options", Label().Contains("SelectWord") &&
                Label().Contains("4 options"), Label());
            var worldBefore = c.World;
            var timeBefore = worldBefore.Time;
            var levelBefore = run.UnitLevels[0];
            var leftBefore = worldBefore.EnemiesLeft;
            Advance(20f, true);
            Check(Running, "the battle kept running for 20 s with the panel open",
                c.World == worldBefore && c.World.Time - timeBefore >= 19.5f && c.World.EnemiesLeft != leftBefore &&
                SessionOpen, $"{c.World.Time - timeBefore}s");
            Check(Running, "levels unchanged until Check", run.UnitLevels[0] == levelBefore);
            c.World.BaseHp = 100f;
            Fake.AnswerNext(false);
            Check(Answers, "wrong answer: levels unchanged, base 100 -> 80", run.UnitLevels[0] == levelBefore &&
                c.World.BaseHp == 80f, $"{c.World.BaseHp}");
            Check(Answers, "wrong answer keeps the same question open", SessionOpen && Label().Contains("Fake question 1"));
            c.World.BaseHp = 100f;
            Fake.AnswerNext(true);
            Check(Answers, "correct answer: level +1 and base HP +10", run.UnitLevels[0] == levelBefore + 1 &&
                c.World.BaseHp == 110f, $"level {run.UnitLevels[0]} base {c.World.BaseHp}");
            Check(Answers, "the next question of the same row follows without a tap", SessionOpen &&
                Label().Contains("Fake question 2"), Label());
            Check(Answers, "the unit spawns at the new rate at once", c.World.UnitKinds.Rows[0].Rate > 4f,
                $"{c.World.UnitKinds.Rows[0].Rate}");
            Fake.AnswerNext(true);
            yield return Frames();
            Check(Answers, "Guard reaches level 3", run.UnitLevels[0] == 3, $"{run.UnitLevels[0]}");
            Check(Answers, "Archer row becomes available", c.GetRow(1).Status == RowStatus.Available);
            Check(Answers, "Archer reason text hidden", !Rel(game.transform, Row(1, "Reason")).gameObject.activeSelf);
            Check(Answers, "level badge text", TextAt(Row(0, "LevelBadge")) == "Lv. 3", TextAt(Row(0, "LevelBadge")));

            PressFake("CloseButton");
            yield return null;
            Check(Running, "the panel's close button returns to the Army list", !SessionOpen &&
                game.RunScreen.ArmyArea.Find("FakeQuestionPanel") == null);
            Press(Row(0, "AnswerButton"));
            var firstSession = Fake.LastSession;
            Press(Row(1, "AnswerButton"));
            Check(Running, "another row can be tapped at once, no cooldown", SessionOpen && Fake.LastSession != firstSession, Label());
            Check(Tiers, "Archer preset: 6 options", Label().Contains("6 options"), Label());

            SetLevel(0, 2);
            game.RunScreen.RefreshRows();
            Check(Tiers, "Guard level 2: Archer says reach level 3", c.GetRow(1).Status == RowStatus.Locked &&
                c.GetRow(1).Reason == LockReason.PreviousLevel && TextAt(Row(1, "Reason")) == "Reach level 3 with the Guard",
                TextAt(Row(1, "Reason")));
            var sessionBeforeLocked = Fake.LastSession;
            ButtonAt(Row(1, "AnswerButton")).onClick.Invoke();
            Check(Tiers, "a locked row's button does nothing", Fake.LastSession == sessionBeforeLocked);
            SetLevel(0, 3);
            game.RunScreen.RefreshRows();

            for (var t = 0; t < 8; t++)
            {
                if (t > 0)
                {
                    run.UnitLevels[t - 1] = 3;
                }
            }

            game.RunScreen.RefreshRows();
            var presetsOk = true;
            var rowsAvailable = true;
            var labelsOk = true;
            var taskLabels = new[]
            {
                "Translate the word", "Find the Thai word", "Listen and choose", "Place 2 words", "Place 3 words",
                "3 words, Thai script only", "4 words, Thai script only", "Listen and place 4 words"
            };
            for (var t = 0; t < 8; t++)
            {
                rowsAvailable &= c.GetRow(t).Status == RowStatus.Available;
                labelsOk &= TextAt(Row(t, "Task")) == taskLabels[t];
                Press(Row(t, "AnswerButton"));
                var text = Label();
                var p = config.Presets[t];
                presetsOk &= p.Kind == (t < 3 ? QuestionKind.SelectWord : QuestionKind.BuildSentence);
                presetsOk &= SessionOpen && (p.Kind == QuestionKind.SelectWord
                    ? text.Contains($"SelectWord") && text.Contains($"{p.Options} options")
                    : text.Contains($"{p.WordsToPlace} places, {p.ExtraWords} extra"));
                presetsOk &= text.Contains($"translation {p.ShowTranslation}") || p.Kind == QuestionKind.SelectWord;
                presetsOk &= text.Contains($"transliteration {p.ShowTransliteration}");
            }

            Check(Tiers, "all eight rows open their own preset in the host", presetsOk && rowsAvailable);
            Check(Tiers, "every row says its kind of question", labelsOk);
            Check(Tiers, "tier 7: 4 places, 3 extra (7 choices), no transliteration",
                config.Presets[6].WordsToPlace == 4 && config.Presets[6].ExtraWords == 3 && !config.Presets[6].ShowTransliteration);
            Check(Tiers, "tier 8: sound only, 4 places, 4 extra (8 choices), translation hidden",
                config.Presets[7].Prompt == PromptMode.SoundOnly && config.Presets[7].WordsToPlace == 4 &&
                config.Presets[7].ExtraWords == 4 && !config.Presets[7].ShowTranslation);
            Fake.LastSession?.Close();
            run.UnitLevels[7] = 0;
            for (var t = 1; t < 8; t++)
            {
                run.UnitLevels[t] = 0;
            }

            run.UnitLevels[0] = 3;
            game.RunScreen.RefreshRows();

            bootstrap.CycleAvailability(1);
            Check(Tiers, "needs played words", TextAt(Row(1, "Reason")) == "Learn a few words first" &&
                c.GetRow(1).Reason == LockReason.NeedsPlayedWords, TextAt(Row(1, "Reason")));
            bootstrap.CycleAvailability(1);
            Check(Tiers, "needs played sentences", c.GetRow(1).Reason == LockReason.NeedsPlayedSentences);
            bootstrap.CycleAvailability(1);
            Check(Tiers, "unsupported preset", c.GetRow(1).Reason == LockReason.Unsupported &&
                TextAt(Row(1, "Reason")) == "Not available yet", TextAt(Row(1, "Reason")));
            bootstrap.CycleAvailability(1);
            Check(Tiers, "availability back to available", c.GetRow(1).Status == RowStatus.Available);
            run.UnitLevels[5] = 3;
            host.Questions.SetAvailability(config.Presets[6], new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedSentences, 4));
            game.RunScreen.RefreshRows();
            Check(Tiers, "War Drummer asks to learn sentences of 4 or more words",
                c.GetRow(6).Status == RowStatus.Locked && TextAt(Row(6, "Reason")) == "Learn sentences of 4 or more words",
                TextAt(Row(6, "Reason")));
            host.Questions.SetAvailability(config.Presets[6], new QuestionAvailability(QuestionAvailabilityState.Available));
            run.UnitLevels[5] = 0;
            game.RunScreen.RefreshRows();

            SetLevel(0, 4);
            var damage4 = c.World.UnitKinds.Rows[0].Damage;
            var hp4 = c.World.UnitKinds.Rows[0].Hp;
            Press(Row(0, "AnswerButton"));
            Fake.AnswerNext(true);
            Check(Answers, "level 4 to 5: rate grows, damage and HP stay",
                c.World.UnitKinds.Rows[0].Rate > Stats.UnitRate(config.Units[0], config.Battle, 4) &&
                c.World.UnitKinds.Rows[0].Damage == damage4 && c.World.UnitKinds.Rows[0].Hp == hp4);
            SetLevel(0, 9);
            game.Toast.Clear();
            Fake.AnswerNext(true);
            yield return Frames();
            var fill = Deep(game.RunScreen.Rows[0].transform, "Fill").GetComponent<Image>().fillAmount;
            Check(Answers, "level 9 to 10: first star, damage and HP grow one step, bar empty",
                run.UnitLevels[0] == 10 && Stats.Stars(config.Battle, 10) == 1 &&
                c.World.UnitKinds.Rows[0].Damage > damage4 && c.World.UnitKinds.Rows[0].Hp > hp4 && fill == 0f,
                $"{TextAt(Row(0, "Damage"))} fill {fill}");
            Check(Toasts, "first_star toast", granted.Contains(Achievements.FirstStar) &&
                ToastText() == "First star: +10 points", ToastText());
            Fake.LastSession?.Close();
            SetLevel(0, 3);

            SetLevel(1, 1);
            game.RunScreen.RefreshRows();
            Press(Row(1, "AnswerButton"));
            Advance(25f, true);
            Check(Mechanics, "ranged units draw projectiles", projectileQuadsMax > 0, $"{projectileQuadsMax} quads");
            Check(Mechanics, "bodies of both sides are drawn", bodyQuadsMax > 100, $"{bodyQuadsMax} quads");
            Fake.LastSession?.Close();
            Snap("archer");

            var strongWaves = new List<int>();
            SetLevel(0, 30);
            SetLevel(1, 20);
            granted.Clear();
            var cleared = true;
            var guard = 0;
            while (c.Wave < 6 && guard++ < 6)
            {
                var wave = c.Wave;
                var ok = ClearWave(true);
                cleared &= ok;
                strongWaves.Add(wave);
                if (!ok)
                {
                    break;
                }

                FinishBanner();
                mapNames.Add(c.CurrentMap.Name);
                leftAtStart.Add(c.World.EnemiesLeft);
            }

            Check(Waves, "waves 2 to 5 clear with a strong army", cleared && c.Wave == 6, $"wave {c.Wave}");
            Check(Waves, "maps are taken in turn A, B, C", mapNames.Count >= 5 && mapNames[0] == "A" && mapNames[1] == "B" &&
                mapNames[2] == "C" && mapNames[3] == "A" && mapNames[4] == "B", string.Join(",", mapNames));
            var increasing = true;
            for (var i = 1; i < leftAtStart.Count; i++)
            {
                increasing &= leftAtStart[i] > leftAtStart[i - 1];
            }

            Check(Waves, "every wave starts with more enemies left", increasing, string.Join(",", leftAtStart));
            Check(Waves, "wave 5 ended with a Yak kill (first_boss)", meta.Achievements.Contains(Achievements.FirstBoss) &&
                granted.Contains(Achievements.FirstBoss));
            Check(Toasts, "boss achievement raised with 20 points", Achievements.PointsOf(Achievements.FirstBoss) == 20);
            Check(Mechanics, "boss wave drew bodies and puffs", bodyQuadsMax > 100 && puffQuadsMax > 0);
            Snap("wave6");

            SetLevel(0, 3);
            SetLevel(1, 1);
            for (var t = 2; t < 8; t++)
            {
                SetLevel(t, 0);
            }

            var bossHorde = Horde.Build(config.Enemies, config.Waves, 5);
            Check(Waves, "wave 5 horde ends with the Yak", config.Enemies[bossHorde[bossHorde.Length - 1].Kind].IsBoss);

            FinishBanner();
            Fake.LastSession?.Close();
            c.World.BaseHp = c.World.MaxBaseHp;
            var wavePlaying = c.Wave;
            var levelSum = RunRules.LevelSum(run);
            Press(Row(1, "AnswerButton"));
            c.World.BaseHp = 5f;
            Fake.AnswerNext(false);
            yield return Frames();
            Check(Fell, "wrong answer at low HP: the school falls, the session is closed, the panel is shown",
                c.Phase == RunPhase.Fell && !SessionOpen && game.FellPanel.IsShown);
            Check(Fell, "the battle stopped", c.World.Result == BattleResult.Fell);
            Check(Fell, "panel offers Start over with its points", TextAt("FellPanel/Card/StartOverButton/Label").Contains("Start over") &&
                Rel(game.FellPanel.transform, "Card/StartOverButton").gameObject.activeSelf,
                TextAt("FellPanel/Card/StartOverButton/Label"));
            Check(Fell, "no unlock offer below the cap", !Rel(game.FellPanel.transform, "Card/UnlockButton").gameObject.activeSelf);
            Snap("fell");
            var levelsBeforeRetry = (int[])run.UnitLevels.Clone();
            Press("FellPanel/Card/RetryButton");
            Check(Fell, "Try again restarts the same wave with full HP and the levels kept",
                c.Phase == RunPhase.Playing && c.Wave == wavePlaying && c.World.BaseHp == c.World.MaxBaseHp &&
                !game.FellPanel.IsShown && Same(levelsBeforeRetry, run.UnitLevels) && RunRules.LevelSum(run) == levelSum,
                $"wave {c.Wave}");
            Check(Fell, "the retried wave starts from its beginning", c.World.Time < 1f &&
                c.World.EnemiesLeft == Stats.HordeBodies(config.Waves, c.Wave));

            host.Entitlements.Revoke(RunController.ProductId);
            Array.Clear(run.UnitLevels, 0, run.UnitLevels.Length);
            run.UnitLevels[0] = 50;
            run.UnitLevels[1] = 49;
            game.RunScreen.RefreshRows();
            Press(Row(1, "AnswerButton"));
            var timeAtCap = c.World.Time;
            Fake.AnswerNext(true);
            yield return Frames();
            Snap("paywall");
            Check(Cap, "the 100th level still raises its unit", run.UnitLevels[1] == 50);
            Check(Cap, "the question session closed and the paywall shows once", !SessionOpen && game.PaywallPanel.IsShown);
            Check(Cap, "paywall unlock text has no price", PaywallUnlockText() == "Unlock forever", PaywallUnlockText());
            Check(Cap, "paywall offers Start over with points and Keep fighting",
                Rel(game.PaywallPanel.transform, "Card/StartOverButton").gameObject.activeSelf &&
                Rel(game.PaywallPanel.transform, "Card/KeepButton").gameObject.activeSelf);
            Check(Cap, "capped row shows the lock text", TextAt(Row(2, "Reason")) == "Unlock the full version to grow further",
                TextAt(Row(2, "Reason")));
            Check(Cap, "capped rows show the lock icon", Deep(game.RunScreen.Rows[1].transform, "Lock").gameObject.activeSelf);
            Press("PaywallPanel/Card/KeepButton");
            Check(Cap, "keep fighting closes the paywall", !game.PaywallPanel.IsShown);
            Advance(2f, true);
            Check(Cap, "the battle keeps running while capped", c.World.Time > timeAtCap);
            Press(Row(0, "AnswerButton"));
            Check(Cap, "a capped row opens the paywall and asks no question", game.PaywallPanel.IsShown && !SessionOpen);
            Check(Cap, "capped reason text", TextAt(Row(0, "Reason")) == "Unlock the full version to grow further",
                TextAt(Row(0, "Reason")));
            Check(Cap, "level sum stays at 100", RunRules.LevelSum(run) == 100);

            host.Entitlements.CanPurchase = false;
            game.PaywallPanel.Refresh();
            Check(Soon, "disabled button says coming soon", PaywallUnlockText() == "Coming soon" &&
                !Rel(game.PaywallPanel.transform, "Card/UnlockButton").GetComponent<Button>().interactable);
            Check(Soon, "Start over and Keep fighting stay enabled",
                ButtonAt("PaywallPanel/Card/StartOverButton").interactable && ButtonAt("PaywallPanel/Card/KeepButton").interactable);
            host.Player.IsGuest = true;
            game.PaywallPanel.Refresh();
            Check(Soon, "coming soon wins over sign-in", PaywallUnlockText() == "Coming soon");
            var flushesBeforeSoon = host.Save.FlushCount;
            Press("PaywallPanel/Card/UnlockButton");
            Check(Soon, "pressing it does nothing", host.Save.FlushCount == flushesBeforeSoon && !bootstrap.Exited);
            Press("PaywallPanel/Card/KeepButton");
            Check(Soon, "Keep fighting closes the paywall", !game.PaywallPanel.IsShown);
            host.Entitlements.CanPurchase = true;

            Press(Row(0, "AnswerButton"));
            game.PaywallPanel.Refresh();
            Check(SignIn, "guest sees sign in without a price", PaywallUnlockText() == "Sign in to unlock", PaywallUnlockText());
            Check(SignIn, "sign-in hint shown", Rel(game.PaywallPanel.transform, "Card/Hint").gameObject.activeSelf);
            var pointsKept = meta.Points;
            var flushes = host.Save.FlushCount;
            Press("PaywallPanel/Card/UnlockButton");
            yield return Frames();
            Check(SignIn, "the game saved and asked the host for sign-in", host.Save.FlushCount > flushes && bootstrap.Exited);
            Check(SignIn, "no purchase was started", !host.Entitlements.Has(RunController.ProductId));
            bootstrap.Launch();
            yield return Frames(5);
            game = G;
            c = C;
            Hook();
            run = c.Save.Run;
            meta = c.Save.Meta;
            Check(SignIn, "reopening loads the run and the permanent progress", RunRules.LevelSum(run) == 100 && c.IsCapped &&
                meta.Points == pointsKept);
            Press(Row(0, "AnswerButton"));
            Check(SignIn, "the paywall now shows Unlock forever", game.PaywallPanel.IsShown &&
                PaywallUnlockText() == "Unlock forever", PaywallUnlockText());

            host.Entitlements.OutcomeToReturn = PurchaseOutcome.Cancelled;
            Press("PaywallPanel/Card/UnlockButton");
            yield return Frames();
            Check(Unlock, "a cancelled purchase keeps the paywall with a message", game.PaywallPanel.IsShown && c.IsCapped &&
                Rel(game.PaywallPanel.transform, "Card/Message").gameObject.activeSelf);
            host.Entitlements.OutcomeToReturn = PurchaseOutcome.Success;
            game.Toast.Clear();
            Press("PaywallPanel/Card/UnlockButton");
            yield return Frames();
            Check(Unlock, "the purchase removes the cap and closes the paywall", !c.IsCapped && !game.PaywallPanel.IsShown && c.IsUnlocked);
            Check(Unlock, "toast says unlocked", ToastText() == "Full version unlocked!", ToastText());
            Check(Unlock, "rows are available again", c.GetRow(2).Status == RowStatus.Available);
            Press(Row(1, "AnswerButton"));
            Fake.AnswerNext(true);
            Fake.AnswerNext(true);
            Check(Unlock, "answers go past 100", RunRules.LevelSum(run) == 102, $"{RunRules.LevelSum(run)}");

            Fake.LastSession?.Close();
            var snapshotWave = run.BestWaveInRun;
            var snapshotLevels = (int[])run.UnitLevels.Clone();
            run.BestWaveInRun = 25;
            Array.Clear(run.UnitLevels, 0, 8);
            run.UnitLevels[0] = 100;
            Check(Points, "wave 25 with 99 levels gives 174 points", c.StartOverPoints == 174, $"{c.StartOverPoints}");
            run.BestWaveInRun = 4;
            Array.Clear(run.UnitLevels, 0, 8);
            run.UnitLevels[0] = 7;
            Check(Points, "wave 4 with 6 levels gives 11 points", c.StartOverPoints == 11, $"{c.StartOverPoints}");
            run.BestWaveInRun = snapshotWave;
            Array.Copy(snapshotLevels, run.UnitLevels, 8);

            var pointsBefore = meta.Points;
            run.BestWaveInRun = 10;
            var expected = c.StartOverPoints;
            var ranksBefore = (int[])meta.Ranks.Clone();
            Press("Header/StartOverButton");
            Check(Points, "start over asks for confirmation with the points", game.StartOverConfirm.IsShown &&
                TextAt("StartOverConfirm/Card/Body").Contains(expected.ToString()), TextAt("StartOverConfirm/Card/Body"));
            game.Toast.Clear();
            Press("StartOverConfirm/Card/ConfirmButton");
            yield return Frames();
            Check(Points, "start over gave the points", meta.Points >= pointsBefore + expected,
                $"{pointsBefore} + {expected} -> {meta.Points}");
            Check(Points, "wave 1, Guard 1, the other units locked, ranks unchanged", run.Wave == 1 && run.UnitLevels[0] == 1 &&
                run.UnitLevels[1] == 0 && Same(ranksBefore, meta.Ranks) && c.Phase == RunPhase.Playing);
            Snap("camp");
            Check(Camp, "camp shown after start over", game.Camp.IsShown);
            Check(Toasts, "first_restart granted and shown in a toast", meta.Achievements.Contains(Achievements.FirstRestart) &&
                ToastText() == "A new beginning: +10 points", ToastText());

            var ranksRoot = Rel(game.Camp.transform, "Scroll/Viewport/Content/Ranks");
            var upgrade = ranksRoot.GetChild(1).Find("UpgradeButton").GetComponent<Button>();
            Check(Camp, "upgrade enabled with enough points", upgrade.interactable, $"points {meta.Points}");
            var damageBefore = c.World.UnitKinds.Rows[0].Damage;
            upgrade.onClick.Invoke();
            yield return Frames();
            Check(Camp, "rank 1 bought, damage multiplier applies to the next spawns", meta.Ranks[0] == 1 &&
                Mathf.Approximately(c.World.UnitKinds.Rows[0].Damage, damageBefore * 1.25f));
            meta.Points = 30;
            meta.Ranks[1] = 1;
            c.World.SetUnit(1, 1, 1);
            game.Camp.Refresh();
            var archerDamage = c.World.UnitKinds.Rows[1].Damage;
            var archerHp = c.World.UnitKinds.Rows[1].Hp;
            var archerUpgrade = ranksRoot.GetChild(2).Find("UpgradeButton").GetComponent<Button>();
            Check(Camp, "Archer rank 1 -> 2 shows the cost 15", ranksRoot.GetChild(2).GetComponentInChildren<TMP_Text>(true) != null &&
                archerUpgrade.GetComponentInChildren<TMP_Text>().text == "Upgrade (15)", archerUpgrade.GetComponentInChildren<TMP_Text>().text);
            archerUpgrade.onClick.Invoke();
            yield return Frames();
            Check(Camp, "buying costs 15 and leaves 15", meta.Points == 15 && meta.Ranks[1] == 2, $"{meta.Points} rank {meta.Ranks[1]}");
            Check(Camp, "new Archers have 1.25 times damage and HP",
                Mathf.Approximately(c.World.UnitKinds.Rows[1].Damage, archerDamage * 1.25f) &&
                Mathf.Approximately(c.World.UnitKinds.Rows[1].Hp, archerHp * 1.25f));
            meta.Points = 14;
            game.Camp.Refresh();
            Check(Camp, "not enough points: that Upgrade is disabled, a cheaper one is not",
                !ranksRoot.GetChild(2).Find("UpgradeButton").GetComponent<Button>().interactable &&
                ranksRoot.GetChild(3).Find("UpgradeButton").GetComponent<Button>().interactable);
            Check(Camp, "camp lists the twelve achievements", Rel(game.Camp.transform, "Scroll/Viewport/Content/AchievementRows")
                .childCount == Achievements.Ids.Length + 1);
            Press("Camp/BackButton");
            Check(Camp, "camp closes", !game.Camp.IsShown);
            Press("Header/CampButton");
            Check(Camp, "camp opens from the header", game.Camp.IsShown);
            Press("Camp/BackButton");

            host.Texts.SetLanguage("German");
            yield return Frames();
            Check(Texts, "switching to a language with no rows keeps the English fallback and the battle",
                c.Phase == RunPhase.Playing && TextAt("Header/Wave") == "Wave 1", TextAt("Header/Wave"));
            host.Texts.SetLanguage("English");

            var table = LocalizationTable.Parse(
                "Key,English,Russian\nMythArmy.Wave,Wave {0},\u0412\u043e\u043b\u043d\u0430 {0}\nMythArmy.Army,Army,\u0410\u0440\u043c\u0438\u044f\n");
            var russian = new LocalTexts(table, "Russian");
            Check(Texts, "a Russian row shows Russian", MythArmyTexts.Get(russian, MythArmyTexts.Army) == "\u0410\u0440\u043c\u0438\u044f");
            Check(Texts, "a missing key in the table shows English", MythArmyTexts.Get(russian, MythArmyTexts.CampTitle) == "Camp");
            Check(Texts, "a language without a column falls back to English",
                MythArmyTexts.Get(new LocalTexts(table, "German"), MythArmyTexts.Army) == "Army");
            var shipped = new LocalTexts(csv, "Russian");
            Check(Texts, "the shipped CSV gives Russian for the Army title and the Answer button",
                MythArmyTexts.Get(shipped, MythArmyTexts.Army) == "\u0410\u0440\u043c\u0438\u044f" &&
                MythArmyTexts.Get(shipped, MythArmyTexts.ButtonAnswer) == "\u041e\u0442\u0432\u0435\u0442\u0438\u0442\u044c",
                MythArmyTexts.Get(shipped, MythArmyTexts.Army));
            Check(Texts, "the shipped CSV gives the Russian unlock text with the price",
                MythArmyTexts.Format(shipped, MythArmyTexts.PaywallUnlock, "$4.99") == "\u041e\u0442\u043a\u0440\u044b\u0442\u044c \u043d\u0430\u0432\u0441\u0435\u0433\u0434\u0430 \u2014 $4.99",
                MythArmyTexts.Format(shipped, MythArmyTexts.PaywallUnlock, "$4.99"));
            bootstrap.Restart(table, "Russian");
            yield return Frames(5);
            game = G;
            c = C;
            Hook();
            host = bootstrap.Services;
            Check(Texts, "the running game shows the Russian row in the header", TextAt("Header/Wave") == "\u0412\u043e\u043b\u043d\u0430 1",
                TextAt("Header/Wave"));
            Check(Texts, "and in the Army title", Deep(G.transform, "ArmyTitle").GetComponent<TMP_Text>().text == "\u0410\u0440\u043c\u0438\u044f");
            Check(Texts, "a key missing from the table stays English", TextAt("Header/CampButton/Label") == "Camp",
                TextAt("Header/CampButton/Label"));
            host.Texts.SetLanguage("English");
            yield return Frames();
            Check(Texts, "switching the language back updates the header at once", TextAt("Header/Wave") == "Wave 1", TextAt("Header/Wave"));
            host.Texts.SetLanguage("Russian");
            yield return Frames();
            Check(Texts, "and to Russian again", TextAt("Header/Wave") == "\u0412\u043e\u043b\u043d\u0430 1", TextAt("Header/Wave"));
            host.Texts.SetLanguage("English");

            bootstrap.ResetSave();
            yield return Frames(5);
            game = G;
            c = C;
            Hook();
            Check(SaveRelaunch, "reset save returns to a fresh run", c.Save.Meta.Points == 0 && c.Wave == 1 &&
                c.Save.Run.UnitLevels[0] == 1);

            c.Save.Run.UnitLevels[0] = SavedGuardLevel;
            c.Save.Run.Wave = SavedWave;
            c.Save.Meta.Ranks[1] = SavedArcherRank;
            c.Store();
            host.Save.Flush();
            bootstrap.Relaunch();
            yield return Frames(5);
            game = G;
            c = C;
            Hook();
            Check(SaveRelaunch, "the Guard is level 17 with one star", c.Save.Run.UnitLevels[0] == SavedGuardLevel &&
                Stats.Stars(config.Battle, c.Save.Run.UnitLevels[0]) == 1 && TextAt(Row(0, "LevelBadge")) == "Lv. 17" &&
                StarsText(0).EndsWith("1"), StarsText(0));
            Check(SaveRelaunch, "the Archer is rank 2", c.Save.Meta.Ranks[1] == SavedArcherRank &&
                TextAt(Row(1, "Rank")) == "Rank 2", TextAt(Row(1, "Rank")));
            Check(SaveRelaunch, "wave 4 starts from the beginning", c.Wave == SavedWave && c.World.Time < 2f &&
                c.World.EnemiesLeft >= Stats.HordeBodies(config.Waves, SavedWave) - 20,
                $"wave {c.Wave} time {c.World.Time} left {c.World.EnemiesLeft}");

            yield return RunPanelCheck();

            Check(Back, "standalone hides the Back button", !Rel(game.RunScreen.transform, "Header/BackButton").gameObject.activeSelf);
            host.IsHosted = true;
            game.RefreshHosted();
            Check(Back, "hosted shows the Back button", Rel(game.RunScreen.transform, "Header/BackButton").gameObject.activeSelf);
            Advance(3f);
            Rel(game.RunScreen.transform, "Header/BackButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check(Back, "Back asks the host to exit and flushes", bootstrap.Exited && G == null);
            Check(Back, "the battle in progress is dropped without a penalty", host.Save.Load().Run.Wave == SavedWave);
            bootstrap.Launch();
            yield return Frames(5);
            game = G;
            c = C;
            Hook();
            Check(Back, "opening again starts the saved wave from its beginning", c.Wave == SavedWave && c.World.Time < 2f &&
                c.Save.Run.UnitLevels[0] == SavedGuardLevel && c.Save.Meta.Ranks[1] == SavedArcherRank &&
                c.World.BaseHp == c.World.MaxBaseHp);
            Check(SaveRestart, "state written for the cold start of phase 2", PlayerPrefs.GetString(LocalSave.Key).Length > 0);

            Finish();
        }

        IEnumerator RunPanelCheck()
        {
            var host = bootstrap.Services;
            var panel = bootstrap.QuestionPanel;
            Check(Panel, "question panel prefab is wired", panel != null && host.SampleSource != null);
            if (panel == null || host.SampleSource == null)
            {
                yield break;
            }

            host.UsePanel = true;
            var savedGuard = C.Save.Run.UnitLevels[0];
            var savedLevels = (int[])C.Save.Run.UnitLevels.Clone();
            G.RunScreen.RefreshRows();

            Press(Row(0, "AnswerButton"));
            yield return Frames(2);
            Check(Panel, "tier 1 opens real question panel with 4 options", panel.IsShown && panel.VisibleOptionCount == 4,
                $"shown {panel.IsShown} options {panel.VisibleOptionCount}");

            var prompt = panel.PromptText;
            var matchedWord = System.Linq.Enumerable.FirstOrDefault(host.SampleSource.Words, w => w.LearnWord == prompt);
            var expectedText = matchedWord != null ? matchedWord.Translation(host.Player.UiLanguage) : string.Empty;
            var correctIdx = -1;
            for (var i = 0; i < panel.VisibleOptionCount; i++)
            {
                if (panel.OptionText(i) == expectedText)
                {
                    correctIdx = i;
                    break;
                }
            }

            Check(Panel, "tier 1 shows the right translation among options", correctIdx >= 0, $"prompt '{prompt}' expected '{expectedText}'");
            if (correctIdx >= 0)
            {
                Rel(panel.transform, $"Option{correctIdx}").GetComponent<Button>().onClick.Invoke();
                Rel(panel.transform, "CheckButton").GetComponent<Button>().onClick.Invoke();
                yield return Frames(2);
                Check(Panel, "tier 1 right answer raises Guard", C.Save.Run.UnitLevels[0] == savedGuard + 1,
                    $"{savedGuard} -> {C.Save.Run.UnitLevels[0]}");
            }

            Rel(panel.transform, "CloseButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames(2);
            Check(Panel, "closing panel hides it", !panel.IsShown);

            for (var t = 0; t < 3; t++)
            {
                SetLevel(t, Mathf.Max(C.Save.Run.UnitLevels[t], 3));
            }

            var spearBefore = C.Save.Run.UnitLevels[3];
            G.RunScreen.RefreshRows();
            Press(Row(3, "AnswerButton"));
            yield return Frames(2);
            Check(Panel, "tier 4 opens sentence question on panel", panel.IsShown && panel.VisibleDisplayCount >= 2 && panel.VisibleMixCount >= 2,
                $"display {panel.VisibleDisplayCount} mix {panel.VisibleMixCount}");

            var sentenceTranslation = panel.SentenceTranslation;
            var matchedSentence = System.Linq.Enumerable.FirstOrDefault(host.SampleSource.Sentences,
                s => s.Translation(host.Player.UiLanguage) == sentenceTranslation);
            var placedAll = false;
            if (matchedSentence != null)
            {
                var wordMap = new Dictionary<string, QuestionWord>();
                foreach (var w in host.SampleSource.Words)
                {
                    wordMap[w.Key] = w;
                }

                for (var slot = 0; slot < matchedSentence.Words.Count && slot < panel.VisibleDisplayCount; slot++)
                {
                    var displayText = Rel(panel.transform, $"Display{slot}/Text").GetComponent<TMP_Text>().text;
                    if (displayText != "___")
                    {
                        continue;
                    }

                    var neededKey = SentenceQuestionPreparer.FormKey(matchedSentence.Words[slot], wordMap);
                    var needed = wordMap[neededKey].LearnWord;
                    for (var m = 0; m < panel.VisibleMixCount; m++)
                    {
                        if (panel.MixText(m) == needed)
                        {
                            Rel(panel.transform, $"Mix{m}").GetComponent<Button>().onClick.Invoke();
                            break;
                        }
                    }
                }

                placedAll = panel.CheckInteractable;
                if (placedAll)
                {
                    Rel(panel.transform, "CheckButton").GetComponent<Button>().onClick.Invoke();
                    yield return Frames(2);
                }
            }

            Check(Panel, "tier 4 sentence answer raises Spear Thrower", placedAll && C.Save.Run.UnitLevels[3] == spearBefore + 1,
                $"placed {placedAll} level {spearBefore} -> {C.Save.Run.UnitLevels[3]}");
            Rel(panel.transform, "CloseButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames(2);

            Array.Copy(savedLevels, C.Save.Run.UnitLevels, savedLevels.Length);
            for (var t = 0; t < 8; t++)
            {
                C.World.SetUnit(t, savedLevels[t], C.Save.Meta.Ranks[t]);
            }

            host.UsePanel = false;
            G.RunScreen.RefreshRows();
        }

        IEnumerator RunRestart()
        {
            yield return Frames(30);
            var game = G;
            var c = C;
            var config = c.Config;
            Check(SaveRestart, "cold start loads the saved Guard at level 17 with one star", c.Save.Run.UnitLevels[0] == SavedGuardLevel &&
                Stats.Stars(config.Battle, c.Save.Run.UnitLevels[0]) == 1 && TextAt(Row(0, "LevelBadge")) == "Lv. 17",
                TextAt(Row(0, "LevelBadge")));
            Check(SaveRestart, "cold start loads the Archer rank 2", c.Save.Meta.Ranks[1] == SavedArcherRank &&
                TextAt(Row(1, "Rank")) == "Rank 2", TextAt(Row(1, "Rank")));
            Check(SaveRestart, "cold start begins wave 4 from its beginning", c.Wave == SavedWave && c.World.Time < 5f &&
                c.World.BaseHp == c.World.MaxBaseHp, $"wave {c.Wave} time {c.World.Time}");
            Check(SaveRestart, "the header shows wave 4", TextAt("Header/Wave") == "Wave 4", TextAt("Header/Wave"));
            Check(SaveRestart, "the game runs", game.Controller.Phase == RunPhase.Playing);
            Finish();
        }

        bool OnlyWisps(int wave)
        {
            var config = C.Config;
            var horde = Horde.Build(config.Enemies, config.Waves, wave);
            for (var i = 0; i < horde.Length; i++)
            {
                if (config.Enemies[horde[i].Kind].Name != "Will-o'-wisp")
                {
                    return false;
                }
            }

            return horde.Length > 0;
        }

        static bool Same(int[] a, int[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        void Finish()
        {
            finished = true;
            StopAllCoroutines();
            var table = new List<string> { "", "SCENARIO TABLE" };
            foreach (var scenario in Order)
            {
                var p = passed.TryGetValue(scenario, out var pn) ? pn : 0;
                var f = failed.TryGetValue(scenario, out var fn) ? fn : 0;
                if (p + f == 0)
                {
                    continue;
                }

                table.Add($"{(f == 0 ? "PASS" : "FAIL")} {scenario} ({p} of {p + f} checks)");
            }

            lines.AddRange(table);
            lines.Add($"failures {failures}");
            var suffix = phase == 2 ? ".phase2" : string.Empty;
            if (outPath != null)
            {
                File.WriteAllLines($"{outPath}{suffix}", lines);
            }

            Debug.Log(string.Join("\n", lines));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
        }
    }
}
