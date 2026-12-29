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

        public string LearnLanguage => "Thai";
    }

    public class SdkGameServices : IGameServices
    {
        readonly PlayerSession session;
        readonly Action<string> onExit;
        readonly Action onContinueWithGoogle;
        readonly Action onSignOut;
        bool abandoned;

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
            Func<DateTimeOffset> utcNow = null,
            Action onContinueWithGoogle = null,
            Action onSignOut = null,
            string defaultUiLanguage = "English")
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.onExit = onExit;
            this.onContinueWithGoogle = onContinueWithGoogle;
            this.onSignOut = onSignOut;
            Player = new SdkPlayerInfo(session, defaultUiLanguage);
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
        public bool HasStandaloneAccount => !session.IsHosted;
        public bool IsFlushingProgress => !abandoned && Progress.IsPosting;
        public ContentQuestionSource ContentSource { get; }
        public ProgressStore Progress { get; }
        public BackendSaveStore SaveStore { get; }
        public BackendEntitlements EntitlementStore { get; }

        public void Abandon()
        {
            abandoned = true;
            SaveStore.Abandon();
            Progress.Abandon();
        }

        public async Task LoadAsync()
        {
            await SaveStore.LoadAsync();
            await EntitlementStore.LoadAsync();
            await Progress.LoadAsync();
            await ContentSource.LoadAsync();
        }

        public void Tick(float now)
        {
            if (!abandoned)
            {
                SaveStore.Tick(now);
            }
        }

        public void FlushProgress()
        {
            if (!abandoned)
            {
                Progress.Flush();
            }
        }

        public void Exit(string reason)
        {
            if (!abandoned)
            {
                Progress.Flush();
            }

            onExit?.Invoke(reason);
        }

        public void RequestSignIn()
        {
            if (!abandoned)
            {
                Progress.Flush();
            }

            session.RequestSignIn();
        }

        public void ContinueWithGoogle()
        {
            onContinueWithGoogle?.Invoke();
        }

        public void SignOut()
        {
            onSignOut?.Invoke();
        }
    }
}
