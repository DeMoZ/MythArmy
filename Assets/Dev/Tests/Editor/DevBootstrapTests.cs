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

        [Test]
        public void DestroyInstance_KeepsQuestionPanelAlive()
        {
            var instanceGo = new GameObject("EntryInstance");
            var panelGo = new GameObject("QuestionPanel", typeof(RectTransform));
            var panel = panelGo.AddComponent<QuestionPanelView>();
            panelGo.transform.SetParent(instanceGo.transform, false);

            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(DevBootstrap).GetField("instance", flags).SetValue(bootstrap, instanceGo);
            typeof(DevBootstrap).GetField("questionPanel", flags).SetValue(bootstrap, panel);
            typeof(DevBootstrap).GetMethod("DestroyInstance", flags).Invoke(bootstrap, null);

            Assert.IsNotNull(panel);
            Assert.IsTrue(panel != null);
            Assert.IsFalse(panel.gameObject.activeSelf);
            Assert.AreSame(root.transform, panel.transform.parent);
            Object.DestroyImmediate(panelGo);
        }
    }
}
