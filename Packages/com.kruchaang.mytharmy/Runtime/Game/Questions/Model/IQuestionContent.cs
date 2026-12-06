using System.Collections.Generic;
using UnityEngine;

namespace MythArmy
{
    public interface IQuestionContent
    {
        IReadOnlyList<QuestionWord> Words { get; }
        IReadOnlyList<QuestionSentence> Sentences { get; }
        Awaitable<AudioClip> LoadSoundAsync(string path);
    }
}
