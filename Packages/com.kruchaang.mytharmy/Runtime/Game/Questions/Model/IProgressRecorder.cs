using System.Collections.Generic;

namespace MythArmy
{
    public interface IProgressRecorder
    {
        void RecordWordAnswer(string key, bool isCorrect);
        void RecordSentenceAnswer(string key, bool isCorrect, IReadOnlyList<string> wrongWordKeys);
    }
}
