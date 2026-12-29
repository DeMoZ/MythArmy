using System;
using System.Threading.Tasks;
using KruChaang.Games;
using SdkHostMode = KruChaang.Games.HostMode;

namespace MythArmy
{
    public class AppSessionController : IDisposable
    {
        const float NavigateTokenCheckSeconds = 15f;
        const int FlushTimeoutMs = 1500;

        readonly SdkHostLink link;
        readonly bool isDev;
        readonly PlayerSessionOptions sessionOptions;
        readonly Func<PlayerSession, SdkHostMode, SdkGameServices> createSdkServices;
        readonly Func<LocalGameServices> createLocalServices;
        readonly Func<float> clock;
        readonly Action<IGameServices> launchGame;
        readonly Action teardownGame;
        readonly Action storeGame;
        readonly Action refreshAccount;

        AppState state = AppState.Splash;
        PlayerSession session;
        SdkHostMode hostMode = SdkHostMode.Standalone;
        SdkGameServices sdkServices;
        IGameServices activeServices;
        DevProbe probe;
        bool sessionRequested;
        bool suppressSessionChanged;
        bool returningForToken;
        bool disposed;
        float lastTokenCheck;
        Task pendingWork;

        public AppSessionController(
            SdkHostLink link,
            bool isDev,
            PlayerSessionOptions sessionOptions,
            Func<PlayerSession, SdkHostMode, SdkGameServices> createSdkServices,
            Func<LocalGameServices> createLocalServices,
            Func<float> clock,
            Action<IGameServices> launchGame,
            Action teardownGame,
            Action storeGame,
            Action refreshAccount = null)
        {
            this.link = link ?? throw new ArgumentNullException(nameof(link));
            this.isDev = isDev;
            this.sessionOptions = sessionOptions ?? new PlayerSessionOptions();
            this.createSdkServices = createSdkServices ?? throw new ArgumentNullException(nameof(createSdkServices));
            this.createLocalServices = createLocalServices ?? throw new ArgumentNullException(nameof(createLocalServices));
            this.clock = clock ?? (() => 0f);
            this.launchGame = launchGame ?? throw new ArgumentNullException(nameof(launchGame));
            this.teardownGame = teardownGame ?? throw new ArgumentNullException(nameof(teardownGame));
            this.storeGame = storeGame;
            this.refreshAccount = refreshAccount;
        }

        public AppState State => state;
        public bool PreviewAvailable => isDev && (state == AppState.NoHost || state == AppState.Login);
        public bool AuthBusy { get; private set; }
        public string AuthError { get; private set; } = string.Empty;
        public PlayerSession Session => session;
        public IGameServices ActiveServices => activeServices;
        public SdkGameServices ActiveSdkServices => sdkServices;
        public DevProbe Probe => probe;
        public Task PendingWork => pendingWork ?? Task.CompletedTask;

        public event Action<AppState> StateChanged;
        public event Action UiChanged;

        public void Start(float now)
        {
            Tick(now);
        }

        public void Tick(float now)
        {
            if (disposed)
            {
                return;
            }

            link.Tick(now);
            if (!sessionRequested)
            {
                if (link.Mode == HostMode.Unknown)
                {
                    SetState(AppState.WaitingForHost);
                    return;
                }

                sessionRequested = true;
                Track(InitializeSessionAsync());
                return;
            }

            if (sdkServices != null && state == AppState.Run && !AuthBusy)
            {
                sdkServices.Tick(now);
                if (session != null && session.IsHosted && hostMode == SdkHostMode.Navigate
                    && !returningForToken && now - lastTokenCheck >= NavigateTokenCheckSeconds)
                {
                    lastTokenCheck = now;
                    Track(CheckNavigateTokenAsync());
                }
            }
        }

        public Task SignInWithGoogleAsync()
        {
            var task = SignInAsync(true);
            Track(task);
            return task;
        }

        public Task SignInAsGuestAsync()
        {
            var task = SignInAsync(false);
            Track(task);
            return task;
        }

        public bool StartPreview()
        {
            if (!PreviewAvailable || AuthBusy)
            {
                return false;
            }

            AuthError = string.Empty;
            SetState(AppState.Loading);
            var local = createLocalServices();
            sdkServices = null;
            activeServices = local;
            SetState(AppState.Run);
            launchGame(local);
            if (isDev)
            {
                probe = DevProbe.CreatePreview();
                UiChanged?.Invoke();
            }

            return true;
        }

