namespace MythArmy
{
    public static class EngageSystem
    {
        public static void Run(BattleWorld w)
        {
            var units = w.Units;
            var enemies = w.Enemies;
            bool hasEnemy = enemies.Count > 0;
            bool hasUnit = units.Count > 0;
            float frontEnemy = hasEnemy ? enemies.Pos[enemies.Order[0]] : 0f;
            float frontUnit = hasUnit ? units.Pos[units.Order[0]] : 0f;
            var unitRows = w.UnitKinds.Rows;
            var enemyRows = w.EnemyKinds.Rows;
            for (int i = 0; i < units.Count; i++)
            {
                units.Engaged[i] = hasEnemy && units.Pos[i] - frontEnemy <= unitRows[units.Kind[i]].Range;
            }

            for (int i = 0; i < enemies.Count; i++)
            {
                enemies.Engaged[i] = hasUnit && frontUnit - enemies.Pos[i] <= enemyRows[enemies.Kind[i]].Range;
            }
        }
    }
}
