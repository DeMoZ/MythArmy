using System;

namespace MythArmy
{
    public enum AppState
    {
        Splash,
        WaitingForHost,
        NoHost,
        Login,
        Loading,
        LoadFailed,
        Run
    }

    public class AppFlow
    {
        readonly IHostLink link;
        readonly bool isDev;

        public AppFlow(IHostLink link, bool isDev)
        {
            this.link = link;
            this.isDev = isDev;
            link.Started += OnStarted;
        }

        public AppState State { get; private set; }

        public bool PreviewAvailable
        {
            get { return isDev && (State == AppState.NoHost || State == AppState.Login); }
        }

        public event Action<AppState> Changed;

        public void Tick(float now)
        {
            link.Tick(now);
            switch (State)
            {
                case AppState.Splash:
                case AppState.WaitingForHost:
                    Follow(link.Mode);
                    break;
            }
        }

        public bool StartPreview()
        {
            if (!PreviewAvailable)
            {
                return false;
            }

            Set(AppState.Loading);
            return true;
        }

        public void LoadFinished(bool succeeded)
        {
            if (State == AppState.Loading)
            {
                Set(succeeded ? AppState.Run : AppState.LoadFailed);
            }
        }

        public void Retry()
        {
            if (State == AppState.LoadFailed)
            {
                Set(AppState.Loading);
            }
        }

        public static bool IsDev(string url)
        {
            var host = HostOf(url);
            return host == "localhost" || host == "127.0.0.1" || host.StartsWith("dev-", StringComparison.Ordinal);
        }

        static string HostOf(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return string.Empty;
            }

            var start = url.IndexOf("://", StringComparison.Ordinal);
            var rest = start < 0 ? url : url.Substring(start + 3);
            var end = rest.IndexOfAny(new[] { '/', ':', '?', '#' });
            return (end < 0 ? rest : rest.Substring(0, end)).ToLowerInvariant();
        }

        void Follow(HostMode mode)
        {
            switch (mode)
            {
                case HostMode.Unknown: Set(AppState.WaitingForHost); break;
                case HostMode.Standalone: Set(AppState.Login); break;
                case HostMode.NoHost: Set(AppState.NoHost); break;
                default: Set(AppState.Loading); break;
            }
        }

        void OnStarted(HostLaunch launch)
        {
            if (State == AppState.Splash || State == AppState.WaitingForHost)
            {
                Set(AppState.Loading);
            }
        }

        void Set(AppState state)
        {
            if (state == State && state != AppState.Loading)
            {
                return;
            }

            State = state;
            Changed?.Invoke(state);
        }
    }
}
