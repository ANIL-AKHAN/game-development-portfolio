// Independent P2 constructive-witness checks. Root owns Editor execution.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroCityFairnessChecks
    {
        [Serializable] sealed class Report
        {
            public string utc, error;
            public bool success;
            public int seedCount, realWitnesses, frames, phaseBuckets, sameLaneChains, rejectedBadFixtures;
            public string scope = "Two adjacent chunks, real MetroRun.Move/Step, no shields/powers/counter writes";
            public string visibilityLimit = "Distance/stream/cue budget only; camera occlusion and touch UX require separate scene/device checks";
        }

        // A constructive witness is stronger than declaring a metadata lane safe:
        // every move is accepted by the real movement/branch state and every actual
        // swept collision and moving-body overlap executes. One path is sufficient
        // for reachability; this does not prove every optional risk path fair.
        public static void Run()
        {
            var report = new Report { utc = DateTime.UtcNow.ToString("O"), phaseBuckets = 4 };
            MetroRoute route = null;
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root + "Settings/StationRoute.asset");
                if (!source) throw new InvalidOperationException("Exact saved StationRoute asset is required");
                route = Object.Instantiate(source); route.firstSpeed = route.secondSpeed = 18;
                route.accelerationAt = 0;
                RejectBadFixtures(route, report);
                foreach (int hz in new[] { 30, 60, 120 })
                {
                foreach (int pattern in new[] { 1, 3, 6, 8 })
                { DuckJump(route, pattern, hz); report.sameLaneChains++; }
                for (int seed = 0; seed < 1000; seed++)
                {
                    // Alternates interior/bag-boundary seams, including 9->10.
                    long first = seed % 20;
                    var items = MetroRouteFairness.Pair(route, seed, first);
                    MetroRouteFairness.Validate(route, items, 18, hz);
                    int a = MetroChunkCatalog.PatternAt(seed, first,1), b = MetroChunkCatalog.PatternAt(seed, first + 1,1);
                    Require(a != b, "Adjacent pattern repetition");
                    // All1000 seeds use their true seed-derived cart/gate phase;
                    // four extra timing offsets are distributed evenly across seeds.
                    Witness(route, seed, first, a, b, hz, (seed % 4) * 2f, report);
                    report.realWitnesses++;
                }
                }
                report.seedCount = 1000;
                // Existing S9 timing suite verifies the optional same-lane wall ->
                // touch hold -> manual -> reaction -> jump separately, at max speed.
                MetroStreetChecks.WallManualTimingRules(route);
                report.success = true;
            }
            catch (Exception error) { report.error = error.ToString(); Debug.LogException(error); }
            finally
            {
                if (route) Object.DestroyImmediate(route);
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "QA"));
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory,"p2-fairness-results.json"), JsonUtility.ToJson(report, true));
                if (Application.isBatchMode) EditorApplication.Exit(report.success ? 0 : 1);
            }
        }

        static void RejectBadFixtures(MetroRoute route, Report report)
        {
            var roof = new RouteItem { kind=ItemKind.Tunnel, lane=0, z=30, length=5, y=.84f, height=.24f, instanceId=1 };
            var jump = new RouteItem { kind=ItemKind.Barrier, lane=0, z=40, height=.65f, instanceId=2 };
            ExpectRejected(route, new[] { roof, jump }, "unsafe mandatory duck-to-jump chain", report);
            jump.z=80; jump.instanceId=1;
            ExpectRejected(route, new[] { roof, jump }, "duplicate stable identity", report);
            jump.instanceId=2; jump.lane=2;
            ExpectRejected(route, new[] { roof, jump }, "out-of-range route lane", report);
            jump.lane=0; jump.z=float.NaN;
            ExpectRejected(route, new[] { roof, jump }, "nonfinite hazard position", report);
        }
        static void ExpectRejected(MetroRoute route, RouteItem[] items, string label, Report report)
        {
            bool rejected=false;
            try { MetroRouteFairness.Validate(route, items, 18, 30); }
            catch (InvalidOperationException) { rejected=true; }
            Require(rejected, "Production fairness guard accepted " + label); report.rejectedBadFixtures++;
        }

        static void Witness(MetroRoute route, int seed, long first, int a, int b,
            int hz, float phaseOffset, Report report)
        {
            float origin = first * MetroChunkCatalog.Length, end = origin + 2 * MetroChunkCatalog.Length;
            // Actual Endless mode preserves PatternAt, branch metadata, dynamic
            // ArrivalTime and bounded stream. Start at0 and drive to the pair's
            // exit rather than teleporting/rebasing away real timing or seams.
            var definition = new MetroRunDefinition("fairness-pair", "Fairness witness", MetroMode.Endless,
                -1, 0, end, 0, Array.Empty<RouteItem>(), Array.Empty<float>(), seed,
                firstPowerDistance: end + 240, powerInterval: 240, speedCap: 18,routeRevision:1);
            var run = new MetroRun(route, definition) { Phase = RunPhase.Running, Time = phaseOffset };
            long cachedChunk = -1;
            MetroChunkDefinition left = null, right = null;
            int maximum = hz * (Mathf.CeilToInt(end / 18) + 2);
            for (int n = 0; n < maximum && run.Phase == RunPhase.Running; n++)
            {
                long chunk = (long)Math.Floor(run.Distance / MetroChunkCatalog.Length);
                float local = run.Distance - chunk * MetroChunkCatalog.Length;
                if (chunk != cachedChunk)
                {
                    cachedChunk = chunk;
                    left = MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(seed, chunk,1));
                    right = MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(seed, chunk + 1,1));
                }
                int target;
                if (local < left.TurnAt) target = left.EntryLane;
                else if (local < MetroChunkCatalog.SafeSuffixStarts) target = left.ExitLane;
                // Move during the hazard-free seam, including the old chunk's24m
                // suffix. Merely teleporting onto the next lane would hide a fault.
                else target = right.EntryLane;
                if (Mathf.Abs(run.X - run.Target) <= .001f && run.Target != target)
                    Require(run.Move(Math.Sign(target - run.Target)), "Real lane command rejected");
                run.Step(1f / hz); report.frames++;
            }
            Require(run.Phase == RunPhase.Result && run.Won && run.EndReason == MetroEndReason.Completed &&
                run.ShieldBlocks == 0 && run.Distance >= definition.Length - .001f,
                "No real witness seed=" + seed + " chunks=" + first + "/" + (first + 1) +
                " patterns=" + a + "/" + b + " hz=" + hz + " phase=" + phaseOffset + " reason=" + run.Reason);
        }

        static void DuckJump(MetroRoute route, int pattern, int hz)
        {
            var items = MetroChunkCatalog.Create(route, pattern, 0);
            RouteItem roof = null, obstacle = null;
            foreach (var item in items)
                if (item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) { roof = item; break; }
            Require(roof != null, "Missing authored roof fixture");
            foreach (var item in items)
                if (item.lane == roof.lane && item.z > roof.z + roof.length &&
                    (item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart))
                    if (obstacle == null || item.z < obstacle.z) obstacle = item;
            Require(obstacle != null, "Missing authored same-lane jump fixture");
            var definition = new MetroRunDefinition("same-lane-fairness", "Same-lane chain", MetroMode.Career,
                -1, 0, 96, 0, items, Array.Empty<float>());
            var run = new MetroRun(route, definition) { Phase = RunPhase.Running };
            bool ducked = false, jumped = false;
            for (int n = 0; n < hz * 8 && run.Phase == RunPhase.Running; n++)
            {
                if (run.Target != roof.lane && Mathf.Abs(run.X - run.Target) <= .001f)
                    Require(run.Move(Math.Sign(roof.lane - run.Target)), "Same-lane setup move failed");
                if (!ducked && run.Distance >= roof.z - 3.2f) ducked = run.Duck();
                float lip = obstacle.kind == ItemKind.Barrier ? .65f : .32f;
                if (!jumped && run.Distance >= obstacle.z - lip - 18 * .18f) jumped = run.Jump();
                run.Step(1f / hz);
            }
            Require(ducked && jumped && run.Won && run.EndReason == MetroEndReason.Completed && run.HazardClears >= 2 &&
                run.ShieldBlocks == 0, "Actual same-lane roof/jump failed pattern=" + pattern + " hz=" + hz + " " + run.Reason);
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif
