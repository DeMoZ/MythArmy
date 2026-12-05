using NUnit.Framework;

namespace MythArmy.Tests
{
    public class StatsTests
    {
        BattleSettings battle;
        MetaSettings meta;
        WaveSettings waves;
        UnitSettings guard;
        EnemySettings wisp;

        [SetUp]
        public void SetUp()
        {
            battle = MythArmyConfig.DefaultBattle();
            meta = MythArmyConfig.DefaultMeta();
            waves = MythArmyConfig.DefaultWaves();
            waves.HpGrowth = 0.15f;
            guard = MythArmyConfig.DefaultUnits()[0];
            guard.Damage = 5f;
            wisp = MythArmyConfig.DefaultEnemies()[0];
        }

        [Test]
        public void LevelZeroHasNoRate()
        {
            Assert.AreEqual(0f, Stats.UnitRate(guard, battle, 0));
        }

        [Test]
        public void LevelOneIsBase()
        {
            Assert.AreEqual(4f, Stats.UnitRate(guard, battle, 1), 1e-4f);
            Assert.AreEqual(5f, Stats.UnitDamage(guard, battle, meta, 1, 0), 1e-4f);
            Assert.AreEqual(40f, Stats.UnitHp(guard, battle, meta, 1, 0), 1e-4f);
        }

        [Test]
        public void LevelFiveChangesOnlyRate()
        {
            Assert.AreEqual(5.6f, Stats.UnitRate(guard, battle, 5), 1e-4f);
            Assert.AreEqual(5f, Stats.UnitDamage(guard, battle, meta, 5, 0), 1e-4f);
            Assert.AreEqual(40f, Stats.UnitHp(guard, battle, meta, 5, 0), 1e-4f);
        }

        [Test]
        public void LevelTenHasOneStar()
        {
            Assert.AreEqual(1, Stats.Stars(battle, 10));
            Assert.AreEqual(7.5f, Stats.UnitDamage(guard, battle, meta, 10, 0), 1e-4f);
            Assert.AreEqual(60f, Stats.UnitHp(guard, battle, meta, 10, 0), 1e-4f);
        }

        [Test]
        public void LevelTwentyFiveHasTwoStars()
        {
            Assert.AreEqual(2, Stats.Stars(battle, 25));
            Assert.AreEqual(10f, Stats.UnitDamage(guard, battle, meta, 25, 0), 1e-4f);
            Assert.AreEqual(80f, Stats.UnitHp(guard, battle, meta, 25, 0), 1e-4f);
        }

        [Test]
        public void RateStopsAtMaxRate()
        {
            Assert.AreEqual(20f, Stats.UnitRate(guard, battle, 200), 1e-4f);
        }

        [Test]
        public void RankTwoMultipliesDamageAndHp()
        {
            Assert.AreEqual(7.8125f, Stats.UnitDamage(guard, battle, meta, 1, 2), 1e-4f);
            Assert.AreEqual(62.5f, Stats.UnitHp(guard, battle, meta, 1, 2), 1e-3f);
            Assert.AreEqual(4f, Stats.UnitRate(guard, battle, 1), 1e-4f);
        }

        [Test]
        public void EnemyWaveOne()
        {
            Assert.AreEqual(12f, Stats.EnemyHp(wisp, waves, 1), 1e-4f);
            Assert.AreEqual(2f, Stats.EnemyDamage(wisp, waves, 1), 1e-4f);
            Assert.AreEqual(8f, Stats.EnemyRate(waves, 1), 1e-4f);
        }

        [Test]
        public void EnemyWaveFour()
        {
            Assert.AreEqual(18.2505f, Stats.EnemyHp(wisp, waves, 4), 1e-3f);
            Assert.AreEqual(2.519424f, Stats.EnemyDamage(wisp, waves, 4), 1e-4f);
            Assert.AreEqual(9.8f, Stats.EnemyRate(waves, 4), 1e-4f);
        }

        [Test]
        public void EnemyRateStopsAtMaxRate()
        {
            Assert.AreEqual(30f, Stats.EnemyRate(waves, 100), 1e-4f);
        }
    }
}
