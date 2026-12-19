using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class AppFlowTests
    {
        class FakeLink : IHostLink
        {
            readonly float startTime;

            public FakeLink()
            {
            }

            public FakeLink(bool hostedMarker, float now)
            {
                startTime = now;
                Mode = hostedMarker ? HostMode.Unknown : HostMode.Standalone;
            }

            public HostMode Mode { get; set; }

#pragma warning disable CS0067
            public event Action<HostLaunch> Started;
            public event Action Paused;
            public event Action Resumed;
            public event Action BackRequested;
#pragma warning restore CS0067

            public void Tick(float now)
            {
                if (Mode == HostMode.Unknown && now - startTime >= 5f)
                {
                    Mode = HostMode.NoHost;
                }
            }

            public void Exit(string reason)
            {
            }

            public void Launch()
            {
                Mode = HostMode.Hosted;
                Started?.Invoke(new HostLaunch { Env = "dev", UiLang = "ru" });
            }
        }

        static AppFlow Flow(string url, float now, out List<AppState> states)
        {
            var list = new List<AppState>();
            var flow = new AppFlow(new FakeLink(url.Contains("#host=chang&v=1"), now), AppFlow.IsDev(url));
            flow.Changed += list.Add;
            states = list;
            return flow;
        }

        [Test]
        public void Hosted_SkipsLogin()
        {
            var link = new FakeLink { Mode = HostMode.Unknown };
            var flow = new AppFlow(link, false);
            var states = new List<AppState>();
            flow.Changed += states.Add;
            flow.Tick(0f);
            link.Launch();
            flow.Tick(1f);
            Assert.AreEqual(new[] { AppState.WaitingForHost, AppState.Loading }, states.ToArray());
            Assert.IsFalse(flow.PreviewAvailable);
        }

        [Test]
        public void NoLaunch_NoHostAfterWait()
        {
            var flow = Flow("https://dev-mytharmy.kruchaang.win/#host=chang&v=1", 10f, out var states);
            Assert.AreEqual(AppState.Splash, flow.State);
            flow.Tick(10.1f);
            Assert.AreEqual(AppState.WaitingForHost, flow.State);
            flow.Tick(14.9f);
            Assert.AreEqual(AppState.WaitingForHost, flow.State);
            flow.Tick(15f);
            Assert.AreEqual(AppState.NoHost, flow.State);
            Assert.AreEqual(new[] { AppState.WaitingForHost, AppState.NoHost }, states.ToArray());
        }

        [Test]
        public void Standalone_ShowsLogin()
        {
            var flow = Flow("https://mytharmy.kruchaang.win/", 0f, out var states);
            flow.Tick(0f);
            Assert.AreEqual(AppState.Login, flow.State);
            Assert.AreEqual(new[] { AppState.Login }, states.ToArray());
        }

        [Test]
        public void PreviewOnlyOnDev()
        {
            var dev = Flow("https://dev-mytharmy.kruchaang.win/", 0f, out _);
            dev.Tick(0f);
            Assert.IsTrue(dev.PreviewAvailable);
            Assert.IsTrue(dev.StartPreview());
            Assert.AreEqual(AppState.Loading, dev.State);
            var local = Flow("http://localhost:8000/#host=chang&v=1", 0f, out _);
            local.Tick(0f);
            Assert.IsFalse(local.PreviewAvailable);
            local.Tick(5f);
            Assert.IsTrue(local.PreviewAvailable);
            var production = Flow("https://mytharmy.kruchaang.win/", 0f, out _);
            production.Tick(0f);
            Assert.IsFalse(production.PreviewAvailable);
            Assert.IsFalse(production.StartPreview());
            Assert.AreEqual(AppState.Login, production.State);
        }

        [Test]
        public void ProductionHost_NoPreview()
        {
            var flow = Flow("https://mytharmy.kruchaang.win/#host=chang&v=1", 0f, out _);
            flow.Tick(5f);
            Assert.AreEqual(AppState.NoHost, flow.State);
            Assert.IsFalse(flow.PreviewAvailable);
            Assert.IsFalse(flow.StartPreview());
        }

        [Test]
        public void LoadFailure_ShowsRetry()
        {
            var flow = Flow("http://127.0.0.1:8000/", 0f, out _);
            flow.Tick(0f);
            flow.StartPreview();
            flow.LoadFinished(false);
            Assert.AreEqual(AppState.LoadFailed, flow.State);
        }

        [Test]
        public void Retry_LoadsAgain()
        {
            var flow = Flow("http://localhost/", 0f, out var states);
            flow.Tick(0f);
            flow.StartPreview();
            flow.LoadFinished(false);
            flow.Retry();
            Assert.AreEqual(AppState.Loading, flow.State);
            flow.LoadFinished(true);
            Assert.AreEqual(AppState.Run, flow.State);
            Assert.AreEqual(new[] { AppState.Login, AppState.Loading, AppState.LoadFailed, AppState.Loading, AppState.Run },
                states.ToArray());
        }

        [Test]
        public void IsDev_FollowsTheHostname()
        {
            Assert.IsTrue(AppFlow.IsDev("https://dev-mytharmy.kruchaang.win/x"));
            Assert.IsTrue(AppFlow.IsDev("http://localhost:8000/"));
            Assert.IsTrue(AppFlow.IsDev("http://127.0.0.1:8000/#a"));
            Assert.IsFalse(AppFlow.IsDev("https://mytharmy.kruchaang.win/"));
            Assert.IsFalse(AppFlow.IsDev("https://evil.com/dev-x"));
            Assert.IsFalse(AppFlow.IsDev(null));
        }
    }
}
