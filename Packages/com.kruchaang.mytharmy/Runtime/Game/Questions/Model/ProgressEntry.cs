using System;
using System.Collections.Generic;

namespace MythArmy
{
    public class ProgressEntry
    {
        public string Key;
        public float Mark;
        public int SuccessSequence;
        public DateTime UtcTime;
        public List<bool> Answers = new List<bool>();
    }
}
