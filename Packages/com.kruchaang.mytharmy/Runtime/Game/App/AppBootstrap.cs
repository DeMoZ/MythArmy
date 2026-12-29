using System;
using KruChaang.Games;
using TMPro;
using UnityEngine;
using SdkHostMode = KruChaang.Games.HostMode;

namespace MythArmy
{
    public class AppBootstrap : MonoBehaviour
    {
        const float HeapLogSeconds = 10f;
        const float DebugRefreshSeconds = 1f;
        const string DefaultGoogleClientId = "461225971806-k8i5gv2rl3nn4f4nq9imqgem09j8nn5k.apps.googleusercontent.com";

        [SerializeField] GameObject appPrefab;
        [SerializeField] GameObject entryPrefab;
        [SerializeField] GameObject questionPanelPrefab;
        [SerializeField] SampleContent sampleContent;
        [SerializeField] MythArmyConfig config;
        [SerializeField] RectTransform gameRoot;
        [SerializeField] TextAsset localizationCsv;
        [SerializeField] GameTheme theme;
        [SerializeField] string googleWebClientId = DefaultGoogleClientId;
        [SerializeField] string editorUrlOverride;

        LocalizationTable localizationTable;
        LocalTexts texts;
        LocalAudio audio;
        GameUi appUi;
        MythArmyAppView appView;
        QuestionPanelView questionPanel;
        GameObject instance;
        MythArmyGame game;
        SdkHostLink link;
        AppSessionController sessionController;
        GameHostEvents hostEvents;
        bool isDev;
        string url;
        string initialLanguage;
        float nextHeapLog;
        float nextDebugRefresh;

        void Start()
        {
            url = ResolveUrl();
            isDev = AppFlow.IsDev(url);
            AddDefaultFallback();
            localizationTable = localizationCsv != null ? LocalizationTable.Parse(localizationCsv.text) : null;
            initialLanguage = LanguageMap.ColumnName(Application.systemLanguage);
            texts = new LocalTexts(localizationTable, initialLanguage);
            audio = new LocalAudio();
            appUi = new GameUi(texts, theme);

            if (appPrefab != null && gameRoot != null)
            {
                var appObject = Instantiate(appPrefab, gameRoot.parent != null ? gameRoot.parent : gameRoot, false);
                appView = appObject.GetComponent<MythArmyAppView>();
                appView.Bind(appUi);
                appView.GoogleClicked += OnGoogleClicked;
                appView.GuestClicked += OnGuestClicked;
                appView.PreviewClicked += OnPreviewClicked;
                appView.RetryClicked += OnRetryClicked;
                appView.SetDebugLabel(string.Empty);
                appView.transform.SetAsLastSibling();
            }

            if (questionPanelPrefab != null)
            {
                var panelObject = Instantiate(questionPanelPrefab, gameRoot, false);
                questionPanel = panelObject.GetComponent<QuestionPanelView>();
                questionPanel.ApplyTheme(theme);
                questionPanel.Hide();
            }

            link = new SdkHostLink(url, Time.realtimeSinceStartup, audio, OnLanguageFromHost, logTraffic: isDev);
            var options = new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                GoogleWebClientId = googleWebClientId,
                EditorEnvironment = isDev ? GameEnvironment.Dev : GameEnvironment.Production
            };
            sessionController = new AppSessionController(
                link,
                isDev,
                options,
                CreateSdkServices,
                CreatePreviewServices,
                () => Time.realtimeSinceStartup,
                LaunchGame,
                TeardownGame,
                StoreGame,
                RefreshAccount);
            sessionController.StateChanged += OnStateChanged;
            sessionController.UiChanged += OnUiChanged;
            sessionController.Start(Time.realtimeSinceStartup);
            SyncView();
        }

        public static LocalGameServices CreateServices(string url, LocalizationTable table, string language)
        {
            var created = new LocalGameServices(table, language);
            created.Entitlements.CanPurchase = false;
            created.FillCaps = AppFlow.IsDev(url) && url.Contains("fillcaps");
            return created;
        }

        void Update()
        {
            sessionController?.Tick(Time.realtimeSinceStartup);
            if (isDev && Time.unscaledTime >= nextHeapLog)
            {
                nextHeapLog = Time.unscaledTime + HeapLogSeconds;
                Debug.Log($"MYTHARMY heap {MythArmyMemory.HeapBytes / 1048576f:F1} MB");
            }

            var probe = sessionController?.Probe;
            if (probe != null && probe.IsActive && appView != null && Time.unscaledTime >= nextDebugRefresh)
            {
                nextDebugRefresh = Time.unscaledTime + DebugRefreshSeconds;
                appView.SetDebugLabel(probe.FormatLabel(MythArmyMemory.HeapBytes / 1048576f));
            }
        }

        string ResolveUrl()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(editorUrlOverride))
            {
                return editorUrlOverride;
            }
