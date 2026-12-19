namespace MythArmy
{
    public static class MetaRules
    {
        public static int RankCost(MetaSettings settings, int rank)
        {
            return settings.RankBaseCost + settings.RankCostStep * rank;
        }

        public static bool CanBuy(MetaState meta, MetaSettings settings, int tier)
        {
            var rank = meta.Ranks[tier];
            return rank < settings.MaxRank && meta.Points >= RankCost(settings, rank);
        }

        public static bool BuyRank(MetaState meta, MetaSettings settings, int tier)
        {
            if (!CanBuy(meta, settings, tier))
            {
                return false;
            }

            meta.Points -= RankCost(settings, meta.Ranks[tier]);
            meta.Ranks[tier]++;
            return true;
        }
    }
}
