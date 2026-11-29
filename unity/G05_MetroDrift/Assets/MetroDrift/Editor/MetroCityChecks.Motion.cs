using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static readonly string[] SecondaryFields = { "cityCarveLag", "cityHeadLag", "cityLandingLag" };
        static Vector3 Secondary(MetroPresentation view)
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            return new Vector3((float)typeof(MetroPresentation).GetField(SecondaryFields[0], flags).GetValue(view),
                (float)typeof(MetroPresentation).GetField(SecondaryFields[1], flags).GetValue(view),
                (float)typeof(MetroPresentation).GetField(SecondaryFields[2], flags).GetValue(view));
        }
        static MetroRunDefinition Definition(RouteItem[] items = null)
        { return new MetroRunDefinition(MetroProductCatalog.LevelId(0), "P1 real rig motion", MetroMode.Career,
            0, 0, 400, 0, items ?? Array.Empty<RouteItem>(), Array.Empty<float>()); }
        static void Fresh(MetroGame game, RouteItem[] items = null)
        { game.StartProductRun(Definition(items)); game.presentation.Sync(game.Run); }
        static void Advance(MetroGame game, int hz, int frames, bool bounds = false)
        {
            for (int i = 0; i < frames; i++)
            {
                game.Advance(1f / hz); game.presentation.Sync(game.Run);
                Require(game.Run.Phase == RunPhase.Running, "P1 controlled motion unexpectedly ended: " + game.Run.Reason);
                float error = game.presentation.MaxFootError();
                Require(!float.IsNaN(error) && error < .01f, "P1 real rig foot/deck IK drift: " + error);
                if (bounds && i % Math.Max(1, hz / 10) == 0) VisibleBounds(game.presentation);
            }
        }
        static void VisibleBounds(MetroPresentation view)
        {
            var camera = view.followCamera;
            float actorMinX = 1, actorMinY = 1, actorMaxX = 0, actorMaxY = 0;
            foreach (var renderer in view.rider.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.transform == view.shield) continue;
                IEnumerable<Vector3> vertices;
                if (renderer is SkinnedMeshRenderer skin) vertices = MetroChecks.SkinnedWorldVertices(skin);
                else
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh) continue;
                    vertices = filter.sharedMesh.vertices.Select(vertex => renderer.transform.TransformPoint(vertex));
                }
                foreach (var vertex in vertices)
                {
                    Vector3 point = camera.WorldToViewportPoint(vertex);
                    Require(point.z > 0 && point.x > .005f && point.x < .995f && point.y > .005f && point.y < .995f,
                        "P1 actual rendered vertex clipped: " + renderer.name + " " + point + " aspect=" + camera.aspect);
                    actorMinX = Mathf.Min(actorMinX, point.x); actorMaxX = Mathf.Max(actorMaxX, point.x);
                    actorMinY = Mathf.Min(actorMinY, point.y); actorMaxY = Mathf.Max(actorMaxY, point.y);
                }
            }
            var pursuit = view.GetComponent<MetroPursuitView>();
            if (pursuit && pursuit.ActiveDroneCount > 0)
            {
                float minX = 1, minY = 1, maxX = 0, maxY = 0;
                foreach (var renderer in pursuit.Drone.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    var bounds = renderer.bounds;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var point = camera.WorldToViewportPoint(bounds.center + Vector3.Scale(bounds.extents,
                            new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        Require(point.z > 0, "P1 drone moved behind gameplay camera");
                        minX = Mathf.Min(minX, point.x); maxX = Mathf.Max(maxX, point.x);
                        minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y);
                    }
                }
                Require(minX > .005f && maxX < .995f && minY > .005f && maxY < .995f,
                    "P1 actual drone rotor/body bounds clipped at aspect=" + camera.aspect);
                Require(maxX < actorMinX - .005f || minX > actorMaxX + .005f || maxY < actorMinY - .005f || minY > actorMaxY + .005f,
                    "P1 drone obscures actual rider/deck projected geometry: drone=" + new Rect(minX, minY, maxX-minX, maxY-minY) +
                    " rider=" + new Rect(actorMinX, actorMinY, actorMaxX-actorMinX, actorMaxY-actorMinY) + " aspect=" + camera.aspect);
            }
        }
        static Transform Bone(MetroPresentation view, string name)
        { return view.body.GetComponentsInChildren<Transform>().First(transform => transform.name == name); }
        static void MotionScene(MetroGame game)
        {
            var view = game.presentation; float originalAspect = view.followCamera.aspect;
            string store = Path.Combine(Path.GetTempPath(), "MetroDrift-P1-" + Guid.NewGuid().ToString("N"));
            try
            {
                game.Product.UseTestStore(store, "{\"wallet\":5000,\"best\":11}"); game.Product.OpenHome();
                var spine = Bone(view, "Spine"); var head = Bone(view, "Head");
                Vector3 referenceState = Vector3.zero; Quaternion referenceSpine = Quaternion.identity, referenceHead = Quaternion.identity;
                foreach (int hz in new[] { 120, 60, 30 })
                {
                    Fresh(game); Advance(game, hz, hz / 2); Require(game.Run.Move(1), "P1 real lane change rejected");
                    Advance(game, hz, hz / 10);
                    Check(Secondary(view).sqrMagnitude > .0001f && Secondary(view).sqrMagnitude < 3,
                        "P1 actual lane transition has finite nonzero secondary inertia at " + hz + "Hz");
                    float time = game.Run.Time, distance = game.Run.Distance;
                    Vector3 before = Secondary(view), body = view.body.localPosition, camera = view.followCamera.transform.position;
                    Quaternion neck = head.localRotation, torso = spine.localRotation;
                    game.Pause();
                    for (int i = 0; i < 50; i++) { game.Advance(1f / hz); view.Sync(game.Run); }
                    Check(game.Run.Time == time && game.Run.Distance == distance && Vector3.Distance(Secondary(view), before) < .000001f &&
                        Vector3.Distance(view.body.localPosition, body) < .00001f && Vector3.Distance(view.followCamera.transform.position, camera) < .00001f &&
                        Quaternion.Angle(head.localRotation, neck) < .02f && Quaternion.Angle(spine.localRotation, torso) < .02f,
                        "P1 real pause/dt0 keeps secondary state, body, head, spine and follow camera frozen at " + hz + "Hz");
                    Fresh(game);
                    Check(Secondary(view).sqrMagnitude < .000001f, "P1 new genuine run clears previous turn/landing inertia at " + hz + "Hz");
                    Advance(game, hz, hz / 2); game.Run.Move(1); Advance(game, hz, hz / 2);
                    Vector3 state = Secondary(view); Quaternion actualSpine = spine.localRotation, actualHead = head.localRotation;
                    if (hz == 120) { referenceState = state; referenceSpine = actualSpine; referenceHead = actualHead; }
                    else Check(Vector3.Distance(referenceState, state) < .07f && Quaternion.Angle(referenceSpine, actualSpine) < 2.5f &&
                        Quaternion.Angle(referenceHead, actualHead) < 2.5f, "P1 real lane recovery remains equivalent within pose tolerance at " + hz + "Hz");
                    Require(game.Run.Jump(), "P1 real jump rejected");
                    int guard = hz * 4;
                    while (!game.Run.Grounded && guard-- > 0) Advance(game, hz, 1);
                    Require(guard > 0 && game.Run.Grounded && game.Run.Landing > 0, "P1 genuine flight did not land");
                    Advance(game, hz, hz / 10);
                    Check(Secondary(view).z > 0 && !float.IsNaN(Secondary(view).z), "P1 real touchdown drives absorption inertia at " + hz + "Hz");
                    Advance(game, hz, hz);
                    Check(Mathf.Abs(Secondary(view).z) < .001f, "P1 landing inertia settles after actual recovery at " + hz + "Hz");
                    game.EndProductRun();
                }
                foreach (float aspect in new[] { 9f / 16, 9f / 19.5f, 9f / 22, 3f / 4 })
                {
                    view.followCamera.aspect = aspect;
                    Fresh(game);
                    foreach (int direction in new[] { -1, 1, 1, -1 })
                    { Require(game.Run.Move(direction), "P1 framing turn rejected"); Advance(game, 120, 70, true); }
                    Require(game.Run.Duck(), "P1 genuine crouch rejected"); Advance(game, 120, 20, true);
                    if (Mathf.Abs(aspect - 9f / 19.5f) < .001f) Capture(view.followCamera, "p1-motion-crouch.png");
                    Advance(game, 120, 120, true);
                    Require(game.Run.Jump(), "P1 framing jump rejected"); Advance(game, 120, 25, true);
                    if (Mathf.Abs(aspect - 9f / 19.5f) < .001f) Capture(view.followCamera, "p1-motion-trick.png");
                    Advance(game, 120, 120, true);
                    Check(true, "P1 real mesh vertices/IK remain visible during three lanes, turns, crouch and trick at aspect " + aspect);
                    game.EndProductRun();
                }
                view.followCamera.aspect = 9f / 19.5f;
                Fresh(game); Advance(game, 120, 84); Capture(view.followCamera, "p1-motion-normal-070.png");
                Quaternion normalA = spine.localRotation; Advance(game, 120, 72); Capture(view.followCamera, "p1-motion-normal-130.png");
                Check(Quaternion.Angle(normalA, spine.localRotation) > .01f, "P1 normal real rig continues breathing/weight adjustment between0.7s and1.3s");
                int materials = Resources.FindObjectsOfTypeAll<Material>().Length;
                for (int i = 0; i < 800; i++) view.Sync(game.Run);
                Check(Resources.FindObjectsOfTypeAll<Material>().Length == materials, "P1 repeated real Sync does not allocate persistent materials per frame");
                game.EndProductRun();
                GrindMotion(game);
                Checks.AddRange(MetroStreetChecks.WallrideScene(game, name => { VisibleBounds(view); Capture(view.followCamera, "p1-motion-" + name); }));
                Checks.AddRange(MetroStreetChecks.ManualScene(game, name => { VisibleBounds(view); Capture(view.followCamera, "p1-motion-" + name); }));
                Checks.Add("P1 physical drone/rotor projected bounds stay fully framed and separated from actual rider/board geometry in lane, crouch, trick, grind, wall and manual checks");
                Check(new MetroProfileStore(store).Load().Wallet == 5000, "P1 controlled scene checks never pay player currency");
                QualitySlice(game);
            }
            finally { view.followCamera.aspect = originalAspect; game.Product.RestoreDefaultStore(); game.StartRun(); }
        }
        static void GrindMotion(MetroGame game)
        {
            Fresh(game, new[] { new RouteItem { kind = ItemKind.GrindRail, lane = 0, z = 20, length = 24,
                height = .65f, instanceId = 1401001, templateIndex = -1 } });
            int guard = 120 * 5;
            while (game.Run.Distance < 20 - game.Run.CurrentSpeed * .15f && guard-- > 0) Advance(game, 120, 1);
            Require(guard > 0 && game.Run.Jump(), "P1 grind approach jump rejected");
            while (!game.Run.Grinding && !game.Run.Grounded && guard-- > 0) Advance(game, 120, 1);
            Require(guard > 0 && game.Run.Grinding && game.Run.GrindEntries == 1, "P1 real descending rail catch missed");
            Advance(game, 120, 84, true); Capture(game.presentation.followCamera, "p1-motion-grind-070.png");
            Advance(game, 120, 72, true); Capture(game.presentation.followCamera, "p1-motion-grind-130.png");
            Require(game.Run.Grinding, "P1 grind fixture exited before paired active motion captures");
            while ((game.Run.Grinding || !game.Run.Grounded) && guard-- > 0) Advance(game, 120, 1);
            Check(guard > 0 && game.Run.CleanGrindLandings == 1 && game.presentation.MaxFootError() < .01f,
                "P1 actual grind entry/active0.7/1.3s/exit lands with one genuine clean reward and planted IK");
            game.EndProductRun();
        }
        static void QualitySlice(MetroGame game)
        {
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-P1-Slice-" + Guid.NewGuid().ToString("N"));
            game.Product.UseTestStore(directory, "{\"wallet\":0,\"best\":11}"); game.Product.OpenHome();
            game.StartProductRun(MetroProductCatalog.Endless(game.route, 42));
            game.presentation.Sync(game.Run);
            int created = game.presentation.RoutePool.CreatedCount, cards = 0, ticks = 0, shot = 0;
            while (game.Run.Time < 75 && game.Run.Phase != RunPhase.Result && ticks++ < 30 * 90)
            {
                if (game.Run.Phase == RunPhase.PowerChoice) { game.powerButtons[cards % 2].onClick.Invoke(); cards++; }
                var run = game.Run;
                int pattern = MetroChunkCatalog.PatternAt(run.Definition.Seed, (long)(run.Distance / MetroChunkCatalog.Length),run.Definition.RouteRevision);
                int lane = MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance % MetroChunkCatalog.Length);
                if (Mathf.Abs(run.X - run.Target) < .001f && run.Target != lane) run.Move(lane > run.Target ? 1 : -1);
                foreach (var item in run.Items)
                {
                    if (item.lane != lane) continue;
                    float ahead = item.z - run.Distance;
                    if ((item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) && ahead <= 3 && ahead > 2) run.Duck();
                    if ((item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart) && ahead <= 4 && ahead > 1) run.Jump();
                }
                game.Advance(1f / 30); game.presentation.Sync(game.Run);
                Require(game.presentation.MaxFootError() < .01f, "P1 75-second real route lost foot/deck IK");
                Require(game.presentation.RoutePool.CreatedCount == created, "P1 75-second route allocated views after fixed prewarm");
                if (shot < 3 && game.Run.Time >= 10 + shot * 30)
                { Capture(game.presentation.followCamera, "p1-quality-slice-" + (10 + shot * 30) + "s.png"); shot++; }
            }
            Check(game.Run.Phase == RunPhase.Running && game.Run.Time >= 75 && cards >= 3 && shot == 3,
                "P1 real seeded quality slice drives75 simulated seconds through actual card callbacks and three scene captures; not device FPS");
            game.EndProductRun(); int wallet = game.Product.Profile.Wallet;
            game.EndProductRun();
            Check(game.Run.Paid && game.Product.Profile.Wallet == wallet,
                "P1 quality slice settles genuine collected chips once and repeat end cannot pay again");
        }
    }
}
