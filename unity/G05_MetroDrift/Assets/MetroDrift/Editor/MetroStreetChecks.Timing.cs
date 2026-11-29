using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // OFF-ASSETS proposal test. Root invokes only after reviewing/promoting spacing.
    public static partial class MetroStreetChecks
    {
        static bool WallManualJumpChain(MetroRoute route, int pattern, int hz, bool proposedSpacing)
        {
            var items = MetroChunkCatalog.Create(route, pattern, 0);
            int lane = pattern == 6 ? 1 : -1;
            float barrierZ = proposedSpacing ? (pattern == 6 ? 76 : 80) : (pattern == 6 ? 64 : 68);
            foreach (var item in items)
                if (item.kind == ItemKind.Barrier && item.lane == lane) item.z = barrierZ;
            Array.Sort(items, (a, b) => a.z.CompareTo(b.z));
            var definition = new MetroRunDefinition("timing-" + pattern, "Wall/manual timing", MetroMode.Career,
                6, 2, 120, 0, items, new[] { 105f });
            var run = new MetroRun(route, definition) { Phase = RunPhase.Running };
            Require(run.Move(lane), "Timing fixture outer lane move rejected");
            bool ducked = false, approachJump = false, caught = false, landed = false;
            bool manualStarted = false, released = false, escapeJump = false;
            float landTime = 0, releaseTime = 0;
            for (int step = 0; step < hz * 15 && run.Phase == RunPhase.Running; step++)
            {
                if (!ducked && run.Distance >= 25) { ducked = run.Duck(); Require(ducked, "Timing approach duck failed"); }
                if (!approachJump && run.Distance >= 33.8f)
                { approachJump = run.Jump(); Require(approachJump, "Timing wall approach jump failed"); }
                caught |= run.WallRiding;
                if (caught && !run.WallRiding && run.Grounded && !landed)
                { landed = true; landTime = run.Time; }
                // Represents the actual touch adapter's minimum stationary hold.
                if (landed && !manualStarted && run.Time - landTime >= .22f)
                { manualStarted = run.BeginManual(); Require(manualStarted, "Timing real-landing hold failed to enter manual"); }
                if (manualStarted && !released && run.CurrentManualDistance >= 3.3f)
                { run.EndManual(); released = true; releaseTime = run.Time; }
                // Explicit human reaction delay plus a real rising-jump lead. No
                // teleport, counter writes, invulnerability or autojump is used.
                if (released && !escapeJump && run.Time - releaseTime >= .20f &&
                    run.Distance >= barrierZ - .65f - run.CurrentSpeed * .18f)
                { escapeJump = run.Jump(); Require(escapeJump, "Timing explicit escape jump rejected"); }
                run.Step(1f / hz);
                if (escapeJump && run.Distance > barrierZ + .65f && run.Grounded)
                    return run.CleanWallRideLandings == 1 && run.CleanManuals == 1 && run.HazardClears >= 1 &&
                           run.ShieldBlocks == 0 && run.EndReason == MetroEndReason.None;
            }
            Require(caught && landed, "Timing test failed before the actual wall/ground transition");
            return false;
        }
        public static void WallManualTimingRules(MetroRoute source)
        {
            var route = Object.Instantiate(source);
            route.firstSpeed = route.secondSpeed = 18;
            try
            {
                foreach (int pattern in new[] { 6, 8 })
                foreach (int hz in new[] { 30, 60, 120 })
                {
                    Require(!WallManualJumpChain(route, pattern, hz, false),
                        "Old 12m gap unexpectedly supports the full hold/manual/reaction chain; inspect the fixture");
                    Require(WallManualJumpChain(route, pattern, hz, true),
                        "Proposed 24m gap fails actual wall -> .22s hold -> 3.3m manual -> .20s reaction -> jump: " + pattern + "/" + hz);
                    Check(true, "Actual 18m/s wall/manual/explicit-jump chain preserves .22s touch hold and .20s reaction at " + hz + "Hz, pattern " + pattern);
                }
            }
            finally { Object.DestroyImmediate(route); }
        }
    }
}
