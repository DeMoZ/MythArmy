using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class OrderEngageTests
    {
        static readonly float[] Scrambled = { 37f, 5f, 91f, 12f, 64f, 64f, 0f, 88f, 23f, 51f, 3f, 70f };

        [Test]
        public void IndicesAreSortedAfterRandomOrderSpawns()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 1f, 1f) });
            foreach (float p in Scrambled)
            {
                w.AddEnemy(0, p);
                w.AddUnit(0, p);
            }

            OrderSystem.Run(w);
            for (int k = 1; k < w.Enemies.Count; k++)
            {
                Assert.GreaterOrEqual(w.Enemies.Pos[w.Enemies.Order[k - 1]], w.Enemies.Pos[w.Enemies.Order[k]]);
            }

            for (int k = 1; k < w.Units.Count; k++)
            {
                Assert.LessOrEqual(w.Units.Pos[w.Units.Order[k - 1]], w.Units.Pos[w.Units.Order[k]]);
            }
        }

        [Test]
        public void IndicesStaySortedAfterRemovals()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 1f, 1f) });
            foreach (float p in Scrambled)
            {
                w.AddEnemy(0, p);
            }

            OrderSystem.Run(w);
            w.Enemies.Remove(2);
            w.Enemies.Remove(6);
            OrderSystem.Run(w);
            for (int k = 1; k < w.Enemies.Count; k++)
            {
                Assert.GreaterOrEqual(w.Enemies.Pos[w.Enemies.Order[k - 1]], w.Enemies.Pos[w.Enemies.Order[k]]);
            }
        }

        [Test]
        public void ABodyOutOfRangeIsNotEngaged()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 1f, 1f) });
            w.AddUnit(0, 60f);
            w.AddEnemy(0, 40f);
            OrderSystem.Run(w);
            EngageSystem.Run(w);
            Assert.IsFalse(w.Units.Engaged[0]);
            Assert.IsFalse(w.Enemies.Engaged[0]);
        }

        [Test]
        public void ABodyWithinRangeIsEngaged()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 1f, 1f) });
            w.AddUnit(0, 51.5f);
            w.AddEnemy(0, 50f);
            OrderSystem.Run(w);
            EngageSystem.Run(w);
            Assert.IsTrue(w.Units.Engaged[0]);
            Assert.IsTrue(w.Enemies.Engaged[0]);
        }

        [Test]
        public void ARangedUnitIsEngagedWithAnEnemyFifteenAwayWhileTheEnemyIsNot()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Archer() }, new[] { TestBattle.Enemy(10f, 1f, 1f) });
            w.AddUnit(0, 65f);
            w.AddEnemy(0, 50f);
            OrderSystem.Run(w);
            EngageSystem.Run(w);
            Assert.IsTrue(w.Units.Engaged[0]);
            Assert.IsFalse(w.Enemies.Engaged[0]);
        }
    }
}
