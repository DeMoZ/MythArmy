using System.Collections.Generic;

namespace MythArmy
{
    public class BuiltQuestion
    {
        public QuestionKind Kind;
        public string Key;
        public QuestionWord Word;
        public List<QuestionWord> Options = new List<QuestionWord>();
        public int CorrectIndex;
        public QuestionSentence Sentence;
        public List<string> CompareKeys = new List<string>();
        public List<string> DisplayKeys = new List<string>();
        public List<string> MixKeys = new List<string>();
    }
}
