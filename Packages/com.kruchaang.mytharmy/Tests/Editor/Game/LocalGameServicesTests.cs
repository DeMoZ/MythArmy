using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class LocalGameServicesTests
    {
        [Test]
        public void Language_ReachesPlayerAndTexts()
        {
            var table = KruChaang.Games.LocalizationTable.Parse("Key,English,Russian,German\nk,One,Odin,Eins\n");
            var services = new LocalGameServices(table, "Russian");
            Assert.AreEqual("Russian", services.Player.UiLanguage);
            Assert.AreEqual("Odin", services.Texts.Get("k", "x"));
            var changed = 0;
            services.Texts.Changed += () => changed++;
            services.SetLanguage("German");
            Assert.AreEqual("German", services.Player.UiLanguage);
            Assert.AreEqual("Eins", services.Texts.Get("k", "x"));
            Assert.AreEqual(1, changed);
        }
    }
}
