using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class LocalSaveTests
    {
        string savedSave;
        string savedAside;

        [SetUp]
        public void SetUp()
        {
            savedSave = PlayerPrefs.GetString(LocalSave.Key, null);
            savedAside = PlayerPrefs.GetString(LocalSave.UnreadableKey, null);
            PlayerPrefs.DeleteKey(LocalSave.Key);
            PlayerPrefs.DeleteKey(LocalSave.UnreadableKey);
        }

        [TearDown]
        public void TearDown()
        {
            Restore(LocalSave.Key, savedSave);
            Restore(LocalSave.UnreadableKey, savedAside);
        }

        static void Restore(string key, string value)
        {
            if (value == null)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetString(key, value);
            }
        }

        [Test]
        public void UnreadableSave_IsKeptAside()
        {
            const string newer = "{\"Version\":2,\"Run\":{\"Wave\":9}}";
            PlayerPrefs.SetString(LocalSave.Key, newer);
            var save = new LocalSave();
            Assert.AreEqual(1, save.Load().Run.Wave);
            save.MarkChanged(new MythArmySave());
            save.Flush();
            Assert.AreEqual(newer, PlayerPrefs.GetString(LocalSave.UnreadableKey));
            Assert.AreNotEqual(newer, PlayerPrefs.GetString(LocalSave.Key));
        }

        [Test]
        public void ReadableSave_IsNotKeptAside()
        {
            var original = new MythArmySave();
            original.Run.Wave = 4;
            PlayerPrefs.SetString(LocalSave.Key, original.ToJson());
            var save = new LocalSave();
            Assert.AreEqual(4, save.Load().Run.Wave);
            Assert.IsFalse(PlayerPrefs.HasKey(LocalSave.UnreadableKey));
        }
    }
}
