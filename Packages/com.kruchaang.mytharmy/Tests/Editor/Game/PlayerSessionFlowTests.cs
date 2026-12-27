using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using KruChaang.Games.Testing;
using NUnit.Framework;
using SdkHostMode = KruChaang.Games.HostMode;

namespace MythArmy.Game.Tests
{
    public class PlayerSessionFlowTests
    {
        const string GoogleClientId = "test-google-client-id";

        class RecordingHttp : IHttpTransport
        {
            readonly IHttpTransport inner;
            public List<string> AuthHeaders { get; } = new List<string>();

            public RecordingHttp(IHttpTransport inner)
            {
                this.inner = inner;
            }

            public Task<HttpResponse> SendAsync(HttpRequest request)
            {
                if (request.Headers != null && request.Headers.TryGetValue("Authorization", out var auth))
                {
                    AuthHeaders.Add(auth);
                }

                return inner.SendAsync(request);
            }
        }

        SdkHostLink activeLink;
        AppSessionController activeController;
        LocalAudio audio;
        float now;
        long unixNow;
        int launchCount;
        int teardownCount;
        int storeCount;
        IGameServices lastLaunched;
        MythArmySave currentRunSave;

        [SetUp]
        public void SetUp()
        {
            audio = new LocalAudio();
            now = 0f;
            unixNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            launchCount = 0;
            teardownCount = 0;
            storeCount = 0;
            lastLaunched = null;
            currentRunSave = null;
        }

        [TearDown]
        public void TearDown()
        {
            activeController?.Dispose();
            activeController = null;
            activeLink?.Dispose();
            activeLink = null;
            audio?.Dispose();
            audio = null;
        }

        AppSessionController CreateController(
            string url,
            FakeHost fakeHost,
            IHttpTransport http,
            FakeStandaloneAuth standaloneAuth = null,
            FakeGoogleIdTokenSource googleSource = null,
            bool isDev = false)
        {
            activeLink = new SdkHostLink(url, now, audio, transport: fakeHost);
            var options = new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                GoogleWebClientId = GoogleClientId,
                EditorEnvironment = isDev ? GameEnvironment.Dev : GameEnvironment.Production,
                HttpTransport = http,
                StandaloneAuth = standaloneAuth ?? new FakeStandaloneAuth(),
                GoogleIdTokenSource = googleSource ?? new FakeGoogleIdTokenSource(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => unixNow
            };
            var texts = new LocalTexts();
            activeController = new AppSessionController(
                activeLink,
                isDev,
                options,
                (session, mode) => new SdkGameServices(
                    session,
                    mode,
                    new FakeQuestionPanel(),
                    texts,
                    audio,
                    () => now,
                    reason => activeLink.Exit(reason)),
                () => new LocalGameServices(),
                () => now,
                services =>
                {
                    launchCount++;
                    lastLaunched = services;
                    currentRunSave = services.Save.Load();
                },
                () => teardownCount++,
                () =>
                {
                    storeCount++;
                    if (lastLaunched != null && currentRunSave != null)
                    {
                        lastLaunched.Save.MarkChanged(currentRunSave);
                    }
                });
            return activeController;
        }

        [Test]
        public void Hosted_UsesHostToken()
        {
            var token = FakeHost.CreateFakeJwt(unixNow + 3600, "hosted-player");
            var fakeBackend = new FakeBackend(token, playerId: "hosted-player", env: "production");
            var http = new RecordingHttp(fakeBackend);
            var fakeHost = new FakeHost
            {
                Origin = "https://kruchaang.win",
                Hostname = "mytharmy.kruchaang.win",
                Launch = FakeHost.BuildLaunchInfo(token, GameEnvironment.Production, false, "en", "Thai"),
                Backend = fakeBackend
            };
            var states = new List<AppState>();
            var controller = CreateController("https://mytharmy.kruchaang.win/#host=chang&v=1", fakeHost, http);
            controller.StateChanged += states.Add;

            controller.Start(now);
            Assert.AreEqual(AppState.WaitingForHost, controller.State);

            fakeHost.Flush();
            controller.Tick(0.1f);
            controller.PendingWork.GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Run, controller.State);
            Assert.IsFalse(states.Contains(AppState.Login));
            Assert.AreEqual(1, launchCount);
            Assert.IsTrue(lastLaunched.IsHosted);
            Assert.IsFalse(lastLaunched.HasStandaloneAccount);
            Assert.IsTrue(http.AuthHeaders.Contains($"Bearer {token}"));
        }

