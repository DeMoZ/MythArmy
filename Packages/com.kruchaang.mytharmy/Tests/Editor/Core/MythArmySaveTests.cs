using NUnit.Framework;

namespace MythArmy.Tests
{
    public class MythArmySaveTests
    {
        [Test]
        public void FromJson_WaveZero_IsRejectedOrClamped()
        {
            var save = new MythArmySave();
            save.Run.Wave = 0;
            Assert.GreaterOrEqual(MythArmySave.FromJson(save.ToJson()).Run.Wave, 1);
            save.Run.Wave = -3;
            Assert.GreaterOrEqual(MythArmySave.FromJson(save.ToJson()).Run.Wave, 1);
        }

        [Test]
        public void FromJson_NegativeValues_AreRejected()
        {
            var save = new MythArmySave();
            save.Meta.Points = -5;
            Assert.IsFalse(MythArmySave.TryParse(save.ToJson(), out _));
            save = new MythArmySave();
            save.Run.UnitLevels[2] = -1;
            Assert.IsFalse(MythArmySave.TryParse(save.ToJson(), out _));
            save = new MythArmySave();
            save.Meta.Ranks[2] = -1;
            Assert.IsFalse(MythArmySave.TryParse(save.ToJson(), out _));
        }

        [Test]
        public void RoundTripKeepsEveryField()
        {
            var save = new MythArmySave();
            save.Run.Wave = 7;
            save.Run.BestWaveInRun = 6;
            save.Run.CorrectInRun = 40;
            save.Run.Streak = 5;
            save.Run.UnitLevels[3] = 12;
            save.Meta.Points = 33;
            save.Meta.LifetimePoints = 120;
            save.Meta.Ranks[5] = 4;
            save.Meta.Achievements.Add("wave_1");
            save.Meta.Achievements.Add("first_boss");
            save.Meta.BestWaveEver = 11;
            save.Meta.TotalCorrect = 300;
            save.Meta.TotalSentenceCorrect = 21;
            save.Meta.Restarts = 2;
            save.Meta.BestStreak = 18;

            var loaded = MythArmySave.FromJson(save.ToJson());

            Assert.AreEqual(1, loaded.Version);
            Assert.AreEqual(7, loaded.Run.Wave);
            Assert.AreEqual(6, loaded.Run.BestWaveInRun);
            Assert.AreEqual(40, loaded.Run.CorrectInRun);
            Assert.AreEqual(5, loaded.Run.Streak);
            CollectionAssert.AreEqual(save.Run.UnitLevels, loaded.Run.UnitLevels);
            Assert.AreEqual(33, loaded.Meta.Points);
            Assert.AreEqual(120, loaded.Meta.LifetimePoints);
            CollectionAssert.AreEqual(save.Meta.Ranks, loaded.Meta.Ranks);
            CollectionAssert.AreEqual(save.Meta.Achievements, loaded.Meta.Achievements);
            Assert.AreEqual(11, loaded.Meta.BestWaveEver);
            Assert.AreEqual(300, loaded.Meta.TotalCorrect);
            Assert.AreEqual(21, loaded.Meta.TotalSentenceCorrect);
            Assert.AreEqual(2, loaded.Meta.Restarts);
            Assert.AreEqual(18, loaded.Meta.BestStreak);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        [TestCase("[1,2")]
        [TestCase("{\"Version\":2}")]
        [TestCase("{\"Version\":1,\"Run\":{\"UnitLevels\":[1,2]}}")]
        public void MissingOrBrokenTextGivesDefaults(string text)
        {
            var loaded = MythArmySave.FromJson(text);
            Assert.AreEqual(1, loaded.Version);
            Assert.AreEqual(1, loaded.Run.Wave);
            Assert.AreEqual(1, loaded.Run.UnitLevels[0]);
            Assert.AreEqual(RunState.Tiers, loaded.Run.UnitLevels.Length);
            Assert.AreEqual(0, loaded.Meta.Points);
            Assert.AreEqual(RunState.Tiers, loaded.Meta.Ranks.Length);
            Assert.AreEqual(0, loaded.Meta.Achievements.Count);
        }

        [Test]
        public void MergeRankGrowsWithLifetimePoints()
        {
            var save = new MythArmySave();
            Assert.AreEqual(1L, save.MergeRank);
            save.Meta.LifetimePoints = 5;
            Assert.AreEqual(5001L, save.MergeRank);
            save.Meta.LifetimePoints = 6;
            Assert.Greater(save.MergeRank, 5001L);
            save.Run.UnitLevels[2] = 9;
            Assert.AreEqual(6010L, save.MergeRank);
        }
    }
}
