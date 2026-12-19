using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class MoveResultTests
    {
        [Test]
        public void ALoneEnemyReachesTheBaseAfterLaneLengthOverSpeed()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(12f, 2f, 6f, 3f) });
            w.AddEnemy(0, 0f);
            int steps = 0;
            while (w.Enemies.Count > 0 && steps < 2000)
            {
                TestBattle.Tick(w);
                steps++;
            }

            Assert.That(steps, Is.InRange(100f / 6f * 32f - 1f, 100f / 6f * 32f + 1f));
            Assert.AreEqual(197f, w.BaseHp);
            Assert.AreEqual(BattleResult.None, w.Result);
        }

        [Test]
        public void AUnitNeverPassesTheFrontEnemy()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(1e6f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 100f);
            for (int i = 0; i < 400; i++)
            {
                TestBattle.Tick(w);
                Assert.GreaterOrEqual(w.Units.Pos[0], w.Enemies.Pos[0]);
            }

            Assert.AreEqual(1, w.Units.Count);
        }

        [Test]
        public void ARangedUnitStopsAtItsRangeWhileAMeleeUnitWalksToContact()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard(), TestBattle.Archer() },
                new[] { TestBattle.Enemy(1e6f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            int guard = w.AddUnit(0, 100f);
            int archer = w.AddUnit(1, 100f);
            TestBattle.Ticks(w, 400);
            Assert.That(w.Units.Pos[guard], Is.InRange(50f, 52f));
            Assert.That(w.Units.Pos[archer], Is.InRange(67.75f, 68f));
        }

        [Test]
        public void ALoneUnitDisappearsAtZero()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(12f, 2f, 6f) });
            w.AddUnit(0, 100f);
            TestBattle.Ticks(w, 399);
            Assert.AreEqual(1, w.Units.Count);
            TestBattle.Tick(w);
            Assert.AreEqual(0, w.Units.Count);
        }

        [Test]
        public void TheSchoolFallsAtZeroBaseHpClamped()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(12f, 2f, 6f, 5f) });
            w.BaseHp = 3f;
            w.AddEnemy(0, 99.9f);
            TestBattle.Ticks(w, 2);
            Assert.AreEqual(0f, w.BaseHp);
            Assert.AreEqual(BattleResult.Fell, w.Result);
        }

        [Test]
        public void ClearedWhenTheHordeIsEmptyAndNoEnemyLives()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(12f, 2f, 6f) });
            TestBattle.Tick(w);
            Assert.AreEqual(BattleResult.None, w.Result);
            w.HordeBodiesLeft = 0;
            w.AddEnemy(0, 10f);
            TestBattle.Tick(w);
            Assert.AreEqual(BattleResult.None, w.Result);
            w.Enemies.Remove(0);
            TestBattle.Tick(w);
            Assert.AreEqual(BattleResult.Cleared, w.Result);
        }

        [Test]
        public void ARealWorldClearsAfterTheLastEnemyDies()
        {
            var w = TestBattle.World(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 1f, 6f) },
                new[] { 1 }, 1, 3);
            for (int i = 0; i < 32 * 120 && w.Result == BattleResult.None; i++)
            {
                w.Step(1f / 32f);
            }

            Assert.AreEqual(BattleResult.Cleared, w.Result);
            Assert.AreEqual(0, w.EnemiesLeft);
        }

        [Test]
        public void NothingChangesAfterAResult()
        {
            var w = TestBattle.World(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(12f, 2f, 6f) },
                new[] { 1 });
            w.BaseHp = 0.5f;
            w.ApplyAnswer(false);
            Assert.AreEqual(BattleResult.Fell, w.Result);
            long steps = w.StepCount;
            int bodies = w.Units.Count + w.Enemies.Count;
            w.Step(1f);
            w.ApplyAnswer(true);
            w.SetUnit(0, 5, 0);
            Assert.AreEqual(steps, w.StepCount);
            Assert.AreEqual(bodies, w.Units.Count + w.Enemies.Count);
            Assert.AreEqual(0f, w.BaseHp);
            Assert.AreEqual(1, w.UnitLevels[0]);
        }
    }
}
