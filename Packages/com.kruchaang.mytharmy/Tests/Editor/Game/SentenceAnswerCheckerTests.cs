using System.Collections.Generic;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class SentenceAnswerCheckerTests
    {
        static QuestionWord Word(string key, string spelling)
        {
            return new QuestionWord { Key = key, LearnWord = spelling };
        }

        [Test]
        public void SameOrder_Right()
        {
            var words = new List<QuestionWord> { Word("a", "x"), Word("b", "y"), Word("c", "z") };
            Assert.IsTrue(SentenceAnswerChecker.Check(words, words, out var wrong));
            Assert.AreEqual(0, wrong.Count);
        }

        [Test]
        public void SameSpellingSwap_Right()
        {
            var compare = new List<QuestionWord> { Word("a", "x"), Word("b", "x"), Word("c", "z") };
            var display = new List<QuestionWord> { compare[1], compare[0], compare[2] };
            Assert.IsTrue(SentenceAnswerChecker.Check(compare, display, out var wrong));
            Assert.AreEqual(0, wrong.Count);
        }

        [Test]
        public void Swap_ListsBothMisplacedWords()
        {
            var compare = new List<QuestionWord> { Word("a", "x"), Word("b", "y"), Word("c", "z") };
            var display = new List<QuestionWord> { compare[1], compare[0], compare[2] };
            Assert.IsFalse(SentenceAnswerChecker.Check(compare, display, out var wrong));
            CollectionAssert.AreEquivalent(new[] { "a", "b" }, new HashSet<string>(wrong.ConvertAll(word => word.Key)));
        }
    }
}
