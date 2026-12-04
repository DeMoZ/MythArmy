using System;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace MythArmy.Core.Tests
{
    public class BalanceSmokeTests
    {
        static BattleWorld Make(int wave, int[] levels, BattleSettings? battle = null)
        {
            return new BattleWorld(battle ?? MythArmyConfig.DefaultBattle(), MythArmyConfig.DefaultUnits(),
                MythArmyConfig.DefaultEnemies(), MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), wave,
                levels, new int[8]);
        }

        static float Run(BattleWorld w, float maxSeconds)
        {
            while (w.Result == BattleResult.None && w.Time < maxSeconds)
            {
                w.Step(w.Battle.FixedStep);
            }

            return w.Time;
        }

        [Test]
        public void WaveOneWithOnlyTheGuardAtLevelOneIsClearedWithinTwoMinutes()
        {
            var w = Make(1, new[] { 1, 0, 0, 0, 0, 0, 0, 0 });
            Run(w, 120f);
            Assert.AreEqual(BattleResult.Cleared, w.Result);
            Assert.That(w.Time, Is.InRange(25f, 40f));
        }

        [Test]
        public void WaveTenWithEveryUnitAtLevelTenIsCleared()
        {
            var w = Make(10, new[] { 10, 10, 10, 10, 10, 10, 10, 10 });
            Run(w, 600f);
            Assert.AreEqual(BattleResult.Cleared, w.Result);
            Assert.That(w.Time, Is.InRange(20f, 40f));
        }

        [Test]
        public void WaveTenWithOnlyTheGuardAtLevelOneFell()
        {
            var w = Make(10, new[] { 1, 0, 0, 0, 0, 0, 0, 0 });
            Run(w, 600f);
            Assert.AreEqual(BattleResult.Fell, w.Result);
            Assert.That(w.Time, Is.InRange(15f, 40f));
        }

        [Test]
        public void AWorldAtFullCapsRunsTenSecondsWithoutGcAllocation()
        {
            var battle = MythArmyConfig.DefaultBattle();
            battle.BaseHp = 1e9f;
            var w = Make(30, new[] { 20, 20, 20, 20, 20, 20, 20, 20 }, battle);
            for (int i = 0; w.Units.Count < battle.MaxUnits; i++)
            {
                w.AddUnit(i % 8, 40f + (i * 7919 % 6000) * 0.01f);
            }

            for (int i = 0; w.Enemies.Count < battle.MaxEnemies; i++)
            {
                w.AddEnemy(i % 4, (i * 104729 % 4000) * 0.01f);
            }

            w.Step(battle.FixedStep);
            long probe = Profiler.GetMonoUsedSizeLong();
            var garbage = new byte[4096];
            Assert.Greater(Profiler.GetMonoUsedSizeLong() - probe, 4000L + garbage.Length * 0);
            long before = GC.GetAllocatedBytesForCurrentThread();
            long usedBefore = Profiler.GetMonoUsedSizeLong();
            for (int i = 0; i < 320; i++)
            {
                w.Step(battle.FixedStep);
            }

            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(BattleResult.None, w.Result);
            Assert.AreEqual(0L, after - before);
            Assert.AreEqual(0L, Profiler.GetMonoUsedSizeLong() - usedBefore);
            Assert.Greater(w.Units.Count, 0);
        }
    }
}
