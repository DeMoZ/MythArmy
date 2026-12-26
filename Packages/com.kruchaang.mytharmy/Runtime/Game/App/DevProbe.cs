using System;
using System.Threading.Tasks;
using KruChaang.Games;

namespace MythArmy
{
    public class DevProbe
    {
        string playerPart = "-";
        string env = string.Empty;
        string wordsPart = "-";
        string refreshPart = "-";
        bool active;

        public bool IsActive => active;
        public string PlayerPart => playerPart;
        public string Env => env;
        public string WordsPart => wordsPart;
        public string RefreshPart => refreshPart;

        public static DevProbe CreatePreview()
        {
            return new DevProbe
            {
                active = true,
                playerPart = "preview",
                env = "dev",
                wordsPart = "-",
                refreshPart = "-"
            };
        }

        public string FormatLabel(float heapMb)
        {
            if (!active)
            {
                return string.Empty;
            }

            return $"player {playerPart} \u00b7 env {env} \u00b7 words {wordsPart} \u00b7 refresh {refreshPart} \u00b7 heap {heapMb:F1} MB";
        }

        public async Task RunAsync(
            HostMode mode,
            HostLaunch launch,
            ProtocolBridge protocol,
            string apiUrl,
            IHttpTransport httpTransport = null,
            IRealtimeDelay delay = null)
        {
            if (!string.Equals(launch.Env, "dev", StringComparison.Ordinal))
            {
                active = false;
                return;
            }

            active = true;
            env = launch.Env;
            if (protocol == null || string.IsNullOrEmpty(apiUrl))
            {
                return;
            }

            var tokens = new HostTokenSource(protocol);
            var client = new BackendClient(apiUrl, httpTransport ?? new UnityWebRequestTransport(), tokens, delay: delay);
            try
            {
                var me = await client.GetMeAsync();
                playerPart = string.IsNullOrEmpty(me.PlayerId) ? "-" : me.PlayerId;
            }
            catch (BackendException exception)
            {
                playerPart = $"err {exception.Status}";
            }
            catch (Exception)
            {
                playerPart = "err";
            }

            try
            {
                var progress = await client.GetProgressAsync("Thai");
                wordsPart = $"{progress.Words.Count}";
            }
            catch (BackendException exception)
            {
                wordsPart = $"err {exception.Status}";
            }
            catch (Exception)
            {
                wordsPart = "err";
            }

            if (mode == HostMode.Hosted)
            {
                try
                {
                    var refreshed = await protocol.RequestTokenAsync();
                    refreshPart = string.IsNullOrEmpty(refreshed) ? "failed" : "ok";
                }
                catch (Exception)
                {
                    refreshPart = "failed";
                }
            }
            else
            {
                refreshPart = "-";
            }
        }
    }
}
