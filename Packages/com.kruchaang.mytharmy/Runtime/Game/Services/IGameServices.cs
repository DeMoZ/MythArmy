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
        bool HasStandaloneAccount { get; }
        bool IsFlushingProgress { get; }
        void FlushProgress();
        void Exit(string reason);
        void RequestSignIn();
        void ContinueWithGoogle();
        void SignOut();
    }
}
