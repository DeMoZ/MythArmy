using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MythArmy.Web
{
    public static class WebSiteBuild
    {
        const string ScenePath = "Assets/Web/Main.unity";
        const string OutputPath = "Builds/WebGL/MythArmy";

        [MenuItem("MythArmy/Build/WebGL Site")]
        public static void Build()
        {
            Run();
        }

        public static void BuildFromCommandLine()
        {
            EditorApplication.Exit(Run() ? 0 : 1);
        }

        static bool Run()
        {
            if (Directory.Exists(OutputPath))
            {
                Directory.Delete(OutputPath, true);
            }

            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"WebGL site build {OutputPath}: {report.summary.result}, {report.summary.totalErrors} errors");
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}
