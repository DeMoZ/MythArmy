using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class AnswerAndLevelTests
    {
        static BattleWorld Make(int guardLevel = 1)
        {
            return TestBattle.World(new[] { TestBattle.Guard(), TestBattle.Archer() },
                new[] { TestBattle.Enemy(12f, 2f, 6f) }, new[] { guardLevel, 0 });
        }

        [Test]
        public void ACorrectAnswerHealsUpToTheMax()
        {
            var w = Make();
            w.BaseHp = 150f;
            w.ApplyAnswer(true);
            Assert.AreEqual(160f, w.BaseHp);
            w.BaseHp = 195f;
            w.ApplyAnswer(true);
            Assert.AreEqual(200f, w.BaseHp);
        }

        [Test]
        public void AWrongAnswerDamagesTheBase()
        {
            var w = Make();
            w.ApplyAnswer(false);
            Assert.AreEqual(180f, w.BaseHp);
            Assert.AreEqual(BattleResult.None, w.Result);
        }

        [Test]
        public void AWrongAnswerAtTwentyHpGivesFellAtOnce()
        {
            var w = Make();
            w.BaseHp = 20f;
            w.ApplyAnswer(false);
            Assert.AreEqual(0f, w.BaseHp);
            Assert.AreEqual(BattleResult.Fell, w.Result);
        }

        [Test]
        public void AnswersDoNothingAfterAResult()
        {
            var w = Make();
            w.BaseHp = 20f;
            w.ApplyAnswer(false);
            w.ApplyAnswer(true);
            Assert.AreEqual(0f, w.BaseHp);
            Assert.AreEqual(BattleResult.Fell, w.Result);
        }

        [Test]
        public void ANewLevelChangesTheRateAtOnce()
        {
            var w = Make();
            Assert.AreEqual(4f, w.TotalUnitsPerSecond, 1e-5f);
            w.SetUnit(0, 2, 0);
            Assert.AreEqual(4.4f, w.TotalUnitsPerSecond, 1e-5f);
        }

        [Test]
        public void ANewLevelChangesOnlyTheNextSpawnsStats()
        {
            var w = Make();
            for (int i = 0; i < 8; i++)
            {
                SpawnSystem.Run(w);
            }

            Assert.AreEqual(1, w.Units.Count);
            Assert.AreEqual(5f, w.Units.Damage[0]);
            w.SetUnit(0, 10, 0);
            Assert.AreEqual(5f, w.Units.Damage[0]);
            Assert.AreEqual(40f, w.Units.Hp[0]);
            for (int i = 0; i < 8; i++)
            {
                SpawnSystem.Run(w);
            }

            Assert.AreEqual(2, w.Units.Count);
            Assert.AreEqual(5f, w.Units.Damage[0]);
            Assert.AreEqual(7.5f, w.Units.Damage[1]);
            Assert.AreEqual(60f, w.Units.Hp[1]);
        }

        [Test]
        public void ARankMultipliesTheNextSpawns()
        {
            var w = Make();
            w.SetUnit(0, 1, 2);
            SpawnSystem.Run(w);
            for (int i = 0; i < 7; i++)
            {
                SpawnSystem.Run(w);
            }

            Assert.AreEqual(5f * 1.25f * 1.25f, w.Units.Damage[0], 1e-4f);
        }

        [Test]
        public void LevelZeroToOneStartsSpawning()
        {
            var w = Make(0);
            for (int i = 0; i < 64; i++)
            {
                w.RunFixedStep();
            }

            Assert.AreEqual(0, w.Units.Count);
            w.SetUnit(0, 1, 0);
            for (int i = 0; i < 8; i++)
            {
                w.RunFixedStep();
            }

            Assert.AreEqual(1, w.Units.Count);
        }

        [Test]
        public void OneAttackEventPerRangedAttack()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Archer() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            for (int i = 0; i < 3; i++)
            {
                w.AddUnit(0, 60f);
            }

            TestBattle.Prepare(w);
            Assert.AreEqual(3, w.EventCount);
            BattleEvent e = w.EventAt(0);
            Assert.AreEqual(BattleEventType.Attack, e.Type);
            Assert.AreEqual(60f, e.From);
            Assert.AreEqual(50f, e.To);
            Assert.AreEqual(Side.Unit, e.Side);
        }

        [Test]
        public void MeleeAttacksWriteNoAttackEvent()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(0, w.EventCount);
        }

        [Test]
        public void BossKilledWhenAYakDies()
        {
            var yak = TestBattle.Enemy(3f, 20f, 3f, 50f, 1, 0f, 0f, true);
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { yak });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 51f);
            TestBattle.Tick(w);
            bool boss = false;
            bool death = false;
            for (int i = 0; i < w.EventCount; i++)
            {
                boss |= w.EventAt(i).Type == BattleEventType.BossKilled;
                death |= w.EventAt(i).Type == BattleEventType.Death && w.EventAt(i).Side == Side.Enemy;
            }

            Assert.IsTrue(boss);
            Assert.IsTrue(death);
        }

        [Test]
        public void NoBossKilledForAnOrdinaryEnemy()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(3f, 1f, 3f) });
            w.AddEnemy(0, 50f);
            w.AddUnit(0, 51f);
            TestBattle.Tick(w);
            for (int i = 0; i < w.EventCount; i++)
            {
                Assert.AreNotEqual(BattleEventType.BossKilled, w.EventAt(i).Type);
            }
        }
    }
}
