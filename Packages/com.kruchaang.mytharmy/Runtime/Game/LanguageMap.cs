using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythArmy
{
    public static class LanguageMap
    {
        public const string Fallback = "English";

        static readonly Dictionary<string, string> Columns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "English", "English" },
            { "Russian", "Russian" },
            { "Thai", "Thai" },
            { "German", "German" },
            { "French", "French" },
            { "ChineseSimplified", "ChineseSimplified" },
            { "ChineseTraditional", "ChineseTraditional" },
            { "Malay", "Malay" },
            { "Indonesian", "Indonesian" },
            { "Korean", "Korean" },
            { "Japanese", "Japanese" },
            { "Lao", "Lao" },
            { "Vietnamese", "Vietnamese" },
            { "en", "English" },
            { "ru", "Russian" },
            { "th", "Thai" },
            { "de", "German" },
            { "fr", "French" },
            { "zh-CN", "ChineseSimplified" },
            { "zh-TW", "ChineseTraditional" },
            { "ms", "Malay" },
            { "id", "Indonesian" },
            { "ko", "Korean" },
            { "ja", "Japanese" },
            { "lo", "Lao" },
            { "vi", "Vietnamese" },
            { "Chinese", "ChineseSimplified" }
        };

        public static string ColumnName(string language)
        {
            return language != null && Columns.TryGetValue(language.Trim(), out var column) ? column : Fallback;
        }

        static readonly Dictionary<string, string> Codes = new Dictionary<string, string>
        {
            { "English", "en" },
            { "Russian", "ru" },
            { "Thai", "th" },
            { "German", "de" },
            { "French", "fr" },
            { "ChineseSimplified", "zh-CN" },
            { "ChineseTraditional", "zh-TW" },
            { "Malay", "ms" },
            { "Indonesian", "id" },
            { "Korean", "ko" },
            { "Japanese", "ja" },
            { "Lao", "lo" },
            { "Vietnamese", "vi" }
        };

        public static string Code(string language)
        {
            return Codes[ColumnName(language)];
        }

        public static string ColumnName(SystemLanguage language)
        {
            return ColumnName(language.ToString());
        }
    }
}
