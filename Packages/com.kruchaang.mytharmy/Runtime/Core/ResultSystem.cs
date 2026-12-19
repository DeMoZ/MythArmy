namespace MythArmy
{
    public static class ResultSystem
    {
        public static void Run(BattleWorld w)
        {
            if (w.BaseHp <= 0f)
            {
                w.BaseHp = 0f;
                w.Result = BattleResult.Fell;
            }
            else if (w.HordeBodiesLeft == 0 && w.Enemies.Count == 0)
            {
                w.Result = BattleResult.Cleared;
            }
        }
    }
}
