using System;

namespace MythArmy
{
    public class BattleWorld
    {
        public readonly BattleSettings Battle;
        public readonly WaveSettings Waves;
        public readonly MetaSettings Meta;
        public readonly UnitSettings[] UnitSettings;
        public readonly EnemySettings[] EnemySettings;
        public readonly IdCounter Ids = new IdCounter();
        public readonly BodyStore Units;
        public readonly BodyStore Enemies;
        public readonly KindTable UnitKinds;
        public readonly KindTable EnemyKinds;
        public readonly HordeEntry[] Horde;
        public readonly int Wave;
        public readonly int[] UnitLevels;
        public readonly int[] UnitRanks;
        public readonly float EnemyRate;
        public readonly float[] AuraPos;
        public readonly int[] AuraId;
        public readonly float[] AuraRange;
        public readonly float[] AuraBonus;
        readonly BattleEvent[] events;
        int eventStart;
        float accumulator;

        public int AuraCount;
        public int HordeIndex;
        public int HordeBodiesLeft;
        public float EnemyAccumulator;

        public float BaseHp { get; set; }
        public float MaxBaseHp { get; }
        public BattleResult Result { get; set; }
        public float Time { get; private set; }
        public long StepCount { get; private set; }
        public int EventCount { get; private set; }

        public int EnemiesLeft
        {
            get { return HordeBodiesLeft + Enemies.Count; }
        }

        public float TotalUnitsPerSecond
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < UnitKinds.Count; i++)
                {
                    sum += UnitKinds.Rows[i].Rate;
                }

                return sum;
            }
        }

        public BattleWorld(BattleSettings battle, UnitSettings[] units, EnemySettings[] enemies, WaveSettings waves,
            MetaSettings meta, int wave, int[] unitLevels, int[] unitRanks)
        {
            Battle = battle;
            Waves = waves;
            Meta = meta;
            UnitSettings = units;
            EnemySettings = enemies;
            Wave = wave;
            BaseHp = battle.BaseHp;
            MaxBaseHp = battle.BaseHp;
            Units = new BodyStore(battle.MaxUnits, units.Length, Ids);
            Enemies = new BodyStore(battle.MaxEnemies, enemies.Length, Ids);
            UnitKinds = new KindTable(units.Length);
            EnemyKinds = new KindTable(enemies.Length);
            UnitLevels = new int[units.Length];
            UnitRanks = new int[units.Length];
            AuraPos = new float[battle.MaxUnits];
            AuraId = new int[battle.MaxUnits];
            AuraRange = new float[battle.MaxUnits];
            AuraBonus = new float[battle.MaxUnits];
            events = new BattleEvent[Math.Max(16, battle.MaxProjectiles + battle.MaxPuffs)];
            EnemyRate = Stats.EnemyRate(waves, wave);
            for (int i = 0; i < units.Length; i++)
            {
                UnitLevels[i] = i < unitLevels.Length ? unitLevels[i] : 0;
                UnitRanks[i] = i < unitRanks.Length ? unitRanks[i] : 0;
                RefreshUnit(i);
            }

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyKinds.Rows[i] = new KindRow
                {
                    Damage = Stats.EnemyDamage(enemies[i], waves, wave),
                    Hp = Stats.EnemyHp(enemies[i], waves, wave),
                    Speed = enemies[i].Speed,
                    Interval = enemies[i].Interval,
                    Range = enemies[i].Range,
                    Armor = enemies[i].Armor,
                    Regen = enemies[i].Regen,
                    BaseDamage = enemies[i].BaseDamage,
                    Group = enemies[i].GroupSize < 1 ? 1 : enemies[i].GroupSize,
                    IsBoss = enemies[i].IsBoss,
                    Attack = enemies[i].Attack
                };
            }

            Horde = MythArmy.Horde.Build(enemies, waves, wave);
            for (int i = 0; i < Horde.Length; i++)
            {
                HordeBodiesLeft += Horde[i].Group;
            }
        }

        public void SetUnit(int tier, int level, int rank)
        {
            if (Result != BattleResult.None || tier < 0 || tier >= UnitSettings.Length)
            {
                return;
            }

            UnitLevels[tier] = level;
            UnitRanks[tier] = rank;
            RefreshUnit(tier);
        }

        public void ApplyAnswer(bool isCorrect)
        {
            if (Result != BattleResult.None)
            {
                return;
            }

            if (isCorrect)
            {
                BaseHp = Math.Min(MaxBaseHp, BaseHp + Battle.CorrectAnswerHeal);
                return;
            }

            BaseHp -= Battle.WrongAnswerDamage;
            if (BaseHp <= 0f)
            {
                BaseHp = 0f;
                Result = BattleResult.Fell;
            }
        }

        public int AddUnit(int tier, float pos)
        {
            return Units.Add(tier, pos, UnitKinds.Rows[tier].Hp, UnitKinds.Rows[tier].Damage);
        }

        public int AddEnemy(int kind, float pos)
        {
            return Enemies.Add(kind, pos, EnemyKinds.Rows[kind].Hp, EnemyKinds.Rows[kind].Damage);
        }

        public void Step(float frameDeltaTime)
        {
            EventCount = 0;
            eventStart = 0;
            if (Result != BattleResult.None)
            {
                return;
            }

            accumulator = Math.Min(accumulator + frameDeltaTime, Battle.MaxStepsPerFrame * Battle.FixedStep);
            while (accumulator >= Battle.FixedStep)
            {
                accumulator -= Battle.FixedStep;
                RunFixedStep();
                if (Result != BattleResult.None)
                {
                    accumulator = 0f;
                    break;
                }
            }
        }

        public void RunFixedStep()
        {
            if (Result != BattleResult.None)
            {
                return;
            }

            Time += Battle.FixedStep;
            StepCount++;
            SpawnSystem.Run(this);
            OrderSystem.Run(this);
            EngageSystem.Run(this);
            AttackSystem.Run(this);
            EffectSystem.Run(this);
            DamageSystem.Run(this);
            MoveSystem.Run(this);
            ResultSystem.Run(this);
        }

        public void ClearEvents()
        {
            EventCount = 0;
            eventStart = 0;
        }

        public BattleEvent EventAt(int index)
        {
            return events[(eventStart + index) % events.Length];
        }

        public void PushEvent(BattleEventType type, float from, float to, int kind, Side side)
        {
            int slot = (eventStart + EventCount) % events.Length;
            if (EventCount == events.Length)
            {
                eventStart = (eventStart + 1) % events.Length;
            }
            else
            {
                EventCount++;
            }

            events[slot] = new BattleEvent { Type = type, From = from, To = to, Kind = kind, Side = side };
        }

        void RefreshUnit(int tier)
        {
            var u = UnitSettings[tier];
            int level = UnitLevels[tier];
            UnitKinds.Rows[tier] = new KindRow
            {
                Rate = Stats.UnitRate(u, Battle, level),
                Damage = Stats.UnitDamage(u, Battle, Meta, level, UnitRanks[tier]),
                Hp = Stats.UnitHp(u, Battle, Meta, level, UnitRanks[tier]),
                Speed = u.Speed,
                Interval = u.Interval,
                Range = u.Range,
                Ranged = u.Kind == UnitKind.Ranged,
                Attack = u.Attack
            };
        }
    }
}
