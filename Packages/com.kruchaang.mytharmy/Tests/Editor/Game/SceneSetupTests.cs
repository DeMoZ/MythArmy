using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MythArmy.Game.Tests
{
    public class SceneSetupTests
    {
        [TestCase("Assets/Web/Main.unity")]
        [TestCase("Assets/Dev/DevScene.unity")]
        public void MainAndDevScenes_HaveAnAudioListener(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var count = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    count += root.GetComponentsInChildren<AudioListener>(true).Length;
                }

                Assert.AreEqual(1, count);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
        [Test]
        public void UnitySplashScreen_IsDisabled()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
        }
    }
}
