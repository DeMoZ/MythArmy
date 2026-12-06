using UnityEngine;

namespace MythArmy
{
    public interface IQuestionService
    {
        event System.Action AvailabilityChanged;
        QuestionAvailability GetAvailability(QuestionPreset preset);
        IQuestionSession Open(QuestionPreset preset, RectTransform area);
    }
}
