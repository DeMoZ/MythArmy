using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythArmy
{
    public class LocalQuestionContent : IQuestionContentSource, IQuestionContent
    {
        readonly SampleContent sample;
        readonly ContentBase parsed;
        readonly LocalProgress progress;

        public LocalQuestionContent(SampleContent sample)
        {
            this.sample = sample;
            if (sample != null && sample.Base != null)
            {
                parsed = ContentBase.Parse(sample.Base.text);
                var initial = sample.Progress != null ? ProgressLog.Parse(sample.Progress.text) : null;
                progress = new LocalProgress(initial);
                IsLoaded = true;
            }
            else
            {
                progress = new LocalProgress();
            }
        }

#pragma warning disable CS0067
        public event Action Loaded;
#pragma warning restore CS0067

        public bool IsLoaded { get; }
        public IQuestionContent Content => IsLoaded ? this : null;
        public IProgressLog Progress => progress;
        public IReadOnlyList<QuestionWord> Words => parsed?.Words;
        public IReadOnlyList<QuestionSentence> Sentences => parsed?.Sentences;

        public Awaitable<AudioClip> LoadSoundAsync(string path)
        {
            var source = new AwaitableCompletionSource<AudioClip>();
            source.SetResult(sample != null ? sample.Clip(path) : null);
            return source.Awaitable;
        }

        public void Retry()
        {
        }
    }
}
