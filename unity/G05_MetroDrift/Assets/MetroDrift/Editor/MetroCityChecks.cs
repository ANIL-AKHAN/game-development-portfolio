using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Focused independent city acceptance. The root owns invoking the Editor.
    [InitializeOnLoad] public static partial class MetroCityChecks
    {
        const string ActiveKey = "MetroDrift.QA.CityMotion";
        const string ModeKey = "MetroDrift.QA.CityMode";
        static readonly List<string> Checks = new List<string>(), Images = new List<string>(), Errors = new List<string>();
        static double started;
        static bool busy;
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "QA"));
        [Serializable] sealed class Report
        {
            public string utc, unityVersion, mode;
            public bool success;
            public string[] checks, images, errors;
        }
        static MetroCityChecks()
        { if (SessionState.GetBool(ActiveKey, false)) EditorApplication.delayCall += Attach; }
        public static void RunMotion()
        { Begin("motion"); }
        public static void RunLook()
        { Begin("look"); }
        public static void RunLookOnly()
        { Begin("look-only"); }
        public static void RunCueScene()
        { Begin("cue-scene"); }
        public static void RunTrainingScene()
        { Begin("training-scene"); }
        public static void RunCityTricksScene()
        { Begin("city-tricks"); }
        public static void RunCityReplayOnly()
        { Begin("city-replay-only"); }
        public static void RunMasteryScene()
        { Begin("mastery-scene"); }
        public static void RunCityRoutesScene()
        { Begin("city-routes-scene"); }
        public static void RunCityFeedbackScene()
        { Begin("city-feedback-scene"); }
        static void Begin(string mode)
        {
            busy = false; Checks.Clear(); Images.Clear(); Errors.Clear();
            SessionState.SetString(ModeKey, mode);
            SessionState.SetBool(ActiveKey, true);
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            EditorApplication.EnterPlaymode(); Attach();
        }
        static void Attach()
        {
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
        }
        static void Log(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Errors.Add(message + "\n" + stack); }
        static void Tick()
        {
            if (busy) return;
            if (EditorApplication.timeSinceStartup - started > 120)
            { Finish(new TimeoutException("P1 motion startup timed out")); return; }
            if (!EditorApplication.isPlaying) return;
            var game = Object.FindAnyObjectByType<MetroGame>();
            if (!game || !game.presentation) return;
            busy = true;
            try
            {
                game.QaMode = true;
                if (Application.isBatchMode) Check(AudioListener.volume == 0, "P1 batch audio is muted after Play reload");
                if (SessionState.GetString(ModeKey, "motion") == "look") { MotionScene(game); LookScene(game); }
                else if (SessionState.GetString(ModeKey, "motion") == "look-only") LookScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "cue-scene") FairnessScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "training-scene") TrainingScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "city-tricks") CityTricksScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "city-replay-only") CityReplayOnly(game);
                else if (SessionState.GetString(ModeKey, "motion") == "mastery-scene") MasteryScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "city-routes-scene") CityRoutesScene(game);
                else if (SessionState.GetString(ModeKey, "motion") == "city-feedback-scene") Checks.AddRange(MetroCityFeedbackChecks.Scene(game,name=>CaptureHud(game,name)));
                else MotionScene(game);
                if (Application.isBatchMode) Check(AudioListener.volume == 0, "P1 batch audio remains muted after real movement/render checks");
                Finish(null);
            }
            catch (Exception exception) { Finish(exception); }
        }
        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        static void Check(bool condition, string message)
        { Require(condition, message); Checks.Add(message); }
        static void Capture(Camera camera, string name)
        {
            const int width = 780, height = 1688;
            var previous = camera.targetTexture; var active = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                var pixels = texture.GetPixels32(); int min = 255, max = 0;
                for (int i = 0; i < pixels.Length; i += 131)
                { min = Math.Min(min, pixels[i].r); max = Math.Max(max, pixels[i].r); }
                Require(max - min > 30, "P1 blank capture: " + name);
                Directory.CreateDirectory(Output); File.WriteAllBytes(Path.Combine(Output, name), texture.EncodeToPNG()); Images.Add(name);
            }
            finally
            { camera.targetTexture = previous; RenderTexture.active = active; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(texture); }
        }
        static void Finish(Exception exception)
        {
            string mode = SessionState.GetString(ModeKey, "motion");
            SessionState.SetBool(ActiveKey, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
            SessionState.EraseString(ModeKey);
            if (exception != null) Errors.Add(exception.ToString());
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, (mode == "city-feedback-scene" ? "p7-" : mode == "city-routes-scene" ? "p6-" : mode == "mastery-scene" ? "p5-" : mode == "city-tricks" || mode == "city-replay-only" ? "p4-" : mode == "training-scene" ? "p3-" : mode == "cue-scene" ? "p2-" : "p1-") + mode + "-results.json"), JsonUtility.ToJson(new Report
            {
                utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                mode = "Focused real Unity Play Mode / " + mode + ", not physical Android or FPS acceptance",
                success = Errors.Count == 0, checks = Checks.ToArray(), images = Images.ToArray(), errors = Errors.ToArray()
            }, true));
            if (Application.isBatchMode) EditorApplication.Exit(Errors.Count == 0 ? 0 : 1);
            else if (exception != null) throw exception;
        }
    }
}
