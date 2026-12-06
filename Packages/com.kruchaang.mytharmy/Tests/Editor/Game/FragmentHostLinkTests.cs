using NUnit.Framework;

namespace MythArmy.Game.Tests
{
    public class FragmentHostLinkTests
    {
        const string Page = "https://dev-mytharmy.kruchaang.win/";

        [Test]
        public void Marker_WaitsThenNoHost()
        {
            var link = new FragmentHostLink($"{Page}#host=chang&v=1", 100f);
            link.Tick(105f);
            Assert.AreEqual(HostMode.NoHost, link.Mode);
            link.Tick(200f);
            Assert.AreEqual(HostMode.NoHost, link.Mode);
        }

        [Test]
        public void Marker_Before5Seconds_StillWaiting()
        {
            var link = new FragmentHostLink($"{Page}#host=chang&v=1", 100f);
            Assert.AreEqual(HostMode.Unknown, link.Mode);
            link.Tick(104.9f);
            Assert.AreEqual(HostMode.Unknown, link.Mode);
        }

        [Test]
        public void NoMarker_StandaloneAtOnce()
        {
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink(Page, 0f).Mode);
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink($"{Page}?host=chang&v=1", 0f).Mode);
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink(string.Empty, 0f).Mode);
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink(null, 0f).Mode);
        }

        [Test]
        public void OtherVersion_Standalone()
        {
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink($"{Page}#host=chang&v=2", 0f).Mode);
            Assert.AreEqual(HostMode.Standalone, new FragmentHostLink($"{Page}#host=chang", 0f).Mode);
        }

        [Test]
        public void MarkerAmongOtherParts_Detected()
        {
            var link = new FragmentHostLink($"{Page}?x=1#a=b&v=1&c=d&host=chang", 0f);
            Assert.AreEqual(HostMode.Unknown, link.Mode);
        }
    }
}
