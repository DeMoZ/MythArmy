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
        readonly List<string> lines = new List<string>();
        int failures;
        string outPath;
        DevBootstrap bootstrap;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-checkOut")
                {
                    outPath = args[i + 1];
                }
            }

            bootstrap = FindFirstObjectByType<DevBootstrap>();
            StartCoroutine(Run());
        }

        void Check(string name, bool ok, string detail = "")
        {
            lines.Add($"{(ok ? "PASS" : "FAIL")} {name} {detail}");
            if (!ok)
            {
                failures++;
            }
        }

        string TextAt(string path)
        {
            var found = bootstrap.Game.transform.Find(path);
            return found == null ? "<missing>" : found.GetComponent<TMP_Text>().text;
        }

        Button ButtonAt(string path)
        {
            return bootstrap.Game.transform.Find(path).GetComponent<Button>();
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

        IEnumerator Run()
        {
            yield return Frames(30);
            Snap("start");
            var host = bootstrap.Host;
            var game = bootstrap.Game;
            var c = game.Controller;
            var fake = host.FakeQuestions;
            var rows = "ArmyArea/Scroll/Viewport/Content";

            Check("launched through the fake host", host.LaunchedGame == game);
            Check("starts at wave 1 with the Guard at level 1", c.Wave == 1 && c.Save.Run.UnitLevels[0] == 1);
            Check("header shows the English fallbacks", TextAt("Header/Wave") == "Wave 1",
                TextAt("Header/Wave"));
            Check("field texture exists", game.RunScreen.FieldRect.GetComponent<RawImage>().texture != null);
            Check("rows are 8", game.RunScreen.Rows.Length == 8);
            Check("Archer row locked with the previous-level reason",
                TextAt($"{rows}/UnitRow2/Reason") == "Reach level 3 with the Guard", TextAt($"{rows}/UnitRow2/Reason"));
            var guardTask = TextAt($"{rows}/UnitRow1/Task");
            Check("task line from the key fallbacks", guardTask == "Translate the word", guardTask);

            ButtonAt($"{rows}/UnitRow2/AnswerButton").onClick.Invoke();
            Check("locked Answer button does nothing", fake.LastSession == null);

            ButtonAt($"{rows}/UnitRow1/AnswerButton").onClick.Invoke();
            Check("Answer button opens the fake question panel over the Army area",
                fake.LastSession != null && fake.LastSession.IsOpen &&
                game.RunScreen.ArmyArea.Find("FakeQuestionPanel") != null);
            var panelButtons = game.RunScreen.ArmyArea.Find("FakeQuestionPanel").GetComponentsInChildren<Button>();
            panelButtons[0].onClick.Invoke();
            panelButtons[0].onClick.Invoke();
            yield return Frames();
            Check("fake panel Right answers raise the Guard level", c.Save.Run.UnitLevels[0] == 3, $"{c.Save.Run.UnitLevels[0]}");
            Check("Archer row becomes available", c.GetRow(1).Status == RowStatus.Available);
            Check("Archer reason text hidden", !game.transform.Find($"{rows}/UnitRow2/Reason").gameObject.activeSelf);
            Check("level badge text", TextAt($"{rows}/UnitRow1/LevelBadge") == "Lv. 3", TextAt($"{rows}/UnitRow1/LevelBadge"));

            bootstrap.CycleAvailability(1);
            Check("availability per preset: needs played words", TextAt($"{rows}/UnitRow2/Reason") == "Learn a few words first",
                TextAt($"{rows}/UnitRow2/Reason"));
            bootstrap.CycleAvailability(1);
            Check("availability per preset: needs sentences", c.GetRow(1).Reason == LockReason.NeedsPlayedSentences);
            bootstrap.CycleAvailability(1);
            bootstrap.CycleAvailability(1);
            Check("availability back to available", c.GetRow(1).Status == RowStatus.Available);

            var simSeconds = 0f;
            var sawUnits = false;
            while (c.Phase == RunPhase.Playing && simSeconds < 600f)
            {
                c.Tick(0.25f);
                simSeconds += 0.25f;
                sawUnits |= c.World.Units.Count > 0;
            }

            Check("units spawn and fight", sawUnits);
            Check("wave 1 ends without answers (cleared or fell)", c.Phase != RunPhase.Playing, $"{c.Phase} after {simSeconds}s");
            if (c.Phase == RunPhase.Fell)
            {
                Check("fell panel shown", game.FellPanel.IsShown);
                game.FellPanel.transform.Find("Card/RetryButton").GetComponent<Button>().onClick.Invoke();
                Check("retry restarts wave 1", c.Phase == RunPhase.Playing && c.Wave == 1);
            }

            for (var i = 0; i < 20 && c.Phase == RunPhase.Banner; i++)
            {
                c.Tick(0.25f);
            }

            fake.LastSession?.Close();
            c.Save.Run.UnitLevels[0] = 20;
            c.World.SetUnit(0, 20, 0);
            ButtonAt($"{rows}/UnitRow2/AnswerButton").onClick.Invoke();
            var sessionBefore = fake.LastSession;
            var mapBefore = c.CurrentMap.Name;
            var cleared = false;
            for (var i = 0; i < 4000 && !cleared; i++)
            {
                c.World.BaseHp = c.World.MaxBaseHp;
                c.Tick(0.25f);
                cleared = c.Phase == RunPhase.Banner;
            }

            Check("a wave clears with a strong Guard", cleared, $"wave {c.Wave}");
            yield return Frames();
            var banner = TextAt("Banner/BannerText");
            Check("banner shows", banner.StartsWith("Wave ") && banner.EndsWith("cleared!") && game.transform.Find("Banner").gameObject.activeSelf, banner);
            for (var i = 0; i < 20 && c.Phase == RunPhase.Banner; i++)
            {
                c.Tick(0.25f);
            }

            Check("next wave starts with full HP, next map, session still open",
                c.Phase == RunPhase.Playing && c.World.BaseHp == c.World.MaxBaseHp && c.CurrentMap.Name != mapBefore &&
                sessionBefore.IsOpen, $"{c.Phase} {c.CurrentMap.Name}");
            Check("achievement toast raised for wave 1", c.Save.Meta.Achievements.Contains(Achievements.Wave1));
            fake.LastSession?.Close();

            ButtonAt($"{rows}/UnitRow2/AnswerButton").onClick.Invoke();
            c.World.BaseHp = 5f;
            fake.AnswerNext(false);
            yield return Frames();
            Check("wrong answer at low HP: school falls, session closed, panel shown",
                c.Phase == RunPhase.Fell && !fake.LastSession.IsOpen && game.FellPanel.IsShown);
            game.FellPanel.transform.Find("Card/RetryButton").GetComponent<Button>().onClick.Invoke();
            Check("try again", c.Phase == RunPhase.Playing && !game.FellPanel.IsShown);

            host.FakeEntitlements.Revoke(RunController.ProductId);
            var run = c.Save.Run;
            Array.Clear(run.UnitLevels, 0, run.UnitLevels.Length);
            run.UnitLevels[0] = 50;
            run.UnitLevels[1] = 49;
            game.RunScreen.RefreshRows();
            ButtonAt($"{rows}/UnitRow2/AnswerButton").onClick.Invoke();
            fake.AnswerNext(true);
            yield return Frames();
            Snap("paywall");
            Check("the 100th level closes the session and shows the paywall",
                run.UnitLevels[1] == 50 && !fake.LastSession.IsOpen && game.PaywallPanel.IsShown);
            Check("paywall unlock text has the price", PaywallUnlockText().Contains("175 THB"), PaywallUnlockText());
            Check("capped row shows the lock text", TextAt($"{rows}/UnitRow3/Reason") == "Unlock the full version to grow further",
                TextAt($"{rows}/UnitRow3/Reason"));
            game.PaywallPanel.transform.Find("Card/KeepButton").GetComponent<Button>().onClick.Invoke();
            Check("keep fighting closes the paywall", !game.PaywallPanel.IsShown);
            ButtonAt($"{rows}/UnitRow1/AnswerButton").onClick.Invoke();
            Check("capped row opens the paywall", game.PaywallPanel.IsShown && fake.LastSession.IsOpen == false);
            Check("capped reason text",
                TextAt($"{rows}/UnitRow1/Reason") == "Unlock the full version to grow further",
                TextAt($"{rows}/UnitRow1/Reason"));

            host.FakeEntitlements.CanPurchase = false;
            game.PaywallPanel.Refresh();
            Check("coming soon disabled button", PaywallUnlockText() == "Coming soon" &&
                !game.PaywallPanel.transform.Find("Card/UnlockButton").GetComponent<Button>().interactable);
            host.FakePlayer.IsGuest = true;
            game.PaywallPanel.Refresh();
            Check("coming soon wins over sign-in", PaywallUnlockText() == "Coming soon");
            host.FakeEntitlements.CanPurchase = true;
            game.PaywallPanel.Refresh();
            Check("guest sees sign in", PaywallUnlockText() == "Sign in to unlock — 175 THB", PaywallUnlockText());
            Check("sign-in hint shown", game.PaywallPanel.transform.Find("Card/Hint").gameObject.activeSelf);

            var flushes = host.FakeSave.FlushCount;
            game.PaywallPanel.transform.Find("Card/UnlockButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check("guest unlock flushed and left for sign-in", host.FakeSave.FlushCount > flushes && bootstrap.Exited &&
                !host.FakeEntitlements.Has(RunController.ProductId));
            bootstrap.Launch();
            yield return Frames(5);
            game = bootstrap.Game;
            c = game.Controller;
            Check("reopening loads the kept run", RunRules.LevelSum(c.Save.Run) == 100 && c.IsCapped);
            ButtonAt($"{rows}/UnitRow1/AnswerButton").onClick.Invoke();
            Check("paywall shows Unlock forever after sign-in", game.PaywallPanel.IsShown &&
                PaywallUnlockText() == "Unlock forever — 175 THB", PaywallUnlockText());
            host.FakeEntitlements.ResultToReturn = PurchaseResult.Cancelled;
            game.PaywallPanel.transform.Find("Card/UnlockButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check("cancelled purchase keeps the paywall with a message", game.PaywallPanel.IsShown && c.IsCapped &&
                game.PaywallPanel.transform.Find("Card/Message").gameObject.activeSelf);
            host.FakeEntitlements.ResultToReturn = PurchaseResult.Success;
            game.PaywallPanel.transform.Find("Card/UnlockButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check("purchase removes the cap and closes the paywall", !c.IsCapped && !game.PaywallPanel.IsShown && c.IsUnlocked);
            ButtonAt($"{rows}/UnitRow2/AnswerButton").onClick.Invoke();
            fake.AnswerNext(true);
            fake.AnswerNext(true);
            Check("answers go past 100", RunRules.LevelSum(c.Save.Run) == 102, $"{RunRules.LevelSum(c.Save.Run)}");

            fake.LastSession?.Close();
            var pointsBefore = c.Save.Meta.Points;
            c.Save.Run.BestWaveInRun = 10;
            var expected = c.StartOverPoints;
            game.RunScreen.transform.Find("Header/StartOverButton").GetComponent<Button>().onClick.Invoke();
            Check("start over asks for confirmation with the points", game.StartOverConfirm.IsShown &&
                TextAt("StartOverConfirm/Card/Body").Contains(expected.ToString()), TextAt("StartOverConfirm/Card/Body"));
            game.StartOverConfirm.transform.Find("Card/ConfirmButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check("start over gave the points and reset the run", c.Save.Meta.Points >= pointsBefore + expected &&
                c.Save.Run.Wave == 1 && c.Save.Run.UnitLevels[1] == 0 && c.Save.Run.UnitLevels[0] == 1);
            Snap("camp");
            Check("camp shown after start over", game.Camp.IsShown);
            Check("first_restart granted", c.Save.Meta.Achievements.Contains(Achievements.FirstRestart));

            var ranksRoot = game.Camp.transform.Find("Scroll/Viewport/Content/Ranks");
            var upgrade = ranksRoot.GetChild(1).Find("UpgradeButton").GetComponent<Button>();
            Check("upgrade button enabled with enough points", upgrade.interactable, $"points {c.Save.Meta.Points}");
            var damageBefore = c.World.UnitKinds.Rows[0].Damage;
            upgrade.onClick.Invoke();
            yield return Frames();
            Check("rank bought: rank 1, damage multiplier applies to next spawns", c.Save.Meta.Ranks[0] == 1 &&
                Mathf.Approximately(c.World.UnitKinds.Rows[0].Damage, damageBefore * 1.25f));
            Check("camp lists the achievements", game.Camp.transform.Find("Scroll/Viewport/Content/AchievementRows")
                .childCount == Achievements.Ids.Length + 1);
            game.Camp.transform.Find("BackButton").GetComponent<Button>().onClick.Invoke();
            Check("camp closes", !game.Camp.IsShown);

            host.FakeLocalization.SetLanguage("Russian");
            yield return Frames();
            Check("language switch keeps the game running", c.Phase == RunPhase.Playing);

            var levelsNow = c.Save.Run.UnitLevels[0];
            var rankNow = c.Save.Meta.Ranks[0];
            bootstrap.Relaunch();
            yield return Frames(5);
            c = bootstrap.Game.Controller;
            Check("save survives a relaunch", c.Save.Run.UnitLevels[0] == levelsNow && c.Save.Meta.Ranks[0] == rankNow);

            game = bootstrap.Game;
            game.RunScreen.transform.Find("Header/BackButton").GetComponent<Button>().onClick.Invoke();
            yield return Frames();
            Check("Back requests exit and flushes", bootstrap.Exited && host.LaunchedGame == null);

            bootstrap.ResetSave();
            yield return Frames(5);
            Check("reset save returns to a fresh run", bootstrap.Game.Controller.Save.Meta.Points == 0 &&
                bootstrap.Game.Controller.Wave == 1);

            lines.Add($"failures {failures}");
            if (outPath != null)
            {
                File.WriteAllLines(outPath, lines);
            }

            Debug.Log(string.Join("\n", lines));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#endif
        }

        string PaywallUnlockText()
        {
            return bootstrap.Game.PaywallPanel.transform.Find("Card/UnlockButton/Label").GetComponent<TMP_Text>().text;
        }
    }
}
