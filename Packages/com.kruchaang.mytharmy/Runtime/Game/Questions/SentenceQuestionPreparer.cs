using System;
using System.Collections.Generic;
using System.Linq;

namespace MythArmy
{
    public class SentenceQuestionPreparer
    {
        public const string EmptyWordKey = "";
        const int GenderModifier = 4;

        readonly IQuestionContent content;
        readonly Random random;
        readonly Func<List<QuestionWord>> pool;

        public SentenceQuestionPreparer(IQuestionContent content, Random random, Func<List<QuestionWord>> pool)
        {
            this.content = content;
            this.random = random;
            this.pool = pool;
        }

        public BuiltQuestion Prepare(QuestionSentence sentence, QuestionPreset preset)
        {
            var words = content.Words.ToDictionary(word => word.Key);
            var question = new BuiltQuestion { Kind = QuestionKind.BuildSentence, Key = sentence.Key, Sentence = sentence };
            foreach (var part in sentence.Words)
            {
                question.CompareKeys.Add(FormKey(part, words));
            }

            var hidden = new HashSet<int>(PresetRules.SelectHiddenIndices(
                sentence.Words.Select(part => part.DisplayIndex).ToList(), preset.WordsToPlace));
            for (var i = 0; i < question.CompareKeys.Count; i++)
            {
                if (hidden.Contains(i))
                {
                    question.DisplayKeys.Add(EmptyWordKey);
                    question.MixKeys.Add(question.CompareKeys[i]);
                }
                else
                {
                    question.DisplayKeys.Add(question.CompareKeys[i]);
                }
            }

            AddExtraWords(question, preset.ExtraWords, words);
            return question;
        }

        public static string FormKey(SentenceWord part, Dictionary<string, QuestionWord> words)
        {
            if ((part.Modifiers & GenderModifier) == 0)
            {
                return part.WordKey;
            }

            var female = part.WordKey.Replace("_Polite male_", "_Polite female_").Replace("_Man I_", "_Woman I_");
            return words.ContainsKey(female) ? female : part.WordKey;
        }

        void AddExtraWords(BuiltQuestion question, int count, Dictionary<string, QuestionWord> words)
        {
            if (count > 0)
            {
                var spellings = new HashSet<string>(question.CompareKeys.Select(key => words[key].LearnWord));
                var sections = new HashSet<string>(question.CompareKeys.Select(key => words[key].Section));
                var candidates = pool().Where(word => !question.CompareKeys.Contains(word.Key)).ToList();
                var sameSection = candidates.Where(word => sections.Contains(word.Section)).ToList();
                var rest = candidates.Where(word => !sections.Contains(word.Section)).ToList();
                Shuffle(sameSection);
                Shuffle(rest);
                var added = 0;
                foreach (var word in sameSection.Concat(rest))
                {
                    if (added >= count)
                    {
                        break;
                    }

                    if (spellings.Add(word.LearnWord))
                    {
                        question.MixKeys.Add(word.Key);
                        added++;
                    }
                }
            }

            Shuffle(question.MixKeys);
        }

        void Shuffle<T>(IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
