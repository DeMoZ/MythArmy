namespace MythArmy
{
    public interface IQuestionContentSource
    {
        event System.Action Loaded;
        bool IsLoaded { get; }
        IQuestionContent Content { get; }
        IProgressLog Progress { get; }
        void Retry();
    }
}
