using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class QuestionPanelView : MonoBehaviour, IQuestionPanel
    {
        [SerializeField] TMP_Text kindText;
        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] Button closeButton;
        [SerializeField] GameObject loadingGroup;
        [SerializeField] TMP_Text loadingText;
        [SerializeField] GameObject selectWordGroup;
        [SerializeField] GameObject promptGroup;
        [SerializeField] TMP_Text promptText;
        [SerializeField] TMP_Text promptPhoneticsText;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text[] optionTexts;
        [SerializeField] TMP_Text[] optionPhonetics;
        [SerializeField] Image[] optionBackgrounds;
        [SerializeField] GameObject sentenceGroup;
        [SerializeField] TMP_Text sentenceTranslationText;
        [SerializeField] Button[] displayButtons;
        [SerializeField] TMP_Text[] displayTexts;
        [SerializeField] TMP_Text[] displayPhonetics;
        [SerializeField] Image[] displayBackgrounds;
        [SerializeField] Button[] mixButtons;
        [SerializeField] TMP_Text[] mixTexts;
        [SerializeField] TMP_Text[] mixPhonetics;
        [SerializeField] Image[] mixBackgrounds;
        [SerializeField] Button checkButton;
        [SerializeField] TMP_Text checkLabel;
        [SerializeField] GameObject feedbackGroup;
        [SerializeField] Image feedbackBackground;
        [SerializeField] TMP_Text feedbackTitleText;
        [SerializeField] TMP_Text feedbackAnswerText;
        [SerializeField] Button continueButton;
        [SerializeField] TMP_Text continueLabel;

        GameTheme theme;
        bool wired;
        int visibleOptions;
        int visibleDisplay;
        int visibleMix;

        public event Action CheckClicked;
        public event Action ContinueClicked;
        public event Action CloseClicked;
        public event Action PlayClicked;
        public event Action<int> OptionSelected;
        public event Action<int, int> ChipClicked;

        public bool IsShown => gameObject.activeSelf;
        public int VisibleOptionCount => visibleOptions;
        public int VisibleDisplayCount => visibleDisplay;
        public int VisibleMixCount => visibleMix;
        public bool CheckInteractable => checkButton != null && checkButton.interactable;
        public bool FeedbackShown => feedbackGroup != null && feedbackGroup.activeSelf;
        public string PromptText => promptText != null ? promptText.text : string.Empty;
        public string SentenceTranslation => sentenceTranslationText != null ? sentenceTranslationText.text : string.Empty;

        public string OptionText(int index)
        {
            return index >= 0 && index < optionTexts.Length ? optionTexts[index].text : string.Empty;
        }

        public string MixText(int index)
        {
            return index >= 0 && index < mixTexts.Length ? mixTexts[index].text : string.Empty;
        }

        public void ApplyTheme(GameTheme gameTheme)
        {
            theme = gameTheme;
            if (theme != null)
            {
                new GameUi(null, theme).Style(transform);
            }
        }

        public void Place(RectTransform area)
        {
            EnsureWired();
            var rect = (RectTransform)transform;
            if (area != null && rect.parent != area)
            {
                rect.SetParent(area, false);
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();
        }

        public void Show()
        {
            EnsureWired();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetLabels(string loading, string check, string next)
        {
            loadingText.text = loading;
            checkLabel.text = check;
            continueLabel.text = next;
        }

        public void ShowLoading()
        {
            loadingGroup.SetActive(true);
            selectWordGroup.SetActive(false);
            sentenceGroup.SetActive(false);
            feedbackGroup.SetActive(false);
            checkButton.gameObject.SetActive(false);
            playButton.gameObject.SetActive(false);
        }

        public void ShowSelectWord(string kind, bool showPrompt, string prompt, string promptPhonetics,
            bool showPromptPhonetics, bool soundAvailable, IReadOnlyList<PanelOption> options)
        {
            kindText.text = kind;
            playButton.gameObject.SetActive(soundAvailable);
            loadingGroup.SetActive(false);
            selectWordGroup.SetActive(true);
            sentenceGroup.SetActive(false);
            feedbackGroup.SetActive(false);
            checkButton.gameObject.SetActive(true);
            promptGroup.SetActive(showPrompt);
            promptText.text = prompt ?? string.Empty;
            promptPhoneticsText.gameObject.SetActive(showPrompt && showPromptPhonetics && !string.IsNullOrEmpty(promptPhonetics));
            promptPhoneticsText.text = promptPhonetics ?? string.Empty;

            visibleOptions = Math.Min(options.Count, optionButtons.Length);
            for (var i = 0; i < optionButtons.Length; i++)
            {
                var active = i < visibleOptions;
                optionButtons[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                var option = options[i];
                optionButtons[i].interactable = true;
                optionTexts[i].text = option.Text ?? string.Empty;
                var showPhon = option.ShowPhonetics && !string.IsNullOrEmpty(option.Phonetics);
                optionPhonetics[i].gameObject.SetActive(showPhon);
                optionPhonetics[i].text = showPhon ? option.Phonetics : string.Empty;
                optionBackgrounds[i].color = CardIdleColor();
            }
        }

        public void MarkOptions(int correctIndex, int selectedIndex)
        {
            for (var i = 0; i < visibleOptions; i++)
            {
                optionButtons[i].interactable = false;
                if (i == correctIndex)
                {
                    optionBackgrounds[i].color = Tint(ThemeRole.Positive, 0.25f);
                }
                else if (i == selectedIndex)
                {
                    optionBackgrounds[i].color = Tint(ThemeRole.Negative, 0.25f);
                }
            }
        }

        public void ShowSentence(string kind, string translation, bool soundAvailable, IReadOnlyList<PanelChip> display,
            IReadOnlyList<PanelChip> mix)
        {
            kindText.text = kind;
            playButton.gameObject.SetActive(soundAvailable);
            loadingGroup.SetActive(false);
            selectWordGroup.SetActive(false);
            sentenceGroup.SetActive(true);
            feedbackGroup.SetActive(false);
            checkButton.gameObject.SetActive(true);
            var hasTranslation = !string.IsNullOrEmpty(translation);
            sentenceTranslationText.gameObject.SetActive(hasTranslation);
            sentenceTranslationText.text = hasTranslation ? translation : string.Empty;
            UpdateSentence(display, mix);
        }

        public void UpdateSentence(IReadOnlyList<PanelChip> display, IReadOnlyList<PanelChip> mix)
        {
            EnsureWired();
            EnsureChipCapacity(display.Count, ref displayButtons, ref displayTexts, ref displayPhonetics, ref displayBackgrounds, true);
            EnsureChipCapacity(mix.Count, ref mixButtons, ref mixTexts, ref mixPhonetics, ref mixBackgrounds, false);

            visibleDisplay = display.Count;
            for (var i = 0; i < displayButtons.Length; i++)
            {
                var active = i < visibleDisplay;
                displayButtons[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                ApplyChip(display[i], displayButtons[i], displayTexts[i], displayPhonetics[i], displayBackgrounds[i]);
            }

            visibleMix = mix.Count;
            for (var i = 0; i < mixButtons.Length; i++)
            {
                var active = i < visibleMix;
                mixButtons[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                ApplyChip(mix[i], mixButtons[i], mixTexts[i], mixPhonetics[i], mixBackgrounds[i]);
            }
        }

        public void LockSentence()
        {
            for (var i = 0; i < visibleDisplay; i++)
            {
                displayButtons[i].interactable = false;
            }

            for (var i = 0; i < visibleMix; i++)
            {
                mixButtons[i].interactable = false;
            }
        }

        public void SetCheckEnabled(bool enabled)
        {
            checkButton.interactable = enabled;
        }

        public void SetSoundPlaying(bool isPlaying)
        {
            if (playLabel != null)
            {
                playLabel.text = isPlaying ? "..." : ">";
            }
        }

        public void ShowFeedback(bool isCorrect, string title, string answer, bool showContinue)
        {
            checkButton.gameObject.SetActive(false);
            feedbackGroup.SetActive(true);
            feedbackBackground.color = Tint(isCorrect ? ThemeRole.Positive : ThemeRole.Negative, 0.2f);
            feedbackTitleText.text = title ?? string.Empty;
            feedbackAnswerText.text = answer ?? string.Empty;
            continueButton.gameObject.SetActive(showContinue);
        }

        void EnsureWired()
        {
            if (wired)
            {
                return;
            }

            wired = true;
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
            playButton.onClick.AddListener(() => PlayClicked?.Invoke());
            checkButton.onClick.AddListener(() => CheckClicked?.Invoke());
            continueButton.onClick.AddListener(() => ContinueClicked?.Invoke());

            for (var i = 0; i < optionButtons.Length; i++)
            {
                var index = i;
                optionButtons[i].onClick.AddListener(() => SelectOption(index));
            }

            for (var i = 0; i < displayButtons.Length; i++)
            {
                var index = i;
                displayButtons[i].onClick.AddListener(() => ChipClicked?.Invoke(index, -1));
            }

            for (var i = 0; i < mixButtons.Length; i++)
            {
                var index = i;
                mixButtons[i].onClick.AddListener(() => ChipClicked?.Invoke(-1, index));
            }
        }

        void SelectOption(int index)
        {
            for (var i = 0; i < visibleOptions; i++)
            {
                optionBackgrounds[i].color = i == index ? Tint(ThemeRole.Accent, 0.22f) : CardIdleColor();
            }

            OptionSelected?.Invoke(index);
        }

        void ApplyChip(PanelChip chip, Button button, TMP_Text text, TMP_Text phonetics, Image background)
        {
            button.interactable = chip.Interactable;
            if (chip.IsPlaceholder)
            {
                text.text = "___";
                phonetics.gameObject.SetActive(false);
                background.color = chip.IsHighlighted ? Tint(ThemeRole.Accent, 0.25f) : Tint(ThemeRole.Text, 0.08f);
                return;
            }

            text.text = chip.Text ?? string.Empty;
            var showPhon = chip.ShowPhonetics && !string.IsNullOrEmpty(chip.Phonetics);
            phonetics.gameObject.SetActive(showPhon);
            phonetics.text = showPhon ? chip.Phonetics : string.Empty;
            background.color = chip.Interactable ? CardIdleColor() : Tint(ThemeRole.Text, 0.06f);
        }

        void EnsureChipCapacity(
            int needed,
            ref Button[] buttons,
            ref TMP_Text[] texts,
            ref TMP_Text[] phonetics,
            ref Image[] backgrounds,
            bool isDisplay)
        {
            if (needed <= buttons.Length || buttons.Length == 0)
            {
                return;
            }

            var oldCount = buttons.Length;
            var template = buttons[0].gameObject;
            var parent = template.transform.parent;
            Array.Resize(ref buttons, needed);
            Array.Resize(ref texts, needed);
            Array.Resize(ref phonetics, needed);
            Array.Resize(ref backgrounds, needed);

            for (var i = oldCount; i < needed; i++)
            {
                var clone = Instantiate(template, parent, false);
                clone.name = isDisplay ? $"Display{i}" : $"Mix{i}";
                var button = clone.GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                var index = i;
                if (isDisplay)
                {
                    button.onClick.AddListener(() => ChipClicked?.Invoke(index, -1));
                }
                else
                {
                    button.onClick.AddListener(() => ChipClicked?.Invoke(-1, index));
                }

                buttons[i] = button;
                backgrounds[i] = clone.GetComponent<Image>();
                texts[i] = clone.transform.Find("Text").GetComponent<TMP_Text>();
                phonetics[i] = clone.transform.Find("Phonetics").GetComponent<TMP_Text>();
            }
        }

        Color CardIdleColor()
        {
            return new Color(1f, 1f, 1f, 0.92f);
        }

        Color Tint(ThemeRole role, float alpha)
        {
            var baseColor = theme != null ? new GameUi(null, theme).RoleColor(role) : Color.white;
            baseColor.a = alpha;
            return baseColor;
        }
    }
}
