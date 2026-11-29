using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Core;
using G03.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    [InitializeOnLoad]
    public static class G03UnityChecks
    {
        private const string ActiveKey = "G03.QA.Active";
        private static int stage, frame;
        private static double started, next;
        private static readonly List<string> passed = new List<string>();
        private static readonly List<string> errors = new List<string>();
        private static string root { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }
        private static string qaDirectory { get { return Path.Combine(root, "Library", "G03QA"); } }

        [Serializable] private sealed class Report
        {
            public string timestampUtc, editorVersion, mode;
            public bool success;
            public string[] checks, errors;
        }

        static G03UnityChecks()
        {
            if (SessionState.GetBool(ActiveKey, false))
                EditorApplication.delayCall += Attach;
        }

        public static void RunEditChecks()
        {
            passed.Clear(); errors.Clear();
            try
            {
                passed.AddRange(G03CoreChecks.Run());
                string dir = Path.Combine(qaDirectory, "storage-" + Guid.NewGuid().ToString("N"));
                var store = new SaveStore(dir);
                var s = new CareerSession(new CareerProfile());
                Expect(store.Save(s), "initial save");
                Expect(store.Load().Phase == MatchPhase.Career, "initial career JSON round trip");
                s.StartMatch(); s.Fire(new Point2(-24,-8)); s.Advance(.2);
                Expect(store.Save(s), "save active flight");
                var restored = store.Load();
                Expect(restored.Phase == MatchPhase.Aiming && !restored.Shot.Fired, "interrupted flight replay");
                s.Advance(8); store.Save(s); restored = store.Load();
                Expect(restored.Phase == MatchPhase.ShotResult && restored.Goals == s.Goals, "committed result JSON round trip");
                s.ContinuePosition(); s.Advance(16); s.ContinuePosition(); s.OpenInterview();
                store.Save(s); restored = store.Load();
                Expect(restored.Phase == MatchPhase.Interview, "interview JSON round trip");
                restored.FinishInterview(false); int coins = restored.Career.coins;
                Expect(store.Save(restored), "settled save");
                restored = store.Load();
                Expect(restored.Career.coins == coins && restored.Career.matches == 1 && !restored.FinishInterview(false), "no duplicate after disk reload");
                passed.Add("Unity JsonUtility + actual disk: career, flight, result, interview and settled reward round trips");

                string file = Path.Combine(dir, "g03-career-v1.json");
                File.WriteAllText(file, "{invalid-json");
                restored = store.Load();
                Expect(restored.Phase == MatchPhase.Interview && store.Notice.Contains("yedek"), "valid backup fallback");
                passed.Add("Malformed primary JSON recovers last valid backup");
                // Dedicated second directory: simulate a completed temp write before a first rename.
                string tempDir = Path.Combine(qaDirectory, "temp-" + Guid.NewGuid().ToString("N"));
                var tempStore = new SaveStore(tempDir); tempStore.Save(new CareerSession(new CareerProfile()));
                string tempFile = Path.Combine(tempDir, "g03-career-v1.json");
                File.Move(tempFile, tempFile + ".tmp");
                Expect(tempStore.Load().Phase == MatchPhase.Career && tempStore.Notice.Contains("kurtarıldı"), "interrupted rename recovery");
                passed.Add("Interrupted first-write rename recovers checksummed temporary file");
                File.WriteAllText(tempFile + ".tmp", "{}");
                File.WriteAllText(tempFile, "{\"payload\":\"{}\",\"checksum\":\"wrong\"}");
                var fresh = tempStore.Load();
                Expect(fresh.Career.matches == 0 && tempStore.Notice.Contains("okunamadı"), "corrupt save safe fallback");
                Expect(Directory.GetFiles(tempDir, "*.unreadable-*").Length == 1, "corrupt original quarantined");
                passed.Add("Invalid checksum rejected; unreadable save quarantined; fresh career opens");
                EditorSceneManager.OpenScene("Assets/G03/Scenes/G03.unity");
                Expect(EditorSceneManager.GetActiveScene().path == "Assets/G03/Scenes/G03.unity", "entry scene opens");
                Expect(EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].enabled, "scene registered");
                passed.Add("G03 scene loads and is registered in build settings");
                WriteReport("edit", true);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { errors.Add(e.ToString()); WriteReport("edit", false); Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void StartPlayChecks()
        {
            EditorSceneManager.OpenScene("Assets/G03/Scenes/G03.unity");
            // Let startup delay calls (including Search database creation) finish before a domain reload.
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += BeginWhenReady;
        }

        private static void BeginWhenReady()
        {
            if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= BeginWhenReady;
            SessionState.SetBool(ActiveKey, true);
            EditorApplication.isPlaying = true;
            Attach();
        }

        private static void Attach()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            stage = 0; started = EditorApplication.timeSinceStartup; next = started + 1;
            passed.Clear(); errors.Clear();
        }

        private static void OnLog(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message + "\n" + stack); }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .15;
            try
            {
                if (EditorApplication.timeSinceStartup - started > 90) throw new Exception("Play Mode timeout at stage " + stage);
                var app = UnityEngine.Object.FindAnyObjectByType<G03Application>();
                Expect(app != null, "runtime bootstrap");
                var s = (CareerSession)Get(app, "session");
                if (stage == 0)
                {
                    // Redirect to a dedicated test save BEFORE any interaction: preserve the player's career.
                    Set(app, "session", new CareerSession(new CareerProfile()));
                    Set(app, "saves", new SaveStore(Path.Combine(qaDirectory, "play-" + Guid.NewGuid().ToString("N"))));
                    Set(app, "suspended", false);
                    var overlay = (RectTransform)Get(app, "overlay");
                    if (overlay) { UnityEngine.Object.Destroy(overlay.gameObject); Set(app, "overlay", null); }
                    Invoke(app, "Render");
                    frame = Time.frameCount;
                    passed.Add("Runtime bootstrap creates career screen, Canvas and EventSystem");
                    Click("MAÇA BAŞLA  >"); stage++;
                }
                else if (stage == 1)
                {
                    Expect(Time.frameCount > frame + 1, "game advances frames");
                    Expect(s.Phase == MatchPhase.Aiming && s.PositionIndex == 0, "first position");
                    var pitch = UnityEngine.Object.FindAnyObjectByType<PitchGraphic>();
                    Point2 target = new Point2(94,26) - s.Shot.Position;
                    Drag(pitch, target * (-24 / target.Length));
                    Expect(s.Phase == MatchPhase.Flight, "pointer release fires shot");
                    passed.Add("Real uGUI pointer handlers accept pull-back and release into Flight");
                    stage++;
                }
                else if (stage == 2 && s.Phase == MatchPhase.ShotResult)
                {
                    Expect(s.LastOutcome != ShotOutcome.None, "first result");
                    passed.Add("First shot advances in real Play Mode and reaches terminal result");
                    Click("SONRAKİ POZİSYON"); stage++;
                }
                else if (stage == 3)
                {
                    Expect(s.PositionIndex == 1 && s.Phase == MatchPhase.Aiming, "second position");
                    var pitch = UnityEngine.Object.FindAnyObjectByType<PitchGraphic>();
                    Point2 target = new Point2(94,39) - s.Shot.Position;
                    Drag(pitch, target * (-24 / target.Length)); stage++;
                }
                else if (stage == 4 && s.Phase == MatchPhase.ShotResult)
                { Click("MAÇ ÖZETİ"); stage++; }
                else if (stage == 5)
                {
                    Expect(s.Phase == MatchPhase.Summary, "summary");
                    Click("RÖPORTAJA GEÇ"); stage++;
                }
                else if (stage == 6)
                {
                    Expect(s.Phase == MatchPhase.Interview, "interview");
                    Click("Takım güveni +4", true); stage++;
                }
                else if (stage == 7)
                {
                    Expect(s.Phase == MatchPhase.Career && s.Career.matches == 1 && s.Career.trust == 54, "career reward");
                    Expect(!s.FinishInterview(true), "duplicate interview blocked");
                    passed.Add("Two positions -> summary -> interview -> career through actual UI button callbacks");
                    Click("MAÇA BAŞLA  >"); stage++;
                }
                else if (stage == 8)
                {
                    Expect(s.Goals == 0 && s.Career.matches == 1, "new match counter split");
                    Invoke(app, "Pause");
                    Expect((bool)Get(app, "suspended"), "paused");
                    frame = Time.frameCount;
                    SessionState.SetFloat("G03.QA.PauseTime", (float)s.Shot.Time);
                    stage++; next += .5;
                }
                else if (stage == 9)
                {
                    Expect(Math.Abs(s.Shot.Time - SessionState.GetFloat("G03.QA.PauseTime", -1)) < .001, "pause freezes shot timer");
                    Click("DEVAM ET");
                    Expect(!(bool)Get(app, "suspended"), "resume");
                    passed.Add("Next match resets match counters; pause freezes simulation and resume unlocks it");
                    Expect(errors.Count == 0, "no Unity error/exception logs");
                    CompletePlay(true);
                }
            }
            catch (Exception e) { errors.Add(e.ToString()); CompletePlay(false); }
        }

        private static void Drag(PitchGraphic pitch, Point2 pull)
        {
            Expect(pitch != null && EventSystem.current != null, "pitch and event system");
            Point2 ball = pitch.Session.Shot.Position;
            Vector2 from = RectTransformUtility.WorldToScreenPoint(null, pitch.transform.TransformPoint(pitch.Project(ball)));
            Vector2 to = RectTransformUtility.WorldToScreenPoint(null, pitch.transform.TransformPoint(pitch.Project(ball + pull)));
            var data = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = from };
            ExecuteEvents.Execute(pitch.gameObject, data, ExecuteEvents.pointerDownHandler);
            data.position = to;
            ExecuteEvents.Execute(pitch.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(pitch.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        private static void Click(string text, bool contains = false)
        {
            foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!button.gameObject.activeInHierarchy) continue;
                Text label = button.GetComponentInChildren<Text>();
                if (label && (contains ? label.text.Contains(text) : label.text == text)) { button.onClick.Invoke(); return; }
            }
            throw new Exception("Button not found: " + text);
        }

        private static object Get(object o, string field) { return o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o); }
        private static void Set(object o, string field, object value) { o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value); }
        private static void Invoke(object o, string method) { o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, null); }
        private static void Expect(bool condition, string description) { if (!condition) throw new Exception("FAIL: " + description); }

        private static void CompletePlay(bool success)
        {
            SessionState.SetBool(ActiveKey, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            WriteReport("play", success);
            EditorApplication.Exit(success ? 0 : 1);
        }

        private static void WriteReport(string mode, bool success)
        {
            var report = new Report { timestampUtc = DateTime.UtcNow.ToString("o"), editorVersion = Application.unityVersion,
                mode = mode, success = success, checks = passed.ToArray(), errors = errors.ToArray() };
            string path = Path.Combine(root, "Tools", "unity-" + mode + "-results.json");
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log("G03 " + mode + ": " + (success ? "PASS" : "FAIL") + " / " + passed.Count + " checks. " + path);
        }
    }
}
