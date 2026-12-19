using NUnit.Framework;

namespace MythArmy.Tests
{
    public class RunRulesTests
    {
        MetaSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = MythArmyConfig.DefaultMeta();
        }

        static RunState RunWith(int bestWave, int levelSum)
        {
            var run = new RunState { BestWaveInRun = bestWave };
            run.UnitLevels[0] = levelSum;
            return run;
        }

        [Test]
        public void DefaultsAreWaveOneAndGuardOne()
        {
            var run = new RunState();
            Assert.AreEqual(1, run.Wave);
            Assert.AreEqual(1, run.UnitLevels[0]);
            for (var i = 1; i < RunState.Tiers; i++)
            {
                Assert.AreEqual(0, run.UnitLevels[i]);
            }

            Assert.AreEqual(1, RunRules.LevelSum(run));
        }

        [Test]
        public void UpgradeRaisesOnlyThatTier()
        {
            var run = new RunState();
            RunRules.Upgrade(run, 3);
            Assert.AreEqual(1, run.UnitLevels[3]);
            Assert.AreEqual(2, RunRules.LevelSum(run));
        }

        [Test]
        public void PointsForWaveTwentyFiveAndNinetyNineLevels()
        {
            Assert.AreEqual(174, RunRules.PointsFor(RunWith(25, 100), settings));
        }

        [Test]
        public void PointsForWaveFourAndSixLevels()
        {
            Assert.AreEqual(11, RunRules.PointsFor(RunWith(4, 7), settings));
        }

        [Test]
        public void PointsForNothingIsZero()
        {
            Assert.AreEqual(0, RunRules.PointsFor(RunWith(0, 1), settings));
        }

        [Test]
        public void StartOverResetsRunAndKeepsRanksAndPoints()
        {
            var run = RunWith(25, 100);
            run.Wave = 26;
            run.CorrectInRun = 50;
            run.Streak = 7;
            var meta = new MetaState { Points = 5, LifetimePoints = 8 };
            meta.Ranks[2] = 3;
            var gained = RunRules.StartOver(run, meta, settings);
            Assert.AreEqual(174, gained);
            Assert.AreEqual(179, meta.Points);
            Assert.AreEqual(182, meta.LifetimePoints);
            Assert.AreEqual(1, meta.Restarts);
            Assert.AreEqual(3, meta.Ranks[2]);
            Assert.AreEqual(1, run.Wave);
            Assert.AreEqual(0, run.BestWaveInRun);
            Assert.AreEqual(0, run.CorrectInRun);
            Assert.AreEqual(0, run.Streak);
            Assert.AreEqual(1, run.UnitLevels[0]);
            Assert.AreEqual(1, RunRules.LevelSum(run));
        }

        [Test]
        public void CappedAtOneHundredUnlessUnlocked()
        {
            var run = RunWith(1, 99);
            Assert.IsFalse(RunRules.IsCapped(run, 100, false));
            RunRules.Upgrade(run, 0);
            Assert.AreEqual(100, RunRules.LevelSum(run));
            Assert.IsTrue(RunRules.IsCapped(run, 100, false));
            Assert.IsFalse(RunRules.IsCapped(run, 100, true));
        }

        [Test]
        public void RecordAnswerCountsAndResetsStreak()
        {
            var run = new RunState();
            var meta = new MetaState();
            RunRules.RecordAnswer(run, meta, true, false);
            RunRules.RecordAnswer(run, meta, true, true);
            Assert.AreEqual(2, run.Streak);
            Assert.AreEqual(2, run.CorrectInRun);
            Assert.AreEqual(2, meta.TotalCorrect);
            Assert.AreEqual(1, meta.TotalSentenceCorrect);
            Assert.AreEqual(2, meta.BestStreak);
            RunRules.RecordAnswer(run, meta, false, false);
            Assert.AreEqual(0, run.Streak);
            Assert.AreEqual(2, meta.BestStreak);
        }

        [Test]
        public void WaveClearedAdvancesAndTracksBest()
        {
            var run = new RunState();
            var meta = new MetaState();
            RunRules.WaveCleared(run, meta, 1);
            Assert.AreEqual(2, run.Wave);
            Assert.AreEqual(1, run.BestWaveInRun);
            Assert.AreEqual(1, meta.BestWaveEver);
        }
    }
}
