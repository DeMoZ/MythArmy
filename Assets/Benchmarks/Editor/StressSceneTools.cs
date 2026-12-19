using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MythArmy.Benchmarks
{
    public static class StressSceneTools
    {
        const string ScenePath = "Assets/Benchmarks/StressScene.unity";
        const string MaterialPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyBatch.mat";

        [MenuItem("MythArmy/Create Stress Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.tag = "MainCamera";
            var go = new GameObject("StressBench");
            var bench = go.AddComponent<StressBench>();
            var so = new SerializedObject(bench);
            so.FindProperty("material").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
