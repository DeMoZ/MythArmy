using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MythArmy.Editor
{
    public static class SampleContentBuilder
    {
        const string Dir = "Packages/com.kruchaang.mytharmy/Content/Dev";

        [MenuItem("MythArmy/Create Sample Content")]
        public static void Create()
        {
            var paths = new List<string>();
            var clips = new List<AudioClip>();
            foreach (var file in Directory.GetFiles(Dir, "*.mp3", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                paths.Add(assetPath.Substring(Dir.Length + 1));
                clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath));
            }

            var assetFile = $"{Dir}/SampleContent.asset";
            var content = AssetDatabase.LoadAssetAtPath<SampleContent>(assetFile);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<SampleContent>();
                AssetDatabase.CreateAsset(content, assetFile);
            }

            content.Base = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Dir}/sample-base.json");
            content.Progress = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Dir}/sample-progress.json");
            content.MediaPaths = paths.ToArray();
            content.Clips = clips.ToArray();
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
        }
    }
}
