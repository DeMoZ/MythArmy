using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy.Game.Tests
{
    public class GameViewsTests
    {
        const string EntryPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyEntry.prefab";

        GameObject root;
        GameObject instance;
        FakeGameServices services;
        MythArmyGame game;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Root", typeof(RectTransform));
            instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EntryPath));
            game = instance.GetComponent<MythArmyGame>();
            services = new FakeGameServices();
            var save = new MythArmySave();
            save.Run.UnitLevels[0] = 50;
            save.Run.UnitLevels[1] = 50;
            services.FakeSave.Preload(save);
            game.Launch(services, (RectTransform)root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            game.End();
            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(root);
        }

        static string ToastText(MythArmyGame game)
        {
            game.Toast.Tick(0.1f);
            return game.Toast.GetComponentInChildren<TMP_Text>(true).text;
        }

        void Fall()
        {
            game.Controller.World.BaseHp = 0f;
            game.Controller.Tick(0.1f);
            Assert.IsTrue(game.FellPanel.IsShown);
        }

        void PressFellUnlock()
        {
            var button = game.FellPanel.GetComponentsInChildren<Button>(true).First(b => b.name == "UnlockButton");
            Assert.IsTrue(button.gameObject.activeInHierarchy);
            button.onClick.Invoke();
        }

        [Test]
        public void FellPanelUnlock_Failed_ShowsMessage()
        {
            Fall();
            services.FakeEntitlements.OutcomeToReturn = PurchaseOutcome.Failed;
            game.Toast.Clear();
            PressFellUnlock();
            Assert.AreEqual("Purchase failed, try again later", ToastText(game));
        }

        [Test]
        public void FellPanelUnlock_Cancelled_ShowsMessage()
        {
            Fall();
            services.FakeEntitlements.OutcomeToReturn = PurchaseOutcome.Cancelled;
            game.Toast.Clear();
            PressFellUnlock();
            Assert.AreEqual("Purchase cancelled", ToastText(game));
        }

        [Test]
        public void FellPanelUnlock_Success_NoFailureMessage()
        {
            Fall();
            game.Toast.Clear();
            PressFellUnlock();
            StringAssert.DoesNotContain("Purchase", ToastText(game));
        }

        [Test]
        public void SaveReloaded_HidesPaywallPanel()
        {
            game.PaywallPanel.Show();
            Assert.IsTrue(game.PaywallPanel.IsShown);
            var loaded = new MythArmySave();
            loaded.Run.Wave = 3;
            services.FakeSave.RaiseReloaded(loaded);
            Assert.IsFalse(game.PaywallPanel.IsShown);
        }

        [Test]
        public void QuestionPanel_MoreThanSixDisplayWords_ShowsAllDisplaySlots()
        {
            const string panelPath = "Packages/com.kruchaang.mytharmy/Content/QuestionPanel.prefab";
            var panelObject = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(panelPath));
            try
            {
                var panel = panelObject.GetComponent<QuestionPanelView>();
                panel.Place((RectTransform)root.transform);
                var display = new System.Collections.Generic.List<PanelChip>();
                for (var i = 0; i < 8; i++)
                {
                    display.Add(new PanelChip { Text = $"w{i}", Interactable = true });
                }

                var mix = new System.Collections.Generic.List<PanelChip>
                {
                    new PanelChip { Text = "m0", Interactable = true }
                };
                var clickedDisplay = -1;
                var clickedMix = -1;
                panel.ChipClicked += (d, m) =>
                {
                    clickedDisplay = d;
                    clickedMix = m;
                };
                panel.ShowSentence("Place words", "Translation", false, display, mix);

                Assert.AreEqual(8, panel.VisibleDisplayCount);
                var slot7 = panel.GetComponentsInChildren<Button>(true).First(b => b.name == "Display7");
                slot7.onClick.Invoke();
                Assert.AreEqual(7, clickedDisplay);
                Assert.AreEqual(-1, clickedMix);
            }
            finally
            {
                Object.DestroyImmediate(panelObject);
            }
        }
    }
}
