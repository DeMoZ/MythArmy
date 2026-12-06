using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class SentenceQuestionPreparerTests
    {
        TestContent content;
        ProgressLog progress;

        [SetUp]
        public void SetUp()
        {
            content = new TestContent();
            progress = new ProgressLog();
            content.AddWords(20);
        }

        SentenceQuestionPreparer Preparer(int seed = 1, int starter = 0)
        {
            var builder = new QuestionBuilder(content, progress, starter, new Random(seed));
            return new SentenceQuestionPreparer(content, new Random(seed), builder.WordPool);
        }

        static QuestionPreset Preset(int places, int extra)
        {
            return new QuestionPreset { Kind = QuestionKind.BuildSentence, WordsToPlace = places, ExtraWords = extra };
        }

        QuestionSentence Sentence(int[] displayIndices)
        {
            var sentence = content.AddSentence("s", Enumerable.Range(0, displayIndices.Length).ToArray());
            for (var i = 0; i < displayIndices.Length; i++)
            {
                sentence.Words[i].DisplayIndex = displayIndices[i];
            }

            return sentence;
        }

        [Test]
        public void HidesLowestDisplayIndices()
        {
            var question = Preparer().Prepare(Sentence(new[] { 7, 5, 0, 4 }), Preset(2, 0));
            Assert.AreEqual(new[] { TestContent.Key(0), TestContent.Key(1), "", "" }, question.DisplayKeys.ToArray());
            Assert.AreEqual(new[] { TestContent.Key(0), TestContent.Key(1), TestContent.Key(2), TestContent.Key(3) }, question.CompareKeys.ToArray());
            CollectionAssert.AreEquivalent(new[] { TestContent.Key(2), TestContent.Key(3) }, question.MixKeys);
        }

        [Test]
        public void MixHasHiddenPlusExtra()
        {
            for (var i = 4; i < 12; i++)
            {
                progress.Set(false, TestContent.Entry(TestContent.Key(i), 1));
            }

            var question = Preparer().Prepare(Sentence(new[] { 0, 1, 2, 3 }), Preset(3, 2));
            Assert.AreEqual(5, question.MixKeys.Count);
            Assert.AreEqual(5, question.MixKeys.Distinct().Count());
            Assert.AreEqual(1, question.DisplayKeys.Count(key => key != ""));
        }

        [Test]
        public void ExtraFromPlayedWords()
        {
            for (var i = 4; i < 8; i++)
            {
                progress.Set(false, TestContent.Entry(TestContent.Key(i), 1));
            }

            for (var seed = 0; seed < 10; seed++)
            {
                var question = Preparer(seed).Prepare(Sentence(new[] { 0, 1, 2 }), Preset(2, 3));
                var extra = question.MixKeys.Where(key => !question.CompareKeys.Contains(key)).ToList();
                Assert.AreEqual(3, extra.Count);
                Assert.IsTrue(extra.All(key => progress.Words.ContainsKey(key)));
            }
        }

        [Test]
        public void SeededRandom_SameResult()
        {
            for (var i = 4; i < 14; i++)
            {
                progress.Set(false, TestContent.Entry(TestContent.Key(i), 1));
            }

            var sentence = Sentence(new[] { 0, 1, 2, 3 });
            var a = Preparer(7).Prepare(sentence, Preset(3, 3));
            var b = Preparer(7).Prepare(sentence, Preset(3, 3));
            Assert.AreEqual(a.MixKeys, b.MixKeys);
        }

        [Test]
        public void ExtraWords_NoSameSpellingAsTheSentence()
        {
            content.WordList[10].LearnWord = content.WordList[0].LearnWord;
            for (var i = 4; i < 12; i++)
            {
                progress.Set(false, TestContent.Entry(TestContent.Key(i), 1));
            }

            for (var seed = 0; seed < 10; seed++)
            {
                var question = Preparer(seed).Prepare(Sentence(new[] { 0, 1, 2 }), Preset(1, 6));
                Assert.IsFalse(question.MixKeys.Contains(TestContent.Key(10)));
            }
        }

        [Test]
        public void GenderWords_UseFemaleForms()
        {
            var male = content.AddWord(20, "G");
            male.Key = "Thai/Vocabulary/Gender/_Polite male_";
            var female = content.AddWord(21, "G");
            female.Key = "Thai/Vocabulary/Gender/_Polite female_";
            var sentence = content.AddSentence("g", 0, 1);
            sentence.Words.Add(new SentenceWord { WordKey = male.Key, DisplayIndex = 4, Modifiers = 4 });
            var question = Preparer().Prepare(sentence, Preset(1, 0));
            Assert.AreEqual(female.Key, question.CompareKeys[2]);
        }
    }
}
