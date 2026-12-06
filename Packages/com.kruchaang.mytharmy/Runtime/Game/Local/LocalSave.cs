using System;
using UnityEngine;

namespace MythArmy
{
    public class LocalSave : ISaveStore
    {
        public const string Key = "MythArmy.LocalSave";

        string json;

        public LocalSave()
        {
            json = PlayerPrefs.GetString(Key, string.Empty);
        }

        public int FlushCount { get; private set; }
        public bool IsFlushing => false;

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
            if (json.Length > 0)
            {
                PlayerPrefs.SetString(Key, json);
                PlayerPrefs.Save();
            }
        }

        public void Reload()
        {
            json = PlayerPrefs.GetString(Key, string.Empty);
            Reloaded?.Invoke(Load());
        }

        public void Clear()
        {
            json = string.Empty;
            PlayerPrefs.DeleteKey(Key);
        }
    }
}
