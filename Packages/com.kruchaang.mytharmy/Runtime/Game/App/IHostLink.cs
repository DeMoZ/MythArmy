using System;

namespace MythArmy
{
    public enum HostMode
    {
        Unknown,
        Standalone,
        Hosted,
        Navigate,
        NoHost
    }

    public interface IHostLink
    {
        HostMode Mode { get; }
        event Action<HostLaunch> Started;
        event Action Paused;
        event Action Resumed;
        event Action BackRequested;
        void Tick(float now);
        void Exit(string reason);
    }
}
