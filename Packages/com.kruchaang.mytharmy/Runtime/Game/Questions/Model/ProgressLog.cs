using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace MythArmy
{
    public class ProgressLog : IProgressLog
    {
        readonly Dictionary<string, ProgressEntry> words = new Dictionary<string, ProgressEntry>();
        readonly Dictionary<string, ProgressEntry> sentences = new Dictionary<string, ProgressEntry>();

        public IReadOnlyDictionary<string, ProgressEntry> Words => words;
        public IReadOnlyDictionary<string, ProgressEntry> Sentences => sentences;

        public static ProgressLog Parse(string json)
        {
            var root = JObject.Parse(json);
            var result = new ProgressLog();
            Read((JArray)root["words"], result.words);
            Read((JArray)root["sentences"], result.sentences);
            return result;
        }

        public void Set(bool sentence, ProgressEntry entry)
        {
            (sentence ? sentences : words)[entry.Key] = entry;
        }

        static void Read(JArray items, Dictionary<string, ProgressEntry> target)
        {
            foreach (var item in items ?? new JArray())
            {
                var entry = new ProgressEntry
                {
                    Key = (string)item["key"],
                    Mark = (float?)item["mark"] ?? 0f,
                    SuccessSequence = (int?)item["successSequence"] ?? 0,
                    UtcTime = DateTime.Parse((string)item["utcTime"] ?? "1970-01-01T00:00:00Z", CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal)
                };
                foreach (var answer in (JArray)item["answers"] ?? new JArray())
                {
                    entry.Answers.Add((bool)answer);
                }

                target[entry.Key] = entry;
            }
        }
    }
}
