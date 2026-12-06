using System.Collections.Generic;

namespace MythArmy
{
    public class SentenceWord
    {
        public string WordKey;
        public int DisplayIndex;
        public int Modifiers;
    }

    public class QuestionSentence
    {
        public string Key;
        public Dictionary<string, string> Translations = new Dictionary<string, string>();
        public List<SentenceWord> Words = new List<SentenceWord>();

        public string Translation(string language)
        {
            return Translations.TryGetValue(LanguageMap.Code(language), out var text) && !string.IsNullOrEmpty(text)
                ? text
                : Translations.TryGetValue("en", out var english) ? english : Key;
        }
    }
}
