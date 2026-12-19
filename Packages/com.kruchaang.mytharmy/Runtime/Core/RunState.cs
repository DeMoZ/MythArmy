using System;

namespace MythArmy
{
    [Serializable]
    public class RunState
    {
        public const int Tiers = 8;

        public int Wave = 1;
        public int BestWaveInRun;
        public int[] UnitLevels = NewLevels();
        public int CorrectInRun;
        public int Streak;

        public static int[] NewLevels()
        {
            var levels = new int[Tiers];
            levels[0] = 1;
            return levels;
        }
    }
}
