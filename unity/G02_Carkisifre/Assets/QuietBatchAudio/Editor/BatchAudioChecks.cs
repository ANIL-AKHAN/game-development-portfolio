using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DemoTools.Editor
{
    public static class BatchAudioChecks
    {
        [Serializable] sealed class Report
        {
            public string utc, project;
            public bool batchMode, success;
            public float startupVolume, finalVolume;
            public string[] checks, errors;
        }

        // Run once in batch mode and once in an interactive Editor launched hidden.
        // No scenes, sources, PlayerPrefs or player save files are changed.
        public static void Run()
        {
            var passed = new List<string>();
            var errors = new List<string>();
            float original = AudioListener.volume;
            void Check(bool ok, string name)
            {
                if (!ok) throw new Exception(name);
                passed.Add(name);
            }
            try
            {
                Check(!Application.isBatchMode || original == 0f, "Editor startup automatically mutes batch output");
                foreach (float requested in new[] { 0f, .37f, 1f })
                    Check(BatchAudioPolicy.ForCurrentMode(requested) == (Application.isBatchMode ? 0f : requested),
                        "Sound preference " + requested + " respects the current launch mode");
                var apply = typeof(BatchAudioPolicy).GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic);
                var hook = apply.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                Check(hook != null && hook.loadType == RuntimeInitializeLoadType.BeforeSceneLoad,
                    "Player startup policy runs before scene audio initialization");
                AudioListener.volume = .37f;
                apply.Invoke(null, null);
                Check(Mathf.Approximately(AudioListener.volume, Application.isBatchMode ? 0f : .37f),
                    Application.isBatchMode ? "Batch output stays muted after a requested volume change" : "Normal play preserves the existing sound volume");
            }
            catch (Exception error) { errors.Add(error.ToString()); }
            finally { if (!Application.isBatchMode) AudioListener.volume = original; }
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-audioPolicyReport");
            string path = flag >= 0 && flag + 1 < args.Length ? args[flag + 1] : Path.GetFullPath("Temp/batch-audio-checks.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(new Report {
                utc = DateTime.UtcNow.ToString("o"), project = Application.dataPath,
                batchMode = Application.isBatchMode, success = errors.Count == 0,
                startupVolume = original, finalVolume = AudioListener.volume,
                checks = passed.ToArray(), errors = errors.ToArray()
            }, true));
            EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
        }
    }
}
