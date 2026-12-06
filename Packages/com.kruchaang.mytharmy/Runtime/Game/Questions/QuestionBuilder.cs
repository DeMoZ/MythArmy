using System;
using System.Collections.Generic;
using System.Linq;

namespace MythArmy
{
    public class QuestionBuilder
    {
        readonly IQuestionContent content;
        readonly IProgressLog progress;
        readonly int starterWords;
        readonly Random random;
        readonly SentenceQuestionPreparer preparer;

        public QuestionBuilder(IQuestionContent content, IProgressLog progress, int starterWords, Random random)
        {
            this.content = content;
            this.progress = progress;
            this.starterWords = starterWords;
            this.random = random;
            preparer = new SentenceQuestionPreparer(content, random, WordPool);
        }

        public List<QuestionWord> WordPool()
        {
            var played = content.Words.Count(word => progress.Words.ContainsKey(word.Key));
            var missing = starterWords - played;
            var pool = new List<QuestionWord>();
            foreach (var word in content.Words)
            {
                if (progress.Words.ContainsKey(word.Key))
                {
                    pool.Add(word);
                }
                else if (missing > 0 && word.Section != null)
                {
                    pool.Add(word);
                    missing--;
                }
            }

            return pool;
        }

        public QuestionAvailability GetAvailability(QuestionPreset preset)
        {
            if (!PresetRules.Validate(preset))
            {
                return new QuestionAvailability(QuestionAvailabilityState.Unsupported);
            }

            var (needsWords, minSentenceWords) = PresetRules.RequiredContent(preset);
            if (needsWords)
            {
                return WordCandidates(preset).Count > 0
                    ? new QuestionAvailability(QuestionAvailabilityState.Available)
                    : new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedWords);
            }

            return SentenceCandidates(preset).Count > 0
                ? new QuestionAvailability(QuestionAvailabilityState.Available)
                : new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedSentences, minSentenceWords);
        }

        public bool TryBuild(QuestionPreset preset, string excludeKey, string uiLanguage, out BuiltQuestion question)
        {
            question = null;
            if (!PresetRules.Validate(preset))
            {
                return false;
            }

            if (preset.Kind == QuestionKind.SelectWord)
            {
                var word = Pick(WordCandidates(preset), excludeKey, w => w.Key, w => Entry(progress.Words, w.Key));
                if (word == null)
                {
                    return false;
                }

                var options = Distractors(word, preset.Options - 1, uiLanguage);
                options.Add(word);
                Shuffle(options);
                question = new BuiltQuestion
                {
                    Kind = QuestionKind.SelectWord,
                    Key = word.Key,
                    Word = word,
                    Options = options,
                    CorrectIndex = options.IndexOf(word)
                };
                return true;
            }

            var sentence = Pick(SentenceCandidates(preset), excludeKey, s => s.Key, s => Entry(progress.Sentences, s.Key));
            if (sentence == null)
            {
                return false;
            }

            question = preparer.Prepare(sentence, preset);
            return true;
        }

        public List<QuestionWord> WordCandidates(QuestionPreset preset)
        {
            var pool = WordPool();
            return preset.Prompt == PromptMode.SoundOnly ? pool.Where(word => word.SoundPath != null).ToList() : pool;
        }

        public List<QuestionSentence> SentenceCandidates(QuestionPreset preset)
        {
            var byKey = content.Words.ToDictionary(word => word.Key);
            return content.Sentences.Where(sentence =>
                progress.Sentences.ContainsKey(sentence.Key)
                && sentence.Words.Count >= preset.WordsToPlace
                && sentence.Words.All(part => byKey.ContainsKey(part.WordKey))
                && (preset.Prompt != PromptMode.SoundOnly
                    || sentence.Words.All(part => byKey[SentenceQuestionPreparer.FormKey(part, byKey)].SoundPath != null)))
                .ToList();
        }

        public List<QuestionWord> Distractors(QuestionWord word, int count, string uiLanguage)
        {
            var result = new List<QuestionWord>();
            var used = new HashSet<string> { word.Translation(uiLanguage) };
            var spellings = new HashSet<string> { word.LearnWord };
            var others = content.Words.Where(other => other.Key != word.Key).ToList();
            var sameSection = others.Where(other => other.Section == word.Section).ToList();
            var rest = others.Where(other => other.Section != word.Section).ToList();
            Shuffle(sameSection);
            Shuffle(rest);
            foreach (var other in sameSection.Concat(rest))
            {
                if (result.Count >= count)
                {
                    break;
                }

                if (!spellings.Contains(other.LearnWord) && used.Add(other.Translation(uiLanguage)))
                {
                    spellings.Add(other.LearnWord);
                    result.Add(other);
                }
            }

            return result;
        }

        static ProgressEntry Entry(IReadOnlyDictionary<string, ProgressEntry> log, string key)
        {
            return log.TryGetValue(key, out var entry) ? entry : null;
        }

        static T Pick<T>(List<T> candidates, string excludeKey, Func<T, string> key, Func<T, ProgressEntry> entry) where T : class
        {
            if (candidates.Count == 0)
            {
                return null;
            }

            var ordered = candidates
                .Select((item, index) => (item, index, entry: entry(item)))
                .OrderBy(x => x.entry == null ? 0f : x.entry.Mark)
                .ThenBy(x => x.entry == null ? DateTime.MinValue : x.entry.UtcTime)
                .ThenBy(x => x.index)
                .Select(x => x.item)
                .ToList();
            return ordered.FirstOrDefault(item => key(item) != excludeKey) ?? ordered[0];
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
