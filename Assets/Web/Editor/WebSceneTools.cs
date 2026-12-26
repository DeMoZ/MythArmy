using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythArmy.Web
{
    public static class WebSceneTools
    {
        const string ScenePath = "Assets/Web/Main.unity";
        const string AppPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyApp.prefab";
        const string EntryPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyEntry.prefab";
        const string QuestionPanelPath = "Packages/com.kruchaang.mytharmy/Content/QuestionPanel.prefab";
        const string SamplePath = "Packages/com.kruchaang.mytharmy/Content/Dev/SampleContent.asset";
        const string ConfigPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyConfig.asset";
        const string CsvPath = "Packages/com.kruchaang.mytharmy/Content/Localization/MythArmy.csv";
        const string ThemePath = "Packages/com.kruchaang.mytharmy/Content/MythArmyTheme.asset";

        [MenuItem("MythArmy/Create Web Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.07f, 0.18f);
            cameraObject.tag = "MainCamera";
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2160f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            var root = new GameObject("GameRoot", typeof(RectTransform));
            root.transform.SetParent(canvasObject.transform, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            var bootstrap = new GameObject("AppBootstrap").AddComponent<AppBootstrap>();
            var so = new SerializedObject(bootstrap);
            so.FindProperty("appPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(AppPath);
            so.FindProperty("entryPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EntryPath);
            so.FindProperty("questionPanelPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(QuestionPanelPath);
            so.FindProperty("sampleContent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SampleContent>(SamplePath);
            so.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(ConfigPath);
            so.FindProperty("gameRoot").objectReferenceValue = rootRect;
            so.FindProperty("localizationCsv").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvPath);
            so.FindProperty("theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameTheme>(ThemePath);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
