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

        class GatedGoogleSource : IGoogleIdTokenSource
        {
            public TaskCompletionSource<GoogleIdTokenResult> Gate { get; } = new TaskCompletionSource<GoogleIdTokenResult>();
            public Task<GoogleIdTokenResult> RequestIdTokenAsync(string clientId) => Gate.Task;
        }

        class FailingAfterSignOutAuth : IStandaloneAuth
        {
            readonly FakeStandaloneAuth inner;
            public bool FailSignInWithGoogle;

            public FailingAfterSignOutAuth(FakeStandaloneAuth inner)
            {
                this.inner = inner;
            }

            public bool SessionTokenExists => inner.SessionTokenExists;
            public bool IsSignedIn => inner.IsSignedIn;
            public string AccessToken => inner.AccessToken;
            public string PlayerId => inner.PlayerId;
            public bool IsGuest => inner.IsGuest;

            public Task InitializeAsync(string environmentName) => inner.InitializeAsync(environmentName);
            public Task SignInAnonymouslyAsync() => inner.SignInAnonymouslyAsync();
            public Task<bool> TryLinkWithGoogleAsync(string idToken) => inner.TryLinkWithGoogleAsync(idToken);
            public void SignOut(bool clearCredentials) => inner.SignOut(clearCredentials);

            public Task SignInWithGoogleAsync(string idToken)
            {
                if (FailSignInWithGoogle)
                {
                    throw new InvalidOperationException("Google sign-in failed after sign-out.");
                }

                return inner.SignInWithGoogleAsync(idToken);
            }
        }

        class PathRecordingHttp : IHttpTransport
        {
            readonly IHttpTransport inner;
            public List<string> Paths { get; } = new List<string>();
            public int PutCount { get; private set; }
            public Queue<TaskCompletionSource<bool>> PostGates { get; } = new Queue<TaskCompletionSource<bool>>();

            public PathRecordingHttp(IHttpTransport inner)
            {
                this.inner = inner;
            }

            public async Task<HttpResponse> SendAsync(HttpRequest request)
            {
                Paths.Add(new Uri(request.Url).AbsolutePath);
                if (request.Method == "PUT")
                {
                    PutCount++;
                }

                if (request.Method == "POST" && PostGates.Count > 0)
                {
                    await PostGates.Dequeue().Task;
                }

                return await inner.SendAsync(request);
            }
        }

        [Test]
        public void ContinueWithGoogle_WhileBusy_DoesNotTickOldSaveStore()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            var http = new PathRecordingHttp(fakeBackend);
            var auth = new FakeStandaloneAuth { NextAccessToken = "guest-tok" };
            var gatedGoogle = new GatedGoogleSource();
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };

            activeLink = new SdkHostLink("https://mytharmy.kruchaang.win/", now, audio, transport: fakeHost);
            var options = new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                GoogleWebClientId = GoogleClientId,
                EditorEnvironment = GameEnvironment.Production,
                HttpTransport = http,
                StandaloneAuth = auth,
                GoogleIdTokenSource = gatedGoogle,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => unixNow
            };
            var texts = new LocalTexts();
            activeController = new AppSessionController(
                activeLink,
                false,
                options,
                (session, mode) => new SdkGameServices(session, mode, new FakeQuestionPanel(), texts, audio, () => now),
                () => new LocalGameServices(),
                () => now,
                services => { lastLaunched = services; currentRunSave = services.Save.Load(); },
                () => teardownCount++,
                () => { });
            activeController.Start(now);
            activeController.PendingWork.GetAwaiter().GetResult();
            activeController.SignInAsGuestAsync().GetAwaiter().GetResult();
            var putsBefore = http.PutCount;

            var continueTask = activeController.ContinueWithGoogleFromCampAsync();
            Assert.IsTrue(activeController.AuthBusy);

            lastLaunched.Save.MarkChanged(currentRunSave);
            now = 25f;
            activeController.Tick(now);
            Assert.AreEqual(putsBefore, http.PutCount);

            gatedGoogle.Gate.SetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled, null));
            continueTask.GetAwaiter().GetResult();
        }

        [Test]
        public void MonotonicClockOffset_DebouncesSaveForFull10s()
        {
            now = 100f;
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            var http = new PathRecordingHttp(fakeBackend);
            var auth = new FakeStandaloneAuth { NextAccessToken = "guest-tok" };
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            var controller = CreateController("https://mytharmy.kruchaang.win/", fakeHost, http, standaloneAuth: auth);

            controller.Start(now);
            controller.PendingWork.GetAwaiter().GetResult();
            controller.SignInAsGuestAsync().GetAwaiter().GetResult();

            lastLaunched.Save.MarkChanged(currentRunSave);
            now = 109.5f;
            controller.Tick(now);
            Assert.AreEqual(0, http.PutCount);

            now = 110f;
            controller.Tick(now);
            Assert.AreEqual(1, http.PutCount);
        }

        [Test]
        public void HostedGuest_SignInWaitsForPendingProgressFlush()
        {
            var token = FakeHost.CreateFakeJwt(unixNow + 3600, "guest-hosted");
            var fakeBackend = new FakeBackend(token, playerId: "guest-hosted", env: "production", signInProvider: "anonymous");
            var http = new PathRecordingHttp(fakeBackend);
            var fakeHost = new FakeHost
            {
                Origin = "https://kruchaang.win",
                Hostname = "mytharmy.kruchaang.win",
                Launch = FakeHost.BuildLaunchInfo(token, GameEnvironment.Production, isGuest: true, uiLang: "en", learnLang: "Thai"),
                Backend = fakeBackend
            };
            var controller = CreateController("https://mytharmy.kruchaang.win/#host=chang&v=1", fakeHost, http);
            controller.Start(now);
            fakeHost.Flush();
            controller.Tick(0.1f);
            controller.PendingWork.GetAwaiter().GetResult();

            var gate = new TaskCompletionSource<bool>();
            http.PostGates.Enqueue(gate);
            controller.ActiveSdkServices.Progress.RecordWordAnswer("w1", true);

            var exit = new GameExit(
                controller.ActiveSdkServices.Save,
                controller.ActiveSdkServices.Exit,
                controller.ActiveSdkServices.FlushProgress,
                () => controller.ActiveSdkServices.IsFlushingProgress);

            exit.FlushThen(controller.ActiveSdkServices.RequestSignIn);
            Assert.AreEqual(0, fakeHost.SignInRequests);

            exit.Tick(0.5f);
            Assert.AreEqual(0, fakeHost.SignInRequests);

            gate.SetResult(true);
            exit.Tick(0.1f);
            Assert.AreEqual(1, fakeHost.SignInRequests);
        }

        [Test]
        public void Hosted_NonThaiOrCodeLearnLang_UsesThaiProgress()
        {
            var token = FakeHost.CreateFakeJwt(unixNow + 3600, "hosted-player");
            var fakeBackend = new FakeBackend(token, playerId: "hosted-player", env: "production");
            var http = new PathRecordingHttp(fakeBackend);
            var fakeHost = new FakeHost
            {
                Origin = "https://kruchaang.win",
                Hostname = "mytharmy.kruchaang.win",
                Launch = FakeHost.BuildLaunchInfo(token, GameEnvironment.Production, false, "en", "th"),
                Backend = fakeBackend
            };
            var controller = CreateController("https://mytharmy.kruchaang.win/#host=chang&v=1", fakeHost, http);
            controller.Start(now);
            fakeHost.Flush();
            controller.Tick(0.1f);
            controller.PendingWork.GetAwaiter().GetResult();

            Assert.AreEqual("Thai", lastLaunched.Player.LearnLanguage);
            Assert.IsTrue(http.Paths.Contains("/v1/me/progress/Thai"));
            Assert.IsFalse(http.Paths.Contains("/v1/me/progress/th"));
        }

        [Test]
        public void Standalone_QuestionUiLanguage_UsesDefaultLanguage()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            var auth = new FakeStandaloneAuth { NextAccessToken = "guest-tok" };
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };
            activeLink = new SdkHostLink("https://mytharmy.kruchaang.win/", now, audio, transport: fakeHost);
            var session = PlayerSession.CreateAsync(activeLink.Bridge.Protocol, activeLink.Bridge.Protocol.Result, new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                HttpTransport = fakeBackend,
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).GetAwaiter().GetResult();
            session.SignInAsGuestAsync().GetAwaiter().GetResult();

            var services = new SdkGameServices(
                session,
                SdkHostMode.Standalone,
                new FakeQuestionPanel(),
                new LocalTexts(),
                audio,
                () => now,
                defaultUiLanguage: "Russian");

            Assert.AreEqual("Russian", services.Player.UiLanguage);
        }

        [Test]
        public void StartPreview_WhileAuthBusy_ReturnsFalse()
        {
            var fakeBackend = new FakeBackend();
            var gatedGoogle = new GatedGoogleSource();
            var fakeHost = new FakeHost { Hostname = "dev-mytharmy.kruchaang.win" };
            activeLink = new SdkHostLink("https://dev-mytharmy.kruchaang.win/", now, audio, transport: fakeHost);
            var options = new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                GoogleWebClientId = GoogleClientId,
                EditorEnvironment = GameEnvironment.Dev,
                HttpTransport = fakeBackend,
                StandaloneAuth = new FakeStandaloneAuth(),
                GoogleIdTokenSource = gatedGoogle,
                Delay = new ImmediateDelay()
            };
            activeController = new AppSessionController(
                activeLink,
                true,
                options,
                (session, mode) => new SdkGameServices(session, mode, new FakeQuestionPanel(), new LocalTexts(), audio, () => now),
                () => new LocalGameServices(),
                () => now,
                _ => launchCount++,
                () => teardownCount++,
                () => { });

            activeController.Start(now);
            activeController.PendingWork.GetAwaiter().GetResult();
            Assert.IsTrue(activeController.PreviewAvailable);

            var signInTask = activeController.SignInWithGoogleAsync();
            Assert.IsTrue(activeController.AuthBusy);
            Assert.IsFalse(activeController.StartPreview());
            Assert.AreEqual(0, launchCount);

            gatedGoogle.Gate.SetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled, null));
            signInTask.GetAwaiter().GetResult();
        }

        [Test]
        public void ContinueWithGoogle_FailsAfterSignOut_TransitionsToLogin()
        {
            var fakeBackend = new FakeBackend();
            fakeBackend.RegisterToken("guest-tok", playerId: "guest-player", env: "production", signInProvider: "anonymous");
            var innerAuth = new FakeStandaloneAuth { LinkReturnsAlreadyLinked = true, NextAccessToken = "guest-tok" };
            var failingAuth = new FailingAfterSignOutAuth(innerAuth) { FailSignInWithGoogle = true };
            var google = new FakeGoogleIdTokenSource();
            var fakeHost = new FakeHost { Hostname = "mytharmy.kruchaang.win" };

            activeLink = new SdkHostLink("https://mytharmy.kruchaang.win/", now, audio, transport: fakeHost);
            var options = new PlayerSessionOptions
            {
                GameId = BackendSaveStore.DefaultGameId,
                GoogleWebClientId = GoogleClientId,
                EditorEnvironment = GameEnvironment.Production,
                HttpTransport = fakeBackend,
                StandaloneAuth = failingAuth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            };
            activeController = new AppSessionController(
                activeLink,
                false,
                options,
                (session, mode) => new SdkGameServices(session, mode, new FakeQuestionPanel(), new LocalTexts(), audio, () => now),
                () => new LocalGameServices(),
                () => now,
                services => { launchCount++; lastLaunched = services; currentRunSave = services.Save.Load(); },
                () => teardownCount++,
                () => { });

            activeController.Start(now);
            activeController.PendingWork.GetAwaiter().GetResult();
            activeController.SignInAsGuestAsync().GetAwaiter().GetResult();
            Assert.AreEqual(AppState.Run, activeController.State);

            activeController.ContinueWithGoogleFromCampAsync().GetAwaiter().GetResult();

            Assert.AreEqual(AppState.Login, activeController.State);
            Assert.AreEqual(1, teardownCount);
            Assert.IsNotEmpty(activeController.AuthError);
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
