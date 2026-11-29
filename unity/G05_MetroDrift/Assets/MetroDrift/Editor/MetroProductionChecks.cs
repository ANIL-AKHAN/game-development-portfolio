using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // All persistence checks use a unique temporary directory, never the player's profile.
    public static class MetroProductionChecks
    {
        public static IEnumerable<string> EndlessRules(MetroRoute source)
        {
            var checks = new List<string>();
            string Fingerprint(int seed) => string.Join("|", Enumerable.Range(0, 40).Select(i =>
                string.Join(";",MetroChunkCatalog.Create(source,MetroChunkCatalog.PatternAt(seed,i,2),i,2,seed).Select(item=>JsonUtility.ToJson(item)))));
            if (Fingerprint(7123) != Fingerprint(7123) || Fingerprint(7123) == Fingerprint(9981))
                throw new Exception("Endless seed replay or seed variation failed.");
            checks.Add("Same endless seed reproduces forty chunk fingerprints; a different seed changes the sequence");
            foreach (float speed in new[] { 12f, 15f, 18f })
            {
                var route = UnityEngine.Object.Instantiate(source);
                route.firstSpeed = route.secondSpeed = speed;
                try
                {
                    foreach (int hz in new[] { 30, 60, 120 })
                    {
                        foreach (float laneDelay in new[] { -.20f, .20f })
                        for (int left = 0; left < MetroChunkCatalog.Count; left++)
                        for (int right = 0; right < MetroChunkCatalog.Count; right++)
                        {
                            var items = MetroChunkCatalog.Create(route,left,0,2,0).Concat(MetroChunkCatalog.Create(route,right,1,2,0))
                                .OrderBy(item => item.z).ToArray();
                            var definition = new MetroRunDefinition("qa-seam", "QA seam", MetroMode.Career, 0, 0,
                                MetroChunkCatalog.Length * 2, 0, items, Array.Empty<float>(),routeRevision:2);
                            var run = new MetroRun(route, definition) { Phase = RunPhase.Running };
                            int guard = hz * 30;
                            while (run.Phase == RunPhase.Running && guard-- > 0)
                            {
                                int pattern = run.Distance < MetroChunkCatalog.Length ? left : right;
                                DriveChunk(run, pattern, laneDelay);
                                run.Step(1f/hz);
                            }
                            if (!run.Won) throw new Exception("Chunk seam " + left + "→" + right + " at " + speed + "m/s " + hz + "Hz: " + run.Reason);
                        }
                        checks.Add("All ordered endless chunk seams survive actual simulation with early/late lane input at " + speed + "m/s and " + hz + "Hz");
                        foreach (int pattern in new[] { 1, 3, 6, 8 })
                        foreach (float duckOffset in new[] { -.25f, 0f, .25f })
                        foreach (float jumpLead in new[] { .20f, .30f, .40f })
                        {
                            var items = MetroChunkCatalog.Create(route, pattern, 0);
                            var roof = items.First(item => item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead);
                            var hazard = items.First(item => item.lane == roof.lane && item.z > roof.z &&
                                (item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart));
                            var definition = new MetroRunDefinition("qa-same-lane", "QA same lane", MetroMode.Career, 0, 0,
                                MetroChunkCatalog.Length, 0, items, Array.Empty<float>());
                            var run = new MetroRun(route, definition) { Phase = RunPhase.Running,
                                Distance = roof.z - speed * .20f + duckOffset, X = roof.lane, Target = roof.lane };
                            run.RefreshContent();
                            if (!run.Duck()) throw new Exception("Chunk duck input rejected.");
                            float jumpAt = hazard.z - speed * jumpLead;
                            while (run.Phase == RunPhase.Running && run.Distance < jumpAt) run.Step(1f/hz);
                            if (!run.Jump()) throw new Exception("Chunk same-lane jump rejected: " + pattern + " speed=" + speed + " hz=" + hz +
                                " duckOffset=" + duckOffset + " jumpLead=" + jumpLead + " phase=" + run.Phase +
                                " distance=" + run.Distance + " duckRemaining=" + run.DuckRemaining + " reason=" + run.Reason);
                            while (run.Phase == RunPhase.Running && run.Distance < hazard.z + hazard.length + 1) run.Step(1f/hz);
                            if (run.Phase != RunPhase.Running || run.Target != roof.lane)
                                throw new Exception("Chunk same-lane roof-to-jump failed: " + pattern + " " + run.Reason);
                        }
                        checks.Add("Four endless roof-to-jump patterns survive nine early/late input combinations in the same lane at " + speed + "m/s and " + hz + "Hz");
                        if (speed == 18 && hz == 30)
                        {
                            var items = MetroChunkCatalog.Create(route, 1, 0);
                            var roof = items.First(item => item.kind == ItemKind.Tunnel);
                            var definition = new MetroRunDefinition("qa-late-duck", "QA late duck", MetroMode.Career, 0, 0,
                                MetroChunkCatalog.Length, 0, items, Array.Empty<float>());
                            // Preserve the original failing input as an intentional negative case:
                            // 1.75m to the nominal entrance, only 1.43m (~79ms) to its collision lip.
                            var late = new MetroRun(route, definition) { Phase = RunPhase.Running,
                                Distance = roof.z - 1.75f, X = roof.lane, Target = roof.lane };
                            late.RefreshContent(); late.Duck();
                            while (late.Phase == RunPhase.Running && late.Distance < roof.z + 2) late.Step(1f/hz);
                            if (late.Phase != RunPhase.Result || late.EndReason != MetroEndReason.Collision)
                                throw new Exception("Deliberately too-late 79ms duck unexpectedly bypassed the tunnel collision.");
                            checks.Add("Original too-late 79ms duck remains a fatal tunnel collision at 18m/s and30Hz");
                        }
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(route); }
            }
            return checks;
        }
        static void DriveChunk(MetroRun run, int pattern, float delaySeconds = 0)
        {
            float local = run.Distance % MetroChunkCatalog.Length;
            int lane = MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(Mathf.Max(0, local - run.CurrentSpeed * delaySeconds));
            if (Mathf.Abs(run.X - run.Target) < .001f && run.Target != lane) run.Move(lane > run.Target ? 1 : -1);
            foreach (var item in run.Items)
            {
                float ahead = item.z - run.Distance;
                if (item.lane != lane) continue;
                if ((item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) && ahead <= 3 && ahead > 2) run.Duck();
                if ((item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart) && ahead <= 4 && ahead > 1) run.Jump();
            }
        }
        public static IEnumerable<string> EndlessScene(MetroGame game, Action<string> capture)
        {
            var checks = new List<string>();
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var product = game.Product;
            try
            {
                product.UseTestStore(directory, "{\"best\":88,\"wallet\":19,\"lastRun\":\"old-paid\"}");
                product.OpenHome();
                int beforeEndlessCreated = game.presentation.RoutePool.CreatedCount;
                product.HomeEndlessButton.onClick.Invoke();
                if (game.Run.Mode != MetroMode.Endless || game.Run.Phase != RunPhase.Running || game.Run.Definition.RouteRevision!=MetroTransferChunks.Revision)
                    throw new Exception("Actual endless home button did not start the current revision3 endless run: "+game.Run.Mode+" / "+game.Run.Phase+" / "+game.Run.Definition.RouteRevision);
                checks.Add("Actual home endless button starts a seeded endless session");
                int revision=game.Run.Definition.RouteRevision;
                var templates=new List<RouteItem[]>();
                for(int pattern=0;pattern<MetroChunkCatalog.CountForRevision(revision);pattern++)
                {
                    for(int variant=0;variant<(pattern<MetroCityChunks.LegacyCount?1:2);variant++)
                        templates.Add(MetroChunkCatalog.CreateVariant(game.route,pattern,0,revision,variant));
                }
                int maximumItems=templates.Max(items=>items.Length)*3;
                var perTemplate=new Dictionary<int,int>();
                foreach(var items in templates)
                    foreach(var group in items.GroupBy(item=>MetroExpansionViews.Key(item)))
                        perTemplate[group.Key]=Math.Max(perTemplate.TryGetValue(group.Key,out int prior)?prior:0,group.Count());
                int fixedPrewarmBudget = perTemplate.Values.Sum() * 3;
                game.presentation.Sync(game.Run);
                int initialCreated = game.presentation.RoutePool.CreatedCount;
                if (initialCreated > beforeEndlessCreated + fixedPrewarmBudget)
                    throw new Exception("Endless initial pool exceeds its finite per-template budget: initial=" + initialCreated +
                        " prior=" + beforeEndlessCreated + " budget=" + fixedPrewarmBudget);
                int warmCreated = -1, cards = 0, peakItems = 0, ticks = 0;
                while (game.Run.Time < 600 && game.Run.Phase != RunPhase.Result && ticks++ < 30 * 660)
                {
                    if (game.Run.Phase == RunPhase.PowerChoice)
                    {
                        game.powerButtons[cards % 2].onClick.Invoke(); cards++;
                    }
                    int pattern = MetroChunkCatalog.PatternAt(game.Run.Definition.Seed, (long)(game.Run.Distance / MetroChunkCatalog.Length),game.Run.Definition.RouteRevision);
                    DriveChunk(game.Run, pattern);
                    game.Advance(1f/30);
                    if (ticks % 15 != 0) continue;
                    game.presentation.Sync(game.Run);
                    peakItems = Math.Max(peakItems, game.Run.Items.Count);
                    if (game.Run.Items.Count > maximumItems || game.Run.Items.Select(item => item.instanceId).Distinct().Count() != game.Run.Items.Count ||
                        game.presentation.RoutePool.ActiveCount != game.Run.Items.Count)
                        throw new Exception("Endless live source/view window overflow or duplicate identity.");
                    if (game.presentation.RoutePool.CreatedCount != initialCreated)
                        throw new Exception("Endless allocates route views after fixed prewarm: initial=" + initialCreated +
                            " created=" + game.presentation.RoutePool.CreatedCount + " peak=" + game.presentation.RoutePool.PeakActiveCount +
                            " active=" + game.presentation.RoutePool.ActiveCount + " time=" + game.Run.Time + " itemsLimit=" + maximumItems + " budget=" + fixedPrewarmBudget);
                    if (game.Run.Time > 300 && warmCreated < 0) warmCreated = game.presentation.RoutePool.CreatedCount;
                }
                game.presentation.Sync(game.Run);
                if (game.Run.Phase == RunPhase.Result || game.Run.Time < 600 || cards < 3)
                    throw new Exception("Ten-minute endless simulation failed at " + game.Run.Distance + ": " + game.Run.Reason);
                checks.Add("Ten simulated minutes of actual endless gameplay continue through " + cards + " power-card callbacks; seed=" + game.Run.Definition.Seed + " distance=" + game.Run.Distance);
                if (peakItems <= 0 || game.presentation.RoutePool.CreatedCount > beforeEndlessCreated + fixedPrewarmBudget ||
                    game.presentation.RoutePool.CreatedCount != warmCreated)
                    throw new Exception("Endless pool is not bounded/stable: initial=" + initialCreated + " created=" + game.presentation.RoutePool.CreatedCount +
                        " warm=" + warmCreated + " peak=" + game.presentation.RoutePool.PeakActiveCount + " peakItems=" + peakItems +
                        " itemsLimit=" + maximumItems + " budget=" + fixedPrewarmBudget);
                checks.Add("Ten-minute simulation bounds items=" + peakItems + "/" + maximumItems + "; pool created=" + game.presentation.RoutePool.CreatedCount + " initial=" + initialCreated + " warmup=" + warmCreated + " fixedBudget=" + fixedPrewarmBudget + " (simulation, not device performance)");
                game.SendMessage("UpdateUI"); capture("m2-endless-longrun.png");
                game.EndProductRun(); game.SendMessage("UpdateUI");
                var saved = new MetroProfileStore(directory).Load();
                if (!game.Run.Paid || !product.LastSettlement.Applied || saved.EndlessDistance < game.Run.Distance - .01f ||
                    saved.EndlessBest != game.Run.Score || saved.LegacyBest != 88 || saved.Level(0).Completed || saved.Wallet != 19 + game.Run.Chips)
                    throw new Exception("Endless abort/settlement/reload mixed career or legacy records or lost its reward.");
                checks.Add("Actual endless abort settles once to disk with independent endless records and no career first-clear bonus");
                capture("m2-endless-result.png");
            }
            finally
            {
                product.RestoreDefaultStore(); game.StartRun();
                string full = Path.GetFullPath(directory);
                string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(temp, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("MetroDrift-QA-", StringComparison.Ordinal))
                    throw new InvalidOperationException("Refusing to clean an unexpected QA path.");
                if (Directory.Exists(full)) Directory.Delete(full, true);
            }
            return checks;
        }
        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            var checks = new List<string>();
            void Expect(bool condition, string name) { if (!condition) throw new Exception(name); checks.Add(name); }
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var product = game.Product;
            try
            {
                product.UseTestStore(directory, "{\"best\":88,\"wallet\":19,\"lastRun\":\"old-paid\"}");
                product.OpenHome();
                capture("m1-home.png");
                product.HomeCareerButton.onClick.Invoke();
                Expect(product.MapScreen.activeInHierarchy, "Actual home career button opens the station map");
                product.MapListButton.onClick.Invoke();
                Expect(product.CareerScreen.activeInHierarchy, "Actual map list button opens the level selector");
                product.CareerButtons[0].onClick.Invoke();
                Expect(game.Run.Mode == MetroMode.Career && game.Run.Definition.CareerIndex == 0 && game.Run.Phase == RunPhase.Running,
                    "Actual first career card starts its session definition");
                game.presentation.Sync(game.Run);
                capture("m1-career.png");
                AdvanceCareerScene(game, 0);
                game.SendMessage("UpdateUI");
                Expect(game.Run.Won && game.Run.Paid && product.LastSettlement.Applied && product.Profile.IsUnlocked(1),
                    "Actual career scene completion settles its isolated profile and unlocks level two");
                int wallet = product.Profile.Wallet;
                Expect(new MetroProfileStore(directory).Load().Wallet == wallet && wallet == 19 + game.Run.Chips + 100,
                    "Real game settlement writes run chips and first-clear reward to isolated profile storage");
                capture("m1-result.png");
                product.NextButton.onClick.Invoke();
                Expect(game.Run.Mode == MetroMode.Career && game.Run.Definition.CareerIndex == 1 && game.Run.Phase == RunPhase.Running,
                    "Actual next-level button starts the newly unlocked second career level");
                AdvanceCareerScene(game, 1);
                game.SendMessage("UpdateUI");
                Expect(game.Run.Won && product.Profile.Level(1).Completed,
                    "Second authored career finishes in the live bounded-view scene");
                Expect(game.presentation.RoutePool.PeakActiveCount < game.Run.Definition.Items.Length &&
                       game.presentation.RoutePool.CreatedCount < game.Run.Definition.Items.Length,
                    "Scene route pool reuses views instead of instantiating the complete repeated career definition");
                product.RetryButton.onClick.Invoke();
                Expect(game.Run.Definition.CareerIndex == 1 && game.Run.Distance == 0,
                    "Actual retry restarts the selected career level without changing mode");
                game.EndProductRun();
                game.SendMessage("UpdateUI");
                Expect(!game.Run.Won && product.Profile.Level(1).Completed,
                    "Aborting a replay does not erase prior career completion");
                product.ResultHomeButton.onClick.Invoke();
                Expect(product.HomeScreen.activeInHierarchy, "Actual result home button returns to product home");
            }
            finally
            {
                product.RestoreDefaultStore();
                game.StartRun();
                string full = Path.GetFullPath(directory);
                string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(temp, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("MetroDrift-QA-", StringComparison.Ordinal))
                    throw new InvalidOperationException("Refusing to clean an unexpected QA path.");
                if (Directory.Exists(full)) Directory.Delete(full, true);
            }
            return checks;
        }
        static void AdvanceCareerScene(MetroGame game, int index)
        {
            int guard = 120 * 200;
            while (game.Run.Phase != RunPhase.Result && guard-- > 0)
            {
                if (game.Run.Phase == RunPhase.PowerChoice) game.powerButtons[(int)PowerKind.Magnet].onClick.Invoke();
                DriveCareer(game.Run, index, game.route.finish);
                game.Advance(1f/120);
                if (guard % 8 != 0) continue;
                game.presentation.Sync(game.Run);
                if (game.Run.Items.Select(item => item.instanceId).Distinct().Count() != game.Run.Items.Count)
                    throw new Exception("Live route contains duplicate stable instance identities.");
                if (game.Run.Items.Any(item => item.z > game.Run.Distance + MetroRouteStream.Ahead + .5f ||
                    item.z + item.length < game.Run.Distance - MetroRouteStream.Behind - .5f))
                    throw new Exception("Live route contains content outside its bounded window.");
                if (game.presentation.RoutePool.ActiveCount != game.Run.Items.Count)
                    throw new Exception("View pool bindings do not match actual active simulation items.");
            }
            game.presentation.Sync(game.Run);
            if (!game.Run.Won) throw new Exception("Live career scene failed at " + game.Run.Distance + ": " + game.Run.Reason);
        }
        static MetroRunSummary CompleteCareer(MetroRoute route, int index, int hz)
        {
            var run = new MetroRun(route, MetroProductCatalog.Career(route, index));
            run.Phase = RunPhase.Running;
            int guard = hz * 200;
            while (run.Phase != RunPhase.Result && guard-- > 0)
            {
                if (run.Phase == RunPhase.PowerChoice) run.SelectPower(PowerKind.Magnet);
                DriveCareer(run, index, route.finish);
                run.Step(1f / hz);
            }
            if (!run.Won) throw new Exception("Career " + index + " failed at " + run.Distance + ": " + run.Reason);
            return run.CreateSummary();
        }
        static void DriveCareer(MetroRun run, int index, float repeatLength)
        {
            float z = run.Distance % repeatLength;
            int lane = z < 64 ? 0 : z < 87 ? -1 : z < 122 ? 1 : z < 151 ? 0 :
                       z < 188 ? -1 : z < 216 ? 1 : z < 259 ? 0 : z < 287 ? -1 : z < 326 ? 1 : -1;
            if (z >= 75.5f && z < 87) lane = 0;
            if (z >= 124 && z < 134) lane = -1;
            if (z >= 264 && z < 276) lane = 0;
            if (index == 1 && run.Distance < repeatLength) lane = -lane;
            if (Math.Abs(run.X - run.Target) < .001f && run.Target != lane)
                run.Move(lane > run.Target ? 1 : -1);
            foreach (var item in run.Items)
            {
                if (item.lane == lane && (item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) &&
                    item.z - run.Distance <= 2 && item.z - run.Distance > 1)
                    run.Duck();
                if (item.lane == lane && (item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart) &&
                    item.z - run.Distance <= 3 && item.z - run.Distance > .9f)
                    run.Jump();
            }
        }
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            var checks = new List<string>();
            void Expect(bool condition, string name) { if (!condition) throw new Exception(name); checks.Add(name); }
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var store = new MetroProfileStore(directory);
                var profile = store.Load("{\"best\":321,\"wallet\":47,\"lastRun\":\"legacy-paid\"}");
                Expect(profile.LegacyBest == 321 && profile.Wallet == 47 && profile.IsUnlocked(0),
                    "Production profile migrates legacy best/wallet and unlocks first career level");
                long first = profile.BeginRun();
                store.Save(profile);
                var restored = new MetroProfileStore(directory).Load();
                Expect(restored.LegacyBest == 321 && restored.Wallet == 47 && restored.IssuedSequence == first,
                    "Real isolated profile file reload preserves migrated balances and issued ticket");
                long second = restored.BeginRun();
                store.Save(restored);
                var latest = new MetroProfileStore(directory).Load();
                Expect(latest.IssuedSequence == second, "Latest valid atomic profile generation wins on reload");
                File.WriteAllText(store.PrimaryPath, "corrupted-primary");
                var fallback = new MetroProfileStore(directory).Load();
                Expect(fallback.IssuedSequence == first && fallback.Wallet == 47,
                    "Corrupted primary profile recovers the previous valid backup generation");
                File.WriteAllText(store.BackupPath, "corrupted-backup");
                var fresh = new MetroProfileStore(directory).Load();
                Expect(fresh.Wallet == 0 && fresh.IsUnlocked(0),
                    "Both invalid profile files recover a clean playable profile without invented currency");
                Expect(MetroProductCatalog.CareerCount >= 2, "Career catalog contains at least the two M1 levels");
                var firstLevel = MetroProductCatalog.Career(route, 0);
                var nextLevel = MetroProductCatalog.Career(route, 1);
                Expect(firstLevel.CareerIndex == 0 && nextLevel.CareerIndex == 1 && firstLevel.Id != nextLevel.Id,
                    "First two career definitions have distinct stable identifiers and ordered progression");
                var rewardsDirectory = Path.Combine(directory, "rewards");
                Directory.CreateDirectory(rewardsDirectory);
                var rewardStore = new MetroProfileStore(rewardsDirectory);
                var rewardProfile = rewardStore.Load();
                var failed = new MetroRun(route, firstLevel);
                failed.Phase = RunPhase.Running;
                failed.Abort();
                long failedTicket = rewardProfile.BeginRun();
                rewardProfile.Settle(failed.CreateSummary(), failedTicket);
                Expect(!rewardProfile.IsUnlocked(1), "Abandoned first career level does not unlock the next level");
                var summary = CompleteCareer(route, 0, 120);
                long ticket = rewardProfile.BeginRun(summary.RunId);
                rewardStore.Save(rewardProfile);
                var foreign = new MetroRunSummary { RunId = "foreign-ticket", Mode = MetroMode.Career,
                    DefinitionId = firstLevel.Id, CareerIndex = 0, EndReason = MetroEndReason.Completed, Won = true };
                int beforeForeign = rewardProfile.Wallet;
                Expect(!rewardProfile.Settle(foreign, ticket).Applied && rewardProfile.Wallet == beforeForeign && !rewardProfile.IsUnlocked(1),
                    "A persisted ticket bound to another run cannot unlock or pay a forged summary");
                int previousWallet = rewardProfile.Wallet;
                var settlement = rewardProfile.Settle(summary, ticket);
                Expect(settlement.Applied && settlement.FirstClearReward == firstLevel.FirstClearReward &&
                       rewardProfile.Wallet == previousWallet + summary.Chips + firstLevel.FirstClearReward && rewardProfile.IsUnlocked(1),
                    "Actual career win pays run chips plus first-clear reward and unlocks next level");
                rewardStore.Save(rewardProfile);
                var paid = new MetroProfileStore(rewardsDirectory).Load();
                int paidWallet = paid.Wallet;
                Expect(!paid.Settle(summary, ticket).Applied && paid.Wallet == paidWallet,
                    "Duplicate settlement ticket after real disk reload cannot pay again");
                var replay = CompleteCareer(route, 0, 120);
                long replayTicket = paid.BeginRun(replay.RunId);
                var replaySettlement = paid.Settle(replay, replayTicket);
                Expect(replaySettlement.Applied && replaySettlement.FirstClearReward == 0 && paid.Wallet == paidWallet + replay.Chips,
                    "Replaying a cleared career level pays chips but never repeats the first-clear bonus");
                rewardStore.Save(paid);
                var careerReload = new MetroProfileStore(rewardsDirectory).Load();
                Expect(careerReload.IsUnlocked(1) && careerReload.Level(0).Completed && careerReload.Wallet == paid.Wallet,
                    "Career completion, unlock and wallet persist through a second real disk reload");
                foreach (int hz in new[] { 30, 60, 120 })
                {
                    var one = CompleteCareer(route, 0, hz);
                    var two = CompleteCareer(route, 1, hz);
                    Expect(one.Won && two.Won && one.Distance == firstLevel.Length && two.Distance == nextLevel.Length,
                        "Both actual authored career routes complete at " + hz + " Hz");
                }
            }
            finally
            {
                // The resolved target is our GUID-named child of the OS temporary directory.
                string full = Path.GetFullPath(directory);
                string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(temp, StringComparison.OrdinalIgnoreCase) ||
                    !Path.GetFileName(full).StartsWith("MetroDrift-QA-", StringComparison.Ordinal))
                    throw new InvalidOperationException("Refusing to clean an unexpected QA path.");
                if (Directory.Exists(full)) Directory.Delete(full, true);
            }
            return checks;
        }
    }
}
