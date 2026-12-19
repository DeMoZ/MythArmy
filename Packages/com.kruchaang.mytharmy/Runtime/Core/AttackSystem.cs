using System;

namespace MythArmy
{
    public static class AttackSystem
    {
        public static uint Hash(int id)
        {
            return unchecked((uint)id * 2654435761u);
        }

        public static int SpreadIndex(int id, int candidates, int spread)
        {
            int n = Math.Min(candidates, Math.Max(1, spread));
            return (int)(Hash(id) % (uint)n);
        }

        public static void Run(BattleWorld w)
        {
            CollectAuras(w);
            UnitsAttack(w);
            EnemiesAttack(w);
        }

        static void CollectAuras(BattleWorld w)
        {
            var units = w.Units;
            var rows = w.UnitKinds.Rows;
            int n = 0;
            for (int k = 0; k < units.Count; k++)
            {
                int i = units.Order[k];
                AttackProfile a = rows[units.Kind[i]].Attack;
                if (a.AuraRange > 0f)
                {
                    w.AuraPos[n] = units.Pos[i];
                    w.AuraId[n] = units.Id[i];
                    w.AuraRange[n] = a.AuraRange;
                    w.AuraBonus[n] = a.AuraDamageBonus;
                    n++;
                }
            }

            w.AuraCount = n;
        }

        static float AuraMultiplier(BattleWorld w, int id, float pos)
        {
            int n = w.AuraCount;
            if (n == 0)
            {
                return 1f;
            }

            for (int k = 0; k < n; k++)
            {
                if (w.AuraId[k] != id && Math.Abs(w.AuraPos[k] - pos) <= w.AuraRange[k])
                {
                    return 1f + w.AuraBonus[k];
                }
            }

            return 1f;
        }

        static void UnitsAttack(BattleWorld w)
        {
            var units = w.Units;
            var enemies = w.Enemies;
            var rows = w.UnitKinds.Rows;
            float h = w.Battle.FixedStep;
            for (int i = 0; i < units.Count; i++)
            {
                if (!units.Engaged[i])
                {
                    units.Cooldown[i] = Math.Max(0f, units.Cooldown[i] - h);
                    continue;
                }

                units.Cooldown[i] -= h;
                if (units.Cooldown[i] > 0f)
                {
                    continue;
                }

                KindRow row = rows[units.Kind[i]];
                units.Cooldown[i] += row.Interval;
                if (row.Attack.AuraRange > 0f)
                {
                    continue;
                }

                float damage = units.Damage[i] * AuraMultiplier(w, units.Id[i], units.Pos[i]);
                float limit = units.Pos[i] - row.Range;
                int lo = 0;
                int hi = enemies.Count;
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (enemies.Pos[enemies.Order[mid]] >= limit)
                    {
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid;
                    }
                }

                int candidates = Math.Max(1, lo);
                int target = SpreadIndex(units.Id[i], candidates, w.Battle.TargetSpread);
                float targetPos = enemies.Pos[enemies.Order[target]];
                AttackProfile a = row.Attack;
                if (a.SplashRadius > 0f)
                {
                    HitArea(w, enemies, w.EnemyKinds, target, a, damage);
                }
                else
                {
                    int count = Math.Max(1, a.Pierce);
                    for (int k = 0; k < count && target + k < candidates; k++)
                    {
                        Hit(w, enemies, w.EnemyKinds, enemies.Order[target + k], damage, a);
                    }
                }

                if (row.Ranged)
                {
                    w.PushEvent(BattleEventType.Attack, units.Pos[i], targetPos, units.Kind[i], Side.Unit);
                }
            }
        }

        static void EnemiesAttack(BattleWorld w)
        {
            var units = w.Units;
            var enemies = w.Enemies;
            var rows = w.EnemyKinds.Rows;
            float h = w.Battle.FixedStep;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (!enemies.Engaged[i])
                {
                    enemies.Cooldown[i] = Math.Max(0f, enemies.Cooldown[i] - h);
                    continue;
                }

                enemies.Cooldown[i] -= h;
                if (enemies.Cooldown[i] > 0f)
                {
                    continue;
                }

                KindRow row = rows[enemies.Kind[i]];
                enemies.Cooldown[i] += row.Interval;
                float limit = enemies.Pos[i] + row.Range;
                int lo = 0;
                int hi = units.Count;
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (units.Pos[units.Order[mid]] <= limit)
                    {
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid;
                    }
                }

                int candidates = Math.Max(1, lo);
                int target = SpreadIndex(enemies.Id[i], candidates, w.Battle.TargetSpread);
                float targetPos = units.Pos[units.Order[target]];
                AttackProfile a = row.Attack;
                if (a.SplashRadius > 0f)
                {
                    HitArea(w, units, w.UnitKinds, target, a, enemies.Damage[i]);
                }
                else
                {
                    int count = Math.Max(1, a.Pierce);
                    for (int k = 0; k < count && target + k < candidates; k++)
                    {
                        Hit(w, units, w.UnitKinds, units.Order[target + k], enemies.Damage[i], a);
                    }
                }

                if (row.Ranged)
                {
                    w.PushEvent(BattleEventType.Attack, enemies.Pos[i], targetPos, enemies.Kind[i], Side.Enemy);
                }
            }
        }

        static void HitArea(BattleWorld w, BodyStore victims, KindTable victimKinds, int target, AttackProfile a,
            float damage)
        {
            int[] order = victims.Order;
            float[] pos = victims.Pos;
            float center = pos[order[target]];
            int maxTargets = a.MaxTargets > 0 ? a.MaxTargets : 1;
            Hit(w, victims, victimKinds, order[target], damage, a);
            int hits = 1;
            int near = target - 1;
            int far = target + 1;
            while (hits < maxTargets)
            {
                float dNear = near >= 0 ? Math.Abs(pos[order[near]] - center) : float.MaxValue;
                float dFar = far < victims.Count ? Math.Abs(pos[order[far]] - center) : float.MaxValue;
                if (dNear > a.SplashRadius && dFar > a.SplashRadius)
                {
                    break;
                }

                if (dNear <= dFar)
                {
                    Hit(w, victims, victimKinds, order[near], damage, a);
                    near--;
                }
                else
                {
                    Hit(w, victims, victimKinds, order[far], damage, a);
                    far++;
                }

                hits++;
            }
        }

        static void Hit(BattleWorld w, BodyStore victims, KindTable victimKinds, int index, float damage,
            AttackProfile a)
        {
            float armor = victimKinds.Rows[victims.Kind[index]].Armor;
            victims.Pending[index] += Math.Max(w.Battle.MinHit, damage - armor);
            if (a.SlowSeconds > 0f)
            {
                victims.SlowTimer[index] = a.SlowSeconds;
                victims.SlowFactor[index] = a.SlowFactor;
            }

            if (a.PoisonSeconds > 0f)
            {
                victims.PoisonTimer[index] = a.PoisonSeconds;
                victims.PoisonDps[index] = Math.Max(victims.PoisonDps[index], a.PoisonDps);
            }
        }
    }
}
