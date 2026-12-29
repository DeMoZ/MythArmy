using System;
using KruChaang.Games;
using TMPro;
using UnityEngine;

namespace MythArmy.Dev
{
    public class DevBootstrap : MonoBehaviour
    {
        static readonly string[] Languages =
        {
            "English", "Russian", "German", "French", "ChineseSimplified", "ChineseTraditional", "Malay",
            "Indonesian", "Korean", "Japanese", "Lao", "Vietnamese"
        };

        static readonly PurchaseOutcome[] Results =
        {
            PurchaseOutcome.Success, PurchaseOutcome.Cancelled, PurchaseOutcome.Failed
        };

        [SerializeField] GameObject entryPrefab;
        [SerializeField] GameObject questionPanelPrefab;
        [SerializeField] SampleContent sampleContent;
        [SerializeField] GameTheme theme;
        [SerializeField] RectTransform gameRoot;
        [SerializeField] TextAsset localizationCsv;
        [SerializeField] MythArmyConfig config;
        [SerializeField] TMP_FontAsset thaiRegular;
        [SerializeField] TMP_FontAsset thaiBold;

        LocalGameServices services;
        QuestionPanelView questionPanel;
        GameObject instance;
        MythArmyGame game;
        TMP_FontAsset defaultFont;
        bool panelOpen = true;
        bool exited;
        int languageIndex;
        int resultIndex;
        readonly int[] availabilityStates = new int[8];

        public LocalGameServices Services
        {
            get { return services; }
        }

        public MythArmyGame Game
        {
            get { return game; }
        }

        public QuestionPanelView QuestionPanel
        {
            get { return questionPanel; }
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
            services = new LocalGameServices(table, Languages[0]);
            AddDefaultFallback();
            ConfigureQuestionPanel();
            services.ExitRequested += OnExitRequested;
        }

        void Start()
        {
            Launch();
        }

        void OnDestroy()
        {
            if (services != null)
            {
                services.ExitRequested -= OnExitRequested;
                if (game != null)
                {
                    game.End();
                }

                services.Save.Flush();
                services.Audio.Dispose();
            }

            RemoveDefaultFallback();
        }

        public void Launch()
        {
            exited = false;
            instance = Instantiate(entryPrefab);
            game = instance.GetComponent<MythArmyGame>();
            game.Launch(services, gameRoot);
        }

        public void Relaunch()
        {
            EndGame();
            DestroyInstance();
            services.Save.Flush();
            Launch();
        }

        public void Restart(LocalizationTable table, string language)
        {
            EndGame();
            DestroyInstance();
            services.Save.Flush();
            services.ExitRequested -= OnExitRequested;
            services.Audio.Dispose();
            services = new LocalGameServices(table, language);
            ConfigureQuestionPanel();
            services.ExitRequested += OnExitRequested;
            Launch();
        }

        void ConfigureQuestionPanel()
        {
            if (questionPanelPrefab == null || sampleContent == null)
            {
                return;
            }

            if (questionPanel == null)
            {
                var panelObject = Instantiate(questionPanelPrefab, gameRoot, false);
                questionPanel = panelObject.GetComponent<QuestionPanelView>();
                questionPanel.ApplyTheme(theme);
                questionPanel.Hide();
            }

            services.ConfigurePanel(questionPanel, sampleContent, config);
        }

        public void ResetSave()
        {
            EndGame();
            DestroyInstance();
            services.Save.Clear();
            Launch();
        }

        public void CycleLanguage()
        {
            languageIndex = (languageIndex + 1) % Languages.Length;
            services.SetLanguage(Languages[languageIndex]);
        }

        public void CycleAvailability(int tier)
        {
            availabilityStates[tier] = (availabilityStates[tier] + 1) % 4;
            var preset = config.Presets[tier];
            var state = (QuestionAvailabilityState)availabilityStates[tier];
            var minWords = state == QuestionAvailabilityState.NeedsPlayedSentences ? preset.WordsToPlace : 0;
            services.Questions.SetAvailability(preset, new QuestionAvailability(state, minWords));
            if (game != null && game.Controller != null)
            {
                game.RunScreen.RefreshRows();
            }
        }

        void EndGame()
        {
            if (game != null)
            {
                game.End();
            }
        }

        void OnExitRequested()
        {
            EndGame();
            services.Save.Flush();
            DestroyInstance();
            exited = true;
        }

        void DestroyInstance()
        {
            if (questionPanel != null)
            {
                questionPanel.Hide();
                questionPanel.transform.SetParent(gameRoot != null ? gameRoot : transform, false);
            }

            if (instance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(instance);
                }
                else
                {
                    DestroyImmediate(instance);
                }

                instance = null;
            }

            game = null;
        }

        void OnApplicationQuit()
        {
            if (services != null && game != null)
            {
                game.End();
                services.Save.Flush();
            }
        }

        void AddDefaultFallback()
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
            if (font != null && !font.fallbackFontAssetTable.Contains(defaultFont))
            {
                font.fallbackFontAssetTable.Add(defaultFont);
            }
        }

        void RemoveDefaultFallback()
        {
            if (defaultFont != null)
            {
                RemoveFallback(thaiRegular);
                RemoveFallback(thaiBold);
            }
        }

        void RemoveFallback(TMP_FontAsset font)
        {
            if (font != null)
            {
                font.fallbackFontAssetTable.Remove(defaultFont);
            }
        }

        void OnGUI()
        {
            if (services == null)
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
            var unlocked = services.Entitlements.Has(RunController.ProductId);
            if (GUILayout.Button($"Unlock: {(unlocked ? "granted" : "not granted")}"))
            {
                if (unlocked)
                {
                    services.Entitlements.Revoke(RunController.ProductId);
                }
                else
                {
                    services.Entitlements.Grant(RunController.ProductId);
                }
            }

            if (GUILayout.Button($"CanPurchase: {services.Entitlements.CanPurchase}"))
            {
                services.Entitlements.CanPurchase = !services.Entitlements.CanPurchase;
                RefreshPanels();
            }

            if (GUILayout.Button($"Hosted: {services.IsHosted}"))
            {
                services.IsHosted = !services.IsHosted;
                if (game != null && game.Controller != null)
                {
                    game.RefreshHosted();
                }
            }

            if (GUILayout.Button($"Guest: {services.Player.IsGuest}"))
            {
                services.Player.IsGuest = !services.Player.IsGuest;
                RefreshPanels();
            }

            if (GUILayout.Button($"Purchase result: {Results[resultIndex]}"))
            {
                resultIndex = (resultIndex + 1) % Results.Length;
                services.Entitlements.OutcomeToReturn = Results[resultIndex];
            }

            if (GUILayout.Button($"Language: {Languages[languageIndex]}"))
            {
                CycleLanguage();
            }

            if (questionPanel != null && GUILayout.Button($"Questions: {(services.UsePanel ? "Panel" : "Scripted")}"))
            {
                services.UsePanel = !services.UsePanel;
                RefreshPanels();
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
                services.Questions.AnswerNext(true);
            }

            if (GUILayout.Button("Wrong"))
            {
                services.Questions.AnswerNext(false);
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button("Reset save"))
            {
                ResetSave();
            }

            if (GUILayout.Button("Reload save"))
            {
                services.Save.Reload();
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
