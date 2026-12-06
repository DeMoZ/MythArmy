namespace MythArmy.Game.Tests
{
    public class FakeContentSource : IQuestionContentSource
    {
        public IQuestionContent Content { get; set; }
        public IProgressLog Progress { get; set; }
        public int RetryCount { get; private set; }
        public IQuestionContent LoadOnRetry;

        public bool IsLoaded => Content != null;

        public void Retry()
        {
            RetryCount++;
            if (LoadOnRetry != null)
            {
                Content = LoadOnRetry;
            }
        }
    }
}
