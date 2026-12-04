namespace MythArmy
{
    public struct KindRow
    {
        public float Rate;
        public float Damage;
        public float Hp;
        public float Speed;
        public float Interval;
        public float Range;
        public float Armor;
        public float Regen;
        public float BaseDamage;
        public int Group;
        public bool Ranged;
        public bool IsBoss;
        public AttackProfile Attack;
    }

    public class KindTable
    {
        public readonly KindRow[] Rows;
        public readonly float[] Accumulator;

        public KindTable(int count)
        {
            Rows = new KindRow[count];
            Accumulator = new float[count];
        }

        public int Count
        {
            get { return Rows.Length; }
        }
    }
}
