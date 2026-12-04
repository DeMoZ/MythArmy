using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MythArmy.Benchmarks
{
    public static class WebGLBuildTools
    {
        const string StressScenePath = "Assets/Benchmarks/StressScene.unity";
        const string DevScenePath = "Assets/Dev/DevScene.unity";

        [MenuItem("MythArmy/Build WebGL Stress")]
        public static void BuildStress()
        {
            Build(StressScenePath, "Builds/WebGL-Stress");
        }

        [MenuItem("MythArmy/Build WebGL Dev")]
        public static void BuildDev()
        {
            Build(DevScenePath, "Builds/WebGL-Dev");
        }

        public static void BuildAll()
        {
            Build(StressScenePath, "Builds/WebGL-Stress");
            Build(DevScenePath, "Builds/WebGL-Dev");
        }

        public static void BuildAndroid()
        {
            BuildMobile(DevScenePath, "Builds/Android-Dev/MythArmy.apk", BuildTarget.Android, BuildTargetGroup.Android);
        }

        public static void BuildIOS()
        {
            BuildMobile(DevScenePath, "Builds/iOS-Dev", BuildTarget.iOS, BuildTargetGroup.iOS);
        }

        static void BuildMobile(string scene, string path, BuildTarget target, BuildTargetGroup group)
        {
            var previous = EditorUserBuildSettings.activeBuildTarget;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"{target} build {path}: {report.summary.result}, {report.summary.totalErrors} errors");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }

        static void Build(string scene, string path)
        {
            var format = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            try
            {
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { scene },
                    locationPathName = path,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"WebGL build {path}: {report.summary.result}, {report.summary.totalErrors} errors");
                if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
                {
                    EditorApplication.Exit(1);
                }
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = format;
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }
    }
}
