using System;
using KruChaang.Games;
using KruChaang.Games.Testing;
using TMPro;
using UnityEngine;

namespace MythArmy.Dev
{
    public class DevBootstrap : MonoBehaviour
    {
        const string SaveKey = "MythArmy.Dev.Save";

        static readonly string[] Languages =
        {
            "English", "Russian", "German", "French", "ChineseSimplified", "ChineseTraditional", "Malay",
            "Indonesian", "Korean", "Japanese", "Lao", "Vietnamese"
        };

        static readonly PurchaseResult[] Results =
        {
            PurchaseResult.Success, PurchaseResult.Cancelled, PurchaseResult.Failed
        };

        [SerializeField] GameObject entryPrefab;
        [SerializeField] RectTransform gameRoot;
        [SerializeField] TextAsset localizationCsv;
        [SerializeField] MythArmyConfig config;
        [SerializeField] TMP_FontAsset thaiRegular;
        [SerializeField] TMP_FontAsset thaiBold;

        FakeGameHost host;
        GameObject instance;
        MythArmyGame game;
        TMP_FontAsset defaultFont;
        bool panelOpen = true;
        bool exited;
        int languageIndex;
        int resultIndex;
        readonly int[] availabilityStates = new int[8];

        public FakeGameHost Host
        {
            get { return host; }
        }

        public MythArmyGame Game
        {
            get { return game; }
        }

        public bool Exited
        {
            get { return exited; }
        }

        public string LocalizationCsv
        {
            get { return localizationCsv != null ? localizationCsv.text : string.Empty; }
        }

        void Awake()
        {
            var table = localizationCsv != null ? LocalizationTable.Parse(localizationCsv.text) : null;
            host = new FakeGameHost(table, Languages[0]);
            RestoreSave();
            AddThaiFallback();
            host.ExitRequested += OnExitRequested;
        }

        void Start()
        {
            Launch();
        }

        void OnDestroy()
        {
            if (host != null)
            {
                host.ExitRequested -= OnExitRequested;
                if (host.LaunchedGame != null)
                {
                    host.End();
                }

                PersistSave();
            }

            RemoveThaiFallback();
        }

        public void Launch()
        {
            exited = false;
            instance = Instantiate(entryPrefab);
            game = instance.GetComponent<MythArmyGame>();
            host.Launch(game, gameRoot);
        }

        public void Relaunch()
        {
            if (host.LaunchedGame != null)
            {
                host.End();
            }

            DestroyInstance();
            PersistSave();
            Launch();
        }

        public void Restart(LocalizationTable table, string language)
        {
            if (host.LaunchedGame != null)
            {
                host.End();
            }

            DestroyInstance();
            PersistSave();
            host.ExitRequested -= OnExitRequested;
            host = new FakeGameHost(table, language);
            RestoreSave();
            host.ExitRequested += OnExitRequested;
            Launch();
        }

        public void ResetSave()
        {
            if (host.LaunchedGame != null)
            {
                host.End();
            }

            DestroyInstance();
            host.FakeSave.Store(null);
            PlayerPrefs.DeleteKey(SaveKey);
            Launch();
        }

        public void CycleLanguage()
        {
            languageIndex = (languageIndex + 1) % Languages.Length;
            host.FakeLocalization.SetLanguage(Languages[languageIndex]);
        }

        public void CycleAvailability(int tier)
        {
            availabilityStates[tier] = (availabilityStates[tier] + 1) % 4;
            var preset = config.Presets[tier];
            var state = (QuestionAvailabilityState)availabilityStates[tier];
            var minWords = state == QuestionAvailabilityState.NeedsPlayedSentences ? preset.WordsToPlace : 0;
            host.FakeQuestions.SetAvailability(preset, new QuestionAvailability(state, minWords));
            if (game != null && game.Controller != null)
            {
                game.RunScreen.RefreshRows();
            }
        }

        void OnExitRequested()
        {
            PersistSave();
            DestroyInstance();
            exited = true;
        }

        void DestroyInstance()
        {
            if (instance != null)
            {
                Destroy(instance);
                instance = null;
            }

            game = null;
        }

