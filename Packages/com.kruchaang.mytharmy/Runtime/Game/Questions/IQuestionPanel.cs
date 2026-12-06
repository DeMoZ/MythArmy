using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythArmy
{
    public struct PanelOption
    {
        public string Text;
        public string Phonetics;
        public bool ShowPhonetics;
    }

    public struct PanelChip
    {
        public string Text;
        public string Phonetics;
        public bool ShowPhonetics;
        public bool IsPlaceholder;
        public bool IsHighlighted;
        public bool Interactable;
    }

    public interface IQuestionPanel
    {
        event Action CheckClicked;
        event Action ContinueClicked;
        event Action CloseClicked;
        event Action PlayClicked;
        event Action<int> OptionSelected;
        event Action<int, int> ChipClicked;
        void Place(RectTransform area);
        void Show();
        void Hide();
        void SetLabels(string loading, string check, string next);
        void ShowLoading();
        void ShowSelectWord(string kind, bool showPrompt, string promptText, string promptPhonetics,
            bool showPromptPhonetics, bool soundAvailable, IReadOnlyList<PanelOption> options);
        void MarkOptions(int correctIndex, int selectedIndex);
        void ShowSentence(string kind, string translation, bool soundAvailable, IReadOnlyList<PanelChip> display,
            IReadOnlyList<PanelChip> mix);
        void UpdateSentence(IReadOnlyList<PanelChip> display, IReadOnlyList<PanelChip> mix);
        void LockSentence();
        void SetCheckEnabled(bool enabled);
        void SetSoundPlaying(bool isPlaying);
        void ShowFeedback(bool isCorrect, string title, string answer, bool showContinue);
    }
}
