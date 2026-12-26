using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythArmy.Dev
{
    public static class DevSceneTools
    {
        const string ScenePath = "Assets/Dev/DevScene.unity";
        const string EntryPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyEntry.prefab";
        const string QuestionPanelPath = "Packages/com.kruchaang.mytharmy/Content/QuestionPanel.prefab";
        const string SamplePath = "Packages/com.kruchaang.mytharmy/Content/Dev/SampleContent.asset";
        const string ThemePath = "Packages/com.kruchaang.mytharmy/Content/MythArmyTheme.asset";
        const string CsvPath = "Packages/com.kruchaang.mytharmy/Content/Localization/MythArmy.csv";
        const string ConfigPath = "Packages/com.kruchaang.mytharmy/Content/MythArmyConfig.asset";
        const string RegularFont = "Packages/com.kruchaang.mytharmy/Content/Fonts/NotoSansThaiLooped-Regular.ttf";
        const string BoldFont = "Packages/com.kruchaang.mytharmy/Content/Fonts/NotoSansThaiLooped-Bold.ttf";
        const string RegularAsset = "Packages/com.kruchaang.mytharmy/Content/Fonts/NotoSansThaiLooped-Regular SDF.asset";
        const string BoldAsset = "Packages/com.kruchaang.mytharmy/Content/Fonts/NotoSansThaiLooped-Bold SDF.asset";

        public static void ImportTmpEssentials()
        {
            var package = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            AssetDatabase.ImportPackage(Path.GetFullPath(package), false);
            AssetDatabase.Refresh();
        }

        public static void CreateLocalizationSettings()
        {
            const string path = "Packages/com.kruchaang.mytharmy/Editor/MythArmyLocalizationSettings.asset";
            if (AssetDatabase.LoadAssetAtPath<MythArmyLocalizationSettings>(path) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MythArmyLocalizationSettings>(), path);
                AssetDatabase.SaveAssets();
            }
        }

        public static void CreateFonts()
        {
            Create(RegularFont, RegularAsset);
            Create(BoldFont, BoldAsset);
            AssetDatabase.SaveAssets();
        }

        static void Create(string fontPath, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
            {
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = $"{asset.name} Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTextures[0].name = $"{asset.name} Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            EditorUtility.SetDirty(asset);
        }

        [MenuItem("MythArmy/Create Dev Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
            cameraObject.tag = "MainCamera";
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
            var bootstrap = new GameObject("DevBootstrap").AddComponent<DevBootstrap>();
            var so = new SerializedObject(bootstrap);
            so.FindProperty("entryPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EntryPath);
            so.FindProperty("questionPanelPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(QuestionPanelPath);
            so.FindProperty("sampleContent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SampleContent>(SamplePath);
            so.FindProperty("theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameTheme>(ThemePath);
            so.FindProperty("gameRoot").objectReferenceValue = rootRect;
            so.FindProperty("localizationCsv").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvPath);
            so.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MythArmyConfig>(ConfigPath);
            so.FindProperty("thaiRegular").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RegularAsset);
            so.FindProperty("thaiBold").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldAsset);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
