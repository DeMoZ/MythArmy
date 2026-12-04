using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class EffectSystemTests
    {
        static UnitSettings Blowgun()
        {
            return TestBattle.Unit(UnitKind.Ranged, 5f, 24f, 8f, 1.2f, 16f,
                new AttackProfile { PoisonDps = 12f, PoisonSeconds = 4f });
        }

        [Test]
        public void APoisonedEnemyLosesDpsTimesSecondsWithNoOtherHit()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 1f, 0f) });
            int e = w.AddEnemy(0, 50f);
            w.Enemies.PoisonTimer[e] = 4f;
            w.Enemies.PoisonDps[e] = 12f;
            TestBattle.Ticks(w, 128);
            Assert.AreEqual(52f, w.Enemies.Hp[0], 0.4f);
            TestBattle.Ticks(w, 64);
            Assert.AreEqual(52f, w.Enemies.Hp[0], 0.4f);
            Assert.AreEqual(0f, w.Enemies.PoisonDps[0]);
        }

        [Test]
        public void AHitOfThreeOnArmorFourRemovesMinHit()
        {
            var yak = TestBattle.Enemy(4000f, 20f, 3f, 50f, 1, 0f, 4f, true);
            var w = TestBattle.Sandbox(new[] { TestBattle.Unit(UnitKind.Melee, 3f, 40f, 8f, 1f, 2f) }, new[] { yak });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(1f, w.Enemies.Pending[0]);
        }

        [Test]
        public void AHitAboveArmorRemovesTheDifference()
        {
            var yak = TestBattle.Enemy(4000f, 20f, 3f, 50f, 1, 0f, 4f, true);
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { yak });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(1f, w.Enemies.Pending[0]);
            var w2 = TestBattle.Sandbox(new[] { TestBattle.Unit(UnitKind.Melee, 9f, 40f, 8f, 1f, 2f) }, new[] { yak });
            w2.AddEnemy(0, 50f);
            w2.AddUnit(0, 51f);
            TestBattle.Prepare(w2);
            Assert.AreEqual(5f, w2.Enemies.Pending[0]);
        }

        [Test]
        public void PoisonOnAnArmoredEnemyIsNotReduced()
        {
            var yak = TestBattle.Enemy(4000f, 20f, 3f, 50f, 1, 0f, 4f, true);
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { yak });
            int e = w.AddEnemy(0, 50f);
            w.Enemies.PoisonTimer[e] = 4f;
            w.Enemies.PoisonDps[e] = 12f;
            TestBattle.Ticks(w, 128);
            Assert.AreEqual(4000f - 48f, w.Enemies.Hp[0], 0.4f);
        }

        [Test]
        public void RegenerationRunsOnlyWhileNotPoisonedAndNeverAboveMax()
        {
            var pop = TestBattle.Enemy(45f, 4f, 0f, 1f, 1, 4f);
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { pop });
            int e = w.AddEnemy(0, 50f);
            w.Enemies.Hp[e] = 20f;
            TestBattle.Ticks(w, 32);
            Assert.AreEqual(24f, w.Enemies.Hp[0], 1e-3f);
            w.Enemies.PoisonTimer[0] = 1f;
            w.Enemies.PoisonDps[0] = 2f;
            TestBattle.Ticks(w, 32);
            Assert.AreEqual(22f, w.Enemies.Hp[0], 1e-3f);
            TestBattle.Ticks(w, 32);
            Assert.AreEqual(26f, w.Enemies.Hp[0], 1e-3f);
            TestBattle.Ticks(w, 32 * 20);
            Assert.AreEqual(45f, w.Enemies.Hp[0], 1e-3f);
        }

        [Test]
        public void TheStrongerPoisonDpsIsKept()
        {
            var w = TestBattle.Sandbox(new[] { Blowgun() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            int e = w.AddEnemy(0, 50f);
            w.Enemies.PoisonDps[e] = 20f;
            w.Enemies.PoisonTimer[e] = 1f;
            w.AddUnit(0, 55f);
            TestBattle.Prepare(w);
            Assert.AreEqual(20f, w.Enemies.PoisonDps[0]);
            Assert.AreEqual(4f, w.Enemies.PoisonTimer[0]);
        }

        [Test]
        public void AWeakerPoisonDpsIsReplacedByTheStrongerHit()
        {
            var w = TestBattle.Sandbox(new[] { Blowgun() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            int e = w.AddEnemy(0, 50f);
            w.Enemies.PoisonDps[e] = 5f;
            w.Enemies.PoisonTimer[e] = 1f;
            w.AddUnit(0, 55f);
            TestBattle.Prepare(w);
            Assert.AreEqual(12f, w.Enemies.PoisonDps[0]);
        }

        [Test]
        public void ABlowgunHitPoisonsForTheFullDuration()
        {
            var w = TestBattle.Sandbox(new[] { Blowgun() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 55f);
            TestBattle.Ticks(w, 1);
            float after = w.Enemies.Hp[0];
            Assert.Less(after, 1000f - 5f);
        }
    }
}
