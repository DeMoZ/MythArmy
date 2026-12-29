using System;
using System.Collections.Generic;
using KruChaang.Games;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class SdkHostLinkTests
    {
        const string DevPage = "https://dev-mytharmy.kruchaang.win/";
        const string DevHostOrigin = "https://dev.kruchaang.win";

        class FakeTransport : IHostTransport
        {
            public HostChannel Channel { get; set; } = HostChannel.Window;
            public string Hostname { get; set; } = "dev-mytharmy.kruchaang.win";
            public List<(string Json, string TargetOrigin)> Sent { get; } = new List<(string, string)>();
            public string NavigatedUrl { get; private set; }

            public event Action<InboundMessage> Received;

            public void Send(string json, string targetOrigin)
            {
                Sent.Add((json, targetOrigin));
            }

            public void Navigate(string url)
            {
                NavigatedUrl = url;
            }

            public void Deliver(string type, JObject payload, string origin = DevHostOrigin, bool fromParent = true)
            {
                var json = ProtocolCodec.Serialize(type, null, payload);
                Received?.Invoke(new InboundMessage(json, origin, fromParent, Channel));
            }
        }

        SdkHostLink activeLink;

        [TearDown]
        public void TearDown()
        {
            activeLink?.Dispose();
            activeLink = null;
        }

        SdkHostLink Create(
            FakeTransport transport,
            string url = DevPage + "#host=chang&v=1",
            float now = 100f,
            IGameAudio audio = null,
            Action<string> setLanguage = null,
            string fragment = null)
        {
            activeLink = new SdkHostLink(url, now, audio, setLanguage, transport, fragment);
            return activeLink;
        }

        static JObject LaunchPayload(
            string env = "dev",
            string uiLang = "ru",
            string learnLang = "Thai",
            bool muted = false,
            bool isGuest = false)
        {
            var payload = new JObject
            {
                ["token"] = "fake-token",
                ["env"] = env,
                ["apiUrl"] = "https://dev-api.kruchaang.win",
                ["contentUrl"] = "https://content.kruchaang.win/dev/",
                ["muted"] = muted,
                ["isGuest"] = isGuest
            };
            if (uiLang != null)
            {
                payload["uiLang"] = uiLang;
            }

            if (learnLang != null)
            {
                payload["learnLang"] = learnLang;
            }

            return payload;
        }

        [Test]
        public void Launch_ReportsHosted()
        {
            var transport = new FakeTransport();
            var link = Create(transport);
            Assert.AreEqual(HostMode.Unknown, link.Mode);

            HostLaunch? received = null;
            link.Started += launch => received = launch;
            transport.Deliver(MessageTypes.Launch, LaunchPayload(env: "dev", uiLang: "ru", learnLang: "Thai", muted: true, isGuest: true));

            Assert.AreEqual(HostMode.Hosted, link.Mode);
            Assert.IsTrue(received.HasValue);
            Assert.AreEqual("dev", received.Value.Env);
            Assert.AreEqual("Russian", received.Value.UiLang);
            Assert.AreEqual("Thai", received.Value.LearnLang);
            Assert.IsTrue(received.Value.Muted);
            Assert.IsTrue(received.Value.IsGuest);
        }

        [Test]
        public void Launch_SetsLanguageAndMuted()
        {
            var transport = new FakeTransport();
            var audio = new LocalAudio();
            string language = null;
            var link = Create(transport, audio: audio, setLanguage: value => language = value);

            transport.Deliver(MessageTypes.Launch, LaunchPayload(uiLang: "ru", learnLang: null, muted: true));

            Assert.AreEqual("Russian", language);
            Assert.IsTrue(audio.Muted);
            Assert.IsTrue(link.Launch.HasValue);
            Assert.AreEqual("Thai", link.Launch.Value.LearnLang);
            audio.Dispose();
        }

        [Test]
        public void NoLaunch_NoHostAfter5s()
        {
            var transport = new FakeTransport();
            var link = Create(transport, now: 100f);
            Assert.AreEqual(HostMode.Unknown, link.Mode);

            link.Tick(104.9f);
            Assert.AreEqual(HostMode.Unknown, link.Mode);

            link.Tick(105f);
            Assert.AreEqual(HostMode.NoHost, link.Mode);
        }

        [Test]
        public void ForeignOrigin_Ignored()
        {
            var transport = new FakeTransport { Hostname = "dev-mytharmy.kruchaang.win" };
            var link = Create(transport);
            var started = 0;
            link.Started += _ => started++;

            transport.Deliver(MessageTypes.Launch, LaunchPayload(), origin: "https://evil.example");
            transport.Deliver(MessageTypes.Launch, LaunchPayload(), origin: SdkHostLink.LocalHostOrigin);

            Assert.AreEqual(HostMode.Unknown, link.Mode);
            Assert.AreEqual(0, started);
        }

        [Test]
        public void Localhost_AllowsLocalHostOrigin()
        {
            var transport = new FakeTransport { Hostname = "localhost" };
            var link = Create(transport, url: "http://localhost:8000/#host=chang&v=1");

            transport.Deliver(MessageTypes.Launch, LaunchPayload(), origin: SdkHostLink.LocalHostOrigin);

            Assert.AreEqual(HostMode.Hosted, link.Mode);
        }

        [Test]
        public void NoMarker_StandaloneAtOnce()
        {
            var transport = new FakeTransport();
            var link = Create(transport, url: DevPage);
            Assert.AreEqual(HostMode.Standalone, link.Mode);
        }

        [Test]
        public void Pause_Resume_Back_Forwarded()
        {
            var transport = new FakeTransport();
            var link = Create(transport);
            var paused = 0;
            var resumed = 0;
            var back = 0;
            link.Paused += () => paused++;
            link.Resumed += () => resumed++;
            link.BackRequested += () => back++;

            transport.Deliver(MessageTypes.Launch, LaunchPayload());
            transport.Deliver(MessageTypes.Pause, new JObject());
            transport.Deliver(MessageTypes.Resume, new JObject());
            transport.Deliver(MessageTypes.Back, new JObject());

            Assert.AreEqual(1, paused);
            Assert.AreEqual(1, resumed);
            Assert.AreEqual(1, back);
        }

        [Test]
        public void Navigate_WithoutUiLang_DoesNotOverwriteLanguage()
        {
            var transport = new FakeTransport();
            var languageCalls = 0;
            var link = Create(
                transport,
                url: $"{DevPage}#host=chang&v=1&token=fake-token&env=dev",
                setLanguage: _ => languageCalls++);

            Assert.AreEqual(HostMode.Navigate, link.Mode);
            Assert.AreEqual(0, languageCalls);
        }

        [Test]
        public void Exit_SendsExit()
        {
            var transport = new FakeTransport();
            var link = Create(transport);
            transport.Deliver(MessageTypes.Launch, LaunchPayload());
            transport.Sent.Clear();

            link.Exit("player");

            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual(DevHostOrigin, transport.Sent[0].TargetOrigin);
            var envelope = ProtocolCodec.Parse(transport.Sent[0].Json);
            Assert.IsNotNull(envelope);
            Assert.AreEqual(MessageTypes.Exit, envelope.Type);
            Assert.AreEqual("player", (string)envelope.Payload["reason"]);
        }
    }
}
