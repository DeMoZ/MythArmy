using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MythArmy.Dev
{
    public static class DevPlayCheckTools
    {
        public static void RunRenderCheck()
        {
            PlayerPrefs.DeleteKey("MythArmy.Dev.Save");
            EditorSceneManager.OpenScene("Assets/Dev/DevScene.unity");
            new GameObject("DevRenderCheck").AddComponent<DevRenderCheck>();
            EditorApplication.EnterPlaymode();
        }

        public static void RunLayoutCheck()
        {
            PlayerPrefs.DeleteKey("MythArmy.Dev.Save");
            EditorSceneManager.OpenScene("Assets/Dev/DevScene.unity");
            new GameObject("DevLayoutCheck").AddComponent<DevLayoutCheck>();
            EditorApplication.EnterPlaymode();
        }

        public static void RunBatch()
        {
            var args = Environment.GetCommandLineArgs();
            var restart = Array.IndexOf(args, "-checkPhase") >= 0 && Array.IndexOf(args, "2") > Array.IndexOf(args, "-checkPhase");
            if (!restart)
            {
                PlayerPrefs.DeleteKey("MythArmy.Dev.Save");
            }

            EditorSceneManager.OpenScene("Assets/Dev/DevScene.unity");
            new GameObject("DevPlayCheck").AddComponent<DevPlayCheck>();
            EditorApplication.EnterPlaymode();
        }
    }
}
