using System;
using System.Threading.Tasks;
using KruChaang.Games;
using SdkHostMode = KruChaang.Games.HostMode;

namespace MythArmy
{
    public class SdkPlayerInfo : IPlayerInfo
    {
        readonly PlayerSession session;
        readonly string defaultUiLanguage;

        public SdkPlayerInfo(PlayerSession session, string defaultUiLanguage = "English")
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.defaultUiLanguage = LanguageMap.ColumnName(defaultUiLanguage);
        }

        public bool IsGuest => session.IsGuest;

        public string UiLanguage => string.IsNullOrEmpty(session.UiLanguage)
            ? defaultUiLanguage
            : LanguageMap.ColumnName(session.UiLanguage);

        public string LearnLanguage => string.IsNullOrEmpty(session.LearnLanguage)
            ? "Thai"
            : session.LearnLanguage;
    }

    public class SdkGameServices : IGameServices
    {
        readonly PlayerSession session;
        readonly Action<string> onExit;

        public SdkGameServices(
            PlayerSession session,
            SdkHostMode hostMode,
            IQuestionPanel panel,
            IGameTexts texts,
            IGameAudio audio,
            Func<float> clock,
            Action<string> onExit = null,
            int starterWords = 50,
            float correctFeedbackSeconds = 0.8f,
            string gameId = BackendSaveStore.DefaultGameId,
            Func<DateTimeOffset> utcNow = null)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.onExit = onExit;
            Player = new SdkPlayerInfo(session);
            Texts = texts ?? throw new ArgumentNullException(nameof(texts));
            Audio = audio ?? throw new ArgumentNullException(nameof(audio));
            Progress = new ProgressStore(session.Backend, Player.LearnLanguage, utcNow);
            ContentSource = new ContentQuestionSource(session.Content, Progress);
            Questions = new QuestionService(panel, ContentSource, Player, Texts, Audio, starterWords, correctFeedbackSeconds);
            SaveStore = new BackendSaveStore(session.Backend, clock, gameId);
            EntitlementStore = new BackendEntitlements(session, hostMode);
        }

        public IPlayerInfo Player { get; }
        public IQuestionService Questions { get; }
        public ISaveStore Save => SaveStore;
        public IEntitlementStore Entitlements => EntitlementStore;
        public IGameTexts Texts { get; }
        public IGameAudio Audio { get; }
        public bool IsHosted => session.IsHosted;
        public ContentQuestionSource ContentSource { get; }
        public ProgressStore Progress { get; }
        public BackendSaveStore SaveStore { get; }
        public BackendEntitlements EntitlementStore { get; }

        public async Task LoadAsync()
        {
            await SaveStore.LoadAsync();
            await EntitlementStore.LoadAsync();
            await Progress.LoadAsync();
            await ContentSource.LoadAsync();
        }

        public void Tick(float now)
        {
            SaveStore.Tick(now);
        }

        public void Exit(string reason)
        {
            Progress.Flush();
            onExit?.Invoke(reason);
        }

        public void RequestSignIn()
        {
            Progress.Flush();
            session.RequestSignIn();
        }
    }
}
