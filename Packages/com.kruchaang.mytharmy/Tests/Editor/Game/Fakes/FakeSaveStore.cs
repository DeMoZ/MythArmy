using System;

namespace MythArmy.Game.Tests
{
    public class FakeSaveStore : ISaveStore
    {
        string json = string.Empty;

        public int FlushCount { get; private set; }
        public bool IsFlushing { get; set; }

        public event Action<MythArmySave> Reloaded;

        public MythArmySave Load()
        {
            return MythArmySave.FromJson(json);
        }

        public void MarkChanged(MythArmySave save)
        {
            json = save.ToJson();
        }

        public void Flush()
        {
            FlushCount++;
        }

        public void Preload(MythArmySave save)
        {
            json = save.ToJson();
        }

        public void RaiseReloaded(MythArmySave save)
        {
            json = save.ToJson();
            Reloaded?.Invoke(Load());
        }
    }
}
