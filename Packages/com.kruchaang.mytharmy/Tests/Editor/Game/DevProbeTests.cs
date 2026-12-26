using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using KruChaang.Games.Testing;
using Newtonsoft.Json;
using NUnit.Framework;
using SdkProgressLog = KruChaang.Games.ProgressLog;

namespace MythArmy.Game.Tests
{
    public class DevProbeTests
    {
        const string LaunchToken = "secret-launch-token-123";
        const string RefreshedToken = "secret-refreshed-token-456";

        class RecordingHttp : IHttpTransport
        {
            readonly IHttpTransport inner;
            public int RequestCount { get; private set; }

            public RecordingHttp(IHttpTransport inner)
            {
                this.inner = inner;
            }

            public Task<HttpResponse> SendAsync(HttpRequest request)
            {
                RequestCount++;
                return inner.SendAsync(request);
            }
        }

        SdkHostLink activeLink;

        [TearDown]
        public void TearDown()
        {
            activeLink?.Dispose();
            activeLink = null;
        }

        (SdkHostLink Link, FakeHost Host, FakeBackend Backend, RecordingHttp Http) StartHosted(string env)
        {
            var gameEnv = env == "dev" ? GameEnvironment.Dev : GameEnvironment.Production;
            var fakeBackend = new FakeBackend(LaunchToken, playerId: "player-abc", env: env);
            var fakeHost = new FakeHost
            {
                Origin = env == "dev" ? "https://dev.kruchaang.win" : "https://kruchaang.win",
                Hostname = env == "dev" ? "dev-mytharmy.kruchaang.win" : "mytharmy.kruchaang.win",
                Launch = FakeHost.BuildLaunchInfo(LaunchToken, gameEnv, false, "en", "Thai"),
                NextToken = RefreshedToken,
                Backend = fakeBackend
            };
            var http = new RecordingHttp(fakeBackend);
            activeLink = new SdkHostLink(
                $"https://{fakeHost.Hostname}/#host=chang&v=1",
                0f,
                transport: fakeHost);
            fakeHost.Flush();
            return (activeLink, fakeHost, fakeBackend, http);
        }

        [Test]
        public void Probe_FillsLabelFields()
        {
            var (link, fakeHost, fakeBackend, http) = StartHosted("dev");
            var seedClient = new BackendClient(link.Bridge.Launch.ApiUrl, fakeBackend, new HostTokenSource(link.Bridge.Protocol), delay: new ImmediateDelay());
            seedClient.PostChangedLogsAsync("Thai", new[]
            {
                new SdkProgressLog { Key = "w1", Mark = 2, SuccessSequence = 2, UtcTime = "2026-12-19T00:00:00.000Z" },
                new SdkProgressLog { Key = "w2", Mark = 3, SuccessSequence = 3, UtcTime = "2026-12-19T00:00:00.000Z" }
            }, null).GetAwaiter().GetResult();

            var probe = new DevProbe();
            var task = probe.RunAsync(link.Mode, link.Launch.Value, link.Bridge.Protocol, link.Bridge.Launch.ApiUrl, http, new ImmediateDelay());
            fakeHost.Flush();
            task.GetAwaiter().GetResult();

            Assert.IsTrue(probe.IsActive);
            var label = probe.FormatLabel(64.5f);
            Assert.IsTrue(label.Contains("player player-abc"), label);
            Assert.IsTrue(label.Contains("env dev"), label);
            Assert.IsTrue(label.Contains("words 2"), label);
            Assert.IsTrue(label.Contains("refresh ok"), label);
            Assert.IsTrue(label.Contains("heap 64.5 MB"), label);
            Assert.IsFalse(label.Contains(LaunchToken), label);
            Assert.IsFalse(label.Contains(RefreshedToken), label);
        }

        [Test]
        public void Probe_BackendError_ShowsError()
        {
            var (link, fakeHost, fakeBackend, http) = StartHosted("dev");
            fakeBackend.FailNext(403);
            fakeBackend.FailNext(403);

            var probe = new DevProbe();
            var task = probe.RunAsync(link.Mode, link.Launch.Value, link.Bridge.Protocol, link.Bridge.Launch.ApiUrl, http, new ImmediateDelay());
            fakeHost.Flush();
            task.GetAwaiter().GetResult();

            Assert.IsTrue(probe.IsActive);
            var label = probe.FormatLabel(64.0f);
            Assert.IsTrue(label.Contains("player err 403"), label);
            Assert.IsTrue(label.Contains("words err 403"), label);
            Assert.IsTrue(label.Contains("refresh ok"), label);
            Assert.IsFalse(label.Contains(LaunchToken), label);
            Assert.IsFalse(label.Contains(RefreshedToken), label);
        }

        [Test]
        public void Production_NoProbe()
        {
            var (link, fakeHost, _, http) = StartHosted("production");
            fakeHost.ReceivedTypes.Clear();

            var probe = new DevProbe();
            probe.RunAsync(link.Mode, link.Launch.Value, link.Bridge.Protocol, link.Bridge.Launch.ApiUrl, http, new ImmediateDelay())
                .GetAwaiter().GetResult();

            Assert.IsFalse(probe.IsActive);
            Assert.AreEqual(string.Empty, probe.FormatLabel(64.0f));
            Assert.AreEqual(0, http.RequestCount);
            Assert.AreEqual(0, fakeHost.ReceivedTypes.Count);
        }
    }
}
