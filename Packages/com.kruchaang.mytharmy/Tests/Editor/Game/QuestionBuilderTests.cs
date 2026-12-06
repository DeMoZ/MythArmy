using System;
using System.Linq;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class QuestionBuilderTests
    {
        static readonly QuestionPreset Select4 = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.LearnWord, Options = 4 };
        static readonly QuestionPreset SelectSound = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.SoundOnly, Options = 4 };
        static readonly QuestionPreset Sentence2 = new QuestionPreset { Kind = QuestionKind.BuildSentence, Prompt = PromptMode.LearnWord, WordsToPlace = 2 };
        static readonly QuestionPreset Sentence4 = new QuestionPreset { Kind = QuestionKind.BuildSentence, Prompt = PromptMode.LearnWord, WordsToPlace = 4 };
        static readonly QuestionPreset SentenceSound = new QuestionPreset { Kind = QuestionKind.BuildSentence, Prompt = PromptMode.SoundOnly, WordsToPlace = 2 };

        TestContent content;
        ProgressLog progress;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent();
            progress = new ProgressLog();
        }

        QuestionBuilder Builder(int starter = 50, int seed = 1)
        {
            return new QuestionBuilder(content, progress, starter, new Random(seed));
        }

        void Played(int index, float mark, int day = 1)
        {
            progress.Set(false, TestContent.Entry(TestContent.Key(index), mark, day));
        }

        string FirstKey(QuestionBuilder builder, string exclude = null, QuestionPreset? preset = null)
        {
            Assert.IsTrue(builder.TryBuild(preset ?? Select4, exclude, "English", out var question));
            return question.Key;
        }

        [Test]
        public void NewPlayer_PoolIsFirst50BookWords()
        {
            content.AddWords(80);
            var pool = Builder().WordPool();
            Assert.AreEqual(50, pool.Count);
            Assert.AreEqual(Enumerable.Range(0, 50).Select(TestContent.Key).ToArray(), pool.Select(word => word.Key).ToArray());
        }

        [Test]
        public void FewPlayed_FilledTo50InBookOrder()
        {
            content.AddWords(80);
            Played(70, 1);
            Played(71, 1);
            Played(72, 1);
            var keys = Builder().WordPool().Select(word => word.Key).ToList();
            Assert.AreEqual(50, keys.Count);
            var expected = Enumerable.Range(0, 47).Concat(new[] { 70, 71, 72 }).Select(TestContent.Key).ToList();
            Assert.AreEqual(expected, keys);
        }

        [Test]
        public void ManyPlayed_NoUnplayedAdded()
        {
            content.AddWords(80);
            for (var i = 10; i < 70; i++)
            {
                Played(i, 1);
            }

            var pool = Builder().WordPool();
            Assert.AreEqual(60, pool.Count);
            Assert.IsTrue(pool.All(word => progress.Words.ContainsKey(word.Key)));
        }

        [Test]
        public void UnplayedWord_CountsAsMarkZeroNeverAnswered()
        {
            content.AddWords(2);
            Played(1, 0, 20);
            Assert.AreEqual(TestContent.Key(0), FirstKey(Builder()));
            progress = new ProgressLog();
            Played(0, 1);
            Assert.AreEqual(TestContent.Key(1), FirstKey(Builder()));
        }

        [Test]
        public void Sentences_NotFilled()
        {
            content.AddWords(10);
            content.AddSentence("a", 0, 1);
            var builder = Builder();
            var availability = builder.GetAvailability(Sentence2);
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedSentences, availability.State);
            Assert.AreEqual(2, availability.MinWords);
            Assert.IsFalse(builder.TryBuild(Sentence2, null, "English", out _));
        }

        [Test]
        public void LowestMarkFirst()
        {
            content.AddWords(3);
            Played(0, 5);
            Played(1, 2);
            Played(2, 4);
            Assert.AreEqual(TestContent.Key(1), FirstKey(Builder(0)));
        }

        [Test]
        public void EqualMarks_OldestFirst()
        {
            content.AddWords(3);
            Played(0, 1, 20);
            Played(1, 1, 5);
            Played(2, 1, 12);
            var builder = Builder(0);
            Assert.AreEqual(TestContent.Key(1), FirstKey(builder));
            Assert.AreEqual(TestContent.Key(2), FirstKey(builder, TestContent.Key(1)));
        }

        [Test]
        public void NotSameKeyTwice()
        {
            content.AddWords(3);
            Played(0, 1);
            Played(1, 2);
            Played(2, 3);
            Assert.AreEqual(TestContent.Key(1), FirstKey(Builder(0), TestContent.Key(0)));
        }

        [Test]
        public void OnlyKeyLeft_RepeatsIt()
        {
            content.AddWords(1);
            Played(0, 1);
            Assert.AreEqual(TestContent.Key(0), FirstKey(Builder(0), TestContent.Key(0)));
        }

        [Test]
        public void Distractors_SameSectionFirst()
        {
            for (var i = 0; i < 10; i++)
            {
                content.AddWord(i, i < 6 ? "A" : "B");
            }

            Played(0, 0);
            for (var seed = 0; seed < 10; seed++)
            {
                Assert.IsTrue(Builder(0, seed).TryBuild(Select4, null, "English", out var question));
                Assert.AreEqual(4, question.Options.Count);
                Assert.IsTrue(question.Options.All(word => word.Section == "A"));
                Assert.AreSame(question.Word, question.Options[question.CorrectIndex]);
            }
        }

        [Test]
        public void Distractors_FallBackToOtherSections()
        {
            content.AddWord(0, "A");
            content.AddWord(1, "A");
            content.AddWord(2, "B");
            content.AddWord(3, "B");
            Played(0, 0);
            Assert.IsTrue(Builder(0).TryBuild(Select4, null, "English", out var question));
            Assert.AreEqual(4, question.Options.Count);
        }

        [Test]
        public void Distractors_NoDuplicateTranslation()
        {
            content.AddWord(0, translation: "same");
            content.AddWord(1, translation: "same");
            content.AddWord(2, translation: "other");
            content.AddWord(3, translation: "other");
            content.AddWord(4, translation: "third");
            content.AddWord(5, translation: "fourth");
            Played(0, 0);
            for (var seed = 0; seed < 10; seed++)
            {
                Assert.IsTrue(Builder(0, seed).TryBuild(Select4, null, "English", out var question));
                var texts = question.Options.Select(word => word.Translation("English")).ToList();
                Assert.AreEqual(texts.Count, texts.Distinct().Count());
                Assert.AreEqual(4, texts.Count);
            }
        }

        [Test]
        public void Distractors_NoDuplicateThaiSpelling()
        {
            content.AddWord(0);
            content.AddWord(1);
            content.AddWord(2);
            content.AddWord(3);
            content.AddWord(4);
            content.AddWord(5);
            content.WordList[1].LearnWord = content.WordList[0].LearnWord;
            Played(0, 0);
            var translation = new QuestionPreset { Kind = QuestionKind.SelectWord, Prompt = PromptMode.Translation, Options = 4 };
            for (var seed = 0; seed < 10; seed++)
            {
                Assert.IsTrue(Builder(0, seed).TryBuild(translation, null, "English", out var question));
                Assert.AreEqual(TestContent.Key(0), question.Key);
                var spellings = question.Options.Select(word => word.LearnWord).ToList();
                Assert.AreEqual(spellings.Count, spellings.Distinct().Count());
                Assert.IsFalse(question.Options.Any(word => word.Key == TestContent.Key(1)));
            }
        }

        [Test]
        public void Fill_OnlyFromBookWords()
        {
            for (var i = 0; i < 10; i++)
            {
                content.AddWord(i, i < 5 ? "S" : null);
            }

            var pool = Builder().WordPool();
            Assert.AreEqual(Enumerable.Range(0, 5).Select(TestContent.Key).ToArray(), pool.Select(word => word.Key).ToArray());
            Played(7, 1);
            Assert.IsTrue(Builder().WordPool().Any(word => word.Key == TestContent.Key(7)));
        }

        [Test]
        public void SentenceSoundOnly_ChecksFemaleFormSound()
        {
            content.AddWord(0, sound: true);
            var male = content.AddWord(1, sound: true);
            male.Key = "x/_Polite male_";
            var female = content.AddWord(2);
            female.Key = "x/_Polite female_";
            var sentence = new QuestionSentence { Key = "g" };
            sentence.Words.Add(new SentenceWord { WordKey = TestContent.Key(0), DisplayIndex = 0 });
            sentence.Words.Add(new SentenceWord { WordKey = male.Key, DisplayIndex = 4, Modifiers = 4 });
            content.SentenceList.Add(sentence);
            progress.Set(true, TestContent.Entry("g", 1));
            Assert.AreEqual(0, Builder().SentenceCandidates(SentenceSound).Count);
            female.SoundPath = "snd/f.mp3";
            Assert.AreEqual(1, Builder().SentenceCandidates(SentenceSound).Count);
        }

        [Test]
        public void SoundOnly_SkipsWordsWithoutSound()
        {
            content.AddWord(0);
            content.AddWord(1, sound: true);
            content.AddWord(2);
            var builder = Builder();
            Assert.AreEqual(TestContent.Key(1), FirstKey(builder, preset: SelectSound));
            Assert.AreEqual(1, builder.WordCandidates(SelectSound).Count);
            content.WordList.Clear();
            content.AddWord(0);
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedWords, Builder().GetAvailability(SelectSound).State);
        }

        [Test]
        public void Sentence_NeedsEnoughWords()
        {
            content.AddWords(10);
            content.AddSentence("s3", 0, 1, 2);
            progress.Set(true, TestContent.Entry("s3", 1));
            var builder = Builder();
            Assert.IsTrue(builder.GetAvailability(Sentence2).IsAvailable);
            var availability = builder.GetAvailability(Sentence4);
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedSentences, availability.State);
            Assert.AreEqual(4, availability.MinWords);
        }

        [Test]
        public void SentenceSoundOnly_NeedsAllWordSounds()
        {
            content.AddWord(0, sound: true);
            content.AddWord(1, sound: true);
            content.AddWord(2);
            content.AddSentence("all", 0, 1);
            content.AddSentence("some", 0, 2);
            progress.Set(true, TestContent.Entry("all", 1));
            progress.Set(true, TestContent.Entry("some", 0));
            var builder = Builder();
            var candidates = builder.SentenceCandidates(SentenceSound);
            Assert.AreEqual(new[] { "all" }, candidates.Select(sentence => sentence.Key).ToArray());
            Assert.AreEqual(2, builder.SentenceCandidates(Sentence2).Count);
        }

        [Test]
        public void InvalidPreset_Unsupported()
        {
            content.AddWords(5);
            var invalid = new QuestionPreset { Kind = QuestionKind.SelectWord, Options = 1 };
            var builder = Builder();
            Assert.AreEqual(QuestionAvailabilityState.Unsupported, builder.GetAvailability(invalid).State);
            Assert.IsFalse(builder.TryBuild(invalid, null, "English", out _));
            var tooLong = new QuestionPreset { Kind = QuestionKind.BuildSentence, WordsToPlace = 5 };
            Assert.AreEqual(QuestionAvailabilityState.Unsupported, builder.GetAvailability(tooLong).State);
        }
    }
}
