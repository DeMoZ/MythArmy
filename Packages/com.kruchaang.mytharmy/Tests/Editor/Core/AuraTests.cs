using NUnit.Framework;

namespace MythArmy.Core.Tests
{
    public class AuraTests
    {
        static UnitSettings Drummer()
        {
            return TestBattle.Unit(UnitKind.Support, 0f, 80f, 8f, 1f, 15f,
                new AttackProfile { AuraRange = 15f, AuraDamageBonus = 0.4f });
        }

        static BattleWorld Make()
        {
            var w = TestBattle.Sandbox(new[] { TestBattle.Guard(), Drummer() },
                new[] { TestBattle.Enemy(1000f, 0f, 0f) });
            w.AddEnemy(0, 50f);
            return w;
        }

        [Test]
        public void AGuardWithinFifteenOfADrummerDealsFortyPercentMore()
        {
            var w = Make();
            w.AddUnit(1, 62f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(7f, w.Enemies.Pending[0], 1e-4f);
        }

        [Test]
        public void AGuardOutOfRangeDealsTheNormalDamage()
        {
            var w = Make();
            w.AddUnit(1, 70f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(5f, w.Enemies.Pending[0], 1e-4f);
        }

        [Test]
        public void TwoDrummersDoNotStack()
        {
            var w = Make();
            w.AddUnit(1, 62f);
            w.AddUnit(1, 58f);
            w.AddUnit(0, 51f);
            TestBattle.Prepare(w);
            Assert.AreEqual(7f, w.Enemies.Pending[0], 1e-4f);
        }

        [Test]
        public void ADrummerAloneNeverDamages()
        {
            var w = Make();
            w.AddUnit(1, 55f);
            TestBattle.Prepare(w);
            Assert.AreEqual(0f, w.Enemies.Pending[0]);
            TestBattle.Ticks(w, 200);
            Assert.AreEqual(1000f, w.Enemies.Hp[0]);
        }
    }
}
