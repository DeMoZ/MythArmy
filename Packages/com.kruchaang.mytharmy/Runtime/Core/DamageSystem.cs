namespace MythArmy
{
    public static class DamageSystem
    {
        public static void Run(BattleWorld w)
        {
            Apply(w, w.Enemies, w.EnemyKinds, Side.Enemy);
            Apply(w, w.Units, w.UnitKinds, Side.Unit);
        }

        static void Apply(BattleWorld w, BodyStore s, KindTable kinds, Side side)
        {
            for (int i = 0; i < s.Count; i++)
            {
                s.Hp[i] -= s.Pending[i];
                s.Pending[i] = 0f;
            }

            for (int i = s.Count - 1; i >= 0; i--)
            {
                if (s.Hp[i] > 0f)
                {
                    continue;
                }

                int kind = s.Kind[i];
                w.PushEvent(BattleEventType.Death, s.Pos[i], s.Pos[i], kind, side);
                if (side == Side.Enemy && kinds.Rows[kind].IsBoss)
                {
                    w.PushEvent(BattleEventType.BossKilled, s.Pos[i], s.Pos[i], kind, side);
                }

                s.Remove(i);
            }
        }
    }
}
