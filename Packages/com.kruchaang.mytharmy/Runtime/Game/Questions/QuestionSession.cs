using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using KruChaang.Games;
using UnityEngine;

namespace MythArmy
{
    public class QuestionSession : IQuestionSession
    {
        class Chip
        {
            public QuestionWord Word;
            public bool Highlighted;
            public bool Interactable;
            public bool IsPlaceholder => Word == null;
        }

        readonly QuestionPreset preset;
        readonly RectTransform area;
        readonly IQuestionPanel panel;
        readonly QuestionBuilder builder;
        readonly IQuestionContent content;
        readonly IPlayerInfo player;
        readonly IGameTexts texts;
        readonly IGameAudio audio;
        readonly IProgressRecorder recorder;
        readonly float correctFeedbackSeconds;
        readonly Func<float, CancellationToken, Awaitable> delay;
        readonly Dictionary<string, QuestionWord> words;

        CancellationTokenSource cts;
        CancellationTokenSource soundCts;
        CancellationTokenSource questionCts;
        BuiltQuestion question;
        BuiltQuestion next;
        bool isChecked;
        int selectedIndex;
        List<Chip> display;
        List<Chip> mix;
        List<QuestionWord> compare;

        public QuestionSession(QuestionPreset preset, RectTransform area, IQuestionPanel panel, QuestionBuilder builder,
            IQuestionContent content, IPlayerInfo player, IGameTexts texts, IGameAudio audio, float correctFeedbackSeconds,
            Func<float, CancellationToken, Awaitable> delay = null, IProgressRecorder recorder = null)
        {
            this.preset = preset;
            this.area = area;
            this.panel = panel;
            this.builder = builder;
            this.content = content;
            this.player = player;
            this.texts = texts;
            this.audio = audio;
            this.recorder = recorder;
            this.correctFeedbackSeconds = correctFeedbackSeconds;
            this.delay = delay ?? ((seconds, token) => Awaitable.WaitForSecondsAsync(seconds, token));
            words = content.Words.ToDictionary(word => word.Key);
        }

        public event Action<AnswerResult> Answered;
        public event Action Closed;

        public bool IsOpen { get; private set; }

        public void Start()
        {
            IsOpen = true;
            cts = new CancellationTokenSource();
            panel.CheckClicked += OnCheck;
            panel.ContinueClicked += OnContinue;
            panel.CloseClicked += Close;
            panel.PlayClicked += OnPlay;
            panel.OptionSelected += OnOptionSelected;
            panel.ChipClicked += OnChipClicked;
            panel.Place(area);
            panel.SetLabels(Text(MythArmyTexts.QuestionLoading), Text(MythArmyTexts.QuestionCheck), Text(MythArmyTexts.QuestionContinue));
            panel.ShowLoading();
            panel.Show();
            var first = Build(null);
            if (first == null)
            {
                Close();
                return;
            }

            Present(first);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            panel.CheckClicked -= OnCheck;
            panel.ContinueClicked -= OnContinue;
            panel.CloseClicked -= Close;
            panel.PlayClicked -= OnPlay;
            panel.OptionSelected -= OnOptionSelected;
            panel.ChipClicked -= OnChipClicked;
            cts.Cancel();
            cts.Dispose();
            questionCts?.Dispose();
            questionCts = null;
            StopSound();
            panel.Hide();
            Closed?.Invoke();
        }

        BuiltQuestion Build(string excludeKey)
        {
            return builder.TryBuild(preset, excludeKey, player.UiLanguage, out var built) ? built : null;
        }

        void Present(BuiltQuestion built)
        {
            StopSound();
            questionCts?.Cancel();
            questionCts?.Dispose();
            questionCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
            question = built;
            next = null;
            isChecked = false;
            selectedIndex = -1;
            if (built.Kind == QuestionKind.SelectWord)
            {
                PresentSelectWord();
            }
            else
            {
                PresentSentence();
            }
        }

