using UnityEngine;

namespace MythArmy
{
    [CreateAssetMenu(fileName = "MythArmyConfig", menuName = "MythArmy/Config")]
    public class MythArmyConfig : ScriptableObject
    {
        public BattleSettings Battle = DefaultBattle();
        public UnitSettings[] Units = DefaultUnits();
        public EnemySettings[] Enemies = DefaultEnemies();
        public WaveSettings Waves = DefaultWaves();
        public MetaSettings Meta = DefaultMeta();
        public MapSettings[] Maps = DefaultMaps();
        public QuestionPreset[] Presets = DefaultPresets();
        public int StarterWords = 50;

        public static BattleSettings DefaultBattle()
        {
            return new BattleSettings
            {
                LaneLength = 100f,
                BaseHp = 200f,
                WrongAnswerDamage = 20f,
                CorrectAnswerHeal = 10f,
                MinHit = 1f,
                TargetSpread = 16,
                MaxUnits = 1500,
                MaxUnitsPerKind = 400,
                MaxEnemies = 1500,
                MaxProjectiles = 600,
                MaxPuffs = 300,
                FixedStep = 1f / 32f,
                MaxStepsPerFrame = 8,
                StarEvery = 10,
                StarDamageGrowth = 0.5f,
                StarHpGrowth = 0.5f,
                RateGrowth = 0.10f,
                UnlockLevel = 3,
                WaveBannerSeconds = 1.5f
            };
        }

        public static UnitSettings[] DefaultUnits()
        {
            return new[]
            {
                Unit("Guard", "ทหารดาบโล่", UnitKind.Melee, 20f, 4f, 40f, 8f, 1.0f, 2f, default),
                Unit("Archer", "นักธนู", UnitKind.Ranged, 20f, 7f, 16f, 8f, 1.0f, 18f, default),
                Unit("Twin Blades", "ดาบสองมือ", UnitKind.Melee, 20f, 6f, 40f, 10f, 0.5f, 2f, default),
                Unit("Spear Thrower", "ทหารพุ่งหอก", UnitKind.Ranged, 15f, 18f, 24f, 8f, 1.2f, 14f,
                    new AttackProfile { Pierce = 2 }),
                Unit("Net Caster", "คนทอดแห", UnitKind.Ranged, 15f, 10f, 26f, 8f, 1.5f, 12f,
                    new AttackProfile { SplashRadius = 1.5f, MaxTargets = 6, SlowFactor = 0.5f, SlowSeconds = 2f }),
                Unit("Blowgun Hunter", "นักเป่าลูกดอก", UnitKind.Ranged, 15f, 5f, 24f, 8f, 1.2f, 16f,
                    new AttackProfile { PoisonDps = 12f, PoisonSeconds = 4f }),
                Unit("War Drummer", "มือกลองศึก", UnitKind.Support, 10f, 0f, 80f, 8f, 1.0f, 15f,
                    new AttackProfile { AuraRange = 15f, AuraDamageBonus = 0.4f }),
                Unit("Rocketeer", "ช่างบั้งไฟ", UnitKind.Ranged, 10f, 32f, 26f, 8f, 2.5f, 22f,
                    new AttackProfile { SplashRadius = 2f, MaxTargets = 8 })
            };
        }

        public static EnemySettings[] DefaultEnemies()
        {
            return new[]
            {
                Enemy("Will-o'-wisp", "ผีโขมด", 1, 1.0f, 12f, 2f, 6f, 1.0f, 2f, 1f, 3, 0f, 0f, false, default),
                Enemy("Krasue", "กระสือ", 3, 0.6f, 20f, 3f, 11f, 1.0f, 2f, 1f, 1, 0f, 0f, false, default),
                Enemy("Phi Pop", "ผีปอบ", 5, 0.4f, 45f, 4f, 5f, 1.0f, 2f, 1f, 1, 4f, 0f, false, default),
                Enemy("Pret", "เปรต", 8, 0.25f, 120f, 6f, 3.5f, 1.0f, 2f, 3f, 1, 0f, 0f, false, default),
                Enemy("Yak", "ยักษ์", 0, 0f, 4000f, 20f, 3f, 1.2f, 2.5f, 50f, 1, 0f, 4f, true,
                    new AttackProfile { SplashRadius = 2.5f, MaxTargets = 10 })
            };
        }

