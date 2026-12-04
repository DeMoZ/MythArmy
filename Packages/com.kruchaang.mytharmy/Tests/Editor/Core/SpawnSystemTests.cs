using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class SpawnSystemTests
    {
        static BattleWorld Make(int[] levels, BattleSettings? battle = null, int baseCount = 10)
        {
            return TestBattle.World(new[] { TestBattle.Guard(), TestBattle.Archer() },
                new[] { TestBattle.Enemy(12f, 2f, 6f, 1f, 3) }, levels, 1, baseCount, battle);
        }

        static void Spawn(BattleWorld w, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                SpawnSystem.Run(w);
            }
        }

        [Test]
        public void TenSecondsAtFourPerSecondGivesFortyGuards()
        {
            var w = Make(new[] { 1, 0 });
            Spawn(w, 320);
            Assert.AreEqual(40, w.Units.Count);
            Assert.AreEqual(40, w.Units.KindCount[0]);
        }

        [Test]
        public void LockedTiersSpawnNothing()
        {
            var w = Make(new[] { 1, 0 });
            Spawn(w, 320);
            Assert.AreEqual(0, w.Units.KindCount[1]);
        }

        [Test]
        public void UnitsSpawnAtTheLaneEnd()
        {
            var w = Make(new[] { 1, 0 });
            Spawn(w, 8);
            Assert.AreEqual(1, w.Units.Count);
            Assert.AreEqual(100f, w.Units.Pos[0]);
        }

        [Test]
        public void MaxUnitsHoldsAndSpawningResumesAfterADeath()
        {
            var b = TestBattle.Battle();
            b.MaxUnits = 5;
            var w = Make(new[] { 1, 0 }, b);
            Spawn(w, 320);
            Assert.AreEqual(5, w.Units.Count);
            w.Units.Remove(0);
            Spawn(w, 8);
            Assert.AreEqual(5, w.Units.Count);
        }

        [Test]
        public void MaxUnitsPerKindHolds()
        {
            var b = TestBattle.Battle();
            b.MaxUnitsPerKind = 3;
            var w = Make(new[] { 1, 1 }, b);
            Spawn(w, 320);
            Assert.AreEqual(3, w.Units.KindCount[0]);
            Assert.AreEqual(3, w.Units.KindCount[1]);
        }

        [Test]
        public void AWispGroupAddsThreeBodiesAtOnce()
        {
            var w = Make(new[] { 0, 0 });
            Spawn(w, 3);
            Assert.AreEqual(0, w.Enemies.Count);
            Spawn(w, 1);
            Assert.AreEqual(3, w.Enemies.Count);
            Assert.AreEqual(0f, w.Enemies.Pos[0], 1e-6f);
            Assert.AreEqual(-0.8f, w.Enemies.Pos[1], 1e-6f);
            Assert.AreEqual(-1.6f, w.Enemies.Pos[2], 1e-6f);
        }

        [Test]
        public void EnemiesNeverBreakMaxEnemies()
        {
            var b = TestBattle.Battle();
            b.MaxEnemies = 5;
            var w = Make(new[] { 0, 0 }, b);
            Spawn(w, 400);
            Assert.AreEqual(3, w.Enemies.Count);
            Assert.LessOrEqual(w.Enemies.Count, 5);
        }

        [Test]
        public void SpawnedEnemyBodiesEqualTheHordeTotal()
        {
            var w = Make(new[] { 0, 0 }, null, 100);
            Spawn(w, 32 * 60);
            Assert.AreEqual(100, w.Enemies.Count);
            Assert.AreEqual(0, w.HordeBodiesLeft);
            Assert.AreEqual(100, w.EnemiesLeft);
        }

        [Test]
        public void EnemyEntriesFollowTheWaveRate()
        {
            var w = Make(new[] { 0, 0 }, null, 100);
            Spawn(w, 32 * 4);
            Assert.AreEqual(8 * 4 * 3, w.Enemies.Count);
        }
    }
}
