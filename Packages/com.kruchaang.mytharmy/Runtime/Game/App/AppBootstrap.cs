using KruChaang.Games;
using TMPro;
using UnityEngine;

namespace MythArmy
{
    public class AppBootstrap : MonoBehaviour
    {
        const float HeapLogSeconds = 10f;

        [SerializeField] GameObject entryPrefab;
        [SerializeField] RectTransform gameRoot;
        [SerializeField] TextAsset localizationCsv;
        [SerializeField] GameTheme theme;

        LocalGameServices services;
        GameObject instance;
        MythArmyGame game;
        SdkHostLink link;
        GameHostEvents hostEvents;
        bool logHeap;
        float nextHeapLog;

        void Start()
        {
            var url = Application.absoluteURL ?? string.Empty;
            logHeap = AppFlow.IsDev(url);
            AddDefaultFallback();
            var table = localizationCsv != null ? LocalizationTable.Parse(localizationCsv.text) : null;
            services = CreateServices(url, table, LanguageMap.ColumnName(Application.systemLanguage));
            instance = Instantiate(entryPrefab);
            game = instance.GetComponent<MythArmyGame>();
            game.FillCaps = services.FillCaps;
            game.Launch(services, gameRoot);
            link = new SdkHostLink(url, Time.realtimeSinceStartup, services.Audio, services.SetLanguage, logTraffic: logHeap);
            link.Started += OnHostStarted;
            if (link.Launch.HasValue)
            {
                OnHostStarted(link.Launch.Value);
            }

            services.ExitRequested += OnServiceExit;
            hostEvents = new GameHostEvents(link, services.Save, game.Store, OnPaused, game.RequestExit);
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
            link?.Tick(Time.realtimeSinceStartup);
            if (logHeap && Time.unscaledTime >= nextHeapLog)
            {
                nextHeapLog = Time.unscaledTime + HeapLogSeconds;
                Debug.Log($"MYTHARMY heap {MythArmyMemory.HeapBytes / 1048576f:F1} MB");
            }
        }

        void OnHostStarted(HostLaunch launch)
        {
            services.IsHosted = true;
            services.Player.IsGuest = launch.IsGuest;
            services.Player.LearnLanguage = launch.LearnLang;
            game.RefreshHosted();
        }

        void OnServiceExit()
        {
            link?.Exit(services.LastExitReason);
        }

        void OnPaused(bool paused)
        {
            game.SetPaused(paused);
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
