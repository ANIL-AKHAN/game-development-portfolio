using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroTransitionChecks
    {
        // Migration only: do not run initial project setup over the selected art direction.
        public static void ApplyRoute()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game = Object.FindAnyObjectByType<MetroGame>();
            game.route.AddStationChallenges();
            EditorUtility.SetDirty(game.route);
            MetroProjectSetup.RebuildRoute();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            foreach (var roof in route.items.Where(IsRoof))
            {
                float exit = roof.z + roof.length + .32f;
                var next = route.items.Where(IsJump).Where(item => item.z > exit).OrderBy(item => item.z).FirstOrDefault();
                if (next == null) continue;
                float entry = next.z - (next.kind == ItemKind.LuggageCart ? .32f : .65f);
                float seconds = TravelTime(route, exit, entry);
                Require(seconds >= 1.10f, "Low opening at " + roof.z + " leaves only " + seconds + "s before the next jump hazard");
                yield return "At least 1.10s recovery after low opening " + roof.z + "m: " + seconds.ToString("F2") + "s";
            }
            foreach (int hz in new[] { 30, 60, 120 })
            {
                foreach (var roof in route.items.Where(IsRoof))
                {
                    var s = At(route, roof.z - 2, roof.lane);
                    Require(s.Duck(), "Duck input starts");
                    To(s, roof.z + roof.length * .5f, hz);
                    Require(s.Phase == RunPhase.Running && !s.Jump(), "Jump remains blocked under roof " + roof.z + " at " + hz + "Hz; phase=" + s.Phase + " z=" + s.Distance + " crouch=" + s.Crouch + " duck=" + s.DuckRemaining);
                    To(s, roof.z + roof.length + .5f, hz);
                    Require(s.Phase == RunPhase.Running && s.DuckRemaining > 0 && s.Jump() && s.DuckRemaining == 0,
                            "An explicit up swipe after the exit cancels slide and jumps");
                    Require(!s.Jump(), "A second midair swipe cannot jump again");
                }
                yield return "All four opening exits accept explicit slide-to-jump input at " + hz + " Hz";
                foreach (float duckOffset in new[] { -.25f, 0f, .25f })
                foreach (float jumpLead in new[] { .20f, .30f, .40f })
                {
                    var s = At(route, 68 + duckOffset, -1);
                    s.Duck();
                    To(s, 90 - route.firstSpeed * jumpLead, hz);
                    Require(s.Phase == RunPhase.Running && s.Jump(), "Same-lane tunnel-to-barrier jump accepts varied human timing");
                    To(s, 92, hz);
                    Require(s.Phase == RunPhase.Running && s.Jumps == 1, "First tunnel and barrier clear without lane escape");
                }
                yield return "First tunnel-to-barrier clears in the SAME lane with 9 early/late input timings at " + hz + " Hz";
                var last = At(route, 328, 1);
                last.Duck();
                To(last, 332, hz);
                Require(last.Phase == RunPhase.Running && last.Move(-1), "Last low opening permits a lane change after its lip");
                To(last, 350 - route.secondSpeed * .30f, hz);
                Require(last.Phase == RunPhase.Running && last.Target == 0 && last.Jump(), "Last overhead-to-barrier has jump recovery");
                To(last, 352, hz);
                Require(last.Phase == RunPhase.Running, "Final low opening then jump clears at faster route speed");
                yield return "330m overhead to 350m barrier clears at 15m/s and " + hz + " Hz";
            }
        }
        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            game.StartRun();
            game.Run.Distance = 68;
            game.Run.X = game.Run.Target = -1;
            game.presentation.Sync(game.Run);
            game.Duck();
            while (game.Run.Distance < 86.4f && game.Run.Phase == RunPhase.Running) game.Advance(1f / 120);
            Require(game.Run.Phase == RunPhase.Running, "Actual game survives duck-to-jump recovery distance");
            game.Jump();
            for (int i = 0; i < 30; i++) game.Advance(1f / 120);
            game.presentation.Sync(game.Run);
            Require(game.Run.Phase == RunPhase.Running && !game.Run.Grounded && game.Run.Jumps == 1,
                    "Actual game input clears first same-lane barrier after duck");
            capture("neon-recovery-jump.png");
            while (game.Run.Distance < 92 && game.Run.Phase == RunPhase.Running) game.Advance(1f / 120);
            Require(game.Run.Phase == RunPhase.Running, "Actual rendered transition has no collision");
            yield return "Real game duck then jump clears 70m tunnel and 90m barrier without a lane escape";
            game.StartRun();
        }
        static bool IsRoof(RouteItem item) => item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead;
        static bool IsJump(RouteItem item) => item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart;
        static MetroRun At(MetroRoute route, float z, int lane)
        {
            var run = new MetroRun(route);
            // A late-route checkpoint probe must carry the same completed choices as a
            // real run. Otherwise Step correctly stops it at the still-unclaimed 105m gate.
            foreach (float gate in route.powerDistances)
            {
                if (gate >= z) continue;
                run.Phase = RunPhase.PowerChoice;
                run.SelectPower(PowerKind.Magnet);
            }
            Array.Clear(run.Effects, 0, run.Effects.Length);
            Array.Clear(run.Pickups, 0, run.Pickups.Length);
            run.Phase = RunPhase.Running; run.Distance = z; run.X = lane; run.Target = lane;
            return run;
        }
        static void To(MetroRun s, float z, int hz)
        {
            for (int i = 0; i < 3000 && s.Phase == RunPhase.Running && s.Distance < z; i++) s.Step(1f / hz);
        }
        static float TravelTime(MetroRoute route, float from, float to)
        {
            float slow = Mathf.Max(0, Mathf.Min(to, route.accelerationAt) - from);
            float fast = Mathf.Max(0, to - Mathf.Max(from, route.accelerationAt));
            return slow / route.firstSpeed + fast / route.secondSpeed;
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
