namespace MythArmy
{
    public interface IGameServices
    {
        IPlayerInfo Player { get; }
        IQuestionService Questions { get; }
        ISaveStore Save { get; }
        IEntitlementStore Entitlements { get; }
        IGameTexts Texts { get; }
        IGameAudio Audio { get; }
        bool IsHosted { get; }
        void Exit(string reason);
        void RequestSignIn();
    }
}
