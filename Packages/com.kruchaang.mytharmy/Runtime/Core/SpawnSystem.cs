namespace MythArmy
{
    public static class SpawnSystem
    {
        const float GroupSpacing = 0.8f;

        public static void Run(BattleWorld w)
        {
            float h = w.Battle.FixedStep;
            w.EnemyAccumulator += w.EnemyRate * h;
            while (w.EnemyAccumulator >= 1f && w.HordeIndex < w.Horde.Length
                   && w.Enemies.Count + w.Horde[w.HordeIndex].Group <= w.Battle.MaxEnemies)
            {
                HordeEntry entry = w.Horde[w.HordeIndex++];
                for (int i = 0; i < entry.Group; i++)
                {
                    w.AddEnemy(entry.Kind, -i * GroupSpacing);
                }

                w.HordeBodiesLeft -= entry.Group;
                w.EnemyAccumulator -= 1f;
            }

            if (w.EnemyAccumulator > 1f)
            {
                w.EnemyAccumulator = 1f;
            }

            var kinds = w.UnitKinds;
            for (int t = 0; t < kinds.Count; t++)
            {
                kinds.Accumulator[t] += kinds.Rows[t].Rate * h;
                while (kinds.Accumulator[t] >= 1f && w.Units.Count < w.Battle.MaxUnits
                       && w.Units.KindCount[t] < w.Battle.MaxUnitsPerKind)
                {
                    w.AddUnit(t, w.Battle.LaneLength);
                    kinds.Accumulator[t] -= 1f;
                }

                if (kinds.Accumulator[t] > 1f)
                {
                    kinds.Accumulator[t] = 1f;
                }
            }
        }
    }
}
