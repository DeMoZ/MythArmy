using NUnit.Framework;

namespace MythArmy.Tests
{
    public class AchievementsTests
    {
        RunState run;
        MetaState meta;

        [SetUp]
        public void SetUp()
        {
            run = new RunState();
            meta = new MetaState();
        }

        void AssertOnce(string id, int points, AchievementEvent e)
        {
            var first = Achievements.Evaluate(run, meta, e);
            CollectionAssert.Contains(first, id);
            Assert.AreEqual(points, meta.Points);
            Assert.AreEqual(points, meta.LifetimePoints);
            Assert.IsTrue(meta.Achievements.Contains(id));
            var second = Achievements.Evaluate(run, meta, e);
            CollectionAssert.DoesNotContain(second, id);
            Assert.AreEqual(points, meta.Points);
        }

        [Test]
        public void WaveOne()
        {
            AssertOnce("wave_1", 5, AchievementEvent.WaveCleared(1));
        }

        [Test]
        public void WaveTen()
        {
            Achievements.Evaluate(run, meta, AchievementEvent.WaveCleared(1));
            meta.Points = 0;
            meta.LifetimePoints = 0;
            AssertOnce("wave_10", 20, AchievementEvent.WaveCleared(10));
        }

        [Test]
        public void WaveTwentyFive()
        {
            meta.Achievements.Add("wave_1");
            meta.Achievements.Add("wave_10");
            AssertOnce("wave_25", 50, AchievementEvent.WaveCleared(25));
        }

        [Test]
        public void WaveFifty()
        {
            meta.Achievements.Add("wave_1");
            meta.Achievements.Add("wave_10");
            meta.Achievements.Add("wave_25");
            AssertOnce("wave_50", 100, AchievementEvent.WaveCleared(50));
        }

        [Test]
        public void FirstBoss()
        {
            AssertOnce("first_boss", 20, AchievementEvent.BossKilled());
        }

        [Test]
        public void FirstStar()
        {
            AssertOnce("first_star", 10, AchievementEvent.LevelUp(1));
        }

        [Test]
        public void LevelUpWithoutStarGrantsNothing()
        {
            Assert.AreEqual(0, Achievements.Evaluate(run, meta, AchievementEvent.LevelUp(0)).Count);
            Assert.AreEqual(0, meta.Points);
        }

        [Test]
        public void FullArmyNeedsAllEightInTheSameRun()
        {
            for (var i = 1; i < 7; i++)
            {
                run.UnitLevels[i] = 1;
            }

            Assert.AreEqual(0, Achievements.Evaluate(run, meta, AchievementEvent.LevelUp(0)).Count);
            run.UnitLevels[7] = 1;
            AssertOnce("full_army", 30, AchievementEvent.LevelUp(0));
        }

        [Test]
        public void FullArmyDoesNotCarryOverAStartOver()
        {
            for (var i = 0; i < RunState.Tiers; i++)
            {
                run.UnitLevels[i] = 1;
            }

            RunRules.StartOver(run, meta, MythArmyConfig.DefaultMeta());
            meta.Achievements.Clear();
            Assert.AreEqual(0, Achievements.Evaluate(run, meta, AchievementEvent.LevelUp(0)).Count);
        }

        [Test]
        public void StreakTwentyGrantedAtTwenty()
        {
            for (var i = 0; i < 19; i++)
            {
                RunRules.RecordAnswer(run, meta, true, false);
                Assert.AreEqual(0, Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(false)).Count);
            }

            RunRules.RecordAnswer(run, meta, true, false);
            CollectionAssert.Contains(Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(false)), "streak_20");
            Assert.AreEqual(20, meta.Points);
        }

        [Test]
        public void StreakTwentyResetsOnAWrongAnswer()
        {
            for (var i = 0; i < 19; i++)
            {
                RunRules.RecordAnswer(run, meta, true, false);
                Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(false));
            }

            RunRules.RecordAnswer(run, meta, false, false);
            for (var i = 0; i < 19; i++)
            {
                RunRules.RecordAnswer(run, meta, true, false);
                Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(false));
            }

            Assert.IsFalse(meta.Achievements.Contains("streak_20"));
            RunRules.RecordAnswer(run, meta, true, false);
            Achievements.Evaluate(run, meta, AchievementEvent.CorrectAnswer(false));
            Assert.IsTrue(meta.Achievements.Contains("streak_20"));
        }

        [Test]
        public void AnswersHundred()
        {
            meta.TotalCorrect = 100;
            AssertOnce("answers_100", 20, AchievementEvent.CorrectAnswer(false));
        }

        [Test]
        public void AnswersFiveHundred()
        {
            meta.TotalCorrect = 500;
            meta.Achievements.Add("answers_100");
            AssertOnce("answers_500", 60, AchievementEvent.CorrectAnswer(false));
        }

        [Test]
        public void SentencesFifty()
        {
            meta.TotalSentenceCorrect = 50;
            AssertOnce("sentences_50", 40, AchievementEvent.CorrectAnswer(true));
        }

        [Test]
        public void FirstRestart()
        {
            RunRules.StartOver(run, meta, MythArmyConfig.DefaultMeta());
            var before = meta.Points;
            var granted = Achievements.Evaluate(run, meta, AchievementEvent.StartedOver());
            CollectionAssert.Contains(granted, "first_restart");
            Assert.AreEqual(before + 10, meta.Points);
            Assert.AreEqual(0, Achievements.Evaluate(run, meta, AchievementEvent.StartedOver()).Count);
        }

        [Test]
        public void TwelveIdsWithTheDesignPoints()
        {
            Assert.AreEqual(12, Achievements.Ids.Length);
            var total = 0;
            foreach (var id in Achievements.Ids)
            {
                total += Achievements.PointsOf(id);
            }

            Assert.AreEqual(385, total);
        }
    }
}
