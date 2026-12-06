using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class TestContent : IQuestionContent
    {
        public List<QuestionWord> WordList = new List<QuestionWord>();
        public List<QuestionSentence> SentenceList = new List<QuestionSentence>();
        public List<string> LoadedSounds = new List<string>();
        public AudioClip Clip;

        public IReadOnlyList<QuestionWord> Words => WordList;
        public IReadOnlyList<QuestionSentence> Sentences => SentenceList;

        public Awaitable<AudioClip> LoadSoundAsync(string path)
        {
            LoadedSounds.Add(path);
            var source = new AwaitableCompletionSource<AudioClip>();
            source.SetResult(Clip);
            return source.Awaitable;
        }

        public static string Key(int i) => $"w{i:D3}";

        public QuestionWord AddWord(int i, string section = "S", bool sound = false, string translation = null)
        {
            var word = new QuestionWord
            {
                Key = Key(i),
                Section = section,
                LearnWord = $"th{i}",
                Phonetics = $"ph{i}",
                SoundPath = sound ? $"snd/{Key(i)}.mp3" : null
            };
            word.Translations["en"] = translation ?? $"t{i}";
            WordList.Add(word);
            return word;
        }

        public void AddWords(int count, string section = "S")
        {
            for (var i = WordList.Count; i < count; i++)
            {
                AddWord(i, section);
            }
        }

        public QuestionSentence AddSentence(string key, params int[] wordIndexes)
        {
            var sentence = new QuestionSentence { Key = key };
            sentence.Translations["en"] = $"sentence {key}";
            for (var i = 0; i < wordIndexes.Length; i++)
            {
                sentence.Words.Add(new SentenceWord { WordKey = Key(wordIndexes[i]), DisplayIndex = i });
            }

            SentenceList.Add(sentence);
            return sentence;
        }

        public static ProgressEntry Entry(string key, float mark, int day = 1)
        {
            return new ProgressEntry { Key = key, Mark = mark, UtcTime = new DateTime(2026, 11, day, 0, 0, 0, DateTimeKind.Utc) };
        }
    }
}
