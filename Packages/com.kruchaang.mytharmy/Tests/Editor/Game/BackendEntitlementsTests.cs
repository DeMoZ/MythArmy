using System;
using System.Collections.Generic;
using KruChaang.Games;
using KruChaang.Games.Testing;
using NUnit.Framework;
using UnityEngine;
using SdkHostMode = KruChaang.Games.HostMode;
using SdkPurchaseResult = KruChaang.Games.PurchaseResult;

namespace MythArmy.Game.Tests
{
    public class BackendEntitlementsTests
    {
        readonly List<GameObject> createdObjects = new List<GameObject>();
        MythArmyConfig config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<MythArmyConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < createdObjects.Count; i++)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }

            createdObjects.Clear();
            if (config != null)
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        (PlayerSession Session, FakeHost Host, FakeBackend Backend, SdkHostMode Mode) CreateHosted(
            bool isGuest = false,
            bool linkHostToBackend = true)
        {
            var fakeBackend = new FakeBackend();
            var fakeHost = new FakeHost();
            var token = FakeHost.CreateFakeJwt(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600);
            fakeHost.Launch = FakeHost.BuildLaunchInfo(token, GameEnvironment.Dev, isGuest: isGuest);
            if (linkHostToBackend)
            {
                fakeHost.Backend = fakeBackend;
            }
            else
            {
                fakeBackend.RegisterToken(token);
            }

            var bridge = HostBridge.Create(new HostBridgeOptions
            {
                Transport = fakeHost,
                Fragment = "#host=chang&v=1"
            });
            createdObjects.Add(bridge.gameObject);
            fakeHost.Flush();

            var session = PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                HttpTransport = fakeBackend,
                Delay = new ImmediateDelay()
            }).GetAwaiter().GetResult();

            return (session, fakeHost, fakeBackend, bridge.Mode);
        }

        [Test]
        public void HostedSignedIn_CanPurchase()
        {
            var (session, _, _, mode) = CreateHosted(isGuest: false);
            var entitlements = new BackendEntitlements(session, mode);
            entitlements.LoadAsync().GetAwaiter().GetResult();

            var offer = entitlements.GetUnlock(RunController.ProductId);
            Assert.IsTrue(offer.CanPurchase);
            Assert.IsFalse(offer.NeedsSignIn);
        }

        [Test]
        public void HostedGuest_SignInFirst()
        {
            var (session, fakeHost, fakeBackend, mode) = CreateHosted(isGuest: true);
            var audio = new LocalAudio();
            var services = new SdkGameServices(
                session,
                mode,
                new FakeQuestionPanel(),
                new LocalTexts(),
                audio,
                () => 0f);
            services.LoadAsync().GetAwaiter().GetResult();

            var save = new MythArmySave();
            save.Run.UnitLevels[0] = 50;
            save.Run.UnitLevels[1] = 50;
            services.Save.MarkChanged(save);

            var controller = new RunController(services, config);
            var exit = new GameExit(services.Save, services.Exit);
            controller.FlushThen = exit.FlushThen;

            var offer = services.Entitlements.GetUnlock(RunController.ProductId);
            Assert.IsTrue(offer.CanPurchase);
            Assert.IsTrue(offer.NeedsSignIn);

            controller.RequestUnlock();

            Assert.AreEqual(1, fakeHost.SignInRequests);
            Assert.AreEqual(0, fakeHost.PurchaseRequests.Count);
            Assert.AreEqual(1, services.SaveStore.Revision);
            var remote = session.Backend.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(1, remote.Revision);

            controller.Dispose();
            audio.Dispose();
        }

        [Test]
        public void Standalone_ComingSoon()
        {
            var fakeBackend = new FakeBackend();
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var bridge = HostBridge.Create(new HostBridgeOptions
            {
                Transport = fakeHost,
                Fragment = string.Empty
            });
            createdObjects.Add(bridge.gameObject);

            var session = PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                HttpTransport = fakeBackend,
                StandaloneAuth = new FakeStandaloneAuth(),
                Delay = new ImmediateDelay()
            }).GetAwaiter().GetResult();

            var entitlements = new BackendEntitlements(session, bridge.Mode);
            var offer = entitlements.GetUnlock(RunController.ProductId);
            Assert.IsFalse(offer.CanPurchase);
            Assert.IsFalse(offer.NeedsSignIn);
        }

        [Test]
        public void Navigate_ComingSoon()
        {
            var fakeBackend = new FakeBackend();
            var fakeHost = new FakeHost();
            var token = FakeHost.CreateFakeJwt(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600);
            fakeBackend.RegisterToken(token);

            var bridge = HostBridge.Create(new HostBridgeOptions
            {
                Transport = fakeHost,
                Fragment = $"#host=chang&v=1&token={token}&env=dev"
            });
            createdObjects.Add(bridge.gameObject);

            var session = PlayerSession.CreateAsync(bridge, new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                HttpTransport = fakeBackend,
                Delay = new ImmediateDelay()
            }).GetAwaiter().GetResult();

            Assert.AreEqual(SdkHostMode.Navigate, bridge.Mode);
            var entitlements = new BackendEntitlements(session, bridge.Mode);
            entitlements.LoadAsync().GetAwaiter().GetResult();

            var offer = entitlements.GetUnlock(RunController.ProductId);
            Assert.IsFalse(offer.CanPurchase);
            Assert.IsFalse(offer.NeedsSignIn);
        }

        [Test]
        public void SuccessAndListed_Unlocks()
        {
            var (session, fakeHost, _, mode) = CreateHosted(isGuest: false, linkHostToBackend: true);
            fakeHost.DefaultPurchaseResult = SdkPurchaseResult.Success;
            var entitlements = new BackendEntitlements(session, mode);
            entitlements.LoadAsync().GetAwaiter().GetResult();

            string changedId = null;
            entitlements.Changed += id => changedId = id;

            PurchaseOutcome? callbackOutcome = null;
            var task = entitlements.PurchaseAsync(RunController.ProductId, outcome => callbackOutcome = outcome);
            fakeHost.Flush();
            var result = task.GetAwaiter().GetResult();

            Assert.AreEqual(PurchaseOutcome.Success, result);
            Assert.AreEqual(PurchaseOutcome.Success, callbackOutcome);
            Assert.IsTrue(entitlements.Has(RunController.ProductId));
            Assert.AreEqual(RunController.ProductId, changedId);
        }

        [Test]
        public void SuccessNotListed_Failed()
        {
            var (session, fakeHost, _, mode) = CreateHosted(isGuest: false, linkHostToBackend: false);
            fakeHost.DefaultPurchaseResult = SdkPurchaseResult.Success;
            var entitlements = new BackendEntitlements(session, mode);
            entitlements.LoadAsync().GetAwaiter().GetResult();

            var changed = 0;
            entitlements.Changed += _ => changed++;

            var task = entitlements.PurchaseAsync(RunController.ProductId);
            fakeHost.Flush();
            var result = task.GetAwaiter().GetResult();

            Assert.AreEqual(PurchaseOutcome.Failed, result);
            Assert.IsFalse(entitlements.Has(RunController.ProductId));
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void OwnedAtStart_NoCap()
        {
            var (session, _, fakeBackend, mode) = CreateHosted(isGuest: false);
            fakeBackend.Grant(RunController.ProductId);

            var audio = new LocalAudio();
            var services = new SdkGameServices(
                session,
                mode,
                new FakeQuestionPanel(),
                new LocalTexts(),
                audio,
                () => 0f);
            services.LoadAsync().GetAwaiter().GetResult();

            Assert.IsTrue(services.Entitlements.Has(RunController.ProductId));
            var save = new MythArmySave();
            save.Run.UnitLevels[0] = 50;
            save.Run.UnitLevels[1] = 50;
            services.Save.MarkChanged(save);
            var controller = new RunController(services, config);
            Assert.IsFalse(controller.IsCapped);

            controller.Dispose();
            audio.Dispose();
        }
    }
}
