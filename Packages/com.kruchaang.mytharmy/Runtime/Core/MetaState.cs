using System;
using System.Collections.Generic;

namespace MythArmy
{
    [Serializable]
    public class MetaState
    {
        public int Points;
        public int LifetimePoints;
        public int[] Ranks = new int[RunState.Tiers];
        public List<string> Achievements = new List<string>();
        public int BestWaveEver;
        public int TotalCorrect;
        public int TotalSentenceCorrect;
        public int Restarts;
        public int BestStreak;
    }
}
