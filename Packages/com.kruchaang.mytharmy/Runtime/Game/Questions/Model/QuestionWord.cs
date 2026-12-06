using System.Collections.Generic;

namespace MythArmy
{
    public class QuestionWord
    {
        public string Key;
        public string Section;
        public string LearnWord;
        public string Phonetics;
        public Dictionary<string, string> Translations = new Dictionary<string, string>();
        public string SoundPath;

        public string Translation(string language)
        {
            return Translations.TryGetValue(LanguageMap.Code(language), out var text) && !string.IsNullOrEmpty(text)
                ? text
                : Translations.TryGetValue("en", out var english) ? english : Key;
        }
    }
}
