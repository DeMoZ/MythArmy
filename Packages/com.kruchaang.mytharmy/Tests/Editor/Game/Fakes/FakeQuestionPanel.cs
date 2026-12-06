using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class FakeQuestionPanel : IQuestionPanel
    {
        public event Action CheckClicked;
        public event Action ContinueClicked;
        public event Action CloseClicked;
        public event Action PlayClicked;
        public event Action<int> OptionSelected;
        public event Action<int, int> ChipClicked;

        public bool Visible;
        public int HideCount;
        public int QuestionsShown;
        public string Kind;
        public string PromptText;
        public bool SoundAvailable;
        public List<PanelOption> Options = new List<PanelOption>();
        public List<PanelChip> Display = new List<PanelChip>();
        public List<PanelChip> Mix = new List<PanelChip>();
        public bool CheckEnabled;
        public int MarkedCorrect = -1;
        public int MarkedSelected = -1;
        public bool SentenceLocked;
        public bool? FeedbackCorrect;
        public string FeedbackTitle;
        public string FeedbackAnswer;
        public bool FeedbackShowContinue;

        public void Place(RectTransform area)
        {
        }

        public void Show()
        {
            Visible = true;
        }

        public void Hide()
        {
            Visible = false;
            HideCount++;
        }

        public void SetLabels(string loading, string check, string next)
        {
        }

        public void ShowLoading()
        {
        }

        public void ShowSelectWord(string kind, bool showPrompt, string promptText, string promptPhonetics,
            bool showPromptPhonetics, bool soundAvailable, IReadOnlyList<PanelOption> options)
        {
            QuestionsShown++;
            Kind = kind;
            PromptText = promptText;
            SoundAvailable = soundAvailable;
            Options = new List<PanelOption>(options);
            FeedbackCorrect = null;
            MarkedCorrect = -1;
            MarkedSelected = -1;
        }

        public void MarkOptions(int correctIndex, int selectedIndex)
        {
            MarkedCorrect = correctIndex;
            MarkedSelected = selectedIndex;
        }

        public void ShowSentence(string kind, string translation, bool soundAvailable, IReadOnlyList<PanelChip> display,
            IReadOnlyList<PanelChip> mix)
        {
            QuestionsShown++;
            Kind = kind;
            PromptText = translation;
            SoundAvailable = soundAvailable;
            Display = new List<PanelChip>(display);
            Mix = new List<PanelChip>(mix);
            FeedbackCorrect = null;
            SentenceLocked = false;
        }

        public void UpdateSentence(IReadOnlyList<PanelChip> display, IReadOnlyList<PanelChip> mix)
        {
            Display = new List<PanelChip>(display);
            Mix = new List<PanelChip>(mix);
        }

        public void LockSentence()
        {
            SentenceLocked = true;
        }

        public void SetCheckEnabled(bool enabled)
        {
            CheckEnabled = enabled;
        }

        public void SetSoundPlaying(bool isPlaying)
        {
        }

        public void ShowFeedback(bool isCorrect, string title, string answer, bool showContinue)
        {
            FeedbackCorrect = isCorrect;
            FeedbackTitle = title;
            FeedbackAnswer = answer;
            FeedbackShowContinue = showContinue;
        }

        public void Pick(int index) => OptionSelected?.Invoke(index);
        public void Check() => CheckClicked?.Invoke();
        public void Continue() => ContinueClicked?.Invoke();
        public void CloseButton() => CloseClicked?.Invoke();
        public void Play() => PlayClicked?.Invoke();
        public void Chip(int displayIndex, int mixIndex) => ChipClicked?.Invoke(displayIndex, mixIndex);
    }
}
