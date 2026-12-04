using System;

namespace MythArmy
{
    public static class Stats
    {
        public static int Stars(BattleSettings battle, int level)
        {
            return level <= 0 || battle.StarEvery <= 0 ? 0 : level / battle.StarEvery;
        }

        public static float UnitRate(UnitSettings unit, BattleSettings battle, int level)
        {
            if (level <= 0)
            {
                return 0f;
            }

            return Math.Min(unit.BaseRate * (1f + battle.RateGrowth * (level - 1)), unit.MaxRate);
        }

        public static float UnitDamage(UnitSettings unit, BattleSettings battle, MetaSettings meta, int level, int rank)
        {
            return unit.Damage * (1f + battle.StarDamageGrowth * Stars(battle, level)) * RankFactor(meta, rank);
        }

        public static float UnitHp(UnitSettings unit, BattleSettings battle, MetaSettings meta, int level, int rank)
        {
            return unit.Hp * (1f + battle.StarHpGrowth * Stars(battle, level)) * RankFactor(meta, rank);
        }

        public static float EnemyHp(EnemySettings enemy, WaveSettings waves, int wave)
        {
            return enemy.Hp * (float)Math.Pow(1f + waves.HpGrowth, wave - 1);
        }

        public static float EnemyDamage(EnemySettings enemy, WaveSettings waves, int wave)
        {
            return enemy.Damage * (float)Math.Pow(1f + waves.DamageGrowth, wave - 1);
        }

        public static float EnemyRate(WaveSettings waves, int wave)
        {
            return Math.Min(waves.BaseRate + waves.RatePerWave * (wave - 1), waves.MaxRate);
        }

        public static int HordeBodies(WaveSettings waves, int wave)
        {
            return waves.BaseCount + waves.CountPerWave * (wave - 1);
        }

        static float RankFactor(MetaSettings meta, int rank)
        {
            return (float)Math.Pow(meta.RankMultiplier, rank);
        }
    }
}
