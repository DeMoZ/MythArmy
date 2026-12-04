using System;

namespace MythArmy
{
    public static class MoveSystem
    {
        public static void Run(BattleWorld w)
        {
            float h = w.Battle.FixedStep;
            var units = w.Units;
            var enemies = w.Enemies;
            float frontEnemy = enemies.Count > 0 ? enemies.Pos[enemies.Order[0]] : -1e9f;
            for (int i = units.Count - 1; i >= 0; i--)
            {
                if (!units.Engaged[i])
                {
                    float speed = w.UnitKinds.Rows[units.Kind[i]].Speed;
                    if (units.SlowTimer[i] > 0f)
                    {
                        speed *= 1f - units.SlowFactor[i];
                    }

                    units.Pos[i] = Math.Max(units.Pos[i] - speed * h, frontEnemy);
                }

                if (units.Pos[i] <= 0f)
                {
                    units.Remove(i);
                }
            }

            float frontUnit = 1e9f;
            for (int i = 0; i < units.Count; i++)
            {
                if (units.Pos[i] < frontUnit)
                {
                    frontUnit = units.Pos[i];
                }
            }

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (!enemies.Engaged[i])
                {
                    float speed = w.EnemyKinds.Rows[enemies.Kind[i]].Speed;
                    if (enemies.SlowTimer[i] > 0f)
                    {
                        speed *= 1f - enemies.SlowFactor[i];
                    }

                    enemies.Pos[i] = Math.Min(enemies.Pos[i] + speed * h, frontUnit);
                }

                if (enemies.Pos[i] >= w.Battle.LaneLength)
                {
                    w.BaseHp -= w.EnemyKinds.Rows[enemies.Kind[i]].BaseDamage;
                    enemies.Remove(i);
                }
            }
        }
    }
}
