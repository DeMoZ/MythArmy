using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace MythArmy
{
    public class ContentBase
    {
        public const int SchemaVersion = 1;

        public string ContentVersion;
        public string LearnLanguage;
        public List<QuestionWord> Words = new List<QuestionWord>();
        public List<QuestionSentence> Sentences = new List<QuestionSentence>();

        public static ContentBase Parse(string json)
        {
            var root = JObject.Parse(json);
            var schema = (int?)root["schema"] ?? 0;
            if (schema != SchemaVersion)
            {
                throw new FormatException($"Unknown content base schema {schema}");
            }

            var result = new ContentBase
            {
                ContentVersion = (string)root["contentVersion"],
                LearnLanguage = (string)root["learnLanguage"]
            };
            var byKey = new Dictionary<string, QuestionWord>();
            foreach (var item in (JArray)root["words"] ?? new JArray())
            {
                var word = new QuestionWord
                {
                    Key = (string)item["key"],
                    LearnWord = (string)item["learnWord"],
                    Phonetics = (string)item["phonetics"],
                    Translations = ReadTranslations(item["translations"]),
                    SoundPath = (string)item["media"]?["sound"]?["female"] ?? (string)item["media"]?["sound"]?["male"]
                };
                byKey[word.Key] = word;
            }

            foreach (var section in (JArray)root["books"]?["vocabulary"] ?? new JArray())
            {
                var name = (string)section["key"];
                foreach (var lesson in (JArray)section["lessons"] ?? new JArray())
                {
                    foreach (var key in lesson)
                    {
                        if (byKey.TryGetValue((string)key, out var word) && !result.Words.Contains(word))
                        {
                            word.Section = name;
                            result.Words.Add(word);
                        }
                    }
                }
            }

            foreach (var word in byKey.Values)
            {
                if (!result.Words.Contains(word))
                {
                    result.Words.Add(word);
                }
            }

            foreach (var item in (JArray)root["sentences"] ?? new JArray())
            {
                var sentence = new QuestionSentence
                {
                    Key = (string)item["key"],
                    Translations = ReadTranslations(item["translations"])
                };
                foreach (var part in (JArray)item["words"] ?? new JArray())
                {
                    sentence.Words.Add(new SentenceWord
                    {
                        WordKey = (string)part["wordKey"],
                        DisplayIndex = (int?)part["displayIndex"] ?? 0,
                        Modifiers = (int?)part["modifiers"] ?? 0
                    });
                }

                result.Sentences.Add(sentence);
            }

            return result;
        }

        static Dictionary<string, string> ReadTranslations(JToken token)
        {
            var result = new Dictionary<string, string>();
            if (token is JObject obj)
            {
                foreach (var property in obj.Properties())
                {
                    result[property.Name] = (string)property.Value;
                }
            }

            return result;
        }
    }
}
