using System;

namespace MythArmy
{
    public interface IQuestionSession
    {
        event Action<AnswerResult> Answered;
        event Action Closed;
        bool IsOpen { get; }
        void Close();
    }
}
