using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using SdkProgressLog = KruChaang.Games.ProgressLog;

namespace MythArmy
{
    public class ProgressStore : IProgressLog, IProgressRecorder
    {
        readonly BackendClient backend;
        readonly string language;
        readonly Func<DateTimeOffset> utcNow;
        readonly Dictionary<string, SdkProgressLog> wordLogs = new Dictionary<string, SdkProgressLog>(StringComparer.Ordinal);
        readonly Dictionary<string, SdkProgressLog> sentenceLogs = new Dictionary<string, SdkProgressLog>(StringComparer.Ordinal);
        readonly Dictionary<string, ProgressEntry> words = new Dictionary<string, ProgressEntry>(StringComparer.Ordinal);
        readonly Dictionary<string, ProgressEntry> sentences = new Dictionary<string, ProgressEntry>(StringComparer.Ordinal);
        readonly HashSet<string> pendingWords = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> pendingSentences = new HashSet<string>(StringComparer.Ordinal);
        bool abandoned;
        Task inFlight;

        public ProgressStore(BackendClient backend, string language = "Thai", Func<DateTimeOffset> utcNow = null)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            this.language = string.IsNullOrEmpty(language) ? "Thai" : language;
            this.utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        }

        public IReadOnlyDictionary<string, ProgressEntry> Words => words;
        public IReadOnlyDictionary<string, ProgressEntry> Sentences => sentences;
        public bool HasPending => pendingWords.Count > 0 || pendingSentences.Count > 0;
        public bool IsPosting => inFlight != null && !inFlight.IsCompleted;

        public async Task LoadAsync()
        {
            var loaded = await backend.GetProgressAsync(language);
            wordLogs.Clear();
            sentenceLogs.Clear();
            words.Clear();
            sentences.Clear();
            StoreAll(loaded.Words, wordLogs, words);
            StoreAll(loaded.Sentences, sentenceLogs, sentences);
        }

        public void Abandon()
        {
            abandoned = true;
            pendingWords.Clear();
            pendingSentences.Clear();
        }

        public void RecordWordAnswer(string key, bool isCorrect)
        {
            if (abandoned || string.IsNullOrEmpty(key))
            {
                return;
            }

            LocalProgress.ApplyUpdate(wordLogs, words, key, LearningQuestionKind.SelectWord, isCorrect, utcNow());
            pendingWords.Add(key);
            TriggerPost();
        }

        public void RecordSentenceAnswer(string key, bool isCorrect, IReadOnlyList<string> wrongWordKeys)
        {
            if (abandoned || string.IsNullOrEmpty(key))
            {
                return;
            }

            var now = utcNow();
            LocalProgress.ApplyUpdate(sentenceLogs, sentences, key, LearningQuestionKind.SentenceSelectWord, isCorrect, now);
            pendingSentences.Add(key);
            if (!isCorrect && wrongWordKeys != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < wrongWordKeys.Count; i++)
                {
                    var wordKey = wrongWordKeys[i];
                    if (!string.IsNullOrEmpty(wordKey) && seen.Add(wordKey))
                    {
                        LocalProgress.ApplyUpdate(wordLogs, words, wordKey, LearningQuestionKind.SentenceSelectWord, false, now);
                        pendingWords.Add(wordKey);
                    }
                }
            }

            TriggerPost();
        }

        public void Flush()
        {
            if (abandoned)
            {
                return;
            }

            _ = FlushAsync();
        }

        public async Task FlushAsync()
        {
            if (abandoned)
            {
                return;
            }

            if (inFlight != null && !inFlight.IsCompleted)
            {
                await inFlight;
            }

            if (abandoned)
            {
                return;
            }

            if (HasPending)
            {
                var task = PostLoopAsync();
                if (!task.IsCompleted)
                {
                    inFlight = task;
                }

                await task;
            }
        }

        void TriggerPost()
        {
            if (!abandoned && (inFlight == null || inFlight.IsCompleted) && HasPending)
            {
                var task = PostLoopAsync();
                if (!task.IsCompleted)
                {
                    inFlight = task;
                }
            }
        }

        async Task PostLoopAsync()
        {
            try
            {
                while (!abandoned && HasPending)
                {
                    var wordKeys = new List<string>(pendingWords);
                    var sentenceKeys = new List<string>(pendingSentences);
                    pendingWords.Clear();
                    pendingSentences.Clear();
                    var batchWords = new List<SdkProgressLog>(wordKeys.Count);
                    for (var i = 0; i < wordKeys.Count; i++)
                    {
                        batchWords.Add(wordLogs[wordKeys[i]]);
                    }

                    var batchSentences = new List<SdkProgressLog>(sentenceKeys.Count);
                    for (var i = 0; i < sentenceKeys.Count; i++)
                    {
                        batchSentences.Add(sentenceLogs[sentenceKeys[i]]);
                    }

                    try
                    {
                        var merged = await backend.PostChangedLogsAsync(language, batchWords, batchSentences);
                        if (abandoned)
                        {
                            break;
                        }

                        ApplyMerged(merged.Words, wordLogs, words, pendingWords);
                        ApplyMerged(merged.Sentences, sentenceLogs, sentences, pendingSentences);
                    }
                    catch (Exception)
                    {
                        if (!abandoned)
                        {
                            for (var i = 0; i < wordKeys.Count; i++)
                            {
                                pendingWords.Add(wordKeys[i]);
                            }

                            for (var i = 0; i < sentenceKeys.Count; i++)
                            {
                                pendingSentences.Add(sentenceKeys[i]);
                            }
                        }

                        break;
                    }
                }
            }
            finally
            {
                inFlight = null;
            }
        }

        static void StoreAll(
            List<SdkProgressLog> source,
            Dictionary<string, SdkProgressLog> logs,
            Dictionary<string, ProgressEntry> entries)
        {
            if (source == null)
            {
                return;
            }

            for (var i = 0; i < source.Count; i++)
            {
                var log = source[i];
                if (log == null || string.IsNullOrEmpty(log.Key))
                {
                    continue;
                }

                logs[log.Key] = log;
                entries[log.Key] = LocalProgress.ToEntry(log);
            }
        }

        static void ApplyMerged(
            List<SdkProgressLog> merged,
            Dictionary<string, SdkProgressLog> logs,
            Dictionary<string, ProgressEntry> entries,
            HashSet<string> pending)
        {
            if (merged == null)
            {
                return;
            }

            for (var i = 0; i < merged.Count; i++)
            {
                var log = merged[i];
                if (log == null || string.IsNullOrEmpty(log.Key) || pending.Contains(log.Key))
                {
                    continue;
                }

                logs[log.Key] = log;
                entries[log.Key] = LocalProgress.ToEntry(log);
            }
        }
    }
}
