using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class BattleWorldTests
    {
        static BattleWorld Make(int guardLevel)
        {
            return TestBattle.World(new[] { TestBattle.Guard() },
                new[] { TestBattle.Enemy(12f, 2f, 6f, 1f, 3) }, new[] { guardLevel });
        }

        [Test]
        public void NewWorldIsEmptyWithFullBaseAndTheHordeTotal()
        {
            var w = Make(0);
            Assert.AreEqual(0, w.Units.Count);
            Assert.AreEqual(0, w.Enemies.Count);
            Assert.AreEqual(200f, w.BaseHp);
            Assert.AreEqual(BattleResult.None, w.Result);
            Assert.AreEqual(10, w.EnemiesLeft);
            Assert.AreEqual(1, w.Wave);
        }

        [Test]
        public void TotalUnitsPerSecondSumsTheRates()
        {
            var w = TestBattle.World(new[] { TestBattle.Guard(), TestBattle.Archer() },
                new[] { TestBattle.Enemy(12f, 2f, 6f) }, new[] { 1, 3 });
            Assert.AreEqual(4f + 4f * 1.2f, w.TotalUnitsPerSecond, 1e-4f);
        }

        [Test]
        public void HugeFrameAdvancesAtMostTheCap()
        {
            var w = Make(1);
            w.Step(60f);
            Assert.AreEqual(8, w.StepCount);
            Assert.AreEqual(0.25f, w.Time, 1e-6f);
        }

        [Test]
        public void ManySmallStepsEqualOneLargeUpToTheCap()
        {
            var a = Make(1);
            var b = Make(1);
            a.Step(0.25f);
            for (int i = 0; i < 16; i++)
            {
                b.Step(1f / 64f);
            }

            Assert.AreEqual(a.StepCount, b.StepCount);
            Assert.AreEqual(a.Time, b.Time);
            Assert.AreEqual(a.Units.Count, b.Units.Count);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
            for (int i = 0; i < a.Enemies.Count; i++)
            {
                Assert.AreEqual(a.Enemies.Id[i], b.Enemies.Id[i]);
                Assert.AreEqual(a.Enemies.Pos[i], b.Enemies.Pos[i]);
            }
        }

        [Test]
        public void SmallFramesBelowTheFixedStepAccumulate()
        {
            var w = Make(1);
            w.Step(1f / 64f);
            Assert.AreEqual(0, w.StepCount);
            w.Step(1f / 64f);
            Assert.AreEqual(1, w.StepCount);
        }

        [Test]
        public void EventsOfTheLastStepCallOnlyAreKept()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Archer() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 55f);
            w.Step(1f / 32f);
            Assert.AreEqual(1, w.EventCount);
            w.Step(1f / 64f);
            Assert.AreEqual(0, w.EventCount);
        }

        [Test]
        public void EventRingKeepsTheNewestWhenFull()
        {
            var b = TestBattle.Battle();
            b.MaxProjectiles = 8;
            b.MaxPuffs = 8;
            var w = new BattleWorld(b, new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(1f, 1f, 1f) },
                TestBattle.Waves(), TestBattle.Meta(), 1, new[] { 0 }, new[] { 0 });
            for (int i = 0; i < 20; i++)
            {
                w.PushEvent(BattleEventType.Death, i, i, 0, Side.Enemy);
            }

            Assert.AreEqual(16, w.EventCount);
            Assert.AreEqual(4f, w.EventAt(0).From);
            Assert.AreEqual(19f, w.EventAt(15).From);
        }
    }
}
