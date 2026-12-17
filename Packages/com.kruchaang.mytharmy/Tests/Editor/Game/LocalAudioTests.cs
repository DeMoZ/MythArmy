using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class LocalAudioTests
    {
        [Test]
        public void PlayOneShot_Uses2DSource()
        {
            var audio = new LocalAudio();
            audio.PlayOneShot(AudioClip.Create("c", 100, 1, 8000, false));
            Assert.AreEqual(0f, audio.Source.spatialBlend);
            audio.Dispose();
        }

        [Test]
        public void Dispose_DestroysSourceObject()
        {
            var audio = new LocalAudio();
            audio.PlayOneShot(AudioClip.Create("c", 100, 1, 8000, false));
            var host = audio.Source.gameObject;
            audio.Dispose();
            Assert.IsTrue(host == null);
        }

        [Test]
        public void Muted_PlaysNothing()
        {
            var audio = new LocalAudio { Muted = true };
            audio.PlayOneShot(AudioClip.Create("c", 100, 1, 8000, false));
            Assert.IsNull(audio.Source);
            Assert.AreEqual(1, audio.PlayCount);
        }
    }
}
