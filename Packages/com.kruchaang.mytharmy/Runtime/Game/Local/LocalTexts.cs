using System;
using KruChaang.Games;

namespace MythArmy
{
    public class LocalTexts : IGameTexts
    {
        readonly LocalizationTable table;
        string language;

        public LocalTexts(LocalizationTable table = null, string language = "English")
        {
            this.table = table;
            this.language = language;
        }

        public event Action Changed;

        public string Get(string key, string fallback)
        {
            return table != null && table.TryGet(key, language, out var text) ? text : fallback;
        }

        public void SetLanguage(string value)
        {
            language = value;
            Changed?.Invoke();
        }
    }
}