        void RestoreSave()
        {
            var json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (json.Length > 0)
            {
                host.FakeSave.Store(JsonUtility.FromJson<GameSaveSlot>(json));
            }
        }

        void PersistSave()
        {
            var slot = host.FakeSave.Load();
            if (!string.IsNullOrEmpty(slot.Json))
            {
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(slot));
                PlayerPrefs.Save();
            }
        }

        void OnApplicationQuit()
        {
            if (host != null && host.LaunchedGame != null)
            {
                host.End();
                PersistSave();
            }
        }

        void AddThaiFallback()
        {
            defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont == null)
            {
                return;
            }

            AddFallback(thaiRegular);
            AddFallback(thaiBold);
        }

        void AddFallback(TMP_FontAsset font)
        {
            if (font != null && !defaultFont.fallbackFontAssetTable.Contains(font))
            {
                defaultFont.fallbackFontAssetTable.Add(font);
            }
        }

        void RemoveThaiFallback()
        {
            if (defaultFont != null)
            {
                defaultFont.fallbackFontAssetTable.Remove(thaiRegular);
                defaultFont.fallbackFontAssetTable.Remove(thaiBold);
            }
        }

        void OnGUI()
        {
            if (host == null)
            {
                return;
            }

            var scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = 230f;
            var x = Screen.width / scale - width - 4f;
            if (GUI.Button(new Rect(x, 4f, width, 26f), panelOpen ? "Dev panel [hide]" : "Dev panel [show]"))
            {
                panelOpen = !panelOpen;
            }

            if (!panelOpen)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(x, 34f, width, Screen.height / scale - 38f), GUI.skin.box);
            DrawPanel();
            GUILayout.EndArea();
        }

        void DrawPanel()
        {
            var unlocked = host.FakeEntitlements.Has(RunController.ProductId);
            if (GUILayout.Button($"Unlock: {(unlocked ? "granted" : "not granted")}"))
            {
                if (unlocked)
                {
                    host.FakeEntitlements.Revoke(RunController.ProductId);
                }
                else
                {
                    host.FakeEntitlements.Grant(RunController.ProductId);
                }
            }

            if (GUILayout.Button($"CanPurchase: {host.FakeEntitlements.CanPurchase}"))
            {
                host.FakeEntitlements.CanPurchase = !host.FakeEntitlements.CanPurchase;
                RefreshPanels();
            }

            if (GUILayout.Button($"Guest: {host.FakePlayer.IsGuest}"))
            {
                host.FakePlayer.IsGuest = !host.FakePlayer.IsGuest;
                RefreshPanels();
            }

            if (GUILayout.Button($"Purchase result: {Results[resultIndex]}"))
            {
                resultIndex = (resultIndex + 1) % Results.Length;
                host.FakeEntitlements.ResultToReturn = Results[resultIndex];
            }

            if (GUILayout.Button($"Language: {Languages[languageIndex]}"))
            {
                CycleLanguage();
            }

            GUILayout.Label("Availability by preset (tap to cycle)");
            for (var i = 0; i < availabilityStates.Length; i++)
            {
                if (GUILayout.Button($"T{i + 1}: {(QuestionAvailabilityState)availabilityStates[i]}"))
                {
                    CycleAvailability(i);
                }
            }

            GUILayout.Label("Fake question panel");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Right"))
            {
                host.FakeQuestions.AnswerNext(true);
            }

            if (GUILayout.Button("Wrong"))
            {
                host.FakeQuestions.AnswerNext(false);
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button("Reset save"))
            {
                ResetSave();
            }

            if (exited && GUILayout.Button("Game exited: launch again"))
            {
                Launch();
            }
        }

        void RefreshPanels()
        {
            if (game != null && game.Controller != null)
            {
                game.RunScreen.RefreshRows();
                if (game.PaywallPanel.IsShown)
                {
                    game.PaywallPanel.Refresh();
                }

                if (game.FellPanel.IsShown)
                {
                    game.FellPanel.Refresh();
                }
            }
        }
    }
}