        void PresentSelectWord()
        {
            var inTranslation = preset.Prompt == PromptMode.Translation;
            var word = question.Word;
            var options = question.Options.Select(option => inTranslation
                ? new PanelOption { Text = option.LearnWord, Phonetics = option.Phonetics, ShowPhonetics = preset.ShowTransliteration }
                : new PanelOption { Text = option.Translation(player.UiLanguage), Phonetics = string.Empty }).ToList();
            panel.ShowSelectWord(KindText(),
                preset.Prompt != PromptMode.SoundOnly,
                inTranslation ? word.Translation(player.UiLanguage) : word.LearnWord,
                word.Phonetics,
                !inTranslation && preset.ShowTransliteration,
                !inTranslation && word.SoundPath != null,
                options);
            panel.SetCheckEnabled(false);
            if (!inTranslation)
            {
                PlaySound(new[] { word });
            }
        }

        void PresentSentence()
        {
            compare = question.CompareKeys.Select(key => words[key]).ToList();
            display = question.DisplayKeys.Select(key => key == SentenceQuestionPreparer.EmptyWordKey
                ? new Chip { Interactable = true }
                : new Chip { Word = words[key] }).ToList();
            mix = question.MixKeys.Select(key => new Chip { Word = words[key], Interactable = true }).ToList();
            panel.ShowSentence(KindText(),
                preset.ShowTranslation ? question.Sentence.Translation(player.UiLanguage) : string.Empty,
                compare.Any(word => word.SoundPath != null),
                Chips(display),
                Chips(mix));
            panel.SetCheckEnabled(!display.Any(chip => chip.IsPlaceholder));
            PlaySound(compare);
        }

        List<PanelChip> Chips(List<Chip> chips)
        {
            return chips.Select(chip => new PanelChip
            {
                Text = chip.IsPlaceholder ? string.Empty : chip.Word.LearnWord,
                Phonetics = chip.IsPlaceholder ? string.Empty : chip.Word.Phonetics,
                ShowPhonetics = preset.ShowTransliteration && !chip.IsPlaceholder,
                IsPlaceholder = chip.IsPlaceholder,
                IsHighlighted = chip.Highlighted,
                Interactable = chip.Interactable
            }).ToList();
        }

        void OnOptionSelected(int index)
        {
            if (!IsOpen || isChecked)
            {
                return;
            }

            selectedIndex = index;
            panel.SetCheckEnabled(selectedIndex >= 0);
        }

        void OnChipClicked(int displayIndex, int mixIndex)
        {
            if (!IsOpen || isChecked || question.Kind != QuestionKind.BuildSentence)
            {
                return;
            }

            if (displayIndex > -1)
            {
                if (!display[displayIndex].IsPlaceholder)
                {
                    if (!display[displayIndex].Interactable)
                    {
                        return;
                    }

                    mix.Add(display[displayIndex]);
                    display[displayIndex] = new Chip { Interactable = true };
                }
                else
                {
                    var wasHighlighted = display[displayIndex].Highlighted;
                    for (var i = 0; i < display.Count; i++)
                    {
                        display[i].Highlighted = false;
                    }

                    display[displayIndex].Highlighted = !wasHighlighted;
                }
            }

            if (mixIndex > -1)
            {
                PlaySound(new[] { mix[mixIndex].Word });
                var place = display.FirstOrDefault(chip => chip.Highlighted) ?? display.FirstOrDefault(chip => chip.IsPlaceholder);
                if (place == null)
                {
                    return;
                }

                display[display.IndexOf(place)] = mix[mixIndex];
                mix.RemoveAt(mixIndex);
            }

            var hasPlace = display.Any(chip => chip.IsPlaceholder);
            foreach (var chip in mix)
            {
                chip.Interactable = hasPlace;
            }

            panel.UpdateSentence(Chips(display), Chips(mix));
            panel.SetCheckEnabled(!hasPlace);
        }

