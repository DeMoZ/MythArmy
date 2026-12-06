using System;

namespace MythArmy
{
    public interface ISaveStore
    {
        MythArmySave Load();
        void MarkChanged(MythArmySave save);
        void Flush();
        event Action<MythArmySave> Reloaded;
    }
}
