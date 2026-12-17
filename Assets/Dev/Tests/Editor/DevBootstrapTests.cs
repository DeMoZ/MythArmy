using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace MythArmy.Dev.Tests
{
    public class DevBootstrapTests
    {
        GameObject root;
        DevBootstrap bootstrap;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("bootstrap");
            bootstrap = root.AddComponent<DevBootstrap>();
            if (bootstrap.Services == null)
            {
                typeof(DevBootstrap).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bootstrap, null);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null)
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Destroy_DestroysAudioSource()
        {
            var audio = (LocalAudio)bootstrap.Services.Audio;
            audio.PlayOneShot(AudioClip.Create("c", 100, 1, 8000, false));
            var host = audio.Source.gameObject;
            typeof(DevBootstrap).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bootstrap, null);
            Assert.IsTrue(host == null);
        }

        [Test]
        public void Restart_DisposesOldAudio()
        {
            var audio = (LocalAudio)bootstrap.Services.Audio;
            audio.PlayOneShot(AudioClip.Create("c", 100, 1, 8000, false));
            var host = audio.Source.gameObject;
            Assert.Throws<System.ArgumentException>(() => bootstrap.Restart(null, "English"));
            Assert.IsTrue(host == null);
        }
    }
}
