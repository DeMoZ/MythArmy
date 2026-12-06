namespace MythArmy
{
    public interface IQuestionContentSource
    {
        bool IsLoaded { get; }
        IQuestionContent Content { get; }
        IProgressLog Progress { get; }
        void Retry();
    }
}
