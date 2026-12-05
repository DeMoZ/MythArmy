using System;
using System.Collections;
using System.IO;
using KruChaang.Games;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy.Dev
{
    public class DevLayoutCheck : MonoBehaviour
    {
        static readonly Vector2Int[] Sizes = { new Vector2Int(750, 1334), new Vector2Int(1600, 900) };

        string dir;
        string russianCsv;
        DevBootstrap bootstrap;
        Camera cam;
        Canvas canvas;
        RenderTexture target;
        string tag;
        string toastText = "Achievement: Ten waves: +20 points";

        MythArmyGame G
        {
            get { return bootstrap.Game; }
        }

        RunController C
        {
            get { return bootstrap.Game.Controller; }
        }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-shotDir")
                {
                    dir = args[i + 1];
                }
                else if (args[i] == "-russianCsv")
                {
                    russianCsv = args[i + 1];
                }
            }

            StartCoroutine(Run());
        }

        IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        IEnumerator Run()
        {
            bootstrap = FindFirstObjectByType<DevBootstrap>();
            cam = Camera.main;
            canvas = FindFirstObjectByType<Canvas>();
            yield return Frames(10);
            var languages = new[] { "en", "ru" };
            for (var l = 0; l < languages.Length; l++)
            {
                if (languages[l] == "ru")
                {
                    bootstrap.Restart(LocalizationTable.Parse(File.ReadAllText(russianCsv)), "Russian");
                    yield return Frames(10);
                }

                for (var s = 0; s < Sizes.Length; s++)
                {
                    tag = $"{languages[l]}-{Sizes[s].x}x{Sizes[s].y}";
                    SetSize(Sizes[s]);
                    yield return Frames(5);
                    yield return Sequence();
                }
            }

            Debug.Log("LAYOUTCHECK DONE");
            UnityEditor.EditorApplication.Exit(0);
        }

        void SetSize(Vector2Int size)
        {
            if (target != null)
            {
                cam.targetTexture = null;
                target.Release();
            }

            target = new RenderTexture(size.x, size.y, 24);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            cam.targetTexture = target;
        }

        IEnumerator Shot(string name)
        {
            yield return Frames(4);
            Canvas.ForceUpdateCanvases();
            yield return null;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes($"{dir}/{tag}-{name}.png", texture.EncodeToPNG());
            RenderTexture.active = previous;
            Destroy(texture);
        }

        void Seed(int[] levels)
        {
            var c = C;
            for (var t = 0; t < 8; t++)
            {
                c.Save.Run.UnitLevels[t] = levels[t];
                c.World.SetUnit(t, levels[t], c.Save.Meta.Ranks[t]);
            }

            c.Save.Meta.Ranks[0] = 3;
            c.Save.Meta.Ranks[1] = 1;
            c.Save.Meta.Points = 128;
            c.Save.Meta.Achievements.Clear();
            for (var i = 0; i < 5; i++)
            {
                c.Save.Meta.Achievements.Add(Achievements.Ids[i]);
            }

            c.World.BaseHp = c.World.MaxBaseHp * 0.75f;
            G.RunScreen.RefreshRows();
        }

        void Scroll(float position)
        {
            var scroll = G.RunScreen.ArmyArea.GetComponentInChildren<ScrollRect>();
            scroll.verticalNormalizedPosition = position;
        }

        IEnumerator Sequence()
        {
            var host = bootstrap.Host;
            host.FakeEntitlements.Revoke(RunController.ProductId);
            host.FakeEntitlements.CanPurchase = true;
            host.FakePlayer.IsGuest = false;
            Seed(new[] { 12, 8, 5, 2, 0, 0, 0, 0 });
            G.FellPanel.Hide();
            G.PaywallPanel.Hide();
            G.StartOverConfirm.Hide();
            G.Camp.Hide();
            Scroll(1f);
            yield return Shot("run");
            Scroll(0f);
            yield return Shot("run-scrolled");
            Scroll(1f);
            var answer = G.RunScreen.Rows[0].GetComponentInChildren<Button>(true);
            answer.onClick.Invoke();
            yield return Shot("question");
            host.FakeQuestions.LastSession.Close();
            yield return Frames(2);
            G.FellPanel.Show();
            yield return Shot("fell");
            G.FellPanel.Hide();
            Seed(new[] { 30, 30, 20, 10, 5, 3, 2, 0 });
            yield return Shot("run-capped");
            G.PaywallPanel.Show();
            yield return Shot("paywall-unlock");
            host.FakeEntitlements.CanPurchase = false;
            G.PaywallPanel.Refresh();
            yield return Shot("paywall-soon");
            host.FakeEntitlements.CanPurchase = true;
            host.FakePlayer.IsGuest = true;
            G.PaywallPanel.Refresh();
            yield return Shot("paywall-signin");
            host.FakePlayer.IsGuest = false;
            G.PaywallPanel.ShowResult(PurchaseResult.Failed);
            yield return Shot("paywall-failed");
            G.PaywallPanel.Hide();
            Seed(new[] { 12, 8, 5, 2, 0, 0, 0, 0 });
            G.StartOverConfirm.Show();
            yield return Shot("startover");
            G.StartOverConfirm.Hide();
            G.Camp.Show();
            var campScroll = G.Camp.GetComponentInChildren<ScrollRect>();
            campScroll.verticalNormalizedPosition = 1f;
            yield return Shot("camp");
            campScroll.verticalNormalizedPosition = 0f;
            yield return Shot("camp-bottom");
            G.Camp.Hide();
            G.Toast.Show(toastText);
            yield return Frames(3);
            yield return Shot("toast");
            G.Toast.Clear();
        }
    }
}
