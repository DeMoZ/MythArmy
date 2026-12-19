using System;
using KruChaang.Games;

namespace MythArmy
{
    public class LocalGameServices : IGameServices
    {
        public LocalGameServices(LocalizationTable table = null, string language = "English")
        {
            Player = new LocalPlayerInfo { UiLanguage = language };
            Questions = new ScriptedQuestionService();
            Save = new LocalSave();
            Entitlements = new LocalEntitlements(Player);
            Texts = new LocalTexts(table, language);
            Audio = new LocalAudio();
        }

        public LocalPlayerInfo Player { get; }
        public ScriptedQuestionService Questions { get; }
        public LocalSave Save { get; }
        public LocalEntitlements Entitlements { get; }
        public LocalTexts Texts { get; }
        public LocalAudio Audio { get; }

        public bool IsHosted { get; set; }
        public bool FillCaps { get; set; }

        IPlayerInfo IGameServices.Player => Player;
        IQuestionService IGameServices.Questions => Questions;
        ISaveStore IGameServices.Save => Save;
        IEntitlementStore IGameServices.Entitlements => Entitlements;
        IGameTexts IGameServices.Texts => Texts;
        IGameAudio IGameServices.Audio => Audio;

        public event Action ExitRequested;
        public event Action SignInRequested;

        public void SetLanguage(string language)
        {
            Player.UiLanguage = language;
            Texts.SetLanguage(language);
        }

        public string LastExitReason { get; private set; }

        public void Exit(string reason)
        {
            LastExitReason = reason;
            ExitRequested?.Invoke();
        }

        public void RequestSignIn()
        {
            if (!Player.IsGuest)
            {
                return;
            }

            Player.IsGuest = false;
            SignInRequested?.Invoke();
            Exit("signin");
        }
    }
}
