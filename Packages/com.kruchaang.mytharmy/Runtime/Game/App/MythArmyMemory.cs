using System;
using System.Runtime.InteropServices;

namespace MythArmy
{
    public static class MythArmyMemory
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int MythArmyHeapBytes();

        public static long HeapBytes
        {
            get { return MythArmyHeapBytes(); }
        }
#else
        public static long HeapBytes
        {
            get { return GC.GetTotalMemory(false); }
        }
#endif
    }
}