#endif
            return Application.absoluteURL ?? string.Empty;
        }

        SdkGameServices CreateSdkServices(PlayerSession session, SdkHostMode hostMode)
        {
            if (!string.IsNullOrEmpty(session.UiLanguage))
            {
                texts.SetLanguage(LanguageMap.ColumnName(session.UiLanguage));
            }

            var starterWords = config != null ? config.StarterWords : 50;
            return new SdkGameServices(
                session,
                hostMode,
                questionPanel,
                texts,
                audio,
                () => Time.realtimeSinceStartup,
                reason => link?.Exit(reason),
                starterWords,
                0.8f,
                BackendSaveStore.DefaultGameId,
                onContinueWithGoogle: () => _ = sessionController.ContinueWithGoogleFromCampAsync(),
                onSignOut: () => _ = sessionController.SignOutFromCampAsync(),
                defaultUiLanguage: initialLanguage);
        }

        LocalGameServices CreatePreviewServices()
        {
            var local = CreateServices(url, localizationTable, LanguageMap.ColumnName(Application.systemLanguage));
            if (questionPanel != null && sampleContent != null)
            {
                local.ConfigurePanel(questionPanel, sampleContent, config);
                local.UsePanel = true;
            }

            local.ExitRequested += () => link?.Exit(local.LastExitReason);
            return local;
        }

        void OnLanguageFromHost(string language)
        {
            texts.SetLanguage(language);
            if (appView != null && appUi != null)
            {
                appView.RefreshTexts(appUi);
            }
        }

        void OnGoogleClicked()
        {
            _ = sessionController?.SignInWithGoogleAsync();
        }

        void OnGuestClicked()
        {
            _ = sessionController?.SignInAsGuestAsync();
        }

        void OnPreviewClicked()
        {
            sessionController?.StartPreview();
        }

        void OnRetryClicked()
        {
            _ = sessionController?.RetryAsync();
        }

        void OnStateChanged(AppState state)
        {
            SyncView();
        }

        void OnUiChanged()
        {
            SyncView();
        }

        void SyncView()
        {
            if (appView == null || sessionController == null)
            {
                return;
            }

            appView.ShowState(sessionController.State, sessionController.PreviewAvailable);
            appView.SetAuthState(sessionController.AuthBusy, sessionController.AuthError);
            var probe = sessionController.Probe;
            appView.SetDebugLabel(probe != null && probe.IsActive
                ? probe.FormatLabel(MythArmyMemory.HeapBytes / 1048576f)
                : string.Empty);
            appView.transform.SetAsLastSibling();
        }

        void LaunchGame(IGameServices activeServices)
        {
            TeardownGame();
            instance = Instantiate(entryPrefab);
            game = instance.GetComponent<MythArmyGame>();
            if (activeServices is LocalGameServices local)
            {
                game.FillCaps = local.FillCaps;
            }

            game.Launch(activeServices, gameRoot);
            hostEvents = new GameHostEvents(link, activeServices.Save, StoreGame, OnPaused, RequestGameExit, activeServices.FlushProgress);
            appView?.transform.SetAsLastSibling();
        }

        void TeardownGame()
        {
            AudioListener.pause = false;
            Time.timeScale = 1f;
            hostEvents?.Dispose();
            hostEvents = null;
            if (questionPanel != null)
            {
                questionPanel.Hide();
                questionPanel.transform.SetParent(gameRoot, false);
            }

            if (game != null)
            {
                game.End();
                game = null;
            }

            if (instance != null)
            {
                Destroy(instance);
                instance = null;
            }
        }

        void RefreshAccount()
        {
            game?.Controller?.RefreshAccount();
        }

        void StoreGame()
        {
            game?.Store();
        }

        void RequestGameExit(string reason)
        {
            if (game != null)
            {
                game.RequestExit(reason);
            }
            else
            {
                link?.Exit(reason);
            }
        }

        void OnPaused(bool paused)
        {
            game?.SetPaused(paused);
            AudioListener.pause = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && sessionController?.ActiveServices != null)
            {
                StoreGame();
                sessionController.ActiveServices.Save.Flush();
                sessionController.ActiveServices.FlushProgress();
            }
        }

        void OnDestroy()
        {
            AudioListener.pause = false;
            Time.timeScale = 1f;
            TeardownGame();
            if (appView != null)
            {
                appView.GoogleClicked -= OnGoogleClicked;
                appView.GuestClicked -= OnGuestClicked;
                appView.PreviewClicked -= OnPreviewClicked;
                appView.RetryClicked -= OnRetryClicked;
            }

            if (sessionController != null)
            {
                sessionController.StateChanged -= OnStateChanged;
                sessionController.UiChanged -= OnUiChanged;
                sessionController.Dispose();
            }

            link?.Dispose();
            audio?.Dispose();
        }

        void AddDefaultFallback()
        {
            var fallback = TMP_Settings.defaultFontAsset;
            if (fallback == null || theme == null)
            {
                return;
            }

            AddFallback(theme.Font, fallback);
            AddFallback(theme.BoldFont, fallback);
        }

        static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
        {
            if (font != null && !font.fallbackFontAssetTable.Contains(fallback))
            {
                font.fallbackFontAssetTable.Add(fallback);
            }
        }
    }
}
