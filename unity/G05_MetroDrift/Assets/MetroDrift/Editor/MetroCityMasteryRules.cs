// OFF-ASSETS P5 acceptance draft. Do not promote before the P4 gate/runtime hooks.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroCityMasteryRules
    {
        [Serializable] sealed class Envelope {public string payload;}
        [Serializable] sealed class Report {public string utc,error;public bool success;public string[] checks;}
        static readonly List<string> checks=new List<string>();
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        public static void Run()
        {
            var report=new Report{utc=DateTime.UtcNow.ToString("O")};checks.Clear();
            try
            {
                var route=AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root+"Settings/StationRoute.asset");
                Require(route,"P5 exact saved StationRoute required");Catalog();OldProfile();SequentialAndRewards();MalformedAndExcluded();ReadOnlyGetters();ActualP4(route);
                report.success=true;
            }
            catch(Exception exception){report.error=exception.ToString();Debug.LogException(exception);}
            report.checks=checks.ToArray();string output=Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"p5-city-mastery-rule-results.json"),JsonUtility.ToJson(report,true));
            if(Application.isBatchMode)EditorApplication.Exit(report.success?0:1);
        }
        static void Catalog()
        {
            var all=Enumerable.Range(0,18).Select(MetroMasteryContracts.At).ToArray();
            Require(MetroMasteryContracts.Count==18&&all.Select(item=>item.Id).Distinct().Count()==18,"P5 contract IDs/count are not18 unique targets");
            foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))
                Require(all.Where(item=>item.Branch==branch).Select(item=>item.Order).SequenceEqual(Enumerable.Range(0,6)),"P5 branch order invalid "+branch);
            Require(all.All(item=>item.Target>0&& !string.IsNullOrWhiteSpace(item.Title))&&
                all.Where(item=>!string.IsNullOrEmpty(item.RewardId)).Select(item=>item.RewardId).Distinct().Count()==6,
                "P5 contract targets/reward map invalid");
            Require(MetroWardrobeCatalog.Count==17&&Enumerable.Range(0,17).Select(i=>MetroWardrobeCatalog.At(i).Id).Distinct().Count()==17,
                "P5 wardrobe catalog must append six real IDs to old eleven");
            var profile=MetroProfileV2.FromJson(null,"{\"wallet\":9999,\"best\":11}");string before=profile.ToJson();
            for(int i=0;i<6;i++)
            {
                var reward=MetroCityRewards.At(i);
                Require(MetroCityRewards.UnlockOnly(reward.Id)&&MetroWardrobeCatalog.TryGet(reward.Id,out var entry)&&entry.Slot==reward.Slot&&
                    !profile.BuyWardrobe(reward.Id)&&!profile.EquipWardrobe(reward.Id)&&!profile.OwnedWardrobe.Contains(reward.Id),
                    "P5 unearned zero-price mastery reward can be bought/equipped: "+reward.Id);
            }
            Require(profile.ToJson()==before,"P5 blocked unlock-only purchase mutated profile");
            checks.Add("18 unique ordered contracts, three branches, six unique unlock-only rewards and17 wardrobe IDs; free-buy bypass denied");
        }
        static void OldProfile()
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string root=Directory.GetParent(Directory.GetParent(project).FullName).FullName;
            string path=Path.Combine(root,"output","G05_city_P0_20261127","profile","profile-v2.json");
            Require(File.Exists(path),"P5 requires the real preserved pre1.4 profile envelope");
            string old=JsonUtility.FromJson<Envelope>(File.ReadAllText(path)).payload;
            var raw=JsonUtility.FromJson<MetroProfileV2>(old);var loaded=MetroProfileV2.FromJson(old,null);
            Require(raw.Wallet==loaded.Wallet&&raw.LegacyBest==loaded.LegacyBest&&raw.EndlessBest==loaded.EndlessBest&&
                raw.EndlessDistance==loaded.EndlessDistance&&raw.IssuedSequence==loaded.IssuedSequence&&raw.SettledSequence==loaded.SettledSequence&&
                raw.ActiveRunId==loaded.ActiveRunId,"P5 old profile lost wallet/records/sequence/reservation owner");
            foreach(var level in raw.Levels)
                Require(loaded.Levels.Any(value=>value.LevelId==level.LevelId&&value.Completed==level.Completed&&value.Stars==level.Stars&&value.BestScore==level.BestScore),
                    "P5 old level progress lost: "+level.LevelId);
            foreach(var mission in raw.ActiveMissions)
                Require(loaded.ActiveMissions.Any(value=>value.InstanceId==mission.InstanceId&&value.TemplateId==mission.TemplateId&&value.Progress==mission.Progress),
                    "P5 old mission identity/progress changed");
            Require(raw.OwnedWardrobe.All(id=>loaded.OwnedWardrobe.Contains(id))&&raw.OwnedBoards.All(id=>loaded.OwnedBoards.Contains(id))&&
                raw.EquippedJacket==loaded.EquippedJacket&&raw.EquippedShoes==loaded.EquippedShoes&&raw.EquippedHead==loaded.EquippedHead&&raw.EquippedNeon==loaded.EquippedNeon&&
                raw.RewardClaims.All(id=>loaded.RewardClaims.Contains(id))&&raw.DailyDay==loaded.DailyDay&&raw.DailyAttempts==loaded.DailyAttempts&&
                raw.DailyReservedTicket==loaded.DailyReservedTicket&&raw.DailyReservedRunId==loaded.DailyReservedRunId&&
                loaded.CityClaims==0&&loaded.CityRank==0&&loaded.CityContracts.Count==18,"P5 old cosmetics/default city upgrade invalid");
            string upgraded=loaded.ToJson();var reloaded=MetroProfileV2.FromJson(upgraded,null);
            Require(reloaded.ToJson()==upgraded,"P5 old envelope to newJSON to reload did not stabilize");
            checks.Add("Real preserved pre1.4 profile upgrades and roundtrips with old wallet, records, mission identities, career and owned cosmetics retained");
        }
        static MetroRunSummary ModelResult(string id)
        {
            // Explicit model boundary fixture, not a gameplay-completion claim.
            return new MetroRunSummary{RunId=id,Mode=MetroMode.Endless,DefinitionId="model-contract-case",EndReason=MetroEndReason.Completed,
                Distance=2000,HazardClears=50,CleanManuals=10,GrindDistance=500,PulseBest=10,CleanWallRideLandings=10,CleanGrindLandings=10,
                CleanCity180s=10,CleanBoardslides=10,RoofDistance=200,Won=true};
        }
        static long Pay(MetroProfileV2 profile,MetroRunSummary summary)
        {long ticket=profile.BeginRun(summary.RunId);Require(profile.Settle(summary,ticket).Applied,"P5 valid model/real result settlement rejected");return ticket;}
        static void SequentialAndRewards()
        {
            var profile=MetroProfileV2.FromJson(null,null);var rewards=new HashSet<string>();int claims=0;
            for(int order=0;order<6;order++)
            {
                var summary=ModelResult("p5-model-"+order);long ticket=Pay(profile,summary);
                foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))
                {
                    var current=MetroMasteryContracts.At(branch,order);
                    Require(profile.CityState(current.Id).Progress==current.Target&&!profile.CityState(current.Id).Claimed,"P5 current branch target not ready");
                    for(int later=order+1;later<6;later++)Require(profile.CityState(MetroMasteryContracts.At(branch,later).Id).Progress==0,
                        "P5 one settlement retroactively advanced locked later target");
                }
                string settled=profile.ToJson();Require(!profile.Settle(summary,ticket).Applied&&profile.ToJson()==settled,"P5 duplicate settlement advanced city twice");
                foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))
                {
                    var current=MetroMasteryContracts.At(branch,order);int wallet=profile.Wallet;
                    Require(profile.ClaimCityContract(current.Id),"P5 ready contract claim rejected "+current.Id);claims++;
                    if(!string.IsNullOrEmpty(current.RewardId))rewards.Add(current.RewardId);
                    Require(!profile.ClaimCityContract(current.Id)&&profile.Wallet==wallet&&profile.CityClaims==claims&&profile.CityRank==Math.Min(3,claims/6),
                        "P5 duplicate claim paid extra or rank boundary invalid");
                    if(order<5)Require(profile.CityState(MetroMasteryContracts.At(branch,order+1).Id).Progress==0,
                        "P5 claim replayed previous summary into newly unlocked contract");
                }
                profile=MetroProfileV2.FromJson(profile.ToJson(),null);
            }
            Require(claims==18&&profile.CityRank==3&&rewards.Count==6&&rewards.All(id=>profile.OwnedWardrobe.Count(value=>value==id)==1),
                "P5 complete model sequence did not yield exactly three ranks/six unique cosmetics");
            foreach(var mode in new[]{MetroMode.Legacy,MetroMode.Training,(MetroMode)999})
            {
                var summary=ModelResult("excluded");summary.Mode=mode;
                foreach(MetroCityMetric metric in Enum.GetValues(typeof(MetroCityMetric)))Require(MetroMasteryContracts.Measure(metric,summary)==0,
                    "P5 excluded mode measured progress: "+mode+"/"+metric);
            }
            checks.Add("Model settlement boundaries: only first unclaimed per branch advances, no overflow/duplicate/reload retro-credit;6/12/18 rank thresholds and six one-time rewards");
        }
        static void ReadOnlyGetters()
        {
            var profile=MetroProfileV2.FromJson(null,null);var list=profile.CityContracts;var objects=list.ToArray();string before=profile.ToJson();
            // ToJson intentionally normalizes; establish identities AFTER that boundary.
            list=profile.CityContracts;objects=list.ToArray();var contract=MetroMasteryContracts.At(0);int sink=0;
            for(int i=0;i<100;i++){profile.CityState(contract.Id);sink+=profile.CityClaims+profile.CityRank;profile.CityUnlocked(contract);var title=profile.CityRankTitle;}
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<1000;i++)
            {sink+=profile.CityState(contract.Id)!=null?1:0;sink+=profile.CityClaims+profile.CityRank;sink+=profile.CityUnlocked(contract)?1:0;sink+=profile.CityRankTitle.Length;}
            long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Require(ReferenceEquals(list,profile.CityContracts)&&objects.Where((state,index)=>!ReferenceEquals(state,profile.CityContracts[index])).Count()==0&&bytes==0&&sink>0,
                "P5 read-only getters re-normalized/replaced states or allocated managed memory: "+bytes);
            Require(profile.ToJson()==before,"P5 read-only getters changed serialized data meaning");
            checks.Add("1000 warmed getter reads preserve all list/state identities and allocate0 managed bytes; JSON excluded from measured window");
        }
        static void MalformedAndExcluded()
        {
            var profile=MetroProfileV2.FromJson(null,null);
            profile.CityContracts.Add(null);
            profile.CityContracts.Add(new MetroCityContractState{Id="city-flow-01",Progress=float.NaN});
            profile.CityContracts.Add(new MetroCityContractState{Id="city-flow-01",Progress=1,Claimed=true});
            profile.CityContracts.Add(new MetroCityContractState{Id="city-flow-02",Progress=float.MaxValue});
            for(int i=0;i<300;i++)profile.CityContracts.Add(new MetroCityContractState{Id="future-target-"+i,Claimed=true,Progress=float.PositiveInfinity});
            profile=MetroProfileV2.FromJson(profile.ToJson(),null);
            Require(profile.CityContracts.Count<=128&&profile.CityContracts.Select(item=>item.Id).Distinct().Count()==profile.CityContracts.Count&&
                profile.CityClaims==1&&profile.CityRank==0&&profile.CityState("city-flow-01").Progress==1200&&
                profile.CityState("city-flow-02").Progress==12&&profile.CityContracts.All(item=>!float.IsNaN(item.Progress)&&!float.IsInfinity(item.Progress)),
                "P5 malformed duplicate/NaN/overflow/unknown saved states are unbounded or alter current ranks");
            foreach(var mode in new[]{MetroMode.Legacy,MetroMode.Training,(MetroMode)999})
            {
                var clean=MetroProfileV2.FromJson(null,null);var summary=ModelResult("p5-mode-"+(int)mode);summary.Mode=mode;
                long ticket=clean.BeginRun(summary.RunId);string before=clean.ToJson();var settled=clean.Settle(summary,ticket);
                Require(clean.CityContracts.All(state=>state.Progress==0&&!state.Claimed)&&clean.CityClaims==0,
                    "P5 excluded mode advanced contract settlement hook "+mode);
                if(mode!=MetroMode.Legacy)Require(!settled.Applied&&clean.ToJson()==before,"P5 invalid financial mode mutated profile "+mode);
            }
            checks.Add("Malformed/duplicate/future IDs normalize to bounded finite states; Legacy/Training/unknown settlements cannot advance city contracts");
        }
        static void ActualP4(MetroRoute route)
        {
            var profile=MetroProfileV2.FromJson(null,null);
            for(int n=0;n<3;n++)Pay(profile,MetroCityTrickRules.Grind(route,120,false).CreateSummary());
            Require(profile.ClaimCityContract("city-tech-01"),"P5 three real grind landings did not unlock first technical claim");
            for(int n=0;n<3;n++)Pay(profile,RealWall(route).CreateSummary());
            Require(profile.ClaimCityContract("city-tech-02"),"P5 three real wall landings did not unlock second technical claim");
            var fakeEntries=new MetroRunSummary{RunId="p5-entry-only",Mode=MetroMode.Endless,EndReason=MetroEndReason.Abandoned,
                City180Entries=100,BoardslideEntries=100};Pay(profile,fakeEntries);
            Require(profile.CityState("city-tech-03").Progress==0,"P5180 attempts/entries masqueraded as committed clean landings");
            Pay(profile,MetroCityTrickRules.High(route,120,true).Run.CreateSummary());
            Require(profile.CityState("city-tech-03").Progress==1&&profile.ClaimCityContract("city-tech-03")&&profile.OwnedWardrobe.Contains("jacket-city-tech"),
                "P5 real clean180 summary did not earn the actual technical jacket");
            for(int n=0;n<3;n++)Pay(profile,MetroCityTrickRules.Grind(route,120,true).CreateSummary());
            Require(profile.CityState("city-tech-04").Progress==3,"P5 actual boardslide summaries did not progress next technical contract");
            checks.Add("Actual P4 grind/wall/180/boardslide summaries progress only committed clean targets; entry-only counts cannot earn technical rewards");
        }
        static MetroRun RealWall(MetroRoute route)
        {
            var wall=new RouteItem{kind=ItemKind.WallRide,lane=1,z=20,height=.8f,length=24,instanceId=145001,templateIndex=-1};
            var run=new MetroRun(route,MetroCityTrickRules.Definition(new[]{wall})){Phase=RunPhase.Running};bool jumped=false;int guard=2400;
            while(run.Phase!=RunPhase.Result&&guard-->0)
            {
                if(run.Target!=1&&Mathf.Abs(run.X-run.Target)<.001f)run.Move(1);
                if(!jumped&&run.Distance>=20-run.CurrentSpeed*.15f){Require(run.Jump(),"P5 real wall approach failed");jumped=true;}
                run.Step(1f/120);
            }
            Require(guard>0&&run.Won&&run.CleanWallRideLandings==1,"P5 real wall witness missed clean landing");return run;
        }
    }
}
