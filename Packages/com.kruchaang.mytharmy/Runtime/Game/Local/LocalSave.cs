using System;
using UnityEngine;

namespace MythArmy
{
    public class LocalSave : ISaveStore
    {
        public const string Key = "MythArmy.LocalSave";
        public const string UnreadableKey = "MythArmy.LocalSave.Unreadable";

        string json;

        public LocalSave()
        {
            json = Read();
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
            json = Read();
            Reloaded?.Invoke(Load());
        }

        static string Read()
        {
            var stored = PlayerPrefs.GetString(Key, string.Empty);
            if (stored.Length > 0 && !MythArmySave.TryParse(stored, out _))
            {
                PlayerPrefs.SetString(UnreadableKey, stored);
                PlayerPrefs.Save();
            }

            return stored;
        }

        public void Clear()
        {
            json = string.Empty;
            PlayerPrefs.DeleteKey(Key);
        }
    }
}
