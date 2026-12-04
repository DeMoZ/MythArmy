using System.Collections.Generic;

namespace MythArmy
{
    public struct HordeEntry
    {
        public int Kind;
        public int Group;
    }

    public static class Horde
    {
        public static HordeEntry[] Build(EnemySettings[] enemies, WaveSettings waves, int wave)
        {
            int total = Stats.HordeBodies(waves, wave);
            int typeCount = 0;
            float weightSum = 0f;
            int boss = -1;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].IsBoss)
                {
                    if (boss < 0)
                    {
                        boss = i;
                    }
                }
                else if (enemies[i].FromWave <= wave)
                {
                    typeCount++;
                    weightSum += enemies[i].Weight;
                }
            }

            var types = new int[typeCount];
            int t = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemies[i].IsBoss && enemies[i].FromWave <= wave)
                {
                    types[t++] = i;
                }
            }

            var entries = new List<HordeEntry>();
            var acc = new float[typeCount];
            int bodies = 0;
            while (typeCount > 0 && bodies < total)
            {
                int best = 0;
                for (int i = 0; i < typeCount; i++)
                {
                    acc[i] += enemies[types[i]].Weight / weightSum;
                    if (acc[i] > acc[best])
                    {
                        best = i;
                    }
                }

                acc[best] -= 1f;
                int group = enemies[types[best]].GroupSize < 1 ? 1 : enemies[types[best]].GroupSize;
                if (group > total - bodies)
                {
                    group = total - bodies;
                }

                entries.Add(new HordeEntry { Kind = types[best], Group = group });
                bodies += group;
            }

            if (boss >= 0 && waves.BossEvery > 0 && wave % waves.BossEvery == 0)
            {
                entries.Add(new HordeEntry { Kind = boss, Group = 1 });
            }

            return entries.ToArray();
        }
    }
}
