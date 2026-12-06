using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class QuestionServiceTests
    {
        static readonly QuestionPreset Select4 = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.LearnWord, Options = 4 };
        static readonly QuestionPreset Sentence4 = new QuestionPreset { Kind = QuestionKind.BuildSentence, Prompt = PromptMode.LearnWord, WordsToPlace = 4 };

        FakeContentSource source;
        FakeQuestionPanel panel;
        GameObject areaObject;

        [SetUp]
        public void SetUp()
        {
            source = new FakeContentSource();
            panel = new FakeQuestionPanel();
            areaObject = new GameObject("Area", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(areaObject);
        }

        QuestionService Service(int starterWords = 0)
        {
            return new QuestionService(panel, source, new LocalPlayerInfo(), new LocalTexts(), new LocalAudio(), starterWords, 1f);
        }

        static TestContent Content(int words)
        {
            var content = new TestContent();
            content.AddWords(words);
            return content;
        }

        [Test]
        public void NoWords_NeedsPlayedWords()
        {
            source.Content = Content(5);
            source.Progress = new ProgressLog();
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedWords, Service().GetAvailability(Select4).State);
            Assert.IsNull(Service().Open(Select4, (RectTransform)areaObject.transform));
            Assert.IsTrue(Service(50).GetAvailability(Select4).IsAvailable);
        }

        [Test]
        public void NoLongSentence_NeedsPlayedSentencesWithMinWords()
        {
            var content = Content(8);
            content.AddSentence("s", 0, 1, 2);
            var progress = new ProgressLog();
            progress.Set(true, TestContent.Entry("s", 1));
            source.Content = content;
            source.Progress = progress;
            var availability = Service().GetAvailability(Sentence4);
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedSentences, availability.State);
            Assert.AreEqual(4, availability.MinWords);
        }

        [Test]
        public void ContentMissing_NoContent()
        {
            var service = Service();
            Assert.AreEqual(QuestionAvailabilityState.NoContent, service.GetAvailability(Select4).State);
            Assert.IsNull(service.Open(Select4, (RectTransform)areaObject.transform));
            Assert.AreEqual(1, source.RetryCount);
        }

        [Test]
        public void ContentRetriedOnOpen()
        {
            source.LoadOnRetry = Content(6);
            source.Progress = new ProgressLog();
            var service = Service(50);
            Assert.AreEqual(QuestionAvailabilityState.NoContent, service.GetAvailability(Select4).State);
            var session = service.Open(Select4, (RectTransform)areaObject.transform);
            Assert.IsNotNull(session);
            Assert.IsTrue(session.IsOpen);
            Assert.AreEqual(1, source.RetryCount);
            Assert.IsTrue(service.GetAvailability(Select4).IsAvailable);
        }

        [Test]
        public void InvalidPreset_StaysUnsupportedWithoutContent()
        {
            var invalid = new QuestionPreset { Kind = QuestionKind.SelectWord, Options = 1 };
            Assert.AreEqual(QuestionAvailabilityState.Unsupported, Service().GetAvailability(invalid).State);
        }

        [Test]
        public void ReplacedProgress_IsUsed()
        {
            source.Content = Content(5);
            var first = new ProgressLog();
            first.Set(false, TestContent.Entry(TestContent.Key(0), 0));
            first.Set(false, TestContent.Entry(TestContent.Key(1), 5));
            source.Progress = first;
            var service = Service();
            Assert.IsNotNull(service.Open(Select4, (RectTransform)areaObject.transform));
            Assert.AreEqual("th0", panel.PromptText);
            var second = new ProgressLog();
            second.Set(false, TestContent.Entry(TestContent.Key(0), 5));
            second.Set(false, TestContent.Entry(TestContent.Key(1), 0));
            source.Progress = second;
            var reopened = service.Open(Select4, (RectTransform)areaObject.transform);
            Assert.IsNotNull(reopened);
            Assert.AreEqual("th1", panel.PromptText);
        }

        [Test]
        public void OpeningAgain_ClosesThePreviousSession()
        {
            source.Content = Content(6);
            source.Progress = new ProgressLog();
            var service = Service(50);
            var first = service.Open(Select4, (RectTransform)areaObject.transform);
            var second = service.Open(Select4, (RectTransform)areaObject.transform);
            Assert.IsFalse(first.IsOpen);
            Assert.IsTrue(second.IsOpen);
        }
    }
}
