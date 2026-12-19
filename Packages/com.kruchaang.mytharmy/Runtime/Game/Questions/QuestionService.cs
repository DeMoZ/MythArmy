using System;
using UnityEngine;

namespace MythArmy
{
    public class QuestionService : IQuestionService
    {
        readonly IQuestionPanel panel;
        readonly IQuestionContentSource source;
        readonly IPlayerInfo player;
        readonly IGameTexts texts;
        readonly IGameAudio audio;
        readonly int starterWords;
        readonly float correctFeedbackSeconds;
        readonly Func<float, System.Threading.CancellationToken, Awaitable> delay;
        readonly System.Random random = new System.Random();

        QuestionSession session;
        IProgressLog builderProgress;
        QuestionBuilder builder;
        IQuestionContent builderContent;

        public QuestionService(IQuestionPanel panel, IQuestionContentSource source, IPlayerInfo player, IGameTexts texts,
            IGameAudio audio, int starterWords, float correctFeedbackSeconds,
            Func<float, System.Threading.CancellationToken, Awaitable> delay = null)
        {
            this.panel = panel;
            this.source = source;
            this.player = player;
            this.texts = texts;
            this.audio = audio;
            this.starterWords = starterWords;
            this.correctFeedbackSeconds = correctFeedbackSeconds;
            this.delay = delay;
            source.Loaded += () => AvailabilityChanged?.Invoke();
        }

        public event Action AvailabilityChanged;

        public QuestionAvailability GetAvailability(QuestionPreset preset)
        {
            if (!PresetRules.Validate(preset))
            {
                return new QuestionAvailability(QuestionAvailabilityState.Unsupported);
            }

            if (!source.IsLoaded)
            {
                return new QuestionAvailability(QuestionAvailabilityState.NoContent);
            }

            return Builder().GetAvailability(preset);
        }

        public IQuestionSession Open(QuestionPreset preset, RectTransform area)
        {
            if (!source.IsLoaded)
            {
                source.Retry();
            }

            if (!GetAvailability(preset).IsAvailable)
            {
                return null;
            }

            session?.Close();
            var opened = new QuestionSession(preset, area, panel, Builder(), source.Content, player, texts, audio,
                correctFeedbackSeconds, delay, source.Progress as IProgressRecorder);
            opened.Closed += () =>
            {
                if (session == opened)
                {
                    session = null;
                }
            };
            session = opened;
            opened.Start();
            return opened;
        }

        QuestionBuilder Builder()
        {
            if (builder == null || builderContent != source.Content || builderProgress != source.Progress)
            {
                builderContent = source.Content;
                builderProgress = source.Progress;
                builder = new QuestionBuilder(source.Content, source.Progress, starterWords, random);
            }

            return builder;
        }
    }
}
