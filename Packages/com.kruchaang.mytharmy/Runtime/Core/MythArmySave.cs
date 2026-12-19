using System;
using UnityEngine;

namespace MythArmy
{
    [Serializable]
    public class MythArmySave
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public RunState Run = new RunState();
        public MetaState Meta = new MetaState();

        public long MergeRank
        {
            get { return Meta.LifetimePoints * 1000L + RunRules.LevelSum(Run); }
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

        public static MythArmySave FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new MythArmySave();
            }

            try
            {
                var save = JsonUtility.FromJson<MythArmySave>(json);
                return IsValid(save) ? save : new MythArmySave();
            }
            catch (ArgumentException)
            {
                return new MythArmySave();
            }
        }

        static bool IsValid(MythArmySave save)
        {
            return save != null
                && save.Version == CurrentVersion
                && save.Run != null
                && save.Meta != null
                && save.Run.UnitLevels != null
                && save.Run.UnitLevels.Length == RunState.Tiers
                && save.Meta.Ranks != null
                && save.Meta.Ranks.Length == RunState.Tiers
                && save.Meta.Achievements != null;
        }
    }
}
