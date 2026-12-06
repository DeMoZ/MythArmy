using System;

namespace MythArmy
{
    public interface ISaveStore
    {
        MythArmySave Load();
        void MarkChanged(MythArmySave save);
        bool IsFlushing { get; }
        void Flush();
        event Action<MythArmySave> Reloaded;
    }
}
