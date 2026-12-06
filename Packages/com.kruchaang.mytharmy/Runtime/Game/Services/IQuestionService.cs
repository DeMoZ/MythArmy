using UnityEngine;

namespace MythArmy
{
    public interface IQuestionService
    {
        QuestionAvailability GetAvailability(QuestionPreset preset);
        IQuestionSession Open(QuestionPreset preset, RectTransform area);
    }
}
