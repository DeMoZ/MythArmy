namespace MythArmy.Core.Tests
{
    public static class TestBattle
    {
        public static BattleSettings Battle()
        {
            return new BattleSettings
            {
                LaneLength = 100f,
                BaseHp = 200f,
                WrongAnswerDamage = 20f,
                CorrectAnswerHeal = 10f,
                MinHit = 1f,
                TargetSpread = 16,
                MaxUnits = 100,
                MaxUnitsPerKind = 100,
                MaxEnemies = 100,
                MaxProjectiles = 50,
                MaxPuffs = 50,
                FixedStep = 1f / 32f,
                MaxStepsPerFrame = 8,
                StarEvery = 10,
                StarDamageGrowth = 0.5f,
                StarHpGrowth = 0.5f,
                RateGrowth = 0.1f,
                UnlockLevel = 3,
                WaveBannerSeconds = 1.5f
            };
        }

        public static WaveSettings Waves(int baseCount = 10)
        {
            return new WaveSettings
            {
                BaseCount = baseCount,
                CountPerWave = 0,
                BaseRate = 8f,
                RatePerWave = 0f,
                MaxRate = 30f,
                HpGrowth = 0f,
                DamageGrowth = 0f,
                BossEvery = 5
            };
        }

        public static MetaSettings Meta()
        {
            return new MetaSettings { RankMultiplier = 1.25f, MaxRank = 20 };
        }

        public static UnitSettings Unit(UnitKind kind, float damage, float hp, float speed, float interval,
            float range, AttackProfile attack = default)
        {
            return new UnitSettings
            {
                Name = "u",
                Kind = kind,
                BaseRate = 4f,
                MaxRate = 20f,
                Damage = damage,
                Hp = hp,
                Speed = speed,
                Interval = interval,
                Range = range,
                Attack = attack
            };
        }

        public static UnitSettings Guard()
        {
            return Unit(UnitKind.Melee, 5f, 40f, 8f, 1f, 2f);
        }

        public static UnitSettings Archer()
        {
            return Unit(UnitKind.Ranged, 7f, 16f, 8f, 1f, 18f);
        }

        public static EnemySettings Enemy(float hp, float damage, float speed, float baseDamage = 1f, int group = 1,
            float regen = 0f, float armor = 0f, bool boss = false, AttackProfile attack = default, float range = 2f)
        {
            return new EnemySettings
            {
                Name = "e",
                FromWave = 1,
                Weight = 1f,
                Hp = hp,
                Damage = damage,
                Speed = speed,
                Interval = 1f,
                Range = range,
                BaseDamage = baseDamage,
                GroupSize = group,
                Regen = regen,
                Armor = armor,
                IsBoss = boss,
                Attack = attack
            };
        }

        public static BattleWorld World(UnitSettings[] units, EnemySettings[] enemies, int[] levels, int wave = 1,
            int baseCount = 10, BattleSettings? battle = null)
        {
            return new BattleWorld(battle ?? Battle(), units, enemies, Waves(baseCount), Meta(), wave, levels,
                new int[units.Length]);
        }

        public static BattleWorld Sandbox(UnitSettings[] units, EnemySettings[] enemies, int spread = 1)
        {
            var b = Battle();
            b.TargetSpread = spread;
            var w = World(units, enemies, new int[units.Length], 1, 10, b);
            w.HordeIndex = w.Horde.Length;
            return w;
        }

        public static void Tick(BattleWorld w)
        {
            OrderSystem.Run(w);
            EngageSystem.Run(w);
            AttackSystem.Run(w);
            EffectSystem.Run(w);
            DamageSystem.Run(w);
            MoveSystem.Run(w);
            ResultSystem.Run(w);
        }

        public static void Ticks(BattleWorld w, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Tick(w);
            }
        }

        public static void Prepare(BattleWorld w)
        {
            OrderSystem.Run(w);
            EngageSystem.Run(w);
            AttackSystem.Run(w);
        }
    }
}
