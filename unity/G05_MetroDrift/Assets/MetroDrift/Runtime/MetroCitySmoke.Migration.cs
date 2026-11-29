#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        const string Legacy13Sha="7210E72B61FCF392D30CFB4D53B99D91F2154437DB9955B0D2168FD0A3A0F7B5";
        static string Sha(byte[] data){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");}
        static string ShaFile(string path)=>Sha(File.ReadAllBytes(path));
        void Migration()
        {
            string directory=Store("P6-valid13-ghost",73);
            // Resources access happens only inside the explicitly opted-in batch harness.
            // Original bytes came from successful1.3 retained temporary QA, NOT player data.
            var resource=Resources.Load<TextAsset>("MetroQA/Legacy13Endless");Require(resource,"Packaged genuine1.3 QA fixture missing");byte[] bytes=resource.bytes;
            Require(bytes.Length==16237&&Sha(bytes)==Legacy13Sha,"Genuine1.3 QA fixture byte/SHA mismatch");var historical=MetroGhostStore.Decode(bytes);
            R(historical.Mode==MetroMode.Endless&&historical.CareerIndex==-1&&historical.BoneNames.Length==13&&historical.Seed==12&&historical.FinalDistance==105&&
                historical.FinalScore==165&&!historical.Truncated&&historical.Frames.Count>1,"NativeDecode genuine1.3 temporary-QA recording:13bones/seed12/105m/165score; historical provenance preserved");
            var legacy=new MetroGhostStore(directory);var current=MetroGhostStore.ForCurrentContent(directory);
            Require(legacy.NamespaceRevision==1&&current.NamespaceRevision==2&&legacy.DirectoryPath!=current.DirectoryPath,"Two explicit replay namespaces collapsed");
            Directory.CreateDirectory(legacy.DirectoryPath);string old=legacy.SlotPath(MetroMode.Endless,-1),backup=old+".bak";
            File.WriteAllBytes(old,bytes);File.WriteAllBytes(backup,bytes);
            var historicalTime=DateTime.Parse("2026-11-26T18:30:31.882880Z",null,System.Globalization.DateTimeStyles.RoundtripKind);
            File.SetLastWriteTimeUtc(old,historicalTime);File.SetLastWriteTimeUtc(backup,historicalTime);
            long oldTicks=File.GetLastWriteTimeUtc(old).Ticks,bakTicks=File.GetLastWriteTimeUtc(backup).Ticks;
            Require(legacy.Load(MetroMode.Endless,-1)!=null&&current.Load(MetroMode.Endless,-1)==null&&!Directory.Exists(current.DirectoryPath),"Current replay reader fell back into valid old namespace or wrote on read");
            int revision=MetroProductCatalog.Endless(game.route,1,2).RouteRevision;int seed=1;
            while(MetroChunkCatalog.PatternAt(seed,0,revision)!=10)Require(++seed<100000,"Migration rev2 fixture seed search failed");
            game.StartProductRun(MetroProductCatalog.Endless(game.route,seed,2));Flush();var definition=game.Run.Definition;var skin=MetroGhostController.FindSkin(game.presentation);
            string fp2=MetroGhostFingerprint.Build(game.Run,game.presentation,skin);
            var explicitOne=new MetroRun(game.route,new MetroRunDefinition(definition.Id,"Explicit rev1 compatibility fixture",MetroMode.Endless,-1,0,float.PositiveInfinity,0,
                Array.Empty<RouteItem>(),Array.Empty<float>(),seed,definition.FirstPowerDistance,definition.PowerInterval,definition.SpeedCap,routeRevision:1));
            Require(fp2!=historical.Fingerprint&&fp2!=MetroGhostFingerprint.Build(explicitOne,game.presentation,skin),"Current fingerprint accepted old recording or omitted explicit route revision");
            game.Ghost.Begin(game.Run,game.presentation,historical,true);Flush();
            U(game.Ghost.Reference==null&&game.Ghost.StoreDirectoryPath==current.DirectoryPath,"Actual configured current controller rejects genuine1.3 reference and uses ghosts-r2 without fallback");
            To(18);int actualScore=game.Run.Score;float actualDistance=game.Run.Distance;End();
            var recorded=current.Load(MetroMode.Endless,-1);
            U(game.Ghost.SavedNewBest&&recorded!=null&&recorded.FinalScore==actualScore&&recorded.FinalDistance==actualDistance&&recorded.Fingerprint==fp2,
                "Actual rev2 simulation/ending saves and reloads earned replay only in current namespace");
            U(ShaFile(old)==Legacy13Sha&&ShaFile(backup)==Legacy13Sha&&File.GetLastWriteTimeUtc(old).Ticks==oldTicks&&File.GetLastWriteTimeUtc(backup).Ticks==bakTicks,
                "Real current record save preserves valid1.3 QA primary+backup SHA and exact mtimes");
            DailyMigration();completed.Add("migration");
        }
        static void DailyModelDrive(MetroRun run,float target)
        {
            int guard=120*10;
            while(run.Phase==RunPhase.Running&&run.Distance<target&&guard-->0)
            {
                int pattern=MetroChunkCatalog.PatternAt(run.Definition.Seed,(long)(run.Distance/120),run.Definition.RouteRevision);
                int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance%120);
                if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)run.Move(lane>run.Target?1:-1);run.Step(1f/120);
            }
            Require(guard>0&&run.Phase==RunPhase.Running,"Daily migration real-rule partial run failed");run.Abort();
        }
        void DailyMigration()
        {
            const int day=20261127;int seed=MetroDailyRoute.Seed(day,1);var items=new List<RouteItem>();
            for(int chunk=0;chunk<12;chunk++)items.AddRange(MetroChunkCatalog.Create(game.route,MetroChunkCatalog.PatternAt(seed,chunk,1),chunk,1,seed));
            var oldDefinition=new MetroRunDefinition(MetroDailyRoute.Id(day,1),"Recovered1.3 Daily fixture",MetroMode.Daily,-1,0,1440,0,
                items.OrderBy(item=>item.z).ToArray(),Array.Empty<float>(),seed,speedCap:18,routeRevision:1);
            var oldRun=new MetroRun(game.route,oldDefinition){Phase=RunPhase.Running};
            // Old serialized reservation metadata fixture; movement/score counters below
            // come from actual Rules.Step, never set to satisfy gameplay goals.
            var oldProfile=MetroProfileV2.FromJson(null,"{\"wallet\":73,\"best\":11}");
            oldProfile.DailyRevision=1;oldProfile.DailyDay=day;oldProfile.DailyAttempts=2;oldProfile.DailyBestScore=123;oldProfile.DailyBestDistance=450;
            oldProfile.IssuedSequence=7;oldProfile.SettledSequence=6;oldProfile.ActiveRunId=oldRun.Id;
            oldProfile.DailyReservedTicket=7;oldProfile.DailyReservedDay=day;oldProfile.DailyReservedRunId=oldRun.Id;
            oldProfile.DailyReservedDefinition=oldDefinition.Id;oldProfile.DailyReservedSeed=seed;oldProfile.DailyReservedRevision=0;
            string directory=System.IO.Path.Combine(rootDirectory,"P6-daily-upgrade-model");var store=new MetroProfileStore(directory);store.Save(oldProfile);
            var upgraded=new MetroProfileStore(directory).Load();
            R(upgraded.DailyAttempts==2&&upgraded.DailyAttemptsLeft(day)==1&&upgraded.DailyReservedTicket==7&&upgraded.DailyReservedRevision==0&&
                upgraded.ActiveRunId==oldRun.Id&&upgraded.IssuedSequence==7&&upgraded.SettledSequence==6&&upgraded.DailyBestScoreFor(day,1)==123&&upgraded.DailyBestScoreFor(day,2)==0,
                "Serialized metadata migration fixture: old valid ticket/2 consumed attempts/legacy best survive real disk reload without refund");
            DailyModelDrive(oldRun,12);var prior=oldRun.CreateSummary();
            Require(upgraded.ValidDailySettlement(prior,7)&&upgraded.Settle(prior,7).Applied&&!upgraded.Settle(prior,7).Applied,"Valid old ticket failed once-only actual rev1 partial-result settlement");
            int beforeWallet=upgraded.Wallet;var current=new MetroRun(game.route,MetroDailyRoute.Create(game.route,day)){Phase=RunPhase.Running};
            long ticket=upgraded.ReserveDaily(current.Definition,current.Id,day);
            Require(upgraded.DailyAttempts==3&&upgraded.DailyAttemptsLeft(day)==0&&upgraded.DailyReservedRevision==2&&upgraded.DailyBestScoreFor(day,1)==123&&upgraded.DailyBestDistanceFor(day,1)==450,
                "New rev2 reservation refreshed consumed attempts or erased legacy record");
            DailyModelDrive(current,18);var actual=current.CreateSummary();var payment=upgraded.Settle(actual,ticket);
            Require(payment.Applied&&!upgraded.Settle(actual,ticket).Applied&&upgraded.Wallet==beforeWallet+actual.Chips&&upgraded.DailyBestScoreFor(day,2)==actual.Score&&
                upgraded.DailyBestDistanceFor(day,2)==actual.Distance&&upgraded.DailyBestScoreFor(day,1)==123,"Rev2 actual partial-result payment/record leaked into old revision or paid twice");
            store.Save(upgraded);var reloaded=new MetroProfileStore(directory).Load();
            R(reloaded.DailyAttempts==3&&reloaded.DailyAttemptsLeft(day)==0&&reloaded.Wallet==upgraded.Wallet&&reloaded.DailyBestScoreFor(day,1)==123&&reloaded.DailyBestScoreFor(day,2)==actual.Score,
                "Rules.Step rev1/rev2 partial-results settle once against metadata fixture; same-day third attempt and separate best records survive disk reload without refund");
        }
    }
}
#endif
