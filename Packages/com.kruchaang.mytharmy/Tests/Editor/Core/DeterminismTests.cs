using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class DeterminismTests
    {
        static BattleWorld Make()
        {
            var battle = MythArmyConfig.DefaultBattle();
            battle.BaseHp = 1e9f;
            return new BattleWorld(battle, MythArmyConfig.DefaultUnits(), MythArmyConfig.DefaultEnemies(),
                MythArmyConfig.DefaultWaves(), MythArmyConfig.DefaultMeta(), 6,
                new[] { 12, 8, 6, 5, 4, 4, 3, 2 }, new[] { 1, 0, 0, 2, 0, 0, 0, 0 });
        }

        static void AssertSame(BodyStore a, BodyStore b)
        {
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a.Id[i], b.Id[i]);
                Assert.AreEqual(a.Kind[i], b.Kind[i]);
                Assert.AreEqual(a.Pos[i], b.Pos[i]);
                Assert.AreEqual(a.Hp[i], b.Hp[i]);
            }
        }

        [Test]
        public void TwoWorldsWithTheSameInputsAgreeAfterSixtySeconds()
        {
            var a = Make();
            var b = Make();
            for (int i = 0; i < 32 * 60; i++)
            {
                a.Step(1f / 32f);
                b.Step(1f / 32f);
                if (i % 200 == 100)
                {
                    a.ApplyAnswer(i % 400 == 100);
                    b.ApplyAnswer(i % 400 == 100);
                    a.SetUnit(i % 8, 7 + i % 5, 0);
                    b.SetUnit(i % 8, 7 + i % 5, 0);
                }
            }

            Assert.Greater(a.Units.Count + a.Enemies.Count, 0);
            AssertSame(a.Units, b.Units);
            AssertSame(a.Enemies, b.Enemies);
            Assert.AreEqual(a.BaseHp, b.BaseHp);
            Assert.AreEqual(a.EnemiesLeft, b.EnemiesLeft);
            Assert.AreEqual(a.Result, b.Result);
            Assert.AreEqual(a.Ids.Last, b.Ids.Last);
        }

        [Test]
        public void IdsAreUniqueAmongLivingBodies()
        {
            var w = Make();
            for (int i = 0; i < 32 * 20; i++)
            {
                w.Step(1f / 32f);
            }

            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < w.Units.Count; i++)
            {
                Assert.IsTrue(seen.Add(w.Units.Id[i]));
            }

            for (int i = 0; i < w.Enemies.Count; i++)
            {
                Assert.IsTrue(seen.Add(w.Enemies.Id[i]));
            }
        }
    }
}
