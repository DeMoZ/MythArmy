using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class AttackProfileTests
    {
        static UnitSettings Spear()
        {
            return TestBattle.Unit(UnitKind.Ranged, 18f, 24f, 8f, 1.2f, 14f, new AttackProfile { Pierce = 2 });
        }

        static UnitSettings Net(int maxTargets)
        {
            return TestBattle.Unit(UnitKind.Ranged, 10f, 26f, 8f, 1.5f, 12f,
                new AttackProfile { SplashRadius = 1.5f, MaxTargets = maxTargets, SlowFactor = 0.5f, SlowSeconds = 2f });
        }

        static float PendingOnEnemy(BattleWorld w, float pos)
        {
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                if (System.Math.Abs(w.Enemies.Pos[i] - pos) < 1e-4f)
                {
                    return w.Enemies.Pending[i];
                }
            }

            return -1f;
        }

        [Test]
        public void PierceHitsTheTargetAndTheNextOneWhenInRange()
        {
            var w = TestBattle.Sandbox(new[] { Spear() }, new[] { TestBattle.Enemy(1000f, 1f, 0f) });
            w.AddEnemy(0, 55f);
            w.AddEnemy(0, 54f);
            w.AddEnemy(0, 40f);
            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(18f, PendingOnEnemy(w, 55f));
            Assert.AreEqual(18f, PendingOnEnemy(w, 54f));
            Assert.AreEqual(0f, PendingOnEnemy(w, 40f));
        }

        [Test]
        public void PierceSkipsTheNextOneWhenOutOfRange()
        {
            var w = TestBattle.Sandbox(new[] { Spear() }, new[] { TestBattle.Enemy(1000f, 1f, 0f) });
            w.AddEnemy(0, 55f);
            w.AddEnemy(0, 40f);
            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(18f, PendingOnEnemy(w, 55f));
            Assert.AreEqual(0f, PendingOnEnemy(w, 40f));
        }

        [Test]
        public void AreaHitsEveryEnemyWithinTheRadiusUpToMaxTargets()
        {
            var w = TestBattle.Sandbox(new[] { Net(6) }, new[] { TestBattle.Enemy(1000f, 1f, 0f) });
            for (int i = 0; i < 10; i++)
            {
                w.AddEnemy(0, 55f - 0.1f * i);
            }

            w.AddEnemy(0, 52f);
            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            int hit = 0;
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                if (w.Enemies.Pending[i] > 0f)
                {
                    hit++;
                }
            }

            Assert.AreEqual(6, hit);
            for (int k = 0; k < 6; k++)
            {
                Assert.AreEqual(10f, w.Enemies.Pending[w.Enemies.Order[k]]);
            }

            Assert.AreEqual(0f, PendingOnEnemy(w, 52f));
        }

        [Test]
        public void AreaStopsAtTheRadius()
        {
            var w = TestBattle.Sandbox(new[] { Net(6) }, new[] { TestBattle.Enemy(1000f, 1f, 0f) });
            w.AddEnemy(0, 55f);
            w.AddEnemy(0, 54f);
            w.AddEnemy(0, 53.4f);
            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(10f, PendingOnEnemy(w, 55f));
            Assert.AreEqual(10f, PendingOnEnemy(w, 54f));
            Assert.AreEqual(0f, PendingOnEnemy(w, 53.4f));
        }

        [Test]
        public void AreaTakesTheNearestToTheTargetFirst()
        {
            var w = TestBattle.Sandbox(new[] { Net(2) }, new[] { TestBattle.Enemy(1000f, 1f, 0f) }, 16);
            w.AddEnemy(0, 56f);
            w.AddEnemy(0, 55f);
            w.AddEnemy(0, 54.5f);
            while (AttackSystem.SpreadIndex(w.Ids.Last + 1, 3, 16) != 1)
            {
                w.Ids.Next();
            }

            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(0f, PendingOnEnemy(w, 56f));
            Assert.AreEqual(10f, PendingOnEnemy(w, 55f));
            Assert.AreEqual(10f, PendingOnEnemy(w, 54.5f));
        }

        [Test]
        public void ASlowedEnemyCoversHalfTheDistancePerSecondUntilTheSlowEnds()
        {
            var w = TestBattle.Sandbox(new[] { Net(6) }, new[] { TestBattle.Enemy(1000f, 0f, 8f) });
            int e = w.AddEnemy(0, 0f);
            w.Enemies.SlowTimer[e] = 2f;
            w.Enemies.SlowFactor[e] = 0.5f;
            TestBattle.Ticks(w, 32);
            Assert.AreEqual(4f, w.Enemies.Pos[0], 1e-4f);
            TestBattle.Ticks(w, 31);
            Assert.AreEqual(7.875f, w.Enemies.Pos[0], 1e-4f);
            TestBattle.Ticks(w, 32);
            Assert.AreEqual(15.875f, w.Enemies.Pos[0], 1e-4f);
        }

        [Test]
        public void ANewHitRefreshesTheSlow()
        {
            var w = TestBattle.Sandbox(new[] { Net(6) }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            int e = w.AddEnemy(0, 55f);
            w.Enemies.SlowTimer[e] = 0.5f;
            w.Enemies.SlowFactor[e] = 0.1f;
            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(2f, w.Enemies.SlowTimer[0]);
            Assert.AreEqual(0.5f, w.Enemies.SlowFactor[0]);
        }

        [Test]
        public void TheYakAreaHitDamagesUpToTenUnits()
        {
            var yak = TestBattle.Enemy(4000f, 20f, 3f, 50f, 1, 0f, 4f, true,
                new AttackProfile { SplashRadius = 2.5f, MaxTargets = 10 });
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { yak });
            w.AddEnemy(0, 50f);
            for (int i = 0; i < 15; i++)
            {
                w.AddUnit(0, 51f + 0.1f * i);
            }

            TestBattle.Prepare(w);
            int hit = 0;
            for (int i = 0; i < w.Units.Count; i++)
            {
                if (w.Units.Pending[i] == 20f)
                {
                    hit++;
                }
            }

            Assert.AreEqual(10, hit);
        }

        [Test]
        public void ARangedAttackWritesOneEventNotOnePerTarget()
        {
            var w = TestBattle.Sandbox(new[] { Net(6) }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            for (int i = 0; i < 5; i++)
            {
                w.AddEnemy(0, 55f - 0.1f * i);
            }

            w.AddUnit(0, 60f);
            TestBattle.Prepare(w);
            Assert.AreEqual(1, w.EventCount);
        }
    }
}
