using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    // Invoked by the root-owned isolated Play Mode runner. These are desktop
    // offscreen Unity checks, not measurements of a phone or human usability.
    public static class G03Pro3DChecks
    {
        private static readonly List<string> checks = new List<string>();
        private static readonly List<string> frames = new List<string>();
        private static string Root { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }
        private static void Check(bool ok, string label)
        { if (!ok) throw new Exception("Modern Pro 3D: " + label); checks.Add(label); }

        public static void Run(ModernApplication app)
        {
            checks.Clear(); frames.Clear();
            Check(Application.isPlaying, "Checks execute in Unity Play Mode");
            InterfaceFrames(app);
            WeatherAndProjection(app);
            ScenariosFraming(app);
            ReducedMotion(app);
            PointerAndMotion(app);
            NavigationLifetime(app);
            File.WriteAllText(Path.Combine(Root, "Tools/pro3d-results.json"), JsonUtility.ToJson(new Results {
                success = true, timestampUtc = DateTime.UtcNow.ToString("o"), editorVersion = Application.unityVersion,
                environment = "Unity Play Mode; desktop offscreen render; deterministic simulation; not physical device performance",
                checks = checks.ToArray(), screenshots = frames.ToArray()
            }, true));
        }

        private static void InterfaceFrames(ModernApplication app)
        {
            foreach (string tab in new[] { "Kariyer", "Telefon", "Sosyal", "Stil", "Merkez", "Antrenman", "Görevler" })
            {
                var match = new ModernMatch(new ModernProfile { matches = 1, coins = 1200, followers = 1200 });
                match.Paused = true; app.SetFixture(match, tab);
                Check(app.Tab == tab, "Page route remains available: " + tab);
                Capture(app, tab + "-430", 430, 860);
                Capture(app, tab + "-360", 360, 640);
                if (tab == "Kariyer" || tab == "Telefon" || tab == "Stil") Capture(app, tab + "-notched", 390, 844, true);
            }
        }

        private static ModernMatch Fixture(WeatherKind weather)
        {
            var match = new ModernMatch(new ModernProfile { chemistry = 65 });
            match.StartFixture(new ScenarioFixture { Id = "open-play", Seed = 2, Weather = weather });
            match.Advance(1.6); match.FirstTouch(0); match.Advance(.16);
            return match;
        }

        private static void Prepare(ModernApplication app)
        {
            app.Render();
            Canvas.ForceUpdateCanvases();
            foreach (ModernPitch pitch in app.GetComponentsInChildren<ModernPitch>()) pitch.Prepare3D();
            // Hero rendering is a visual component; invoke its optional public
            // preparation hook without making this acceptance file own that API.
            foreach (MonoBehaviour component in app.GetComponentsInChildren<MonoBehaviour>())
            {
                if (!component || component is ModernPitch || component is ModernApplication) continue;
                if (component.GetType().Name.IndexOf("Portrait", StringComparison.Ordinal) < 0 && component.GetType().Name.IndexOf("Hero", StringComparison.Ordinal) < 0 && component.GetType().Name.IndexOf("Backdrop", StringComparison.Ordinal) < 0) continue;
                MethodInfo method = component.GetType().GetMethod("Prepare3D", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                if (method != null) method.Invoke(component, null);
            }
        }

        private static void WeatherAndProjection(ModernApplication app)
        {
            var fingerprints = new HashSet<long>();
            foreach (WeatherKind weather in Enum.GetValues(typeof(WeatherKind)))
            {
                ModernMatch match = Fixture(weather); app.SetFixture(match); Prepare(app);
                ModernPitch pitch = app.Pitch; var stadium = pitch.Stadium;
                Check(stadium && stadium.SceneCamera && !stadium.SceneCamera.orthographic,
                    "Gameplay uses an actual perspective camera: " + weather);
                Check(stadium.TargetTexture && stadium.TargetTexture.IsCreated(), "Created 3D render target: " + weather);
                Check(stadium.GetComponentsInChildren<MeshRenderer>().Length >= 12, "3D scene contains rendered meshes: " + weather);
                string before = JsonUtility.ToJson(match.Capture()); double beforeTime = match.Time, beforeMotion = match.MotionTime;
                Vector3 beforeBall = new Vector3((float)match.BallX, (float)match.BallZ, (float)match.BallHeight);
                stadium.RenderFrame(2.1f, false);
                Check(JsonUtility.ToJson(match.Capture()) == before && match.Time == beforeTime && match.MotionTime == beforeMotion &&
                    beforeBall == new Vector3((float)match.BallX, (float)match.BallZ, (float)match.BallHeight), "Visual render cannot change match state: " + weather);
                Vector2 left = stadium.WorldToViewport(-ModernMatch.GoalHalfWidth, 1, 0);
                Vector2 right = stadium.WorldToViewport(ModernMatch.GoalHalfWidth, 1, 0);
                Vector2 top = stadium.WorldToViewport(0, 1, ModernMatch.GoalHeight);
                Check(left.x > 0 && right.x < 1 && left.x < right.x && left.y > 0 && top.y > left.y && top.y < 1,
                    "Physical goal mouth projects visibly and upright: " + weather);
                Renderer goal = null;
                foreach (Renderer candidate in stadium.GetComponentsInChildren<Renderer>())
                    if (candidate.name == "Regulation model goal frame") { goal = candidate; break; }
                Check(goal && Math.Abs(goal.bounds.min.x - stadium.ModelToWorld(-ModernMatch.GoalHalfWidth, 1).x) < .2 &&
                    Math.Abs(goal.bounds.max.x - stadium.ModelToWorld(ModernMatch.GoalHalfWidth, 1).x) < .2 &&
                    Math.Abs(goal.bounds.max.y - stadium.ModelToWorld(0, 1, ModernMatch.GoalHeight).y) < .2,
                    "Rendered goal mesh spans the same physical scoring bounds: " + weather);
                Vector2 ball = stadium.WorldToViewport(match.BallX, match.BallZ, 0);
                Rect rect = pitch.rectTransform.rect;
                Vector2 expected = new Vector2(rect.xMin + ball.x * rect.width, rect.yMin + ball.y * rect.height);
                Check(Vector2.Distance(expected, pitch.World(match.BallX, match.BallZ)) < 1f,
                    "Pointer origin uses the 3D camera ground projection: " + weather);
                Check(ball.x > 0 && ball.x < 1 && ball.y > 0 && ball.y < 1, "Controlled ball remains inside viewport: " + weather);
                long fingerprint; int colors = TextureColors(stadium.TargetTexture, out fingerprint);
                Check(colors > 24, "3D target is a varied scene rather than a blank frame: " + weather);
                fingerprints.Add(fingerprint);
                Capture(app, "pitch-" + weather, 430, 860);
                if (weather == WeatherKind.Rain) Capture(app, "pitch-rain-small", 360, 640);
            }
            Check(fingerprints.Count == 4, "Four weather conditions produce distinct 3D frames");
        }

        private static void PointerAndMotion(ModernApplication app)
        {
            ModernMatch match = Fixture(WeatherKind.Rain); app.SetFixture(match); Prepare(app);
            var pitch = app.Pitch; var stadium = pitch.Stadium;
            Dictionary<Transform, Quaternion> initial = JointRotations(stadium);
            match.Advance(.13); stadium.RenderFrame(2.23f, false);
            Check(ChangedRotations(initial) >= 2, "Footballer joints move while supporting runs advance");
            Vector2 origin = pitch.World(match.BallX, match.BallZ);
            var pointer = Pointer(pitch, origin);
            pitch.OnPointerDown(pointer);
            Check(pitch.Dragging, "Touching the projected 3D ball captures aiming gesture");
            // This aims away from centre; the deliberate opposite-side contact
            // curves it back without cancelling the entire lateral target.
            pointer.position = ScreenPoint(pitch, origin + new Vector2(.105f, -.23f) * pitch.rectTransform.rect.width);
            pitch.OnDrag(pointer); pitch.OnPointerUp(pointer);
            Check(match.Phase == ModernPhase.Contact && !pitch.Dragging, "3D aim release opens the existing contact stage");
            Prepare(app); Capture(app, "contact", 430, 860);
            pointer = Pointer(pitch, pitch.ContactCenter + new Vector2(-.45f, -.35f) * pitch.ContactRadius);
            pitch.OnPointerDown(pointer); pitch.OnPointerUp(pointer);
            Check(match.Phase == ModernPhase.Kick && Math.Abs(match.ContactX + .45) < .01 && Math.Abs(match.ContactY + .35) < .01,
                "Contact target preserves deliberate curve and lift input");
            stadium.RenderFrame(2.3f, false); var kick = JointRotations(stadium);
            match.Advance(.16); stadium.RenderFrame(2.46f, false);
            Check(ChangedRotations(kick) >= 2, "Kick preparation animates articulated joints before ball release");
            Capture(app, "kick", 430, 860);
            for (int i = 0; i < 120 && match.Phase == ModernPhase.Kick; i++) match.Advance(ModernMatch.Step);
            Check(match.Phase == ModernPhase.Flight, "Contact windup releases the same physical ball into flight");
            match.Advance(.14); stadium.RenderFrame(2.7f, false);
            Check(match.BallHeight > .001 && Math.Abs(match.Spin) > .01, "Curved lifted shot remains physical in 3D presentation");
            Check(Vector3.Distance(stadium.Ball.position, stadium.ModelToWorld(match.BallX, match.BallZ, match.BallHeight) + Vector3.up * ModernStadium3D.BallRadius) < .005f,
                "Visible 3D ball position follows actual curved lifted physics state");
            Capture(app, "flight", 430, 860);
            bool dived = false;
            for (int i = 0; i < 480 && match.Phase != ModernPhase.Result; i++)
            {
                match.Advance(ModernMatch.Step); stadium.RenderFrame(2.7f + i / 120f, false);
                if (!match.KeeperDiving) continue;
                dived = true;
                float onset=Math.Abs(Mathf.DeltaAngle(0,stadium.Keeper.Body.localEulerAngles.z));
                for(int j=0;j<12&&match.Phase!=ModernPhase.Result;j++)
                {match.Advance(ModernMatch.Step);stadium.RenderFrame((float)match.MotionTime,false);}
                float committed=Math.Abs(Mathf.DeltaAngle(0,stadium.Keeper.Body.localEulerAngles.z));
                Check(committed>8&&committed>=onset,
                    "Keeper dive smoothly commits over its first tenth of a second");
                Capture(app, "keeper-dive", 430, 860); break;
            }
            Check(dived, "A physical shot elicits goalkeeper dive state rendered in 3D");
            match.Advance(8); app.Render();
            Check(match.Phase == ModernPhase.Result, "3D shot settles to the existing result flow");
            // Result has no advancing match MotionTime. Recovery must use the
            // presentation clock without advancing or rewriting settled physics.
            pitch.VisualTime = 10; Prepare(app);
            float initialRoll = Math.Abs(Mathf.DeltaAngle(0, stadium.Keeper.Body.localEulerAngles.z));
            Check(initialRoll > 8, "First resolved frame retains the physical keeper dive pose");
            string resolved = JsonUtility.ToJson(match.Capture()); double resultTime = match.Time, motionTime = match.MotionTime;
            Vector3 settledBall = new Vector3((float)match.BallX, (float)match.BallZ, (float)match.BallHeight);
            Capture(app, "keeper-landing", 430, 860);
            pitch.VisualTime = 10.4f; Prepare(app);
            float landingRoll = Math.Abs(Mathf.DeltaAngle(0, stadium.Keeper.Body.localEulerAngles.z));
            Check(landingRoll < initialRoll - .5f, "Keeper starts recovering while result simulation time is frozen");
            pitch.VisualTime = 11.4f; Prepare(app);
            Check(Math.Abs(Mathf.DeltaAngle(0, stadium.Keeper.Body.localEulerAngles.z)) < 1,
                "Keeper returns upright after presentation recovery interval");
            Check(JsonUtility.ToJson(match.Capture()) == resolved && match.Time == resultTime && match.MotionTime == motionTime &&
                settledBall == new Vector3((float)match.BallX, (float)match.BallZ, (float)match.BallHeight),
                "Keeper landing and recovery do not alter resolved match or physical ball state");
            Capture(app, "keeper-recovered", 430, 860);
            Capture(app, "result", 360, 640);
            KeeperSave(app);
        }

        private static void ScenariosFraming(ModernApplication app)
        {
            var cases = new List<FramingCase>();
            foreach (ModernScenario scenario in ModernScenarioCatalog.All)
            {
                foreach (int side in scenario.IsDefense ? new[] { 0 } : new[] { -1, 1 })
                {
                    var match = new ModernMatch(new ModernProfile { chemistry = 65 });
                    match.StartFixture(new ScenarioFixture { Id = scenario.Id, Version = scenario.Version, Seed = 2, Weather = WeatherKind.Sunny });
                    if (!scenario.IsDefense)
                    {
                        match.Advance(1.6);
                        Check(match.FirstTouch(side * .2), "Framing uses legal first touch: " + scenario.Id + " / " + side);
                        match.Advance(.16);
                        Check(match.Phase == ModernPhase.Aim && !match.Controlling,
                            "Framing samples actual controlled aim state: " + scenario.Id + " / " + side);
                    }
                    app.SetFixture(match); Prepare(app); var stadium = app.Pitch.Stadium;
                    Vector2 ball = stadium.WorldToViewport(match.BallX, match.BallZ, match.BallHeight);
                    Vector2 feet = stadium.WorldToViewport(match.PlayerX, match.PlayerZ);
                    Vector2 left = stadium.WorldToViewport(-ModernMatch.GoalHalfWidth, 1);
                    Vector2 right = stadium.WorldToViewport(ModernMatch.GoalHalfWidth, 1);
                    Vector2 upperLeft = stadium.WorldToViewport(-ModernMatch.GoalHalfWidth, 1, ModernMatch.GoalHeight);
                    Vector2 upperRight = stadium.WorldToViewport(ModernMatch.GoalHalfWidth, 1, ModernMatch.GoalHeight);
                    string name = scenario.Id + (side < 0 ? " / left" : side > 0 ? " / right" : " / defense");
                    // Incoming defensive passes may begin off-screen. The attacker
                    // only gets this ball visibility assertion after legal control.
                    if (!scenario.IsDefense) Check(InView(ball, .03f), "Controlled ball has usable viewport margin: " + name + " " + ball);
                    Check(InView(feet, 0), "Player feet remain in the perspective viewport: " + name + " " + feet);
                    Check(InView(left, 0) && InView(right, 0) && InView(upperLeft, 0) && InView(upperRight, 0),
                        "Whole physical goal mouth stays visible: " + name + " " + left + " " + right);
                    cases.Add(new FramingCase { scenario = scenario.Id, side = side, phase = match.Phase.ToString(),
                        ballModelX = match.BallX, ballModelZ = match.BallZ, ball = ball, feet = feet,
                        goalLowerLeft = left, goalLowerRight = right, goalUpperLeft = upperLeft, goalUpperRight = upperRight });
                    if (scenario.Id == "narrow-angle" && side == 1) Capture(app, "framing-narrow-angle-right", 430, 860);
                    if (scenario.Id == "run-through" && side == -1) Capture(app, "framing-run-through-left", 430, 860);
                }
            }
            Check(cases.Count == 22, "Framing covers both control directions in all ten attacks and both defensive highlights");
            File.WriteAllText(Path.Combine(Root, "Tools/pro3d-framing-results.json"), JsonUtility.ToJson(new FramingResults {
                success = true, timestampUtc = DateTime.UtcNow.ToString("o"), cases = cases.ToArray()
            }, true));
        }

        private static bool InView(Vector2 point, float margin)
        { return point.x >= margin && point.x <= 1 - margin && point.y >= margin && point.y <= 1 - margin; }

        private static void ReducedMotion(ModernApplication app)
        {
            var match = Fixture(WeatherKind.Rain); app.SetFixture(match); Prepare(app); var stadium = app.Pitch.Stadium;
            stadium.RenderFrame(2, true); var before = JointRotations(stadium);
            match.Advance(.13); stadium.RenderFrame(2.13f, true);
            Check(ChangedRotations(before) >= 2,
                "Reduced motion preserves articulated running as physical footballers move");
        }

        private static void KeeperSave(ModernApplication app)
        {
            // Same legal centre-shot fixture as G03ModernChecks.KeeperSaveFrames;
            // no mutation of private keeper state or resolved outcome.
            var match = new ModernMatch(); match.Start(); match.Advance(1.6); match.FirstTouch(0); match.Advance(.16);
            app.SetFixture(match); Prepare(app); var pitch = app.Pitch;
            Vector2 origin = pitch.World(match.BallX, match.BallZ); var pointer = Pointer(pitch, origin);
            pitch.OnPointerDown(pointer);
            pointer.position = ScreenPoint(pitch, origin + new Vector2(0, -.23f) * pitch.rectTransform.rect.width);
            pitch.OnDrag(pointer); pitch.OnPointerUp(pointer);
            pointer = Pointer(pitch, pitch.ContactCenter); pitch.OnPointerDown(pointer); pitch.OnPointerUp(pointer);
            Check(match.Phase == ModernPhase.Kick, "Centre save fixture starts with legal pointer aim and contact");
            for (int i = 0; i < 720 && match.Phase != ModernPhase.Result; i++)
            { match.Advance(ModernMatch.Step); pitch.Stadium.RenderFrame((float)match.MotionTime, false); }
            Check(match.Phase == ModernPhase.Result && match.Result.StartsWith("KURTARIŞ", StringComparison.Ordinal),
                "3D save evidence uses an actually resolved physical goalkeeper save");
            app.Render(); Prepare(app); Capture(app, "keeper-save", 430, 860);
        }

        private static void NavigationLifetime(ModernApplication app)
        {
            for (int i = 0; i < 3; i++)
            {
                app.SetFixture(Fixture(WeatherKind.Sunny)); Prepare(app);
                var oldPitch = app.Pitch;
                app.SetFixture(new ModernMatch(), "Sosyal"); Prepare(app);
                Check(!oldPitch || !oldPitch.isActiveAndEnabled, "Old gameplay render is inactive after menu navigation: " + i);
                int active = 0;
                foreach (var renderer in UnityEngine.Object.FindObjectsByType<ModernStadium3D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (renderer.isActiveAndEnabled) active++;
                Check(active <= 1, "Navigation does not retain multiple active stadium renderers: " + i);
            }
            G03ClubChecks.Click(app, "KARİYER");
            Check(app.Tab == "Kariyer", "Modern Pro social screen returns to career through uGUI raycast");
            G03ClubChecks.Click(app, "MAÇA BAŞLA"); G03ClubChecks.EnterPreparedMatch(app); Prepare(app);
            Check(app.Match.OnPitch && app.Pitch.Stadium.TargetTexture, "Career match action reopens actual 3D gameplay");
        }

        private static Dictionary<Transform, Quaternion> JointRotations(ModernStadium3D stadium)
        {
            var result = new Dictionary<Transform, Quaternion>();
            foreach (ModernFootballer3D actor in stadium.GetComponentsInChildren<ModernFootballer3D>())
                foreach (Transform joint in new[] { actor.LeftThigh, actor.RightThigh, actor.LeftShin, actor.RightShin })
                    if (joint) result[joint] = joint.localRotation;
            return result;
        }
        private static int ChangedRotations(Dictionary<Transform, Quaternion> before)
        { int count = 0; foreach (var pair in before) if (pair.Key && Quaternion.Angle(pair.Value, pair.Key.localRotation) > .3f) count++; return count; }
        private static Vector2 ScreenPoint(ModernPitch pitch, Vector2 point)
        { return RectTransformUtility.WorldToScreenPoint(null, pitch.rectTransform.TransformPoint(point)); }
        private static PointerEventData Pointer(ModernPitch pitch, Vector2 point)
        { return new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = ScreenPoint(pitch, point) }; }

        private static int TextureColors(RenderTexture target, out long fingerprint)
        {
            var previous = RenderTexture.active; Texture2D copy = null;
            try
            {
                RenderTexture.active = target; copy = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); copy.Apply();
                var colors = new HashSet<int>(); fingerprint = 17;
                Color32[] pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i += 71)
                {
                    var p = pixels[i]; int color = (p.r >> 3) | ((p.g >> 3) << 5) | ((p.b >> 3) << 10);
                    colors.Add(color); unchecked { fingerprint = fingerprint * 31 + color; }
                }
                return colors.Count;
            }
            finally { RenderTexture.active = previous; if (copy) UnityEngine.Object.DestroyImmediate(copy); }
        }

        private static void Capture(ModernApplication app, string name, int width, int height, bool notched = false)
        {
            var canvas = app.GetComponentInChildren<Canvas>(); var scaler = canvas.GetComponent<CanvasScaler>();
            var camera = Camera.main; Check(camera, "Main UI camera is available for " + name);
            var safe = (RectTransform)app.transform.Find("Modern Canvas/Safe area");
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32); var previous = RenderTexture.active;
            var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; var oldTarget = camera.targetTexture; int oldMask = camera.cullingMask;
            float oldPlane = canvas.planeDistance, oldScale = canvas.scaleFactor; bool oldEnabled = scaler.enabled;
            Vector2 oldMin = safe.anchorMin, oldMax = safe.anchorMax; Texture2D copy = null;
            try
            {
                target.Create(); camera.targetTexture = target; camera.cullingMask = -1; canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera; canvas.planeDistance = 10; scaler.enabled = false;
                canvas.scaleFactor = Mathf.Sqrt(width / 430f * height / 860f);
                safe.anchorMin = notched ? new Vector2(0, 24f / height) : Vector2.zero;
                safe.anchorMax = notched ? new Vector2(1, 1 - 44f / height) : Vector2.one;
                Prepare(app); camera.Render();
                var issues = new List<string>();
                foreach (Text label in app.GetComponentsInChildren<Text>())
                    if (label.isActiveAndEnabled && !label.resizeTextForBestFit && label.preferredHeight > label.rectTransform.rect.height + .1f)
                        issues.Add("Text overflow: " + label.text.Replace("\n", " / "));
                foreach (UnityEngine.UI.Button button in app.GetComponentsInChildren<UnityEngine.UI.Button>())
                {
                    if (!button.isActiveAndEnabled) continue;
                    var rect = (RectTransform)button.transform; Vector2 size = rect.rect.size * canvas.scaleFactor;
                    if (size.x < 47.5f || size.y < 47.5f) issues.Add("Small touch target: " + button.name);
                    var corners = new Vector3[4]; rect.GetWorldCorners(corners);
                    foreach (Vector3 corner in corners)
                    {
                        Vector3 p = safe.InverseTransformPoint(corner);
                        if (p.x < safe.rect.xMin - 1 || p.x > safe.rect.xMax + 1 || p.y < safe.rect.yMin - 1 || p.y > safe.rect.yMax + 1)
                        { issues.Add("Outside safe area: " + button.name); break; }
                    }
                }
                RenderTexture.active = target; copy = new Texture2D(width, height, TextureFormat.RGB24, false);
                copy.ReadPixels(new Rect(0, 0, width, height), 0, 0); copy.Apply();
                string file = "pro3d-" + name + ".png"; File.WriteAllBytes(Path.Combine(Root, "Tools", file), copy.EncodeToPNG()); frames.Add(file);
                var visibleColors = new HashSet<int>(); Color32[] sampled = copy.GetPixels32();
                for (int i = 0; i < sampled.Length; i += 97)
                { var p = sampled[i]; visibleColors.Add((p.r >> 3) | ((p.g >> 3) << 5) | ((p.b >> 3) << 10)); }
                Check(visibleColors.Count > 24, "Offscreen whole UI frame is not blank: " + name);
                Check(issues.Count == 0, "Layout " + name + ": " + string.Join("; ", issues));
            }
            finally
            {
                safe.anchorMin = oldMin; safe.anchorMax = oldMax; RenderTexture.active = previous;
                canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldPlane;
                camera.targetTexture = oldTarget; camera.cullingMask = oldMask; scaler.enabled = oldEnabled; canvas.scaleFactor = oldScale;
                if (copy) UnityEngine.Object.DestroyImmediate(copy); target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
        }
        [Serializable] private sealed class Results
        { public bool success; public string timestampUtc, editorVersion, environment; public string[] checks, screenshots; }
        [Serializable] private sealed class FramingCase
        {
            public string scenario, phase; public int side; public double ballModelX, ballModelZ;
            public Vector2 ball, feet, goalLowerLeft, goalLowerRight, goalUpperLeft, goalUpperRight;
        }
        [Serializable] private sealed class FramingResults
        { public bool success; public string timestampUtc; public FramingCase[] cases; }
    }
}
