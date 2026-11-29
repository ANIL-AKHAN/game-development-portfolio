using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace G03.Editor
{
    public static class G03WebBuild
    {
        [MenuItem("G03/Localhost Web demosunu derle")]
        public static void Build()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string output = Path.Combine(root, "Builds", "WebLocal");
            Directory.CreateDirectory(output);
            PlayerSettings.productName = "New Star Legacy";
            PlayerSettings.defaultWebScreenWidth = 430;
            PlayerSettings.defaultWebScreenHeight = 860;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template = "PROJECT:G03Local";
            // UI and font resources are created at runtime; keep their native engine classes in this local demo.
            PlayerSettings.stripEngineCode = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/G03/Scenes/G03.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.Development
            });
            var summary = new WebBuildReport {
                unityVersion = Application.unityVersion,
                result = report.summary.result.ToString(),
                errors = report.summary.totalErrors,
                warnings = report.summary.totalWarnings,
                bytes = (long)report.summary.totalSize,
                seconds = report.summary.totalTime.TotalSeconds
            };
            File.WriteAllText(Path.Combine(root, "Tools", "web-build-results.json"), JsonUtility.ToJson(summary, true));
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("G03 Web build failed. Check Tools/web-build-results.json and Editor log.");
            Debug.Log("G03 Web build succeeded: " + output);
        }

        [Serializable] private sealed class WebBuildReport
        {
            public string unityVersion, result;
            public int errors, warnings;
            public long bytes;
            public double seconds;
        }
    }
}
