using System;
using UnityEngine;

namespace MythArmy
{
    public class FragmentHostLink : IHostLink
    {
        public const float WaitSeconds = 5f;

        readonly float startTime;

        public FragmentHostLink(string url, float now)
        {
            startTime = now;
            Mode = HasMarker(url) ? HostMode.Unknown : HostMode.Standalone;
        }

        public HostMode Mode { get; private set; }

#pragma warning disable CS0067
        public event Action<HostLaunch> Started;
        public event Action Paused;
        public event Action Resumed;
        public event Action BackRequested;
#pragma warning restore CS0067

        public void Tick(float now)
        {
            if (Mode == HostMode.Unknown && now - startTime >= WaitSeconds)
            {
                Mode = HostMode.NoHost;
            }
        }

        public void Exit(string reason)
        {
            Debug.Log($"Host exit requested: {reason}");
        }

        public static bool HasMarker(string url)
        {
            var hash = url == null ? -1 : url.IndexOf('#');
            if (hash < 0)
            {
                return false;
            }

            var host = false;
            var version = false;
            var parts = url.Substring(hash + 1).Split('&');
            for (var i = 0; i < parts.Length; i++)
            {
                host |= parts[i] == "host=chang";
                version |= parts[i] == "v=1";
            }

            return host && version;
        }
    }
}