        [Test]
        public void Hosted401Twice_FallsBackToLogin()
        {
            var badToken = FakeHost.CreateFakeJwt(unixNow + 3600, "hosted-player");
            var fakeBackend = new FakeBackend();
            var fakeHost = new FakeHost
            {
                Origin = "https://kruchaang.win",
                Hostname = "mytharmy.kruchaang.win",
                Launch = FakeHost.BuildLaunchInfo(badToken, GameEnvironment.Production, false, "en", "Thai"),
                NextToken = badToken
            };
            var controller = CreateController("https://mytharmy.kruchaang.win/#host=chang&v=1", fakeHost, fakeBackend);

            controller.Start(now);
            fakeHost.Flush();
            controller.Tick(0.1f);
            fakeHost.Flush();
            controller.PendingWork.GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Login, controller.State);
            Assert.AreEqual(SessionState.NeedsSignIn, controller.Session.State);
            Assert.AreEqual(0, launchCount);
        }

        [Test]
        public void SavedSession_SkipsLogin()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("cached-tok", playerId: "cached-player", env: "production");
            var auth = new FakeStandaloneAuth
            {
                SessionTokenExists = true,
                CachedPlayerId = "cached-player",
                CachedIsGuest = false,
                NextAccessToken = "cached-tok"
            };
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var states = new List<AppState>();
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, fakeBackend, standaloneAuth: auth);
            controller.StateChanged += states.Add;

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Run, controller.State);
            Assert.IsFalse(states.Contains(AppState.Login));
            Assert.AreEqual(1, launchCount);
            Assert.IsFalse(lastLaunched.IsHosted);
            Assert.IsTrue(lastLaunched.HasStandaloneAccount);
        }

        [Test]
        public void NavigateTokenExpiring_FlushesAndReturns()
        {
            var exp = unixNow + 600;
            var token = FakeHost.CreateFakeJwt(exp, "nav-player");
            var fakeBackend = new FakeBackend(token, playerId: "nav-player", env: "production");
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var url = $"https://mytharmy.kruchaang.win/#host=chang&v=1&token={token}&env=production&return=https%3A%2F%2Fkruchaang.win%2F";
            var controller = CreateController(url, fakeHost, fakeBackend);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Run, controller.State);
            Assert.AreEqual(SdkHostMode.Navigate, activeLink.Bridge.Mode);

            currentRunSave.Run.Wave = 6;
            unixNow = exp - 120;
            now = 20f;
            controller.Tick(now);
            controller.PendingWork.GetAwaiter().GetResult();

            Assert.AreEqual(1, storeCount);
            Assert.AreEqual(1, fakeHost.Navigations.Count);
            Assert.AreEqual("https://kruchaang.win/#game=mytharmy", fakeHost.Navigations[0]);
            var saved = controller.Session.Backend.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(1, saved.Revision);
            Assert.AreEqual(6, MythArmySave.FromJson(saved.DataJson).Run.Wave);
        }

        [Test]
        public void Guest_SignsInAsGuest()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            var auth = new FakeStandaloneAuth { NextAccessToken = "guest-tok" };
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, fakeBackend, standaloneAuth: auth);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Login, controller.State);

            controller.SignInAsGuestAsync().GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Run, controller.State);
            Assert.IsTrue(controller.Session.IsGuest);
            Assert.AreEqual(1, launchCount);
            Assert.IsTrue(lastLaunched.HasStandaloneAccount);
        }

        [Test]
        public void Google_Cancelled_StaysOnLogin()
        {
            var fakeBackend = new FakeBackend();
            var google = new FakeGoogleIdTokenSource
            {
                NextResult = new GoogleIdTokenResult(GoogleSignInStatus.Cancelled, null)
            };
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, fakeBackend, googleSource: google);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Login, controller.State);

            controller.SignInWithGoogleAsync().GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Login, controller.State);
            Assert.AreEqual(SessionState.NeedsSignIn, controller.Session.State);
            Assert.AreEqual(string.Empty, controller.AuthError);
            Assert.IsFalse(controller.AuthBusy);
            Assert.AreEqual(0, launchCount);
        }

        [Test]
        public void ContinueWithGoogle_ExistingAccount_ReloadsWithoutMerge()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            fakeBackend.RegisterToken("google-tok", playerId: "google-player", env: "production", signInProvider: "google.com");

            var existingGoogleSave = new MythArmySave();
            existingGoogleSave.Run.Wave = 9;
            existingGoogleSave.Meta.Points = 42;
            var seedClient = new BackendClient(
                EnvironmentTable.ApiUrl(GameEnvironment.Production),
                fakeBackend,
                new StaticToken("google-tok"),
                delay: new ImmediateDelay());
            seedClient.PutSaveAsync(BackendSaveStore.DefaultGameId, 0, existingGoogleSave.ToJson()).GetAwaiter().GetResult();

            var auth = new FakeStandaloneAuth
            {
                LinkReturnsAlreadyLinked = true,
                NextAccessToken = "guest-tok"
            };
            var google = new FakeGoogleIdTokenSource();
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, fakeBackend, standaloneAuth: auth, googleSource: google);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            controller.SignInAsGuestAsync().GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Run, controller.State);

            currentRunSave.Run.Wave = 3;
            currentRunSave.Meta.Points = 5;
            auth.NextAccessToken = "google-tok";

            controller.ContinueWithGoogleFromCampAsync().GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Run, controller.State);
            Assert.IsFalse(controller.Session.IsGuest);
            Assert.AreEqual("google-player", controller.Session.PlayerId);
            Assert.AreEqual(1, teardownCount);
            Assert.AreEqual(2, launchCount);
            Assert.AreEqual(9, currentRunSave.Run.Wave);
            Assert.AreEqual(42, currentRunSave.Meta.Points);

            var googleRemote = seedClient.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(1, googleRemote.Revision);
            Assert.AreEqual(9, MythArmySave.FromJson(googleRemote.DataJson).Run.Wave);
        }

        [Test]
        public void SignOut_ShowsLogin()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("google-tok", playerId: "google-player", env: "production", signInProvider: "google.com");
            var auth = new FakeStandaloneAuth { NextAccessToken = "google-tok" };
            var google = new FakeGoogleIdTokenSource();
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, fakeBackend, standaloneAuth: auth, googleSource: google);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            controller.SignInWithGoogleAsync().GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Run, controller.State);

            currentRunSave.Run.Wave = 4;
            controller.SignOutFromCampAsync().GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Login, controller.State);
            Assert.AreEqual(SessionState.NeedsSignIn, controller.Session.State);
            Assert.AreEqual(1, teardownCount);
            Assert.AreEqual(1, auth.SignOutCalls);
            Assert.IsTrue(auth.LastSignOutClearedCredentials);

            var savedClient = new BackendClient(
                EnvironmentTable.ApiUrl(GameEnvironment.Production),
                fakeBackend,
                new StaticToken("google-tok"),
                delay: new ImmediateDelay());
            var remote = savedClient.GetSaveAsync(BackendSaveStore.DefaultGameId).GetAwaiter().GetResult();
            Assert.AreEqual(1, remote.Revision);
            Assert.AreEqual(4, MythArmySave.FromJson(remote.DataJson).Run.Wave);
        }

        class StaticToken : IAccessTokenSource
        {
            readonly string token;
            public StaticToken(string token) => this.token = token;
            public Task<string> GetTokenAsync(bool forceRefresh) => Task.FromResult(token);
            public void ReportUnauthorized() { }
        }
    }
}
