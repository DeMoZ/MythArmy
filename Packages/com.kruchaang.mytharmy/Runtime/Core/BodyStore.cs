using System;

namespace MythArmy
{
    public class IdCounter
    {
        int last;

        public int Last
        {
            get { return last; }
        }

        public int Next()
        {
            return ++last;
        }
    }

    public class BodyStore
    {
        public readonly int Capacity;
        public readonly int[] Id;
        public readonly int[] Kind;
        public readonly float[] Pos;
        public readonly float[] Hp;
        public readonly float[] MaxHp;
        public readonly float[] Damage;
        public readonly float[] Cooldown;
        public readonly float[] Pending;
        public readonly float[] SlowTimer;
        public readonly float[] SlowFactor;
        public readonly float[] PoisonTimer;
        public readonly float[] PoisonDps;
        public readonly bool[] Engaged;
        public readonly int[] Order;
        public readonly int[] KindCount;
        readonly IdCounter ids;

        public int Count { get; private set; }

        public BodyStore(int capacity, int kindCount, IdCounter ids)
        {
            Capacity = capacity;
            this.ids = ids;
            Id = new int[capacity];
            Kind = new int[capacity];
            Pos = new float[capacity];
            Hp = new float[capacity];
            MaxHp = new float[capacity];
            Damage = new float[capacity];
            Cooldown = new float[capacity];
            Pending = new float[capacity];
            SlowTimer = new float[capacity];
            SlowFactor = new float[capacity];
            PoisonTimer = new float[capacity];
            PoisonDps = new float[capacity];
            Engaged = new bool[capacity];
            Order = new int[capacity];
            KindCount = new int[kindCount];
        }

        public int Add(int kind, float pos, float hp, float damage)
        {
            if (Count >= Capacity)
            {
                return -1;
            }

            int i = Count;
            Id[i] = ids.Next();
            Kind[i] = kind;
            Pos[i] = pos;
            Hp[i] = hp;
            MaxHp[i] = hp;
            Damage[i] = damage;
            Cooldown[i] = 0f;
            Pending[i] = 0f;
            SlowTimer[i] = 0f;
            SlowFactor[i] = 0f;
            PoisonTimer[i] = 0f;
            PoisonDps[i] = 0f;
            Engaged[i] = false;
            Order[i] = i;
            KindCount[kind]++;
            Count++;
            return i;
        }

        public void Remove(int index)
        {
            int last = Count - 1;
            int slot = -1;
            int lastSlot = -1;
            for (int k = 0; k < Count; k++)
            {
                int v = Order[k];
                if (v == index)
                {
                    slot = k;
                }

                if (v == last)
                {
                    lastSlot = k;
                }
            }

            KindCount[Kind[index]]--;
            if (index != last)
            {
                Order[lastSlot] = index;
                Id[index] = Id[last];
                Kind[index] = Kind[last];
                Pos[index] = Pos[last];
                Hp[index] = Hp[last];
                MaxHp[index] = MaxHp[last];
                Damage[index] = Damage[last];
                Cooldown[index] = Cooldown[last];
                Pending[index] = Pending[last];
                SlowTimer[index] = SlowTimer[last];
                SlowFactor[index] = SlowFactor[last];
                PoisonTimer[index] = PoisonTimer[last];
                PoisonDps[index] = PoisonDps[last];
                Engaged[index] = Engaged[last];
            }

            Array.Copy(Order, slot + 1, Order, slot, last - slot);
            Count = last;
        }

        public int IndexOfId(int id)
        {
            for (int i = 0; i < Count; i++)
            {
                if (Id[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
