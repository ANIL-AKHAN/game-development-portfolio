using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static class MetroStationChecks
    {
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        static MetroRunSummary Complete(MetroRoute route, int index, int hz)
        {
            var run = new MetroRun(route, MetroProductCatalog.Career(route, index)) { Phase = RunPhase.Running };
            int guard = hz * 180;
            string lastAttempt = "none", lastAccepted = "none";
            while (run.Phase != RunPhase.Result && guard-- > 0)
            {
                if (run.Phase == RunPhase.PowerChoice) run.SelectPower(PowerKind.Double);
                int jumps = run.Jumps;
                Drive(run, index, route.finish, ref lastAttempt);
                if (run.Jumps != jumps) lastAccepted = lastAttempt;
                run.Step(1f/hz);
            }
            Require(run.Won && run.GoalCompleted, "Career " + index + " " + hz + "Hz failed at " + run.Distance + ": " + run.Reason +
                " goal=" + run.GoalProgress + "/" + run.GoalTarget + " jumps=" + run.Jumps + " lastAccepted=" + lastAccepted + " lastAttempt=" + lastAttempt);
            return run.CreateSummary();
        }
        static void Drive(MetroRun run, int index, float repeatLength, ref string lastAttempt)
        {
            int lane;
            float local;
            if (index < 2)
            {
                local = run.Distance % repeatLength;
                lane = local < 64 ? 0 : local < 87 ? -1 : local < 122 ? 1 : local < 151 ? 0 : local < 188 ? -1 :
                    local < 216 ? 1 : local < 259 ? 0 : local < 287 ? -1 : local < 326 ? 1 : -1;
                if (local >= 75.5f && local < 87) lane = 0;
                if (local >= 124 && local < 134) lane = -1;
                if (local >= 264 && local < 276) lane = 0;
                if (index == 1 && run.Distance < repeatLength) lane = -lane;
            }
            else
            {
                var patterns = MetroProductCatalog.CareerPatterns(index);
                int chunk = Math.Min(patterns.Count - 1, (int)(run.Distance / MetroChunkCatalog.Length));
                int pattern = patterns[chunk];
                local = run.Distance % MetroChunkCatalog.Length;
                lane = MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(local);
                if (run.Definition.Goal == MetroCareerGoal.RoofDistance)
                {
                    if (pattern == 2) lane = 0;
                    if (pattern == 5) lane = 1;
                    if (pattern == 8) lane = local < 72 ? 1 : 0;
                }
                if (run.Definition.Goal == MetroCareerGoal.HazardClears)
                {
                    if (pattern == 1 || pattern == 8) lane = -1;
                    if (pattern == 3) lane = 0;
                    if (pattern == 6) lane = 1;
                }
            }
            if (Mathf.Abs(run.X - run.Target) < .001f && run.Target != lane) run.Move(lane > run.Target ? 1 : -1);
            foreach (var item in run.Items)
            {
                if (item.lane != lane) continue;
                float ahead = item.z - run.Distance;
                // The first two routes retain their proven M1 driver, including the
                // 87m lane entry before the 90m cart. New chunk goals use timed leads.
                float duckLead = index < 2 ? 2 : run.CurrentSpeed * .20f;
                float duckEnd = index < 2 ? 1 : duckLead - .6f;
                if ((item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) && ahead <= duckLead && ahead > duckEnd) run.Duck();
                float jumpLead = index < 2 ? 3 : run.CurrentSpeed * .30f;
                // Keep the retry window open across the 180m speed transition;
                // a narrow fixed-width window can leap over the input between ticks.
                if ((item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart) && ahead <= jumpLead && ahead > .9f)
                {
                    bool accepted = run.Jump();
                    lastAttempt = "z=" + run.Distance + " speed=" + run.CurrentSpeed + " hazard=" + item.z + " accepted=" + accepted;
                }
            }
        }
        static string FamilyAssetFingerprint(MetroStationFamilies families)
        {
            return string.Join("|", families.Rows.SelectMany(row=>row.Roots).SelectMany(root=>root.GetComponentsInChildren<MeshFilter>(true))
                .Select(filter=>filter.GetInstanceID()+":"+(filter.sharedMesh?filter.sharedMesh.GetInstanceID():0)+":"+
                    string.Join(",",filter.GetComponent<Renderer>().sharedMaterials.Select(material=>material?material.GetInstanceID():0))));
        }
        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            var checks = new List<string>();
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var product = game.Product;
            try
            {
                product.UseTestStore(directory);
                for (int index = 0; index < 9; index++)
                {
                    var summary = Complete(game.route,index,120);
                    Require(product.Profile.Settle(summary,product.Profile.BeginRun(summary.RunId)).Applied,
                        "An actual career win could not establish isolated M4 scene progression.");
                }
                product.OpenCareer(); Canvas.ForceUpdateCanvases();
                Require(product.CareerButtons.Length == 12 && product.CareerButtons.All(button => button.gameObject.activeSelf),
                    "The saved career screen does not expose twelve actual level rows.");
                Bounds? previous = null;
                foreach (var button in product.CareerButtons)
                {
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(product.CareerContent,button.transform);
                    Require(bounds.size.y >= 48 && product.CareerContent.rect.Contains(new Vector2(bounds.min.x,bounds.min.y)) &&
                        product.CareerContent.rect.Contains(new Vector2(bounds.max.x,bounds.max.y)), "A career row is undersized or outside the scroll content.");
                    if (previous.HasValue) Require(bounds.max.y < previous.Value.min.y, "Career rows overlap in scroll content.");
                    previous = bounds;
                }
                var scroll = product.CareerContent.GetComponentInParent<ScrollRect>();
                Require(scroll && scroll.vertical && !scroll.horizontal, "Twelve career rows are not inside a vertical scroll view.");
                scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
                var last = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,product.CareerButtons[11].transform);
                Require(scroll.viewport.rect.Contains(new Vector2(last.center.x,last.center.y)), "The twelfth career row cannot be reached by scrolling.");
                capture("m4-nine-levels.png");
                checks.Add("Twelve saved career rows fit non-overlapping scroll content and the final row is reachable");
                var families = game.presentation.stationFlow.GetComponent<MetroStationFamilies>();
                Require(families && families.Rows.Length >= 2, "Saved station family rows are missing.");
                foreach (var row in families.Rows)
                foreach (var root in row.Roots)
                {
                    Require(root && root.GetComponentsInChildren<Collider>(true).Length == 0,
                        "Decorative station family contains a physics collider.");
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!filter.name.StartsWith("Shared side architecture",StringComparison.Ordinal)) continue;
                        foreach (var vertex in filter.sharedMesh.vertices)
                            Require(Mathf.Abs(row.Module.InverseTransformPoint(filter.transform.TransformPoint(vertex)).x) >= 4f,
                                "Station side geometry intrudes into the runner corridor.");
                    }
                }
                for (int family = 0; family < 3; family++)
                {
                    var reference = families.Rows[0].Roots[family].GetComponentsInChildren<MeshFilter>(true)
                        .Where(filter => filter.name.StartsWith("Shared side architecture",StringComparison.Ordinal)).ToArray();
                    foreach (var row in families.Rows.Skip(1))
                    {
                        var next = row.Roots[family].GetComponentsInChildren<MeshFilter>(true)
                            .Where(filter => filter.name.StartsWith("Shared side architecture",StringComparison.Ordinal)).ToArray();
                        Require(reference.Length == 4 && next.Length == reference.Length, "Station family shared mesh groups differ between modules.");
                        for (int part = 0; part < reference.Length; part++)
                            Require(reference[part].sharedMesh == next[part].sharedMesh &&
                                reference[part].GetComponent<Renderer>().sharedMaterial == next[part].GetComponent<Renderer>().sharedMaterial,
                                "Station modules duplicate their family meshes or materials instead of sharing saved assets.");
                    }
                    product.OpenCareer(); product.CareerButtons[family * 3].onClick.Invoke();
                    game.presentation.Sync(game.Run); game.SendMessage("UpdateUI");
                    for (int module = 0; module < families.Rows.Length; module++)
                        Require(families.ActiveFamilyForModule(module) == family && families.Rows[module].Roots[family].activeSelf,
                            "The actual career entry activated the wrong station architecture family.");
                    capture("m4-family-" + family + ".png"); game.EndProductRun();
                }
                checks.Add("Three actual career entries activate distinct saved station families; side meshes/materials are shared and stay outside collision space");
                // Presentation-only travel sampling: no physics, collisions or device performance are inferred.
                var visualRun = new MetroRun(game.route,MetroProductCatalog.Endless(game.route,7123)) { Phase=RunPhase.Running };
                var seenFamilies = new HashSet<int>();
                int[] priorFamilies = new int[families.Rows.Length];
                int[] priorCycles = new int[families.Rows.Length];
                float[] priorZ = new float[families.Rows.Length];
                string assetsBefore = FamilyAssetFingerprint(families);
                for (int distance = 0; distance <= 2000; distance += 2)
                {
                    visualRun.Distance = distance;
                    families.Sync(visualRun,game.presentation.distanceScale);
                    for (int module = 0; module < families.Rows.Length; module++)
                    {
                        int active = families.ActiveFamilyForModule(module);
                        if (active >= 0) seenFamilies.Add(active);
                        float z = MetroStationFlow.ModuleZ(module,distance * game.presentation.distanceScale,families.Rows.Length,out int cycle);
                        if (distance > 0 && active != priorFamilies[module])
                            Require(cycle==priorCycles[module]+1 && priorZ[module] <= -MetroStationFlow.BackMargin+2*game.presentation.distanceScale+.01f && z > 80,
                                "Endless station architecture changed before its module wrapped: distance=" + distance +
                                " module=" + module + " priorZ=" + priorZ[module] + " newZ=" + z + " family=" + priorFamilies[module] + "→" + active);
                        priorFamilies[module] = active; priorZ[module] = z;priorCycles[module]=cycle;
                    }
                }
                Require(seenFamilies.Count == 3 && assetsBefore == FamilyAssetFingerprint(families),
                    "Endless presentation did not use all three families or replaced their shared mesh/material assets.");
                checks.Add("Presentation-only 0–2000m endless sampling uses all three families; architecture changes only on rear module wraps and shared asset IDs remain stable");

                product.OpenGarage();
                Require(product.GaragePreviews.Length == 3 && product.GaragePreviews.All(preview => preview.sprite && preview.preserveAspect && !preview.raycastTarget) &&
                    product.GaragePreviews.Select(preview => preview.sprite).Distinct().Count() == 3,
                    "Garage does not show three distinct undistorted non-blocking board preview sprites.");
                capture("m4-garage-previews.png");
                checks.Add("Garage presents three separate approved board-shape preview sprites without blocking touch targets");
            }
            finally
            {
                product.RestoreDefaultStore(); game.StartRun();
                string full = Path.GetFullPath(directory), temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(temp,StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("MetroDrift-QA-",StringComparison.Ordinal))
                    throw new InvalidOperationException("Unexpected M4 QA cleanup path.");
                if (Directory.Exists(full)) Directory.Delete(full,true);
            }
            return checks;
        }
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            var checks = new List<string>();
            Require(MetroProductCatalog.CareerCount == 12, "Career catalog does not contain twelve levels.");
            Require(MetroProductCatalog.LevelId(0) == "kadikoy-01" && MetroProductCatalog.LevelId(1) == "kadikoy-02",
                "M4 changed the persisted first two career identifiers.");
            var migrated = MetroProfileV2.FromJson("{\"Version\":2,\"Wallet\":73,\"LegacyBest\":11,\"IssuedSequence\":0,\"SettledSequence\":0,\"Levels\":[{\"LevelId\":\"kadikoy-01\",\"Completed\":true,\"Unlocked\":true,\"Stars\":2}],\"RewardClaims\":[\"first-clear:kadikoy-01\"]}",null);
            Require(migrated.Wallet == 73 && migrated.Level(0).Completed && migrated.Level(0).Stars == 2 && migrated.IsUnlocked(1) && migrated.Levels.Count == 12,
                "Twelve-level migration reset prior wallet/stars/unlock state.");
            checks.Add("Twelve-level catalog preserves the original two IDs and migrates their wallet, completion, stars and next unlock");
            foreach (int hz in new[] {30,60,120})
            {
                // The appended finals have separate real skill drivers in FinalsRules.
                for (int index = 0; index < 9; index++)
                {
                    var summary = Complete(route,index,hz);
                    Require(summary.GoalCompleted && summary.Stars >= 1 && summary.Stars <= 3,
                        "Actual career win has invalid objective or star outcome.");
                }
                checks.Add("All nine actual career goals are winnable at " + hz + "Hz without shield or objective-counter shortcuts");
            }
            foreach (int hz in new[] {30,60,120})
            {
                var items = MetroChunkCatalog.Create(route,0,0).Concat(MetroChunkCatalog.Create(route,3,1)).OrderBy(item=>item.z).ToArray();
                var definition = new MetroRunDefinition("qa-acceleration", "QA acceleration", MetroMode.Career,0,0,240,0,items,Array.Empty<float>());
                var boundary = new MetroRun(route,definition) { Phase=RunPhase.Running, Distance=180.2f, X=0, Target=0 };
                boundary.RefreshContent();
                Require(boundary.CurrentSpeed == route.secondSpeed && boundary.Jump(), "Single post-acceleration jump was rejected.");
                while (boundary.Phase == RunPhase.Running && boundary.Distance < 187) boundary.Step(1f/hz);
                Require(boundary.Phase == RunPhase.Running && boundary.Jumps == 1 && boundary.Target == 0,
                    "Single post-acceleration jump failed the same-lane 184m cart at " + hz + "Hz: " + boundary.Reason);
            }
            checks.Add("One explicit jump after the 180m acceleration clears the same-lane 184m cart at 30/60/120Hz");
            var fresh = MetroProfileV2.FromJson(null,null);
            var aborted = new MetroRun(route,MetroProductCatalog.Career(route,0)) { Phase=RunPhase.Running };
            aborted.Abort(); fresh.Settle(aborted.CreateSummary(),fresh.BeginRun(aborted.Id));
            Require(!fresh.IsUnlocked(1) && !fresh.Level(0).Completed, "A failed M4 career run unlocked progression.");
            checks.Add("Failed career attempts cannot unlock the next level");
            return checks;
        }
    }
}
