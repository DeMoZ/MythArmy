using System;
using KruChaang.Games;
using TMPro;
using UnityEngine;

namespace MythArmy
{
    public class AppBootstrap : MonoBehaviour
    {
        const float HeapLogSeconds = 10f;
        const float DebugRefreshSeconds = 1f;

        [SerializeField] GameObject appPrefab;
        [SerializeField] GameObject entryPrefab;
        [SerializeField] GameObject questionPanelPrefab;
        [SerializeField] SampleContent sampleContent;
        [SerializeField] MythArmyConfig config;
        [SerializeField] RectTransform gameRoot;
        [SerializeField] TextAsset localizationCsv;
        [SerializeField] GameTheme theme;
        [SerializeField] string editorUrlOverride;

        LocalGameServices services;
        GameUi appUi;
        MythArmyAppView appView;
        QuestionPanelView questionPanel;
        GameObject instance;
        MythArmyGame game;
        SdkHostLink link;
        AppFlow flow;
        GameHostEvents hostEvents;
        DevProbe probe;
        bool isDev;
        bool hosted;
        bool launched;
        float nextHeapLog;
        float nextDebugRefresh;

        void Start()
        {
            var url = ResolveUrl();
            isDev = AppFlow.IsDev(url);
            AddDefaultFallback();
            var table = localizationCsv != null ? LocalizationTable.Parse(localizationCsv.text) : null;
            services = CreateServices(url, table, LanguageMap.ColumnName(Application.systemLanguage));
            appUi = new GameUi(services.Texts, theme);

            if (appPrefab != null && gameRoot != null)
            {
                var appObject = Instantiate(appPrefab, gameRoot.parent != null ? gameRoot.parent : gameRoot, false);
                appView = appObject.GetComponent<MythArmyAppView>();
                appView.Bind(appUi);
                appView.PreviewClicked += OnPreviewClicked;
                appView.RetryClicked += OnRetryClicked;
                appView.SetDebugLabel(string.Empty);
                appView.transform.SetAsLastSibling();
            }

            if (questionPanelPrefab != null && sampleContent != null)
            {
                var panelObject = Instantiate(questionPanelPrefab, gameRoot, false);
                questionPanel = panelObject.GetComponent<QuestionPanelView>();
                questionPanel.ApplyTheme(theme);
                questionPanel.Hide();
                services.ConfigurePanel(questionPanel, sampleContent, config);
                services.UsePanel = true;
            }

            link = new SdkHostLink(url, Time.realtimeSinceStartup, services.Audio, OnLanguageFromHost, logTraffic: isDev);
            link.Started += OnHostStarted;
            flow = new AppFlow(link, isDev);
            flow.Changed += OnFlowChanged;
            services.ExitRequested += OnServiceExit;
            hostEvents = new GameHostEvents(link, services.Save, StoreGame, OnPaused, RequestGameExit);

            if (link.Launch.HasValue)
            {
                OnHostStarted(link.Launch.Value);
            }

            flow.Tick(Time.realtimeSinceStartup);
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
            flow?.Tick(Time.realtimeSinceStartup);
            if (isDev && Time.unscaledTime >= nextHeapLog)
            {
                nextHeapLog = Time.unscaledTime + HeapLogSeconds;
                Debug.Log($"MYTHARMY heap {MythArmyMemory.HeapBytes / 1048576f:F1} MB");
            }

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

        void OnLanguageFromHost(string language)
        {
            services.SetLanguage(language);
            if (appView != null && appUi != null)
            {
                appView.RefreshTexts(appUi);
            }
        }

        void OnHostStarted(HostLaunch launch)
        {
            hosted = true;
            services.IsHosted = true;
            services.Player.IsGuest = launch.IsGuest;
            services.Player.LearnLanguage = launch.LearnLang;
            game?.RefreshHosted();
            if (string.Equals(launch.Env, "dev", StringComparison.Ordinal))
            {
                RunDevProbeAsync(launch);
            }
            else
            {
                probe = null;
                appView?.SetDebugLabel(string.Empty);
            }
        }

        async void RunDevProbeAsync(HostLaunch launch)
        {
            probe = new DevProbe();
            var apiUrl = link.Bridge != null ? link.Bridge.Launch?.ApiUrl : null;
            await probe.RunAsync(link.Mode, launch, link.Bridge?.Protocol, apiUrl);
            if (this != null && appView != null && probe != null && probe.IsActive)
            {
                appView.SetDebugLabel(probe.FormatLabel(MythArmyMemory.HeapBytes / 1048576f));
            }
        }

        void OnPreviewClicked()
        {
            if (flow != null && flow.StartPreview())
            {
                if (isDev)
                {
                    probe = DevProbe.CreatePreview();
                    appView?.SetDebugLabel(probe.FormatLabel(MythArmyMemory.HeapBytes / 1048576f));
                }
            }
        }

        void OnRetryClicked()
        {
            flow?.Retry();
        }

        void OnFlowChanged(AppState state)
        {
            SyncView();
            if (state == AppState.Loading)
            {
                LaunchGame();
                flow.LoadFinished(true);
            }
        }

        void SyncView()
        {
            if (appView != null && flow != null)
            {
                appView.ShowState(flow.State, flow.PreviewAvailable);
                appView.transform.SetAsLastSibling();
            }
        }

        void LaunchGame()
        {
            if (launched)
            {
                return;
            }

            launched = true;
            instance = Instantiate(entryPrefab);
            game = instance.GetComponent<MythArmyGame>();
            game.FillCaps = services.FillCaps;
            game.Launch(services, gameRoot);
            if (hosted)
            {
                game.RefreshHosted();
            }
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

        void OnServiceExit()
        {
            link?.Exit(services.LastExitReason);
        }

        void OnPaused(bool paused)
        {
            game?.SetPaused(paused);
            AudioListener.pause = paused;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && services != null)
            {
                services.Save.Flush();
            }
        }

        void OnDestroy()
        {
            hostEvents?.Dispose();
            if (appView != null)
            {
                appView.PreviewClicked -= OnPreviewClicked;
                appView.RetryClicked -= OnRetryClicked;
            }

            if (flow != null)
            {
                flow.Changed -= OnFlowChanged;
            }

            if (link != null)
            {
                link.Started -= OnHostStarted;
                link.Dispose();
            }

            if (services != null)
            {
                services.ExitRequested -= OnServiceExit;
                services.Audio.Dispose();
            }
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
