using System;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class QuestionSessionTests
    {
        static readonly QuestionPreset Select4 = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.LearnWord, Options = 4, ShowTransliteration = true };
        static readonly QuestionPreset Sentence = new QuestionPreset { Kind = QuestionKind.BuildSentence, Prompt = PromptMode.LearnWord, WordsToPlace = 2, ExtraWords = 1, ShowTranslation = true };

        TestContent content;
        ProgressLog progress;
        FakeQuestionPanel panel;
        LocalAudio audio;
        LocalTexts texts;
        LocalPlayerInfo player;
        GameObject areaObject;
        int closed;
        readonly System.Collections.Generic.List<AnswerResult> answers = new System.Collections.Generic.List<AnswerResult>();
        AwaitableCompletionSource pendingDelay;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent();
            for (var i = 0; i < 8; i++)
            {
                content.AddWord(i, "S", sound: true);
            }

            progress = new ProgressLog();
            progress.Set(false, TestContent.Entry(TestContent.Key(0), 0));
            panel = new FakeQuestionPanel();
            audio = new LocalAudio();
            texts = new LocalTexts();
            player = new LocalPlayerInfo();
            areaObject = new GameObject("Area", typeof(RectTransform));
            closed = 0;
            answers.Clear();
            pendingDelay = null;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(areaObject);
        }

        QuestionSession Open(QuestionPreset preset, bool manualDelay = false)
        {
            Func<float, CancellationToken, Awaitable> delay = (seconds, token) =>
            {
                pendingDelay = new AwaitableCompletionSource();
                if (!manualDelay)
                {
                    pendingDelay.SetResult();
                }

                return pendingDelay.Awaitable;
            };
            var builder = new QuestionBuilder(content, progress, 0, new System.Random(3));
            var session = new QuestionSession(preset, (RectTransform)areaObject.transform, panel, builder, content, player, texts,
                audio, 1f, delay);
            session.Answered += answers.Add;
            session.Closed += () => closed++;
            session.Start();
            return session;
        }

        [Test]
        public void SelectWord_RightPick_ReportsCorrect()
        {
            var session = Open(Select4, true);
            Assert.AreEqual(4, panel.Options.Count);
            Assert.IsFalse(panel.CheckEnabled);
            var correct = panel.Options.FindIndex(option => option.Text == "t0");
            panel.Pick(correct);
            Assert.IsTrue(panel.CheckEnabled);
            panel.Check();
            Assert.AreEqual(1, answers.Count);
            Assert.IsTrue(answers[0].IsCorrect);
            Assert.AreEqual(QuestionKind.SelectWord, answers[0].Kind);
            Assert.IsTrue(panel.FeedbackCorrect);
            Assert.IsFalse(panel.FeedbackShowContinue);
            Assert.IsTrue(session.IsOpen);
        }

        [Test]
        public void SelectWord_WrongPick_ShowsRightAndWaits()
        {
            Open(Select4);
            var correct = panel.Options.FindIndex(option => option.Text == "t0");
            var wrong = correct == 0 ? 1 : 0;
            panel.Pick(wrong);
            panel.Check();
            Assert.IsFalse(answers[0].IsCorrect);
            Assert.AreEqual(correct, panel.MarkedCorrect);
            Assert.AreEqual(wrong, panel.MarkedSelected);
            Assert.IsFalse(panel.FeedbackCorrect);
            Assert.IsTrue(panel.FeedbackShowContinue);
            Assert.AreEqual(1, panel.QuestionsShown);
            panel.Continue();
            Assert.AreEqual(2, panel.QuestionsShown);
        }

        [Test]
        public void Right_NextQuestionFollows()
        {
            var session = Open(Select4, true);
            var correct = panel.Options.FindIndex(option => option.Text == "t0");
            panel.Pick(correct);
            panel.Check();
            Assert.AreEqual(1, panel.QuestionsShown);
            pendingDelay.SetResult();
            Assert.AreEqual(2, panel.QuestionsShown);
            Assert.IsNull(panel.FeedbackCorrect);
            Assert.IsTrue(session.IsOpen);
        }

        [Test]
        public void Right_NextQuestionFollows_NotAfterClose()
        {
            var session = Open(Select4, true);
            panel.Pick(panel.Options.FindIndex(option => option.Text == "t0"));
            panel.Check();
            session.Close();
            pendingDelay.SetResult();
            Assert.AreEqual(1, panel.QuestionsShown);
        }

        [Test]
        public void Right_ContinueThenTimer_KeepsNextQuestionOpen()
        {
            var session = Open(Select4, true);
            panel.Pick(panel.Options.FindIndex(option => option.Text == "t0"));
            panel.Check();
            panel.Continue();
            Assert.AreEqual(2, panel.QuestionsShown);
            pendingDelay.SetResult();
            Assert.IsTrue(session.IsOpen);
            Assert.AreEqual(0, closed);
            Assert.AreEqual(2, panel.QuestionsShown);
        }

        [Test]
        public void FixedWord_ClickIgnored()
        {
            content.AddSentence("s", 0, 1, 2);
            progress.Set(false, TestContent.Entry(TestContent.Key(1), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(2), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(3), 1));
            progress.Set(true, TestContent.Entry("s", 0));
            Open(Sentence, true);
            var fixedIndex = panel.Display.FindIndex(chip => !chip.IsPlaceholder);
            Assert.GreaterOrEqual(fixedIndex, 0);
            var mixBefore = panel.Mix.Count;
            panel.Chip(fixedIndex, -1);
            Assert.AreEqual(mixBefore, panel.Mix.Count);
            Assert.IsFalse(panel.Display[fixedIndex].IsPlaceholder);
            panel.Chip(-1, panel.Mix.FindIndex(chip => chip.Text == "th0"));
            var placed = panel.Display.FindIndex(chip => chip.Text == "th0");
            panel.Chip(placed, -1);
            Assert.IsTrue(panel.Display[placed].IsPlaceholder);
        }

        [Test]
        public void Close_RaisesClosedOnce()
        {
            var session = Open(Select4);
            panel.CloseButton();
            session.Close();
            panel.CloseButton();
            Assert.AreEqual(1, closed);
            Assert.IsFalse(session.IsOpen);
            Assert.IsFalse(panel.Visible);
        }

        [Test]
        public void Muted_NoSound()
        {
            audio.Muted = true;
            Open(Select4);
            panel.Play();
            Assert.AreEqual(0, audio.PlayCount);
            Assert.AreEqual(0, content.LoadedSounds.Count);
        }

        [Test]
        public void Unmuted_PlaysTheWordSound()
        {
            Open(Select4);
            Assert.AreEqual(new[] { "snd/w000.mp3" }, content.LoadedSounds.ToArray());
            Assert.AreEqual(1, audio.PlayCount);
            Assert.IsTrue(panel.SoundAvailable);
        }

        [Test]
        public void Sentence_CheckUsesChecker()
        {
            content.AddSentence("s", 0, 1, 2);
            progress.Set(false, TestContent.Entry(TestContent.Key(1), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(2), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(3), 1));
            progress.Set(true, TestContent.Entry("s", 0));
            Open(Sentence, true);
            Assert.AreEqual(3, panel.Display.Count);
            Assert.AreEqual(2, panel.Display.Count(chip => chip.IsPlaceholder));
            Assert.AreEqual(3, panel.Mix.Count);
            Assert.IsFalse(panel.CheckEnabled);
            var order = new[] { "th0", "th1" };
            foreach (var text in order)
            {
                panel.Chip(-1, panel.Mix.FindIndex(chip => chip.Text == text));
            }

            Assert.IsTrue(panel.CheckEnabled);
            panel.Check();
            Assert.IsTrue(answers[0].IsCorrect);
            Assert.AreEqual(QuestionKind.BuildSentence, answers[0].Kind);
            Assert.IsTrue(panel.SentenceLocked);
        }

        [Test]
        public void Sentence_WrongOrder_IsWrong()
        {
            content.AddSentence("s", 0, 1, 2);
            progress.Set(false, TestContent.Entry(TestContent.Key(1), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(2), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(3), 1));
            progress.Set(true, TestContent.Entry("s", 0));
            Open(Sentence);
            foreach (var text in new[] { "th1", "th0" })
            {
                panel.Chip(-1, panel.Mix.FindIndex(chip => chip.Text == text));
            }

            panel.Check();
            Assert.IsFalse(answers[0].IsCorrect);
            Assert.IsTrue(panel.FeedbackShowContinue);
        }

        [Test]
        public void Sentence_HighlightingSecondPlaceholder_MovesTargetSlot()
        {
            content.AddSentence("s", 0, 1, 2);
            progress.Set(false, TestContent.Entry(TestContent.Key(1), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(2), 1));
            progress.Set(false, TestContent.Entry(TestContent.Key(3), 1));
            progress.Set(true, TestContent.Entry("s", 0));
            Open(Sentence, true);

            var firstPlaceholder = panel.Display.FindIndex(chip => chip.IsPlaceholder);
            var secondPlaceholder = panel.Display.FindIndex(firstPlaceholder + 1, chip => chip.IsPlaceholder);
            Assert.GreaterOrEqual(firstPlaceholder, 0);
            Assert.Greater(secondPlaceholder, firstPlaceholder);

            panel.Chip(firstPlaceholder, -1);
            Assert.IsTrue(panel.Display[firstPlaceholder].IsHighlighted);
            Assert.IsFalse(panel.Display[secondPlaceholder].IsHighlighted);

            panel.Chip(secondPlaceholder, -1);
            Assert.IsFalse(panel.Display[firstPlaceholder].IsHighlighted);
            Assert.IsTrue(panel.Display[secondPlaceholder].IsHighlighted);
        }

        [Test]
        public void WrongAnswer_FeedbackUsesAnswerTemplate()
        {
            Open(Select4);
            var correct = panel.Options.FindIndex(option => option.Text == "t0");
            var wrong = correct == 0 ? 1 : 0;
            panel.Pick(wrong);
            panel.Check();
            StringAssert.StartsWith("Answer: ", panel.FeedbackAnswer);
        }

        [Test]
        public void NothingToAsk_ClosesAtOnce()
        {
            content.WordList.Clear();
            var session = Open(Select4);
            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(1, closed);
        }
    }
}
