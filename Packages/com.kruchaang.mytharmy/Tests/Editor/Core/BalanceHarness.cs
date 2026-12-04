using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Core.Tests
{
    public class BalanceHarness
    {
        const string OutVariable = "MYTHARMY_BALANCE_OUT";
        const float MaxBattleSeconds = 1200f;
        const int MaxTries = 6;
        const float Accuracy = 0.8f;
        const float CorrectSave = 1f;

        static readonly float[] Think = { 5f, 6f, 6f, 9f, 11f, 12f, 14f, 16f };

        public struct BattleOutcome
        {
            public BattleResult Result;
            public float Time;
            public int Answers;
            public int Correct;
            public float BaseHp;
            public int EnemiesLeft;
        }

        public class Counter
        {
            public int Answers;
        }

        static BattleSettings battleCfg = MythArmyConfig.DefaultBattle();
        static WaveSettings waveCfg = MythArmyConfig.DefaultWaves();
        static UnitSettings[] unitCfg = MythArmyConfig.DefaultUnits();

        static BattleWorld NewWorld(int wave, int[] levels, int[] ranks)
        {
            return new BattleWorld(battleCfg, unitCfg, MythArmyConfig.DefaultEnemies(), waveCfg,
                MythArmyConfig.DefaultMeta(), wave, levels, ranks);
        }

        static void Reset()
        {
            battleCfg = MythArmyConfig.DefaultBattle();
            waveCfg = MythArmyConfig.DefaultWaves();
            unitCfg = MythArmyConfig.DefaultUnits();
        }

        static void Apply(string overrides)
        {
            Reset();
            if (string.IsNullOrWhiteSpace(overrides))
            {
                return;
            }

            var parts = overrides.Split(',');
            for (var i = 0; i < parts.Length; i++)
            {
                var pair = parts[i].Split('=');
                var key = pair[0].Trim();
                var value = float.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                switch (key)
                {
                    case "BaseHp": battleCfg.BaseHp = value; break;
                    case "WrongAnswerDamage": battleCfg.WrongAnswerDamage = value; break;
                    case "CorrectAnswerHeal": battleCfg.CorrectAnswerHeal = value; break;
                    case "BaseCount": waveCfg.BaseCount = (int)value; break;
                    case "CountPerWave": waveCfg.CountPerWave = (int)value; break;
                    case "BaseRate": waveCfg.BaseRate = value; break;
                    case "RatePerWave": waveCfg.RatePerWave = value; break;
                    case "HpGrowth": waveCfg.HpGrowth = value; break;
                    case "DamageGrowth": waveCfg.DamageGrowth = value; break;
                    case "GuardHp": unitCfg[0].Hp = value; break;
                    case "GuardDamage": unitCfg[0].Damage = value; break;
                    case "ArcherDamage": unitCfg[1].Damage = value; break;
                    default: throw new ArgumentException(key);
                }
            }
        }

        static int Available(int[] levels, int unlock, int[] buffer)
        {
            var count = 1;
            buffer[0] = 0;
            for (var t = 1; t < levels.Length; t++)
            {
                if (levels[t - 1] < unlock)
                {
                    break;
                }

                buffer[count++] = t;
            }

            return count;
        }

        public static int Spreader(int[] levels, int unlock)
        {
            var buffer = new int[8];
            var count = Available(levels, unlock, buffer);
            var best = buffer[count - 1];
            for (var i = 0; i < count; i++)
            {
                if (levels[buffer[i]] < levels[best])
                {
                    best = buffer[i];
                }
            }

            return best;
        }

        public static BattleOutcome Battle(int wave, int[] levels, int[] ranks, bool answering, int maxCorrect,
            Counter counter)
        {
            var world = NewWorld(wave, levels, ranks);
            var h = world.Battle.FixedStep;
            var unlock = world.Battle.UnlockLevel;
            var tier = answering ? Spreader(levels, unlock) : -1;
            var think = tier >= 0 ? Think[tier] : float.MaxValue;
            var outcome = new BattleOutcome();
            var wrongEvery = Mathf.RoundToInt(1f / (1f - Accuracy));
            var steps = (int)(MaxBattleSeconds / h);
            for (var i = 0; i < steps; i++)
            {
                if (tier >= 0 && outcome.Correct < maxCorrect)
                {
                    think -= h;
                    if (think <= 0f)
                    {
                        outcome.Answers++;
                        counter.Answers++;
                        if (counter.Answers % wrongEvery != 0)
                        {
                            outcome.Correct++;
                            levels[tier]++;
                            world.SetUnit(tier, levels[tier], ranks[tier]);
                            world.ApplyAnswer(true);
                            tier = Spreader(levels, unlock);
                            think = Think[tier] - CorrectSave;
                        }
                        else
                        {
                            world.ApplyAnswer(false);
                            think = Think[tier];
                        }
                    }
                }

                world.RunFixedStep();
                if (world.Result != BattleResult.None)
                {
                    break;
                }
            }

            outcome.Result = world.Result;
            outcome.Time = world.Time;
            outcome.BaseHp = world.BaseHp;
            outcome.EnemiesLeft = world.EnemiesLeft;
            return outcome;
        }

        public struct WaveRow
        {
            public int Wave;
            public int Bodies;
            public BattleResult Result;
            public float Time;
            public int Tries;
            public int Answers;
            public int Correct;
            public int LevelSum;
        }

        public static List<WaveRow> ContinuousPlayer(int lastWave)
        {
            var rows = new List<WaveRow>();
            var levels = new[] { 1, 0, 0, 0, 0, 0, 0, 0 };
            var ranks = new int[8];
            var counter = new Counter();
            for (var wave = 1; wave <= lastWave; wave++)
            {
                var row = new WaveRow { Wave = wave, Bodies = Stats.HordeBodies(waveCfg, wave) };
                BattleOutcome outcome;
                do
                {
                    outcome = Battle(wave, levels, ranks, true, int.MaxValue, counter);
                    row.Tries++;
                    row.Time += outcome.Time;
                    row.Answers += outcome.Answers;
                    row.Correct += outcome.Correct;
                }
                while (outcome.Result != BattleResult.Cleared && row.Tries < MaxTries);

                row.Result = outcome.Result;
                row.LevelSum = Sum(levels);
                rows.Add(row);
                if (outcome.Result != BattleResult.Cleared)
                {
                    break;
                }
            }

            return rows;
        }

        public struct LeanRow
        {
            public int Wave;
            public BattleResult IdleResult;
            public int Needed;
            public float Time;
            public int CumulativeCorrect;
            public int[] Levels;
            public BattleResult Result;
            public int PreparedNeeded;
        }

        public static int PreparedNeeded(int wave, int maxNeeded)
        {
            var ranks = new int[8];
            var levels = new[] { 1, 0, 0, 0, 0, 0, 0, 0 };
            for (var k = 0; k <= maxNeeded; k++)
            {
                if (Battle(wave, (int[])levels.Clone(), ranks, false, 0, new Counter()).Result == BattleResult.Cleared)
                {
                    return k;
                }

                levels[Spreader(levels, battleCfg.UnlockLevel)]++;
            }

            return -1;
        }

        public static List<LeanRow> LeanPlayer(int lastWave, int maxNeeded)
        {
            var rows = new List<LeanRow>();
            var levels = new[] { 1, 0, 0, 0, 0, 0, 0, 0 };
            var ranks = new int[8];
            var counter = new Counter();
            var total = 0;
            for (var wave = 1; wave <= lastWave; wave++)
            {
                var row = new LeanRow
                {
                    Wave = wave,
                    IdleResult = Battle(wave, (int[])levels.Clone(), ranks, false, 0, new Counter()).Result,
                    Result = BattleResult.Fell
                };
                row.PreparedNeeded = PreparedNeeded(wave, 150);
                for (var k = 0; k <= maxNeeded; k++)
                {
                    var trialLevels = (int[])levels.Clone();
                    var trialCounter = new Counter { Answers = counter.Answers };
                    var outcome = Battle(wave, trialLevels, ranks, k > 0, k, trialCounter);
                    if (outcome.Result == BattleResult.Cleared)
                    {
                        row.Needed = k;
                        row.Time = outcome.Time;
                        row.Result = outcome.Result;
                        Array.Copy(trialLevels, levels, levels.Length);
                        counter.Answers = trialCounter.Answers;
                        total += outcome.Correct;
                        break;
                    }
                }

                row.CumulativeCorrect = total;
                row.Levels = (int[])levels.Clone();
                rows.Add(row);
                if (row.Result != BattleResult.Cleared)
                {
                    break;
                }
            }

            return rows;
        }

        static int Sum(int[] values)
        {
            var sum = 0;
            for (var i = 0; i < values.Length; i++)
            {
                sum += values[i];
            }

            return sum;
        }

        [Test]
        public void SweepsTheOverridesOfTheSweepFile()
        {
            var path = Environment.GetEnvironmentVariable("MYTHARMY_BALANCE_SWEEP");
            if (string.IsNullOrEmpty(path))
            {
                Assert.Ignore("no sweep file");
            }

            var text = new StringBuilder();
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                Apply(lines[i]);
                text.AppendLine($"== {lines[i]}");
                var idle = new StringBuilder("idle Guard 1:");
                for (var wave = 1; wave <= 6; wave++)
                {
                    var o = Battle(wave, new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, new int[8], false, 0, new Counter());
                    idle.Append($" {wave}:{(o.Result == BattleResult.Cleared ? $"C{o.BaseHp:0}" : $"F{o.EnemiesLeft}")}");
                }

                text.AppendLine(idle.ToString());
                var needed = new StringBuilder("prepared needed:");
                for (var wave = 1; wave <= 15; wave++)
                {
                    needed.Append($" {PreparedNeeded(wave, 150)}");
                }

                text.AppendLine(needed.ToString());
                var lean = LeanPlayer(15, 80);
                var extra = new StringBuilder("lean extra:");
                for (var j = 0; j < lean.Count; j++)
                {
                    extra.Append($" {(lean[j].Result == BattleResult.Cleared ? lean[j].Needed.ToString() : "X")}");
                }

                text.AppendLine($"{extra} total {(lean.Count > 0 ? lean[lean.Count - 1].CumulativeCorrect : 0)}");
            }

            Reset();
            Debug.Log(text.ToString());
            File.WriteAllText($"{path}.out", text.ToString());
        }

        [Test]
        public void PrintsThePerWaveTableForWavesOneToFifteen()
        {
            Reset();
            var lean = LeanPlayer(15, 80);
            var continuous = ContinuousPlayer(15);
            var text = new StringBuilder();
            text.AppendLine("Lean player: fewest correct answers (answering continuously, 5-16 s per question, every 5th wrong) that clear the wave from the levels kept so far");
            text.AppendLine("wave | correct answers an army must have been given before the wave (no time cost, spreader order) | idle with the levels kept | extra correct needed with the levels kept | time s | cumulative correct | levels after");
            for (var i = 0; i < lean.Count; i++)
            {
                var r = lean[i];
                text.AppendLine($"{r.Wave} | {(r.PreparedNeeded < 0 ? "none" : r.PreparedNeeded.ToString())} | {r.IdleResult} | {(r.Result == BattleResult.Cleared ? r.Needed.ToString() : "not cleared")} | {r.Time:0} | {r.CumulativeCorrect} | {string.Join(",", r.Levels)}");
            }

            text.AppendLine();
            text.AppendLine("Continuous player (spreader, 80 % right, myth_sim.js rules)");
            text.AppendLine("wave | bodies | result | time s | tries | answers | correct | level sum");
            for (var i = 0; i < continuous.Count; i++)
            {
                var r = continuous[i];
                text.AppendLine($"{r.Wave} | {r.Bodies} | {r.Result} | {r.Time:0} | {r.Tries} | {r.Answers} | {r.Correct} | {r.LevelSum}");
            }

            text.AppendLine();
            text.AppendLine("Guard level 1 alone, no answers, per wave");
            text.AppendLine("wave | result | time s | base HP left | enemies left");
            for (var wave = 1; wave <= 15; wave++)
            {
                var o = Battle(wave, new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, new int[8], false, 0, new Counter());
                text.AppendLine($"{wave} | {o.Result} | {o.Time:0} | {o.BaseHp:0} | {o.EnemiesLeft}");
                if (wave == 1)
                {
                    Assert.AreEqual(BattleResult.Cleared, o.Result);
                    Assert.GreaterOrEqual(o.BaseHp, 0.2f * battleCfg.BaseHp, "wave 1 leaves too little base HP");
                }
                else
                {
                    Assert.AreEqual(BattleResult.Fell, o.Result, $"wave {wave} is cleared by the Guard alone");
                }
            }

            Debug.Log(text.ToString());
            var path = Environment.GetEnvironmentVariable(OutVariable);
            if (!string.IsNullOrEmpty(path))
            {
                File.WriteAllText(path, text.ToString());
            }

            Assert.AreEqual(15, lean.Count);
            Assert.AreEqual(BattleResult.Cleared, lean[0].IdleResult);
            Assert.AreEqual(0, lean[0].Needed);
            for (var i = 1; i < lean.Count; i++)
            {
                Assert.AreEqual(BattleResult.Cleared, lean[i].Result, $"wave {lean[i].Wave} not cleared");
                Assert.LessOrEqual(lean[i].Needed, 10, $"wave {lean[i].Wave} needs too many answers");
                Assert.GreaterOrEqual(lean[i].PreparedNeeded, 1, $"wave {lean[i].Wave} needs no answer");
                Assert.LessOrEqual(lean[i].PreparedNeeded, 40, $"wave {lean[i].Wave} needs too many answers");
            }

            Assert.AreEqual(15, continuous.Count);
            Assert.AreEqual(BattleResult.Cleared, continuous[14].Result);
        }
    }
}
