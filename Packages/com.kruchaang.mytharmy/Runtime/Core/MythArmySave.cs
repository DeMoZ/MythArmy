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
            return TryParse(json, out var save) ? save : new MythArmySave();
        }

        public static bool TryParse(string json, out MythArmySave save)
        {
            save = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                var parsed = JsonUtility.FromJson<MythArmySave>(json);
                if (!IsValid(parsed))
                {
                    return false;
                }

                save = parsed;
                return true;
            }
            catch (ArgumentException)
            {
                return false;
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
                && save.Meta.Achievements != null
                && save.Run.Wave >= 1
                && save.Meta.Points >= 0
                && System.Array.TrueForAll(save.Run.UnitLevels, level => level >= 0)
                && System.Array.TrueForAll(save.Meta.Ranks, rank => rank >= 0);
        }
    }
}
