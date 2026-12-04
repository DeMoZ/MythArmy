using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class AttackDamageTests
    {
        [Test]
        public void MeleeDuelEndsWhenTheExpectedSideDies()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(10f, 2f, 6f) });
            w.AddUnit(0, 51f);
            w.AddEnemy(0, 50f);
            TestBattle.Ticks(w, 31);
            Assert.AreEqual(1, w.Enemies.Count);
            Assert.AreEqual(5f, w.Enemies.Hp[0], 1e-4f);
            Assert.AreEqual(38f, w.Units.Hp[0], 1e-4f);
            TestBattle.Tick(w);
            Assert.AreEqual(0, w.Enemies.Count);
            Assert.AreEqual(1, w.Units.Count);
            Assert.AreEqual(36f, w.Units.Hp[0], 1e-4f);
        }

        [Test]
        public void TheFirstHitLandsOnTheFirstEngagedStep()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 6f) });
            w.AddUnit(0, 51f);
            w.AddEnemy(0, 50f);
            TestBattle.Tick(w);
            Assert.AreEqual(95f, w.Enemies.Hp[0], 1e-4f);
        }

        [Test]
        public void TwoBodiesThatKillEachOtherOnTheSameStepBothDisappear()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(5f, 2f, 6f) });
            int u = w.AddUnit(0, 51f);
            w.Units.Hp[u] = 2f;
            w.AddEnemy(0, 50f);
            TestBattle.Tick(w);
            Assert.AreEqual(0, w.Units.Count);
            Assert.AreEqual(0, w.Enemies.Count);
            int deaths = 0;
            for (int i = 0; i < w.EventCount; i++)
            {
                if (w.EventAt(i).Type == BattleEventType.Death)
                {
                    deaths++;
                }
            }

            Assert.AreEqual(2, deaths);
        }

        [Test]
        public void TwentyGuardsHitMoreThanOneWispInOneRound()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 6f) }, 16);
            for (int i = 0; i < 20; i++)
            {
                w.AddEnemy(0, 50f - 0.01f * i);
                w.AddUnit(0, 51f);
            }

            TestBattle.Prepare(w);
            int hit = 0;
            float total = 0f;
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                if (w.Enemies.Pending[i] > 0f)
                {
                    hit++;
                }

                total += w.Enemies.Pending[i];
            }

            Assert.Greater(hit, 1);
            Assert.AreEqual(100f, total, 1e-3f);
        }

        [Test]
        public void ATargetIsNeverChosenOutsideTheSpread()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 6f) }, 4);
            for (int i = 0; i < 20; i++)
            {
                w.AddEnemy(0, 50f - 0.01f * i);
                w.AddUnit(0, 51f);
            }

            TestBattle.Prepare(w);
            for (int k = 4; k < 20; k++)
            {
                Assert.AreEqual(0f, w.Enemies.Pending[w.Enemies.Order[k]]);
            }
        }

        [Test]
        public void TheTargetIndexIsTheSameForTheSameIds()
        {
            for (int id = 1; id < 60; id++)
            {
                Assert.AreEqual(AttackSystem.SpreadIndex(id, 20, 16), AttackSystem.SpreadIndex(id, 20, 16));
                Assert.AreEqual((int)(AttackSystem.Hash(id) % 16u), AttackSystem.SpreadIndex(id, 20, 16));
                Assert.AreEqual(0, AttackSystem.SpreadIndex(id, 1, 16));
                Assert.Less(AttackSystem.SpreadIndex(id, 5, 16), 5);
            }

            var a = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 6f) }, 16);
            var b = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 6f) }, 16);
            foreach (var w in new[] { a, b })
            {
                for (int i = 0; i < 20; i++)
                {
                    w.AddEnemy(0, 50f - 0.01f * i);
                    w.AddUnit(0, 51f);
                }

                TestBattle.Prepare(w);
            }

            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(a.Enemies.Pending[i], b.Enemies.Pending[i]);
            }
        }

        [Test]
        public void ADisengagedBodyCoolsDownTowardZero()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard() }, new[] { TestBattle.Enemy(100f, 2f, 0f) });
            int u = w.AddUnit(0, 90f);
            w.Units.Cooldown[u] = 0.5f;
            w.AddEnemy(0, 10f);
            TestBattle.Ticks(w, 8);
            Assert.AreEqual(0.25f, w.Units.Cooldown[0], 1e-5f);
            TestBattle.Ticks(w, 20);
            Assert.AreEqual(0f, w.Units.Cooldown[0]);
        }
    }
}