        void OnCheck()
        {
            if (!IsOpen || isChecked)
            {
                return;
            }

            if (question.Kind == QuestionKind.SelectWord ? selectedIndex < 0 : display.Any(chip => chip.IsPlaceholder))
            {
                return;
            }

            isChecked = true;
            panel.SetCheckEnabled(false);
            bool isCorrect;
            string answer;
            if (question.Kind == QuestionKind.SelectWord)
            {
                isCorrect = selectedIndex == question.CorrectIndex;
                panel.MarkOptions(question.CorrectIndex, selectedIndex);
                answer = $"{question.Word.LearnWord}\n{question.Word.Translation(player.UiLanguage)}";
                recorder?.RecordWordAnswer(question.Word.Key, isCorrect);
            }
            else
            {
                var expected = compare.Select(word => new SentenceCheckWord { Key = word.Key, LearnWord = word.LearnWord }).ToList();
                var placed = display.Select(chip => new SentenceCheckWord { Key = chip.Word.Key, LearnWord = chip.Word.LearnWord }).ToList();
                var check = LearningRules.CheckSentence(expected, placed);
                isCorrect = check.IsCorrect;
                panel.LockSentence();
                answer = $"{string.Join(string.Empty, compare.Select(word => word.LearnWord))}\n{question.Sentence.Translation(player.UiLanguage)}";
                recorder?.RecordSentenceAnswer(question.Sentence.Key, isCorrect, check.WrongWordKeys);
            }

            Answered?.Invoke(new AnswerResult(isCorrect, preset.Kind));
            if (!IsOpen)
            {
                return;
            }

            var feedbackAnswer = isCorrect ? answer : MythArmyTexts.Format(texts, MythArmyTexts.QuestionAnswer, answer);
            panel.ShowFeedback(isCorrect, Text(isCorrect ? MythArmyTexts.QuestionRight : MythArmyTexts.QuestionWrong), feedbackAnswer, !isCorrect);
            next = Build(question.Key);
            if (isCorrect)
            {
                ShowNextAfterCorrect(questionCts.Token);
            }
        }

        async void ShowNextAfterCorrect(CancellationToken token)
        {
            try
            {
                await delay(correctFeedbackSeconds, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!token.IsCancellationRequested)
            {
                ShowNext();
            }
        }

        void OnContinue()
        {
            if (IsOpen && isChecked && next != null)
            {
                ShowNext();
            }
            else if (IsOpen && isChecked)
            {
                Close();
            }
        }

        void ShowNext()
        {
            if (!IsOpen)
            {
                return;
            }

            if (next == null)
            {
                Close();
                return;
            }

            Present(next);
        }

        void OnPlay()
        {
            if (question.Kind == QuestionKind.SelectWord)
            {
                PlaySound(new[] { question.Word });
            }
            else
            {
                PlaySound(compare);
            }
        }

        async void PlaySound(IEnumerable<QuestionWord> sequence)
        {
            StopSound();
            if (audio.Muted)
            {
                return;
            }

            var paths = sequence.Select(word => word.SoundPath).Where(path => path != null).ToList();
            if (paths.Count == 0)
            {
                return;
            }

            var source = new CancellationTokenSource();
            soundCts = source;
            panel.SetSoundPlaying(true);
            try
            {
                foreach (var path in paths)
                {
                    var clip = await content.LoadSoundAsync(path);
                    if (source.IsCancellationRequested)
                    {
                        return;
                    }

                    audio.PlayOneShot(clip);
                    if (clip != null)
                    {
                        await Awaitable.WaitForSecondsAsync(clip.length, source.Token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Question sound failed: {exception.Message}");
            }

            if (soundCts == source)
            {
                soundCts = null;
                source.Dispose();
                panel.SetSoundPlaying(false);
            }
        }

        void StopSound()
        {
            if (soundCts == null)
            {
                return;
            }

            soundCts.Cancel();
            soundCts.Dispose();
            soundCts = null;
            panel.SetSoundPlaying(false);
        }

        string KindText()
        {
            if (preset.Kind == QuestionKind.BuildSentence)
            {
                return preset.ShowTranslation
                    ? string.Format(Text(MythArmyTexts.KindPlaceWords), preset.WordsToPlace)
                    : Text(MythArmyTexts.KindListenPlace);
            }

            switch (preset.Prompt)
            {
                case PromptMode.Translation: return Text(MythArmyTexts.KindFindThai);
                case PromptMode.SoundOnly: return Text(MythArmyTexts.KindListenChoose);
                default: return Text(MythArmyTexts.KindTranslateWord);
            }
        }

        string Text(string key)
        {
            return MythArmyTexts.Get(texts, key);
        }
    }
}
