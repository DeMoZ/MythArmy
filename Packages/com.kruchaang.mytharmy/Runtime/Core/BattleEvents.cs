namespace MythArmy
{
    public enum Side
    {
        Unit,
        Enemy
    }

    public enum BattleResult
    {
        None,
        Cleared,
        Fell
    }

    public enum BattleEventType
    {
        Attack,
        Death,
        BossKilled
    }

    public struct BattleEvent
    {
        public BattleEventType Type;
        public float From;
        public float To;
        public int Kind;
        public Side Side;
    }
}
