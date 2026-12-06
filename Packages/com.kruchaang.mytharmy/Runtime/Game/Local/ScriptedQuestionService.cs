using System.Collections.Generic;
using UnityEngine;

namespace MythArmy
{
    public class ScriptedQuestionService : IQuestionService
    {
        readonly Dictionary<QuestionPreset, QuestionAvailability> availability = new Dictionary<QuestionPreset, QuestionAvailability>();

#pragma warning disable CS0067
        public event System.Action AvailabilityChanged;
#pragma warning restore CS0067

        public ScriptedQuestionSession LastSession { get; private set; }

        public void SetAvailability(QuestionPreset preset, QuestionAvailability value)
        {
            availability[preset] = value;
        }

        public QuestionAvailability GetAvailability(QuestionPreset preset)
        {
            return availability.TryGetValue(preset, out var value)
                ? value
                : new QuestionAvailability(QuestionAvailabilityState.Available);
        }

        public IQuestionSession Open(QuestionPreset preset, RectTransform area)
        {
            if (!GetAvailability(preset).IsAvailable)
            {
                return null;
            }

            LastSession?.Close();
            LastSession = new ScriptedQuestionSession(preset, area);
            return LastSession;
        }

        public void AnswerNext(bool isCorrect)
        {
            LastSession?.AnswerNext(isCorrect);
        }
    }
}
