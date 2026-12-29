using System;

namespace MythArmy.Game.Tests
{
    public class FakeGameServices : IGameServices
    {
        public FakeGameServices()
        {
            FakePlayer = new LocalPlayerInfo();
            FakeQuestions = new ScriptedQuestionService();
            FakeSave = new FakeSaveStore();
            FakeEntitlements = new FakeEntitlementStore();
            FakeTexts = new LocalTexts();
            FakeAudio = new LocalAudio();
        }

        public LocalPlayerInfo FakePlayer { get; }
        public ScriptedQuestionService FakeQuestions { get; }
        public FakeSaveStore FakeSave { get; }
        public FakeEntitlementStore FakeEntitlements { get; }
        public LocalTexts FakeTexts { get; }
        public LocalAudio FakeAudio { get; }

        public bool IsHosted { get; set; }
        public bool HasStandaloneAccount { get; set; }
        public bool IsFlushingProgress { get; set; }
        public int ProgressFlushCount { get; private set; }
        public int ExitCount { get; private set; }

        public IPlayerInfo Player => FakePlayer;
        public IQuestionService QuestionsOverride { get; set; }
        public IQuestionService Questions => QuestionsOverride ?? FakeQuestions;
        public ISaveStore Save => FakeSave;
        public IEntitlementStore Entitlements => FakeEntitlements;
        public IGameTexts Texts => FakeTexts;
        public IGameAudio Audio => FakeAudio;

        public event Action SignInRequested;

        public string LastExitReason { get; private set; }

        public void Exit(string reason)
        {
            ExitCount++;
            LastExitReason = reason;
        }

        public void RequestSignIn()
        {
            SignInRequested?.Invoke();
        }

        public void FlushProgress()
        {
            ProgressFlushCount++;
        }

        public void ContinueWithGoogle()
        {
        }

        public void SignOut()
        {
        }
    }
}
