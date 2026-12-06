namespace MythArmy.Game.Tests
{
    public class FakeContentSource : IQuestionContentSource
    {
        public IQuestionContent Content { get; set; }
        public IProgressLog Progress { get; set; }
        public int RetryCount { get; private set; }
        public IQuestionContent LoadOnRetry;

        public event System.Action Loaded;

        public void Load(IQuestionContent content)
        {
            Content = content;
            Loaded?.Invoke();
        }

        public bool IsLoaded => Content != null;

        public void Retry()
        {
            RetryCount++;
            if (LoadOnRetry != null)
            {
                Load(LoadOnRetry);
            }
        }
    }
}
