using System;
using UnityEngine;

namespace MythArmy
{
    public enum UnitKind
    {
        Melee,
        Ranged,
        Support
    }

    [Serializable]
    public struct AttackProfile
    {
        public int Pierce;
        public float SplashRadius;
        public int MaxTargets;
        public float SlowFactor;
        public float SlowSeconds;
        public float PoisonDps;
        public float PoisonSeconds;
        public float AuraRange;
        public float AuraDamageBonus;
    }

    [Serializable]
    public struct BattleSettings
    {
        public float LaneLength;
        public float BaseHp;
        public float WrongAnswerDamage;
        public float CorrectAnswerHeal;
        public float MinHit;
        public int TargetSpread;
        public int MaxUnits;
        public int MaxUnitsPerKind;
        public int MaxEnemies;
        public int MaxProjectiles;
        public int MaxPuffs;
        public float FixedStep;
        public int MaxStepsPerFrame;
        public int StarEvery;
        public float StarDamageGrowth;
        public float StarHpGrowth;
        public float RateGrowth;
        public int UnlockLevel;
        public float WaveBannerSeconds;
    }

    [Serializable]
    public struct UnitSettings
    {
        public string Name;
        public string Thai;
        public UnitKind Kind;
        public float BaseRate;
        public float MaxRate;
        public float Damage;
        public float Hp;
        public float Speed;
        public float Interval;
        public float Range;
        public AttackProfile Attack;
    }

    [Serializable]
    public struct EnemySettings
    {
        public string Name;
        public string Thai;
        public int FromWave;
        public float Weight;
        public float Hp;
        public float Damage;
        public float Speed;
        public float Interval;
        public float Range;
        public float BaseDamage;
        public int GroupSize;
        public float Regen;
        public float Armor;
        public bool IsBoss;
        public AttackProfile Attack;
    }

    [Serializable]
    public struct WaveSettings
    {
        public int BaseCount;
        public int CountPerWave;
        public float BaseRate;
        public float RatePerWave;
        public float MaxRate;
        public float HpGrowth;
        public float DamageGrowth;
        public int BossEvery;
    }

    [Serializable]
    public struct MetaSettings
    {
        public int RunLevelCap;
        public float PointsWaveFactor;
        public float PointsWaveExponent;
        public float PointsPerLevel;
        public int RankBaseCost;
        public int RankCostStep;
        public int MaxRank;
        public float RankMultiplier;
    }

    [Serializable]
    public struct MapSettings
    {
        public string Name;
        public Vector2[] Points;
    }
}
