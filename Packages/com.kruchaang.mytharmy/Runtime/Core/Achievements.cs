using System.Collections.Generic;

namespace MythArmy
{
    public enum AchievementEventType
    {
        WaveCleared,
        BossKilled,
        LevelUp,
        CorrectAnswer,
        StartedOver
    }

    public struct AchievementEvent
    {
        public AchievementEventType Type;
        public int Wave;
        public int Stars;
        public bool IsSentence;

        public static AchievementEvent WaveCleared(int wave)
        {
            return new AchievementEvent { Type = AchievementEventType.WaveCleared, Wave = wave };
        }

        public static AchievementEvent BossKilled()
        {
            return new AchievementEvent { Type = AchievementEventType.BossKilled };
        }

        public static AchievementEvent LevelUp(int stars)
        {
            return new AchievementEvent { Type = AchievementEventType.LevelUp, Stars = stars };
        }

        public static AchievementEvent CorrectAnswer(bool isSentence)
        {
            return new AchievementEvent { Type = AchievementEventType.CorrectAnswer, IsSentence = isSentence };
        }

        public static AchievementEvent StartedOver()
        {
            return new AchievementEvent { Type = AchievementEventType.StartedOver };
        }
    }

    public static class Achievements
    {
        public const string Wave1 = "wave_1";
        public const string Wave10 = "wave_10";
        public const string Wave25 = "wave_25";
        public const string Wave50 = "wave_50";
        public const string FirstBoss = "first_boss";
        public const string FirstStar = "first_star";
        public const string FullArmy = "full_army";
        public const string Streak20 = "streak_20";
        public const string Answers100 = "answers_100";
        public const string Answers500 = "answers_500";
        public const string Sentences50 = "sentences_50";
        public const string FirstRestart = "first_restart";

        public static readonly string[] Ids =
        {
            Wave1, Wave10, Wave25, Wave50, FirstBoss, FirstStar, FullArmy,
            Streak20, Answers100, Answers500, Sentences50, FirstRestart
        };

        static readonly int[] PointsById = { 5, 20, 50, 100, 20, 10, 30, 20, 20, 60, 40, 10 };

        public static int PointsOf(string id)
        {
            var index = System.Array.IndexOf(Ids, id);
            return index < 0 ? 0 : PointsById[index];
        }

        public static List<string> Evaluate(RunState run, MetaState meta, AchievementEvent e)
        {
            var granted = new List<string>();
            switch (e.Type)
            {
                case AchievementEventType.WaveCleared:
                    if (e.Wave >= 1) Grant(meta, Wave1, granted);
                    if (e.Wave >= 10) Grant(meta, Wave10, granted);
                    if (e.Wave >= 25) Grant(meta, Wave25, granted);
                    if (e.Wave >= 50) Grant(meta, Wave50, granted);
                    break;
                case AchievementEventType.BossKilled:
                    Grant(meta, FirstBoss, granted);
                    break;
                case AchievementEventType.LevelUp:
                    if (e.Stars >= 1) Grant(meta, FirstStar, granted);
                    if (AllUnlocked(run)) Grant(meta, FullArmy, granted);
                    break;
                case AchievementEventType.CorrectAnswer:
                    if (run.Streak >= 20) Grant(meta, Streak20, granted);
                    if (meta.TotalCorrect >= 100) Grant(meta, Answers100, granted);
                    if (meta.TotalCorrect >= 500) Grant(meta, Answers500, granted);
                    if (meta.TotalSentenceCorrect >= 50) Grant(meta, Sentences50, granted);
                    break;
                case AchievementEventType.StartedOver:
                    if (meta.Restarts >= 1) Grant(meta, FirstRestart, granted);
                    break;
            }

            return granted;
        }

        static bool AllUnlocked(RunState run)
        {
            for (var i = 0; i < run.UnitLevels.Length; i++)
            {
                if (run.UnitLevels[i] <= 0)
                {
                    return false;
                }
            }

            return true;
        }

        static void Grant(MetaState meta, string id, List<string> granted)
        {
            if (meta.Achievements.Contains(id))
            {
                return;
            }

            meta.Achievements.Add(id);
            var points = PointsOf(id);
            meta.Points += points;
            meta.LifetimePoints += points;
            granted.Add(id);
        }
    }
}
