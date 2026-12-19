using System;

namespace MythArmy
{
    public static class RunRules
    {
        public static void Upgrade(RunState run, int tier)
        {
            run.UnitLevels[tier]++;
        }

        public static int LevelSum(RunState run)
        {
            var sum = 0;
            for (var i = 0; i < run.UnitLevels.Length; i++)
            {
                sum += run.UnitLevels[i];
            }

            return sum;
        }

        public static bool IsCapped(RunState run, int cap, bool unlocked)
        {
            return !unlocked && LevelSum(run) >= cap;
        }

        public static int PointsFor(RunState run, MetaSettings settings)
        {
            var levels = Math.Max(0, LevelSum(run) - 1);
            var wave = run.BestWaveInRun;
            var points = settings.PointsWaveFactor * (float)Math.Pow(wave, settings.PointsWaveExponent)
                + settings.PointsPerLevel * levels;
            return (int)Math.Floor(points);
        }

        public static void RecordAnswer(RunState run, MetaState meta, bool isCorrect, bool isSentence)
        {
            if (!isCorrect)
            {
                run.Streak = 0;
                return;
            }

            run.CorrectInRun++;
            run.Streak++;
            meta.TotalCorrect++;
            if (isSentence)
            {
                meta.TotalSentenceCorrect++;
            }

            if (run.Streak > meta.BestStreak)
            {
                meta.BestStreak = run.Streak;
            }
        }

        public static void WaveCleared(RunState run, MetaState meta, int wave)
        {
            if (wave > run.BestWaveInRun)
            {
                run.BestWaveInRun = wave;
            }

            if (wave > meta.BestWaveEver)
            {
                meta.BestWaveEver = wave;
            }

            run.Wave = wave + 1;
        }

        public static int StartOver(RunState run, MetaState meta, MetaSettings settings)
        {
            var points = PointsFor(run, settings);
            meta.Points += points;
            meta.LifetimePoints += points;
            meta.Restarts++;
            run.Wave = 1;
            run.BestWaveInRun = 0;
            run.CorrectInRun = 0;
            run.Streak = 0;
            Array.Clear(run.UnitLevels, 0, run.UnitLevels.Length);
            run.UnitLevels[0] = 1;
            return points;
        }
    }
}
