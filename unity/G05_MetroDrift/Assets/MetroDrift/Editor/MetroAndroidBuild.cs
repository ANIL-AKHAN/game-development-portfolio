using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroAndroidBuild
    {
        [Serializable]
        sealed class Result
        {
            public string unityVersion, version, utc, path, package, architecture, signing, result, error;
            public int versionCode,minSdk, targetSdk, errors, warnings,pixelLightCount,qualityLevel;
            public bool optimizedFramePacing;
            public long bytes;
            public double seconds;
        }

        [MenuItem("Metro Drift/Build/Android APK")]
        public static void Build()
        {
            MetroReleaseSettings.Apply();
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputDirectory = Path.Combine(root, "Builds", "Android-1.5.0");
            string output = Path.Combine(outputDirectory, "MetroDrift.apk");
            string stagingDirectory = Path.Combine(outputDirectory, ".build");
            string stagedApk = Path.Combine(stagingDirectory, "MetroDrift.apk");
            string reportDirectory = Path.Combine(root, "QA");
            Directory.CreateDirectory(reportDirectory);

            var android = NamedBuildTarget.Android;
            var backend = PlayerSettings.GetScriptingBackend(android);
            var architectures = PlayerSettings.Android.targetArchitectures;
            var targetSdk = PlayerSettings.Android.targetSdkVersion;
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            int qualityLevel=QualitySettings.GetQualityLevel();
            bool customKeystore = PlayerSettings.Android.useCustomKeystore;
            bool splitBinary = PlayerSettings.Android.splitApplicationBinary;
            bool appBundle = EditorUserBuildSettings.buildAppBundle;
            bool exportProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var result = new Result
            {
                unityVersion = Application.unityVersion,
                version = PlayerSettings.bundleVersion,
                versionCode = PlayerSettings.Android.bundleVersionCode,
                optimizedFramePacing = PlayerSettings.Android.optimizedFramePacing,
                utc = DateTime.UtcNow.ToString("o"),
                path = output,
                package = PlayerSettings.GetApplicationIdentifier(android),
                architecture = "arm64-v8a",
                signing = "Unity default debug keystore",
                minSdk = (int)PlayerSettings.Android.minSdkVersion,
                targetSdk = 36
            };

            try
            {
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Android Build Support is unavailable.");
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new InvalidOperationException("Switch the active build profile to Android or start Unity with -buildTarget Android.");
                if (!File.Exists(Path.Combine(root, MetroProjectSetup.ScenePath)))
                    throw new FileNotFoundException("MetroStation scene is missing.", MetroProjectSetup.ScenePath);

                Directory.CreateDirectory(stagingDirectory);
                File.Delete(stagedApk);
                try
                {
                    PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
                    // The project's Android default is Medium. Keep one per-pixel
                    // light; neon identity comes from emission, not extra lights.
                    QualitySettings.SetQualityLevel(2,false);
                    result.qualityLevel=QualitySettings.GetQualityLevel();result.pixelLightCount=QualitySettings.pixelLightCount;
                    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                    PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)result.targetSdk;
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                    PlayerSettings.Android.useCustomKeystore = false;
                    PlayerSettings.Android.splitApplicationBinary = false;
                    EditorUserBuildSettings.buildAppBundle = false;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

                    var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                    {
                        scenes = new[] { MetroProjectSetup.ScenePath },
                        locationPathName = stagedApk,
                        target = BuildTarget.Android,
                        options = BuildOptions.CompressWithLz4
                    }).summary;
                    result.result = summary.result.ToString();
                    result.errors = (int)summary.totalErrors;
                    result.warnings = (int)summary.totalWarnings;
                    result.seconds = summary.totalTime.TotalSeconds;
                    if (summary.result != BuildResult.Succeeded || !File.Exists(stagedApk))
                        throw new InvalidOperationException("Unity did not produce a successful APK build.");
                }
                finally
                {
                    PlayerSettings.SetScriptingBackend(android, backend);
                    QualitySettings.SetQualityLevel(qualityLevel,false);
                    PlayerSettings.Android.targetArchitectures = architectures;
                    PlayerSettings.Android.targetSdkVersion = targetSdk;
                    PlayerSettings.defaultInterfaceOrientation = orientation;
                    PlayerSettings.Android.useCustomKeystore = customKeystore;
                    PlayerSettings.Android.splitApplicationBinary = splitBinary;
                    EditorUserBuildSettings.buildAppBundle = appBundle;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = exportProject;
                    AssetDatabase.SaveAssets();
                }

                result.bytes = new FileInfo(stagedApk).Length;
                if (result.bytes == 0)
                    throw new InvalidOperationException("Unity produced an empty APK.");
                if (File.Exists(output))
                    File.Replace(stagedApk, output, null);
                else
                    File.Move(stagedApk, output);
                Debug.Log("METRO_ANDROID_READY " + output);
            }
            catch (Exception exception)
            {
                result.result = BuildResult.Failed.ToString();
                result.errors = Math.Max(result.errors, 1);
                result.error = exception.ToString();
                throw;
            }
            finally
            {
                File.WriteAllText(Path.Combine(reportDirectory, "e4-android-1.5.0-build.json"), JsonUtility.ToJson(result, true));
            }
        }
    }
}
