using System;
using System.Collections.Generic;
using System.Globalization;
using KruChaang.Games;
using SdkProgressLog = KruChaang.Games.ProgressLog;

namespace MythArmy
{
    public class LocalProgress : IProgressLog, IProgressRecorder
    {
        readonly Func<DateTimeOffset> utcNow;
        readonly Dictionary<string, SdkProgressLog> wordLogs = new Dictionary<string, SdkProgressLog>(StringComparer.Ordinal);
        readonly Dictionary<string, SdkProgressLog> sentenceLogs = new Dictionary<string, SdkProgressLog>(StringComparer.Ordinal);
        readonly Dictionary<string, ProgressEntry> words = new Dictionary<string, ProgressEntry>(StringComparer.Ordinal);
        readonly Dictionary<string, ProgressEntry> sentences = new Dictionary<string, ProgressEntry>(StringComparer.Ordinal);

        public LocalProgress(IProgressLog initial = null, Func<DateTimeOffset> utcNow = null)
        {
            this.utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
            if (initial == null)
            {
                return;
            }

            foreach (var pair in initial.Words)
            {
                var log = FromEntry(pair.Value);
                wordLogs[pair.Key] = log;
                words[pair.Key] = ToEntry(log);
            }

            foreach (var pair in initial.Sentences)
            {
                var log = FromEntry(pair.Value);
                sentenceLogs[pair.Key] = log;
                sentences[pair.Key] = ToEntry(log);
            }
        }

        public IReadOnlyDictionary<string, ProgressEntry> Words => words;
        public IReadOnlyDictionary<string, ProgressEntry> Sentences => sentences;

        public void RecordWordAnswer(string key, bool isCorrect)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            ApplyUpdate(wordLogs, words, key, LearningQuestionKind.SelectWord, isCorrect, utcNow());
        }

        public void RecordSentenceAnswer(string key, bool isCorrect, IReadOnlyList<string> wrongWordKeys)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            var now = utcNow();
            ApplyUpdate(sentenceLogs, sentences, key, LearningQuestionKind.SentenceSelectWord, isCorrect, now);
            if (isCorrect || wrongWordKeys == null)
            {
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < wrongWordKeys.Count; i++)
            {
                var wordKey = wrongWordKeys[i];
                if (!string.IsNullOrEmpty(wordKey) && seen.Add(wordKey))
                {
                    ApplyUpdate(wordLogs, words, wordKey, LearningQuestionKind.SentenceSelectWord, false, now);
                }
            }
        }

        internal static SdkProgressLog ApplyUpdate(
            Dictionary<string, SdkProgressLog> logs,
            Dictionary<string, ProgressEntry> entries,
            string key,
            LearningQuestionKind kind,
            bool isCorrect,
            DateTimeOffset now)
        {
            logs.TryGetValue(key, out var existing);
            var mark = existing?.Mark ?? 0;
            var sequence = existing?.SuccessSequence ?? 0;
            var updated = LearningRules.UpdateMark(kind, mark, sequence, false, isCorrect);
            var utc = LearningRules.NormalizeUtcTime(now.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            var answers = LearningRules.AppendAnswer(existing?.Answers, new LogAnswer { UtcTime = utc, IsCorrect = isCorrect });
            var next = new SdkProgressLog
            {
                Key = key,
                Mark = updated.Mark,
                SuccessSequence = updated.SuccessSequence,
                UtcTime = utc,
                Answers = answers
            };
            logs[key] = next;
            entries[key] = ToEntry(next);
            return next;
        }

        internal static ProgressEntry ToEntry(SdkProgressLog log)
        {
            var entry = new ProgressEntry
            {
                Key = log.Key,
                Mark = log.Mark,
                SuccessSequence = log.SuccessSequence,
                UtcTime = ParseUtc(log.UtcTime)
            };
            if (log.Answers != null)
            {
                for (var i = 0; i < log.Answers.Count; i++)
                {
                    entry.Answers.Add(log.Answers[i].IsCorrect);
                }
            }

            return entry;
        }

        static SdkProgressLog FromEntry(ProgressEntry entry)
        {
            var utc = LearningRules.NormalizeUtcTime(new DateTimeOffset(DateTime.SpecifyKind(entry.UtcTime, DateTimeKind.Utc)).ToString("O", CultureInfo.InvariantCulture));
            var answers = new List<LogAnswer>();
            if (entry.Answers != null)
            {
                for (var i = 0; i < entry.Answers.Count; i++)
                {
                    answers.Add(new LogAnswer { UtcTime = utc, IsCorrect = entry.Answers[i] });
                }
            }

            return new SdkProgressLog
            {
                Key = entry.Key,
                Mark = (int)entry.Mark,
                SuccessSequence = entry.SuccessSequence,
                UtcTime = utc,
                Answers = answers
            };
        }

        static DateTime ParseUtc(string utcTime)
        {
            if (string.IsNullOrEmpty(utcTime))
            {
                return DateTime.SpecifyKind(new DateTime(1970, 1, 1), DateTimeKind.Utc);
            }

            return DateTimeOffset.Parse(utcTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).UtcDateTime;
        }
    }
}
