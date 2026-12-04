using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MythArmy.Dev
{
    public static class DevPlayCheckTools
    {
        public static void RunBatch()
        {
            PlayerPrefs.DeleteKey("MythArmy.Dev.Save");
            EditorSceneManager.OpenScene("Assets/Dev/DevScene.unity");
            new GameObject("DevPlayCheck").AddComponent<DevPlayCheck>();
            EditorApplication.EnterPlaymode();
        }
    }
}
