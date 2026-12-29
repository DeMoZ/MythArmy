using System;
using KruChaang.Games;
using UnityEngine;
using SdkHostMode = KruChaang.Games.HostMode;

namespace MythArmy
{
    public class SdkHostLink : IHostLink, IDisposable
    {
        public const string LocalHostOrigin = "http://localhost:8001";

        readonly HostBridge bridge;
        readonly double timeOffset;
        readonly IGameAudio audio;
        readonly Action<string> setLanguage;
        bool disposed;

        public SdkHostLink(
            string url,
            float now,
            IGameAudio audio = null,
            Action<string> setLanguage = null,
            IHostTransport transport = null,
            string fragment = null,
            bool logTraffic = false)
        {
            this.audio = audio;
            this.setLanguage = setLanguage;
            var options = new HostBridgeOptions
            {
                Transport = transport,
                Fragment = fragment ?? FragmentOf(url),
                LogTraffic = logTraffic
            };
            if (IsLocalhost(transport, url))
            {
                options.ExtraHostOrigins.Add(LocalHostOrigin);
            }

            bridge = HostBridge.Create(options);
            timeOffset = Time.realtimeSinceStartupAsDouble - now;
            bridge.Paused += OnPaused;
            bridge.Resumed += OnResumed;
            bridge.BackRequested += OnBackRequested;
            if (bridge.Protocol.Result != null)
            {
                ApplyResult(bridge.Protocol.Result, false);
            }
            else
            {
                Mode = HostMode.Unknown;
                bridge.Protocol.Resolved += OnResolved;
            }
        }

        public HostBridge Bridge => bridge;
        public HostMode Mode { get; private set; }
        public HostLaunch? Launch { get; private set; }

        public event Action<HostLaunch> Started;
        public event Action Paused;
        public event Action Resumed;
        public event Action BackRequested;

        public void Tick(float now)
        {
            if (!disposed)
            {
                bridge.Protocol.Tick(timeOffset + now);
            }
        }

        public void Exit(string reason)
        {
            if (!disposed)
            {
                bridge.Exit(reason);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            bridge.Protocol.Resolved -= OnResolved;
            bridge.Paused -= OnPaused;
            bridge.Resumed -= OnResumed;
            bridge.BackRequested -= OnBackRequested;
            if (bridge != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(bridge.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(bridge.gameObject);
                }
            }
        }

        void OnResolved(HostStartResult result)
        {
            ApplyResult(result, true);
        }

        void ApplyResult(HostStartResult result, bool fromBridgeWait)
        {
            if (!result.IsHosted)
            {
                Mode = fromBridgeWait ? HostMode.NoHost : HostMode.Standalone;
                return;
            }

            Mode = result.Mode == SdkHostMode.Navigate ? HostMode.Navigate : HostMode.Hosted;
            var launch = ToHostLaunch(result.Launch);
            Launch = launch;
            if (audio != null)
            {
                audio.Muted = launch.Muted;
            }

            if (!string.IsNullOrEmpty(result.Launch.UiLanguage))
            {
                setLanguage?.Invoke(launch.UiLang);
            }

            Started?.Invoke(launch);
        }

        void OnPaused()
        {
            Paused?.Invoke();
        }

        void OnResumed()
        {
            Resumed?.Invoke();
        }

        void OnBackRequested()
        {
            BackRequested?.Invoke();
        }

        static HostLaunch ToHostLaunch(LaunchInfo info)
        {
            return new HostLaunch
            {
                Env = EnvironmentTable.ToWireName(info.Environment),
                UiLang = LanguageMap.ColumnName(info.UiLanguage),
                LearnLang = "Thai",
                Muted = info.Muted,
                IsGuest = info.IsGuest
            };
        }

        static string FragmentOf(string url)
        {
            var hash = url == null ? -1 : url.IndexOf('#');
            return hash < 0 ? null : url.Substring(hash);
        }

        static bool IsLocalhost(IHostTransport transport, string url)
        {
            var host = transport != null && !string.IsNullOrEmpty(transport.Hostname)
                ? transport.Hostname
                : HostOf(url);
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase);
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
            return end < 0 ? rest : rest.Substring(0, end);
        }
    }
}