        public Task RetryAsync()
        {
            if (state != AppState.LoadFailed || session == null || session.State != SessionState.SignedIn)
            {
                return Task.CompletedTask;
            }

            var task = LoadAndRunSdkAsync();
            Track(task);
            return task;
        }

        public Task ContinueWithGoogleFromCampAsync()
        {
            var task = RunContinueWithGoogleAsync();
            Track(task);
            return task;
        }

        public Task SignOutFromCampAsync()
        {
            var task = RunSignOutAsync();
            Track(task);
            return task;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (session != null)
            {
                session.Changed -= OnSessionChanged;
                session.TokenExpiring -= OnTokenExpiring;
            }
        }

        async Task InitializeSessionAsync()
        {
            var startResult = link.Bridge.Protocol.Result;
            hostMode = startResult?.Mode ?? SdkHostMode.Standalone;
            try
            {
                session = await PlayerSession.CreateAsync(link.Bridge.Protocol, startResult, sessionOptions);
            }
            catch (Exception)
            {
                session = null;
                SetState(link.Mode == HostMode.NoHost ? AppState.NoHost : AppState.Login);
                return;
            }

            if (disposed)
            {
                return;
            }

            session.Changed += OnSessionChanged;
            session.TokenExpiring += OnTokenExpiring;
            if (session.State == SessionState.SignedIn)
            {
                await LoadAndRunSdkAsync();
            }
            else
            {
                SetState(link.Mode == HostMode.NoHost ? AppState.NoHost : AppState.Login);
            }
        }

        async Task SignInAsync(bool google)
        {
            if (AuthBusy || disposed)
            {
                return;
            }

            AuthBusy = true;
            AuthError = string.Empty;
            UiChanged?.Invoke();
            try
            {
                if (session == null)
                {
                    var startResult = link.Bridge.Protocol.Result ?? new HostStartResult(SdkHostMode.Standalone, null);
                    hostMode = startResult.Mode;
                    session = await PlayerSession.CreateAsync(link.Bridge.Protocol, startResult, sessionOptions);
                    if (disposed)
                    {
                        return;
                    }

                    session.Changed += OnSessionChanged;
                    session.TokenExpiring += OnTokenExpiring;
                }

                if (google)
                {
                    await session.SignInWithGoogleAsync();
                }
                else
                {
                    await session.SignInAsGuestAsync();
                }

                if (disposed)
                {
                    return;
                }

                if (session.State == SessionState.SignedIn)
                {
                    AuthBusy = false;
                    UiChanged?.Invoke();
                    await LoadAndRunSdkAsync();
                    return;
                }
            }
            catch (Exception exception)
            {
                AuthError = exception.Message;
            }

            AuthBusy = false;
            UiChanged?.Invoke();
        }

        async Task LoadAndRunSdkAsync()
        {
            AuthError = string.Empty;
            SetState(AppState.Loading);
            var mode = session.IsHosted ? hostMode : SdkHostMode.Standalone;
            var services = createSdkServices(session, mode);
            try
            {
                await session.Backend.GetMeAsync();
                await services.SaveStore.LoadAsync();
                await services.EntitlementStore.LoadAsync();
                await services.Progress.LoadAsync();
                await services.ContentSource.LoadAsync();
            }
            catch (Exception)
            {
                if (disposed)
                {
                    return;
                }

                if (session.State == SessionState.NeedsSignIn)
                {
                    SetState(AppState.Login);
                    return;
                }

                SetState(AppState.LoadFailed);
                return;
            }

            if (disposed)
            {
                return;
            }

            if (session.State == SessionState.NeedsSignIn)
            {
                SetState(AppState.Login);
                return;
            }

            sdkServices = services;
            activeServices = services;
            lastTokenCheck = clock();
            SetState(AppState.Run);
            launchGame(services);
            if (session.Environment == GameEnvironment.Dev)
            {
                await RunDevProbeAsync(services, mode);
            }
            else
            {
                probe = null;
                UiChanged?.Invoke();
            }
        }

        async Task RunDevProbeAsync(SdkGameServices services, SdkHostMode mode)
        {
            var nextProbe = new DevProbe { ContentVersion = services.ContentSource.ContentVersion };
            probe = nextProbe;
            services.ContentSource.Loaded += () =>
            {
                if (!disposed && probe == nextProbe)
                {
                    nextProbe.ContentVersion = services.ContentSource.ContentVersion;
                    UiChanged?.Invoke();
                }
            };
            await nextProbe.RunAsync(session, mode, link.Bridge.Protocol);
            if (!disposed && probe == nextProbe)
            {
                nextProbe.ContentVersion = services.ContentSource.ContentVersion;
                UiChanged?.Invoke();
            }
        }

