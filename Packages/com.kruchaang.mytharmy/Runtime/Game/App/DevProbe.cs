using System;
using System.Threading.Tasks;
using KruChaang.Games;
using SdkHostMode = KruChaang.Games.HostMode;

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
        public string ContentVersion { get; set; }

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

            var contentPart = string.IsNullOrEmpty(ContentVersion) ? string.Empty : $" \u00b7 content {ContentVersion}";
            return $"player {playerPart} \u00b7 env {env} \u00b7 words {wordsPart} \u00b7 refresh {refreshPart}{contentPart} \u00b7 heap {heapMb:F1} MB";
        }

        public async Task RunAsync(PlayerSession session, SdkHostMode hostMode, ProtocolBridge protocol = null)
        {
            if (session == null || session.Environment != GameEnvironment.Dev)
            {
                active = false;
                return;
            }

            active = true;
            env = EnvironmentTable.ToWireName(session.Environment);
            if (session.Backend == null)
            {
                return;
            }

            try
            {
                var me = await session.Backend.GetMeAsync();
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
                var progress = await session.Backend.GetProgressAsync("Thai");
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

            if (hostMode == SdkHostMode.Bridge && protocol != null)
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
