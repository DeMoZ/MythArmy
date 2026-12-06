using System.Collections.Generic;
using System.Linq;

namespace MythArmy
{
    public static class SentenceAnswerChecker
    {
        public static bool Check(IReadOnlyList<QuestionWord> compare, IReadOnlyList<QuestionWord> display, out List<QuestionWord> wrongWords)
        {
            var compareText = string.Join(string.Empty, compare.Select(word => word.LearnWord));
            var displayText = string.Join(string.Empty, display.Select(word => word.LearnWord));
            wrongWords = new List<QuestionWord>();
            for (var i = 0; i < display.Count && i < compare.Count; i++)
            {
                if (!string.Equals(compare[i].LearnWord, display[i].LearnWord))
                {
                    wrongWords.Add(compare[i]);
                    wrongWords.Add(display[i]);
                }
            }

            return string.Equals(compareText, displayText);
        }
    }
}
