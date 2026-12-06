using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MythArmy.Game.Tests
{
    public class SampleContentTests
    {
        const string Path = "Packages/com.kruchaang.mytharmy/Content/Dev/SampleContent.asset";

        static SampleContent Load()
        {
            var content = AssetDatabase.LoadAssetAtPath<SampleContent>(Path);
            Assert.NotNull(content);
            return content;
        }

        [Test]
        public void Parse_ReadsWordsSentencesAndProgress()
        {
            var content = Load();
            var data = ContentBase.Parse(content.Base.text);
            Assert.AreEqual("Thai", data.LearnLanguage);
            Assert.AreEqual(27, data.Words.Count);
            Assert.AreEqual(8, data.Sentences.Count);
            Assert.AreEqual(new[] { "Mix", "Fruits" }, data.Words.Select(word => word.Section).Distinct().ToArray());
            var want = data.Words[0];
            Assert.AreEqual("Thai/Vocabulary/Mix/Want", want.Key);
            Assert.AreEqual("Want", want.Translation("English"));
            Assert.AreEqual("Хотеть", want.Translation("Russian"));
            Assert.AreEqual("Want", want.Translation("German"));
            Assert.IsFalse(string.IsNullOrEmpty(want.LearnWord));
            Assert.IsFalse(string.IsNullOrEmpty(want.Phonetics));
            Assert.IsNotNull(want.SoundPath);
            Assert.IsNull(data.Words.First(word => word.Key.EndsWith("/Drink")).SoundPath);
            var progress = ProgressLog.Parse(content.Progress.text);
            Assert.AreEqual(7, progress.Words.Count);
            Assert.AreEqual(5, progress.Sentences.Count);
            var entry = progress.Words["Thai/Vocabulary/Mix/Want"];
            Assert.AreEqual(3f, entry.Mark);
            Assert.AreEqual(2, entry.SuccessSequence);
            Assert.AreEqual(new[] { true, true, false }, entry.Answers.ToArray());
            Assert.AreEqual(2026, entry.UtcTime.Year);
            Assert.IsTrue(data.Words.All(word => data.Words.Count(other => other.Key == word.Key) == 1));
            Assert.IsTrue(data.Sentences.SelectMany(sentence => sentence.Words).All(part => data.Words.Any(word => word.Key == part.WordKey)));
        }

        [Test]
        public void EveryMediaPath_HasClip()
        {
            var content = Load();
            var data = ContentBase.Parse(content.Base.text);
            var withSound = data.Words.Where(word => word.SoundPath != null).ToList();
            Assert.GreaterOrEqual(withSound.Count, 8);
            foreach (var word in withSound)
            {
                Assert.NotNull(content.Clip(word.SoundPath), word.SoundPath);
            }
        }

        [Test]
        public void HasSentencesOfFourWords()
        {
            var data = ContentBase.Parse(Load().Base.text);
            Assert.GreaterOrEqual(data.Sentences.Count(sentence => sentence.Words.Count >= 4), 2);
            Assert.IsTrue(data.Sentences.All(sentence => sentence.Words.Count >= 2 && sentence.Words.Count <= 6));
        }

        [Test]
        public void UnknownSchema_Fails()
        {
            Assert.Throws<System.FormatException>(() => ContentBase.Parse("{\"schema\":2}"));
        }
    }
}
