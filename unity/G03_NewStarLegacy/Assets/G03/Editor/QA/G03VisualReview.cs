using System;
using System.IO;
using System.Reflection;
using G03.Core;
using G03.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Editor
{
    // Explicit batch entry point. Captures actual uGUI through an offscreen camera;
    // it does not open a desktop window or use EndOfFrame in batchmode.
    [InitializeOnLoad]
    public static class G03VisualReview
    {
        private const string Key = "G03.VisualReview.Active";
        private static double deadline;
        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static G03VisualReview()
        {
            if (SessionState.GetBool(Key, false)) Attach();
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/G03/Scenes/G03.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
            Attach();
        }

        private static void Attach()
        {
            deadline = EditorApplication.timeSinceStartup + 60;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            var app = UnityEngine.Object.FindAnyObjectByType<G03Application>();
            if (!app && EditorApplication.timeSinceStartup < deadline) return;
            EditorApplication.update -= Tick;
            SessionState.SetBool(Key, false);
            try
            {
                if (!app) throw new Exception("Runtime bootstrap timeout");
                Set(app, "suspended", true);
                Set(app, "saves", new SaveStore(Path.Combine(Root, "Library/G03QA/visual-" + Guid.NewGuid().ToString("N"))));
                var overlay = (RectTransform)Get(app, "overlay");
                if (overlay) { overlay.gameObject.SetActive(false); UnityEngine.Object.DestroyImmediate(overlay.gameObject); Set(app, "overlay", null); }
                var session = new CareerSession(new CareerProfile());
                Set(app, "session", session); Render(app);
                Capture(app, "career", 430, 860);
                session.StartMatch(); Render(app);
                Capture(app, "aim", 430, 860); Capture(app, "aim-small", 360, 640);
                Point2 direction = new Point2(94, 26) - session.Shot.Position;
                session.Fire(direction * (-24 / direction.Length)); session.Advance(.36); Render(app);
                Capture(app, "windup", 430, 860);
                session.Advance(.18); Render(app); Capture(app, "kick", 430, 860);
                // Find a genuine saved shot, then sample its original deterministic animation.
                double arrival = 0;
                for (double y = 23; y <= 41; y += .25)
                {
                    var candidate = new CareerSession(new CareerProfile()); candidate.StartMatch();
                    direction = new Point2(94, y) - candidate.Shot.Position;
                    candidate.Fire(direction * (-24 / direction.Length));
                    double target;
                    if (ShotMotion.GoalArrival(candidate.Shot, out arrival, out target) &&
                        Math.Abs(target - ShotSimulation.KeeperY(arrival)) <= 3.2)
                    { session = candidate; break; }
                }
                session.Advance(arrival - .07); Set(app, "session", session); Render(app);
                if (!ShotMotion.Sample(session.Shot, 0).diveVisible) throw new Exception("Expected keeper dive");
                Capture(app, "dive", 430, 860);
                session.Advance(.10); Render(app);
                if (session.LastOutcome != ShotOutcome.Saved) throw new Exception("Expected saved shot");
                Capture(app, "catch", 430, 860);
                session.ContinuePosition(); Render(app); Capture(app, "position2", 430, 860);
                File.WriteAllText(Path.Combine(Root, "Tools/retro-b-visual-results.json"),
                    "{\"success\":true,\"method\":\"Unity Play Mode uGUI offscreen camera; scripted state samples\",\"timestampUtc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"captures\":8}");
                Debug.Log("G03 visual review: PASS / 8 captures");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                File.WriteAllText(Path.Combine(Root, "Tools/retro-b-visual-results.json"), "{\"success\":false}");
                EditorApplication.Exit(1);
            }
        }

        private static void Capture(G03Application app, string name, int width, int height)
        {
            var canvas = app.GetComponentInChildren<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var mode = canvas.renderMode; var worldCamera = canvas.worldCamera;
            var oldTarget = camera.targetTexture; int mask = camera.cullingMask;
            float distance = canvas.planeDistance; float scale = canvas.scaleFactor;
            bool scalerEnabled = scaler.enabled;
            Texture2D image = null;
            try
            {
                target.Create(); camera.targetTexture = target; camera.cullingMask = -1;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
                scaler.enabled = false;
                canvas.scaleFactor = Mathf.Sqrt((width / 430f) * (height / 860f));
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(Root, "Tools/retro-b-" + name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                canvas.renderMode = mode; canvas.worldCamera = worldCamera; canvas.planeDistance = distance;
                camera.targetTexture = oldTarget; camera.cullingMask = mask;
                canvas.scaleFactor = scale; scaler.enabled = scalerEnabled;
                Canvas.ForceUpdateCanvases();
                if (image) UnityEngine.Object.DestroyImmediate(image);
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static object Get(object obj, string name) => obj.GetType().GetField(name, Private).GetValue(obj);
        private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, Private).SetValue(obj, value);
        private static void Render(object obj)
        {
            obj.GetType().GetMethod("Render", Private).Invoke(obj, null);
            // Refresh timer/power labels while the scripted review keeps simulation suspended.
            obj.GetType().GetMethod("Update", Private).Invoke(obj, null);
        }
    }
}