        async Task RunContinueWithGoogleAsync()
        {
            if (AuthBusy || disposed || session == null || session.IsHosted)
            {
                return;
            }

            AuthBusy = true;
            UiChanged?.Invoke();
            var previousPlayerId = session.PlayerId;
            storeGame?.Invoke();
            if (sdkServices != null)
            {
                await FlushWithTimeoutAsync(sdkServices);
            }

            suppressSessionChanged = true;
            try
            {
                await session.ContinueWithGoogleAsync();
            }
            catch (Exception exception)
            {
                suppressSessionChanged = false;
                AuthBusy = false;
                if (!disposed && (session == null || string.IsNullOrEmpty(session.PlayerId) || session.State == SessionState.NeedsSignIn))
                {
                    sdkServices?.Abandon();
                    teardownGame();
                    sdkServices = null;
                    activeServices = null;
                    probe = null;
                    AuthError = exception.Message;
                    SetState(AppState.Login);
                }

                UiChanged?.Invoke();
                return;
            }

            suppressSessionChanged = false;
            AuthBusy = false;
            if (disposed)
            {
                return;
            }

            if (session.IsGuest && string.Equals(session.PlayerId, previousPlayerId, StringComparison.Ordinal))
            {
                UiChanged?.Invoke();
                return;
            }

            if (string.Equals(session.PlayerId, previousPlayerId, StringComparison.Ordinal))
            {
                refreshAccount?.Invoke();
                if (session.Environment == GameEnvironment.Dev && sdkServices != null)
                {
                    await RunDevProbeAsync(sdkServices, SdkHostMode.Standalone);
                }

                UiChanged?.Invoke();
                return;
            }

            sdkServices?.Abandon();
            teardownGame();
            sdkServices = null;
            activeServices = null;
            await LoadAndRunSdkAsync();
        }

        async Task RunSignOutAsync()
        {
            if (AuthBusy || disposed || session == null || session.IsHosted)
            {
                return;
            }

            AuthBusy = true;
            UiChanged?.Invoke();
            storeGame?.Invoke();
            if (sdkServices != null)
            {
                await FlushWithTimeoutAsync(sdkServices);
            }

            sdkServices?.Abandon();
            teardownGame();
            sdkServices = null;
            activeServices = null;
            probe = null;
            suppressSessionChanged = true;
            session.SignOut();
            suppressSessionChanged = false;
            AuthBusy = false;
            SetState(AppState.Login);
            UiChanged?.Invoke();
        }

        void OnSessionChanged()
        {
            if (disposed || suppressSessionChanged || session == null)
            {
                return;
            }

            if (session.State == SessionState.NeedsSignIn && state == AppState.Run)
            {
                sdkServices?.Abandon();
                teardownGame();
                sdkServices = null;
                activeServices = null;
                probe = null;
                SetState(AppState.Login);
                UiChanged?.Invoke();
            }
        }

        void OnTokenExpiring()
        {
            if (disposed || returningForToken || session == null)
            {
                return;
            }

            returningForToken = true;
            Track(FlushAndReturnForTokenAsync());
        }

        async Task FlushAndReturnForTokenAsync()
        {
            storeGame?.Invoke();
            if (sdkServices != null)
            {
                await FlushWithTimeoutAsync(sdkServices);
            }

            session?.ReturnForNewToken();
        }

        async Task CheckNavigateTokenAsync()
        {
            try
            {
                await session.GetTokenAsync(false);
            }
            catch (Exception)
            {
            }
        }

        static async Task FlushWithTimeoutAsync(SdkGameServices services)
        {
            var flush = FlushBothAsync(services);
            if (!flush.IsCompleted)
            {
                await Task.WhenAny(flush, Task.Delay(FlushTimeoutMs));
            }
        }

        static async Task FlushBothAsync(SdkGameServices services)
        {
            try
            {
                await services.SaveStore.FlushAsync();
            }
            catch (Exception)
            {
            }

            try
            {
                await services.Progress.FlushAsync();
            }
            catch (Exception)
            {
            }
        }

        void Track(Task task)
        {
            pendingWork = task;
        }

        void SetState(AppState next)
        {
            if (next == state && next != AppState.Loading)
            {
                return;
            }

            state = next;
            StateChanged?.Invoke(state);
        }
    }
}
