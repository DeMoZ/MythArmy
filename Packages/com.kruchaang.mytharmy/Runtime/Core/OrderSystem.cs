namespace MythArmy
{
    public static class OrderSystem
    {
        public static void Run(BattleWorld w)
        {
            Sort(w.Enemies, true);
            Sort(w.Units, false);
        }

        public static void Sort(BodyStore s, bool descending)
        {
            int[] order = s.Order;
            float[] pos = s.Pos;
            for (int i = 1; i < s.Count; i++)
            {
                int v = order[i];
                float key = pos[v];
                int j = i - 1;
                if (descending)
                {
                    while (j >= 0 && pos[order[j]] < key)
                    {
                        order[j + 1] = order[j];
                        j--;
                    }
                }
                else
                {
                    while (j >= 0 && pos[order[j]] > key)
                    {
                        order[j + 1] = order[j];
                        j--;
                    }
                }

                order[j + 1] = v;
            }
        }
    }
}
