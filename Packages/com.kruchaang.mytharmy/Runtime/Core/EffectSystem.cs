namespace MythArmy
{
    public static class EffectSystem
    {
        public static void Run(BattleWorld w)
        {
            Apply(w.Units, w.UnitKinds, w.Battle.FixedStep);
            Apply(w.Enemies, w.EnemyKinds, w.Battle.FixedStep);
        }

        static void Apply(BodyStore s, KindTable kinds, float h)
        {
            for (int i = 0; i < s.Count; i++)
            {
                if (s.PoisonTimer[i] > 0f)
                {
                    s.Hp[i] -= s.PoisonDps[i] * h;
                    s.PoisonTimer[i] -= h;
                    if (s.PoisonTimer[i] <= 0f)
                    {
                        s.PoisonTimer[i] = 0f;
                        s.PoisonDps[i] = 0f;
                    }
                }
                else
                {
                    float regen = kinds.Rows[s.Kind[i]].Regen;
                    if (regen > 0f)
                    {
                        s.Hp[i] = System.Math.Min(s.MaxHp[i], s.Hp[i] + regen * h);
                    }
                }

                if (s.SlowTimer[i] > 0f)
                {
                    s.SlowTimer[i] -= h;
                }
            }
        }
    }
}
