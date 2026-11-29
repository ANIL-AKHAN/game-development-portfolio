using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace G03.Editor
{
    public static class G03WindowsBuild
    {
        [MenuItem("G03/Windows oyununu derle")]
        public static void Build()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string directory = Path.Combine(root, "Builds", "Windows");
            Directory.CreateDirectory(directory);
            PlayerSettings.productName = "New Star Legacy";
            PlayerSettings.defaultScreenWidth = 430;
            PlayerSettings.defaultScreenHeight = 860;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            // Avoid Windows.Gaming.Input initialization stalls on this Windows setup.
            PlayerSettings.windowsGamepadBackendHint = WindowsGamepadBackendHint.WindowsGamepadBackendHintXInput;
            // Prefer the compatible renderer on the Windows machine used for this demo.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/G03/Scenes/G03.unity" },
                locationPathName = Path.Combine(directory, "G03_NewStarLegacy.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            var summary = new WindowsBuildReport {
                unityVersion = Application.unityVersion,
                result = report.summary.result.ToString(),
                errors = report.summary.totalErrors, warnings = report.summary.totalWarnings,
                bytes = (long)report.summary.totalSize, seconds = report.summary.totalTime.TotalSeconds
            };
            File.WriteAllText(Path.Combine(root, "Tools/windows-build-results.json"), JsonUtility.ToJson(summary, true));
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("G03 Windows build failed. See Tools/windows-build-results.json.");
            Debug.Log("G03 Windows build succeeded: " + directory);
        }

        [Serializable] private sealed class WindowsBuildReport
        {
            public string unityVersion, result;
            public int errors, warnings;
            public long bytes;
            public double seconds;
        }
    }
}
