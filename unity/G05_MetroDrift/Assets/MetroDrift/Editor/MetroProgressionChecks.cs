using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroProgressionChecks
    {
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        static void Cleanup(string directory)
        {
            string full = Path.GetFullPath(directory);
            string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(temp, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("MetroDrift-QA-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected progression QA cleanup path.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
        static MetroRunSummary GoalRun(MetroRoute route, int target)
        {
            var coin = route.items.First(item => item.kind == ItemKind.Coin && item.y == 0).Copy();
            coin.z = 10; coin.lane = 0; coin.instanceId = 1; coin.templateIndex = route.items.FindIndex(item => item.kind == ItemKind.Coin && item.y == 0);
            var definition = new MetroRunDefinition(MetroProductCatalog.LevelId(0), "QA coin objective", MetroMode.Career, 0, 0,
                40, 100, new[] { coin }, Array.Empty<float>(), goal: MetroCareerGoal.CoinCollections, goalTarget: target);
            var run = new MetroRun(route, definition) { Phase = RunPhase.Running };
            int guard = 120 * 10;
            while (run.Phase == RunPhase.Running && guard-- > 0) run.Step(1f/120);
            Require(run.Phase == RunPhase.Result, "Objective QA run never ended.");
            return run.CreateSummary();
        }
        static void SetMetric(MetroRunSummary summary, MetroMissionMetric metric, float value)
        {
            switch (metric)
            {
                case MetroMissionMetric.Distance: summary.Distance = value; break;
                case MetroMissionMetric.Coins: summary.CoinCollections = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Jumps: summary.Jumps = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Ducks: summary.Ducks = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Hazards: summary.HazardClears = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Tricks: summary.Tricks = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Roof: summary.RoofDistance = value; break;
                case MetroMissionMetric.Magnet: summary.MagnetCoins = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Double: summary.BonusChips = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.Shield: summary.ShieldBlocks = Mathf.CeilToInt(value); break;
                case MetroMissionMetric.ActiveTime: summary.ActiveTime = value; break;
                case MetroMissionMetric.Combo: summary.BestCombo = Mathf.CeilToInt(value); break;
            }
        }
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            var checks = new List<string>();
            Require(MetroMissions.Count == 12 && MetroBoardCatalog.Count == 3, "M3 catalog does not contain twelve missions and three boards.");
            var profile = MetroProfileV2.FromJson(null, null);
            Require(profile.ActiveMissions.Count == 3 && profile.ActiveMissions.Select(m => m.InstanceId).Distinct().Count() == 3,
                "A new profile does not have exactly three distinct active mission instances.");
            checks.Add("Twelve mission templates, three active mission instances and three cosmetic boards are configured");
            for (int templateId = 0; templateId < MetroMissions.Count; templateId++)
            {
                var template = MetroMissions.Template(templateId);
                var missionProfile = MetroProfileV2.FromJson(null, null);
                missionProfile.ActiveMissions = new List<MetroMissionState> {
                    new MetroMissionState { InstanceId = 101, TemplateId = templateId },
                    new MetroMissionState { InstanceId = 102, TemplateId = (templateId + 1) % MetroMissions.Count },
                    new MetroMissionState { InstanceId = 103, TemplateId = (templateId + 2) % MetroMissions.Count } };
                // Explicit synthetic summary isolates each counter from the unrelated score/currency fields.
                var emptySummary = new MetroRunSummary { RunId = "qa-empty-" + templateId, Mode = MetroMode.Endless,
                    EndReason = MetroEndReason.Abandoned, Score = 999, Chips = 999 };
                missionProfile.Settle(emptySummary, missionProfile.BeginRun(emptySummary.RunId));
                Require(missionProfile.ActiveMissions[0].Progress == 0,
                    "Unrelated score/currency advanced mission " + templateId);
                var summary = new MetroRunSummary { RunId = "qa-metric-" + templateId, Mode = MetroMode.Endless,
                    EndReason = MetroEndReason.Abandoned };
                float expected = Mathf.Ceil(template.Target * .5f);
                SetMetric(summary, template.Metric, expected);
                long ticket = missionProfile.BeginRun(summary.RunId);
                Require(missionProfile.Settle(summary, ticket).Applied && missionProfile.ActiveMissions[0].Progress == expected,
                    "Typed run counter did not advance mission " + templateId + " exactly once");
                Require(!missionProfile.Settle(summary, ticket).Applied && missionProfile.ActiveMissions[0].Progress == expected,
                    "Duplicate settlement advanced mission " + templateId + " a second time");
            }
            checks.Add("All twelve missions consume their typed run counter once; unrelated score/currency and duplicate settlement do not advance them");
            var migrated = MetroProfileV2.FromJson("{\"Version\":2,\"Wallet\":73,\"LegacyBest\":11,\"EndlessBest\":0,\"EndlessDistance\":0,\"IssuedSequence\":0,\"SettledSequence\":0,\"Levels\":[],\"RewardClaims\":[]}", null);
            Require(migrated.Wallet == 73 && migrated.LegacyBest == 11 && migrated.ActiveMissions.Count == 3 &&
                migrated.OwnedBoards.Contains(MetroBoardCatalog.OriginalId), "Existing valid M1 v2 profile without M3 fields failed migration: wallet=" + migrated.Wallet + " best=" + migrated.LegacyBest + " missions=" + migrated.ActiveMissions.Count);
            checks.Add("An existing v2 profile missing mission/garage fields gains defaults without losing wallet or legacy best");
            var cycling = MetroProfileV2.FromJson(null, null);
            int startingJsonLength = cycling.ToJson().Length, halfwayLength = 0;
            var visited = new HashSet<int>();
            for (int cycle = 0; cycle < 120; cycle++)
            {
                int slot = cycle % 3;
                var mission = cycling.ActiveMissions[slot];
                var template = MetroMissions.Template(mission.TemplateId);
                visited.Add(mission.TemplateId);
                var earned = new MetroRunSummary { RunId = "qa-cycle-" + cycle, Mode = MetroMode.Endless, EndReason = MetroEndReason.Abandoned };
                SetMetric(earned, template.Metric, template.Target);
                Require(cycling.Settle(earned, cycling.BeginRun(earned.RunId)).Applied, "Mission cycling run did not settle.");
                Require(cycling.ClaimMission(slot, mission.InstanceId), "Earned mission cycling reward was not claimable.");
                int paidWallet = cycling.Wallet;
                Require(!cycling.ClaimMission(slot, mission.InstanceId) && cycling.Wallet == paidWallet && cycling.ActiveMissions.Count == 3 &&
                    cycling.ActiveMissions.Select(item => item.InstanceId).Distinct().Count() == 3,
                    "Mission replacement grew active slots, reused identities or allowed a stale claim.");
                if (cycle == 59) halfwayLength = cycling.ToJson().Length;
            }
            int finalLength = cycling.ToJson().Length;
            Require(visited.Count == 12 && finalLength < 12000 && finalLength - halfwayLength < 512,
                "Repeated mission claims accumulated an unbounded profile history or failed to rotate all twelve templates.");
            string cycleDirectory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            try
            {
                var cycleStore = new MetroProfileStore(cycleDirectory); cycleStore.Save(cycling);
                var loaded = new MetroProfileStore(cycleDirectory).Load();
                Require(loaded.Wallet == cycling.Wallet && loaded.ActiveMissions.Select(item => item.InstanceId).SequenceEqual(cycling.ActiveMissions.Select(item => item.InstanceId)),
                    "Claim-cycle wallet and current three mission identities did not survive disk reload.");
            }
            finally { Cleanup(cycleDirectory); }
            checks.Add("120 earned mission claims rotate all twelve templates, retain three slots and persist bounded profile size " + startingJsonLength + "→" + halfwayLength + "→" + finalLength);

            var failed = GoalRun(route, 2);
            Require(!failed.Won && failed.EndReason == MetroEndReason.ObjectiveFailed && !failed.GoalCompleted,
                "Finishing the road without its coin objective was incorrectly won.");
            var failPay = profile.Settle(failed, profile.BeginRun(failed.RunId));
            Require(failPay.Applied && failPay.FirstClearReward == 0 && !profile.IsUnlocked(1) && !profile.Level(0).Completed,
                "A failed career objective unlocked or granted a first-clear reward.");
            var won = GoalRun(route, 1);
            Require(won.Won && won.GoalCompleted && won.Stars >= 1, "The same content did not win with a satisfied coin objective.");
            profile.Settle(won, profile.BeginRun(won.RunId));
            Require(profile.IsUnlocked(1) && profile.Level(0).Completed && profile.Level(0).Stars == won.Stars,
                "Actual objective completion did not persist its stars and career unlock.");
            checks.Add("Identical career content fails an unmet objective and wins a met objective; only success unlocks and records actual stars");
            var empty = MetroProfileV2.FromJson(null, null);
            string cyan = MetroBoardCatalog.Id(1);
            Require(!empty.BuyBoard(cyan) && !empty.EquipBoard(cyan) && empty.Wallet == 0,
                "An unaffordable or unowned cosmetic was purchased/equipped.");
            checks.Add("Insufficient balance and unowned-board equip are blocked without changing wallet");
            return checks;
        }
        static string BoardFingerprint(MetroPresentation view)
        {
            return string.Join("|", view.board.GetComponentsInChildren<Renderer>(true).Select(renderer => {
                var mesh = renderer.GetComponent<MeshFilter>();
                return renderer.GetInstanceID() + ":" + (mesh && mesh.sharedMesh ? mesh.sharedMesh.GetInstanceID() : 0) + ":" +
                    string.Join(",", renderer.sharedMaterials.Select(material => material ? material.GetInstanceID().ToString() : "null"));
            }));
        }
        static void CheckBoardAccent(MetroPresentation view, string id)
        {
            int slots = 0;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in view.board.GetComponentsInChildren<Renderer>(true))
            for (int slot = 0; slot < renderer.sharedMaterials.Length; slot++)
            {
                if (!renderer.sharedMaterials[slot] || renderer.sharedMaterials[slot].name != "PULSE_Magenta") continue;
                slots++; block.Clear(); renderer.GetPropertyBlock(block, slot);
                if (id == MetroBoardCatalog.OriginalId) Require(block.isEmpty, "Original board did not clear its cosmetic property block.");
                else Require(!block.isEmpty && ((Vector4)(block.GetColor("_EmissionColor") - MetroBoardCatalog.Accent(id) * 1.25f)).sqrMagnitude < .0001f,
                    "Equipped board does not have its visible per-slot emission accent.");
            }
            Require(slots > 0, "No actual PULSE_Magenta renderer slot was available for cosmetic verification.");
        }
        public static IEnumerable<string> Scene(MetroGame game, Action<string> capture)
        {
            var checks = new List<string>();
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-QA-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var product = game.Product;
            try
            {
                product.UseTestStore(directory, "{\"best\":0,\"wallet\":10000}");
                product.OpenHome(); product.HomeMissionsButton.onClick.Invoke();
                Require(product.MissionScreen.activeInHierarchy, "Actual missions home button did not open its screen.");
                var first = product.Profile.ActiveMissions[0];
                first.Progress = MetroMissions.Template(first.TemplateId).Target;
                long oldId = first.InstanceId;
                int before = product.Profile.Wallet, reward = MetroMissions.Template(first.TemplateId).Reward;
                product.OpenMissions(); capture("m3-missions.png");
                product.MissionClaimButtons[0].onClick.Invoke();
                var saved = new MetroProfileStore(directory).Load();
                Require(saved.Wallet == before + reward && saved.ActiveMissions[0].InstanceId != oldId,
                    "Actual claim button did not persist one reward and replace the completed mission instance.");
                Require(!product.ClaimMissionFromUI(0, oldId) && product.Profile.Wallet == saved.Wallet,
                    "Stale mission callback paid a replacement mission or duplicated its reward.");
                checks.Add("Actual mission claim writes one reward and replacement to disk; a stale callback cannot claim again");
                var pending = product.Profile.ActiveMissions[0];
                pending.Progress = MetroMissions.Template(pending.TemplateId).Target;
                product.OpenMissions();
                long pendingId = pending.InstanceId;
                int pendingWallet = product.Profile.Wallet;
                string blocked = new MetroProfileStore(directory).PrimaryPath + ".tmp";
                Directory.CreateDirectory(blocked);
                Require(!product.ClaimMissionFromUI(0, pendingId) && product.Profile.Wallet == pendingWallet &&
                    product.Profile.ActiveMissions[0].InstanceId == pendingId,
                    "Failed mission save did not roll back the uncommitted wallet and mission instance.");
                Directory.Delete(blocked);
                product.OpenMissions(); product.MissionClaimButtons[0].onClick.Invoke();
                Require(new MetroProfileStore(directory).Load().ActiveMissions[0].InstanceId != pendingId,
                    "Mission claim could not be retried after a real filesystem write failure.");
                checks.Add("A real isolated filesystem write failure rolls back claim state; actual claim retry succeeds");
                product.OpenHome(); product.HomeGarageButton.onClick.Invoke();
                Require(product.GarageScreen.activeInHierarchy, "Actual garage button did not open garage.");
                string board = MetroBoardCatalog.Id(1);
                int garageWallet = product.Profile.Wallet;
                string boardFingerprint = BoardFingerprint(game.presentation);
                float speed = game.Run.CurrentSpeed, jump = game.route.jumpSpeed, gravity = game.route.gravity, lane = game.route.laneSeconds;
                Directory.CreateDirectory(blocked);
                Require(!product.BuyOrEquipBoard(board) && product.Profile.Wallet == garageWallet && !product.Profile.OwnedBoards.Contains(board),
                    "Failed garage save did not roll back the purchase and wallet.");
                Directory.Delete(blocked);
                product.OpenGarage();
                product.GarageButtons[1].onClick.Invoke(); product.GarageButtons[1].onClick.Invoke();
                var garageSaved = new MetroProfileStore(directory).Load();
                Require(garageSaved.OwnedBoards.Contains(board) && garageSaved.EquippedBoardId == board &&
                    garageSaved.Wallet == garageWallet - MetroBoardCatalog.Price(board),
                    "Garage buy/equip did not persist or charged the same cosmetic twice.");
                Require(game.Run.CurrentSpeed == speed && game.route.jumpSpeed == jump && game.route.gravity == gravity && game.route.laneSeconds == lane,
                    "Cosmetic garage purchase altered actual runner movement settings.");
                CheckBoardAccent(game.presentation, board);
                Require(BoardFingerprint(game.presentation) == boardFingerprint, "Cosmetic equip replaced a board mesh or shared material.");
                capture("m3-garage.png");
                product.GarageButtons[0].onClick.Invoke();
                CheckBoardAccent(game.presentation, MetroBoardCatalog.OriginalId);
                Require(BoardFingerprint(game.presentation) == boardFingerprint, "Original cosmetic reset replaced the board mesh/material.");
                checks.Add("Actual garage buy/equip persists once, visibly overrides the correct renderer slot, restores original and preserves mesh/material/movement settings");
                product.OpenCareer(); product.CareerButtons[0].onClick.Invoke();
                game.presentation.Sync(game.Run); game.SendMessage("UpdateUI"); capture("m3-goal-hud.png");
                float activeTime = game.Run.Time;
                var progress = product.Profile.ActiveMissions.Select(mission => mission.Progress).ToArray();
                game.Pause();
                for (int i = 0; i < 60; i++) game.Advance(1f/30);
                Require(game.Run.Time == activeTime && progress.SequenceEqual(product.Profile.ActiveMissions.Select(mission => mission.Progress)),
                    "Pause advanced the mission active-time clock or progress.");
                game.Action();
                for (int i = 0; i < 60; i++) game.Advance(1f/30);
                Require(game.Run.Phase == RunPhase.Countdown && game.Run.Time == activeTime,
                    "Resume countdown advanced the active mission clock.");
                checks.Add("Actual game pause and resume countdown do not advance active mission time or profile progress");
                game.EndProductRun();
            }
            finally { product.RestoreDefaultStore(); game.StartRun(); Cleanup(directory); }
            return checks;
        }
    }
}
