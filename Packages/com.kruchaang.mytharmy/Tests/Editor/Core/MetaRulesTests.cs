using NUnit.Framework;

namespace MythArmy.Tests
{
    public class MetaRulesTests
    {
        MetaSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = MythArmyConfig.DefaultMeta();
        }

        [Test]
        public void CostsAreTenFifteenTwenty()
        {
            Assert.AreEqual(10, MetaRules.RankCost(settings, 0));
            Assert.AreEqual(15, MetaRules.RankCost(settings, 1));
            Assert.AreEqual(20, MetaRules.RankCost(settings, 2));
        }

        [Test]
        public void BuyingWithTooFewPointsChangesNothing()
        {
            var meta = new MetaState { Points = 9 };
            Assert.IsFalse(MetaRules.CanBuy(meta, settings, 0));
            Assert.IsFalse(MetaRules.BuyRank(meta, settings, 0));
            Assert.AreEqual(9, meta.Points);
            Assert.AreEqual(0, meta.Ranks[0]);
        }

        [Test]
        public void RankTwentyCannotBeBought()
        {
            var meta = new MetaState { Points = 100000 };
            meta.Ranks[1] = settings.MaxRank;
            Assert.IsFalse(MetaRules.CanBuy(meta, settings, 1));
            Assert.IsFalse(MetaRules.BuyRank(meta, settings, 1));
            Assert.AreEqual(100000, meta.Points);
            Assert.AreEqual(20, meta.Ranks[1]);
        }

        [Test]
        public void BuyLowersPointsAndRaisesOnlyThatTier()
        {
            var meta = new MetaState { Points = 30 };
            Assert.IsTrue(MetaRules.BuyRank(meta, settings, 4));
            Assert.AreEqual(20, meta.Points);
            Assert.AreEqual(1, meta.Ranks[4]);
            for (var i = 0; i < RunState.Tiers; i++)
            {
                if (i != 4)
                {
                    Assert.AreEqual(0, meta.Ranks[i]);
                }
            }

            Assert.IsTrue(MetaRules.BuyRank(meta, settings, 4));
            Assert.AreEqual(5, meta.Points);
            Assert.AreEqual(2, meta.Ranks[4]);
        }

        [Test]
        public void LifetimePointsAreNotSpent()
        {
            var meta = new MetaState { Points = 10, LifetimePoints = 10 };
            MetaRules.BuyRank(meta, settings, 0);
            Assert.AreEqual(10, meta.LifetimePoints);
        }
    }
}
