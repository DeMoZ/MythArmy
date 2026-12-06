using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class AppBootstrapTests
    {
        [Test]
        public void Standalone_PaywallIsComingSoon()
        {
            var config = ScriptableObject.CreateInstance<MythArmyConfig>();
            var services = AppBootstrap.CreateServices("https://mytharmy.kruchaang.win/", null, "English");
            var save = new MythArmySave();
            save.Run.UnitLevels[0] = 50;
            save.Run.UnitLevels[1] = 50;
            services.Save.MarkChanged(save);
            var controller = new RunController(services, config);
            Assert.AreEqual(UnlockMode.ComingSoon, controller.GetPaywall().Mode);
            controller.RequestUnlock();
            Assert.IsFalse(services.Entitlements.Has(RunController.ProductId));
            Assert.IsTrue(controller.IsCapped);
            controller.Dispose();
            Object.DestroyImmediate(config);
        }

        [Test]
        public void FillCaps_OnlyOnDev()
        {
            Assert.IsFalse(AppBootstrap.CreateServices("https://mytharmy.kruchaang.win/?fillcaps", null, "English").FillCaps);
            Assert.IsTrue(AppBootstrap.CreateServices("https://dev-mytharmy.kruchaang.win/?fillcaps", null, "English").FillCaps);
            Assert.IsTrue(AppBootstrap.CreateServices("http://localhost:8000/#fillcaps", null, "English").FillCaps);
            Assert.IsFalse(AppBootstrap.CreateServices("https://dev-mytharmy.kruchaang.win/", null, "English").FillCaps);
        }
    }
}