        public static WaveSettings DefaultWaves()
        {
            return new WaveSettings
            {
                BaseCount = 170,
                CountPerWave = 80,
                BaseRate = 8f,
                RatePerWave = 0.6f,
                MaxRate = 30f,
                HpGrowth = 0.14f,
                DamageGrowth = 0.08f,
                BossEvery = 5
            };
        }

        public static MetaSettings DefaultMeta()
        {
            return new MetaSettings
            {
                RunLevelCap = 100,
                PointsWaveFactor = 1f,
                PointsWaveExponent = 1.5f,
                PointsPerLevel = 0.5f,
                RankBaseCost = 10,
                RankCostStep = 5,
                MaxRank = 20,
                RankMultiplier = 1.25f
            };
        }

        public static MapSettings[] DefaultMaps()
        {
            return new[]
            {
                new MapSettings
                {
                    Name = "A",
                    Points = new[]
                    {
                        new Vector2(0.75f, 1f),
                        new Vector2(0.75f, 0.72f),
                        new Vector2(0.25f, 0.72f),
                        new Vector2(0.25f, 0.42f),
                        new Vector2(0.5f, 0.42f),
                        new Vector2(0.5f, 0.08f)
                    }
                },
                new MapSettings
                {
                    Name = "B",
                    Points = new[]
                    {
                        new Vector2(0.2f, 1f),
                        new Vector2(0.2f, 0.62f),
                        new Vector2(0.8f, 0.62f),
                        new Vector2(0.8f, 0.3f),
                        new Vector2(0.5f, 0.3f),
                        new Vector2(0.5f, 0.08f)
                    }
                },
                new MapSettings
                {
                    Name = "C",
                    Points = new[]
                    {
                        new Vector2(0.5f, 1f),
                        new Vector2(0.5f, 0.82f),
                        new Vector2(0.15f, 0.82f),
                        new Vector2(0.15f, 0.55f),
                        new Vector2(0.85f, 0.55f),
                        new Vector2(0.85f, 0.28f),
                        new Vector2(0.5f, 0.28f),
                        new Vector2(0.5f, 0.08f)
                    }
                }
            };
        }

        public static QuestionPreset[] DefaultPresets()
        {
            return new[]
            {
                Select(PromptMode.LearnWord, 4, true),
                Select(PromptMode.Translation, 6, true),
                Select(PromptMode.SoundOnly, 6, true),
                Sentence(PromptMode.LearnWord, 2, 0, true, true),
                Sentence(PromptMode.LearnWord, 3, 2, true, true),
                Sentence(PromptMode.LearnWord, 3, 3, false, true),
                Sentence(PromptMode.LearnWord, 4, 3, false, true),
                Sentence(PromptMode.SoundOnly, 4, 4, false, false)
            };
        }

        static UnitSettings Unit(string name, string thai, UnitKind kind, float maxRate, float damage, float hp,
            float speed, float interval, float range, AttackProfile attack)
        {
            return new UnitSettings
            {
                Name = name,
                Thai = thai,
                Kind = kind,
                BaseRate = 4f,
                MaxRate = maxRate,
                Damage = damage,
                Hp = hp,
                Speed = speed,
                Interval = interval,
                Range = range,
                Attack = attack
            };
        }

        static EnemySettings Enemy(string name, string thai, int fromWave, float weight, float hp, float damage,
            float speed, float interval, float range, float baseDamage, int groupSize, float regen, float armor,
            bool isBoss, AttackProfile attack)
        {
            return new EnemySettings
            {
                Name = name,
                Thai = thai,
                FromWave = fromWave,
                Weight = weight,
                Hp = hp,
                Damage = damage,
                Speed = speed,
                Interval = interval,
                Range = range,
                BaseDamage = baseDamage,
                GroupSize = groupSize,
                Regen = regen,
                Armor = armor,
                IsBoss = isBoss,
                Attack = attack
            };
        }

        static QuestionPreset Select(PromptMode prompt, int options, bool transliteration)
        {
            return new QuestionPreset
            {
                Kind = QuestionKind.SelectWord,
                Prompt = prompt,
                Options = options,
                ShowTransliteration = transliteration,
                ShowTranslation = true
            };
        }

        static QuestionPreset Sentence(PromptMode prompt, int places, int extra, bool transliteration, bool translation)
        {
            return new QuestionPreset
            {
                Kind = QuestionKind.BuildSentence,
                Prompt = prompt,
                WordsToPlace = places,
                ExtraWords = extra,
                ShowTransliteration = transliteration,
                ShowTranslation = translation
            };
        }
    }
}
