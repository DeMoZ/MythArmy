using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using UnityEngine;
using SdkContentBase = KruChaang.Games.ContentBase;

namespace MythArmy
{
    public class ContentQuestionSource : IQuestionContentSource
    {
        sealed class AdaptedContent : IQuestionContent
        {
            readonly ContentClient client;

            public AdaptedContent(ContentClient client, List<QuestionWord> words, List<QuestionSentence> sentences)
            {
                this.client = client;
                Words = words;
                Sentences = sentences;
            }

            public IReadOnlyList<QuestionWord> Words { get; }
            public IReadOnlyList<QuestionSentence> Sentences { get; }

            public Awaitable<AudioClip> LoadSoundAsync(string path)
            {
                var source = new AwaitableCompletionSource<AudioClip>();
                ForwardSoundAsync(path, source);
                return source.Awaitable;
            }

            async void ForwardSoundAsync(string path, AwaitableCompletionSource<AudioClip> source)
            {
                try
                {
                    var clip = await client.LoadSoundAsync(path);
                    source.SetResult(clip);
                }
                catch (Exception exception)
                {
                    source.SetException(exception);
                }
            }
        }

        readonly ContentClient client;
        Task<bool> loading;

        public ContentQuestionSource(ContentClient client, IProgressLog progress)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        public event Action Loaded;

        public bool IsLoaded { get; private set; }
        public IQuestionContent Content { get; private set; }
        public IProgressLog Progress { get; }
        public string ContentVersion { get; private set; }

        public Task<bool> LoadAsync()
        {
            if (IsLoaded)
            {
                return Task.FromResult(true);
            }

            if (loading != null && !loading.IsCompleted)
            {
                return loading;
            }

            var task = FetchAsync();
            if (!task.IsCompleted)
            {
                loading = task;
            }

            return task;
        }

        public void Retry()
        {
            if (!IsLoaded && (loading == null || loading.IsCompleted))
            {
                _ = LoadAsync();
            }
        }

        async Task<bool> FetchAsync()
        {
            try
            {
                var sdkBase = await client.GetBaseAsync();
                Content = Map(client, sdkBase);
                ContentVersion = sdkBase.ContentVersion;
                IsLoaded = true;
                Loaded?.Invoke();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                loading = null;
            }
        }

        static AdaptedContent Map(ContentClient client, SdkContentBase sdkBase)
        {
            var byKey = new Dictionary<string, QuestionWord>(StringComparer.Ordinal);
            var orderedWords = new List<QuestionWord>();
            var added = new HashSet<QuestionWord>();

            if (sdkBase.Words != null)
            {
                for (var i = 0; i < sdkBase.Words.Count; i++)
                {
                    var item = sdkBase.Words[i];
                    var sound = item.Media?.Sound;
                    var soundPath = !string.IsNullOrEmpty(sound?.Female)
                        ? sound.Female
                        : !string.IsNullOrEmpty(sound?.Male) ? sound.Male : null;
                    var word = new QuestionWord
                    {
                        Key = item.Key,
                        LearnWord = item.LearnWord,
                        Phonetics = item.Phonetics,
                        Translations = item.Translations != null
                            ? new Dictionary<string, string>(item.Translations)
                            : new Dictionary<string, string>(),
                        SoundPath = soundPath
                    };
                    byKey[word.Key] = word;
                }
            }

            var vocabulary = sdkBase.Books?.Vocabulary;
            if (vocabulary != null)
            {
                for (var s = 0; s < vocabulary.Count; s++)
                {
                    var section = vocabulary[s];
                    if (section.Lessons == null)
                    {
                        continue;
                    }

                    for (var l = 0; l < section.Lessons.Count; l++)
                    {
                        var lesson = section.Lessons[l];
                        if (lesson == null)
                        {
                            continue;
                        }

                        for (var k = 0; k < lesson.Count; k++)
                        {
                            if (byKey.TryGetValue(lesson[k], out var word) && added.Add(word))
                            {
                                word.Section = section.Key;
                                orderedWords.Add(word);
                            }
                        }
                    }
                }
            }

            if (sdkBase.Words != null)
            {
                for (var i = 0; i < sdkBase.Words.Count; i++)
                {
                    if (byKey.TryGetValue(sdkBase.Words[i].Key, out var word) && added.Add(word))
                    {
                        orderedWords.Add(word);
                    }
                }
            }

            var sentences = new List<QuestionSentence>();
            if (sdkBase.Sentences != null)
            {
                for (var i = 0; i < sdkBase.Sentences.Count; i++)
                {
                    var item = sdkBase.Sentences[i];
                    var sentence = new QuestionSentence
                    {
                        Key = item.Key,
                        Translations = item.Translations != null
                            ? new Dictionary<string, string>(item.Translations)
                            : new Dictionary<string, string>()
                    };
                    if (item.Words != null)
                    {
                        for (var w = 0; w < item.Words.Count; w++)
                        {
                            var part = item.Words[w];
                            sentence.Words.Add(new SentenceWord
                            {
                                WordKey = part.WordKey,
                                DisplayIndex = part.DisplayIndex,
                                Modifiers = (int)part.Modifiers
                            });
                        }
                    }

                    sentences.Add(sentence);
                }
            }

            return new AdaptedContent(client, orderedWords, sentences);
        }
    }
}
