using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S7 draft; append Daily and all transaction guards before promotion.
    public static partial class MetroStreetChecks
    {
        static readonly DateTime DailyClock=new DateTime(2026,11,26,23,59,59,DateTimeKind.Utc);
        static void DailySafe(MetroRun run)
        {
            int pattern=MetroChunkCatalog.PatternAt(run.Definition.Seed,(long)(run.Distance/MetroChunkCatalog.Length),run.Definition.RouteRevision);
            int lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(run.Distance%MetroChunkCatalog.Length);FinalLane(run,lane);
            foreach(var item in run.Items)
            {
                if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=3&&ahead>2)run.Duck();
                if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=4&&ahead>1)run.Jump();
            }
        }
        static MetroRun DailyPartial(MetroRoute route,int day,float distance)
        {
            var run=new MetroRun(route,MetroDailyRoute.Create(route,day)){Phase=RunPhase.Running};
            int guard=120*180;
            while(run.Phase==RunPhase.Running&&run.Distance<distance&&guard-->0){DailySafe(run);run.Step(1f/120);}
            Require(guard>0&&run.Phase==RunPhase.Running,"Actual partial daily fixture failed before intended abandon");run.Abort();return run;
        }
        static bool ReservationRejected(Action reserve)
        {try{reserve();return false;}catch(Exception error)when(error is InvalidOperationException||error is ArgumentException){return true;}}
        public static void DailyRules(MetroRoute route)
        {
            int day=MetroDailyRoute.DayKey(DailyClock),next=MetroDailyRoute.DayKey(DailyClock.AddSeconds(2));
            Require(day==20261126&&next==20261127&&MetroDailyRoute.Seed(day)==MetroDailyRoute.Seed(MetroDailyRoute.DayKey(DailyClock.AddHours(-12)))&&
                MetroDailyRoute.Seed(day)!=MetroDailyRoute.Seed(next),"UTC day/seed identity is not stable across same-day clock values");
            Require(ReservationRejected(()=>MetroDailyRoute.DayKey(DateTime.SpecifyKind(DailyClock,DateTimeKind.Local)))&&
                ReservationRejected(()=>MetroDailyRoute.Seed(20260230)),"Daily clock accepted non-UTC or invalid calendar date");
            var definition=MetroDailyRoute.Create(route,day);var same=MetroDailyRoute.Create(route,day);
            Require(definition.Mode==MetroMode.Daily&&definition.RouteRevision==2&&definition.CareerIndex==-1&&definition.Length==1440&&definition.Family==0&&definition.FirstClearReward==0&&
                definition.Seed==same.Seed&&definition.Id==same.Id&&definition.Items.Select(item=>item.instanceId+":"+item.kind+":"+item.lane+":"+item.z).SequenceEqual(
                    same.Items.Select(item=>item.instanceId+":"+item.kind+":"+item.lane+":"+item.z)),"Same UTC day failed deterministic finite1440m definition");
            Check(true,"UTC-only day hash produces stable same-day finite1440m/12chunk daily route and distinct next-day seed");

            var profile=MetroProfileV2.FromJson(null,"{\"wallet\":19,\"best\":88}");
            Require(profile.DailyAttemptsLeft(day)==3,"Old v2 did not gain three optional daily attempts");
            for(int attempt=0;attempt<3;attempt++)
            {
                var partial=DailyPartial(route,day,12+attempt*6);var summary=partial.CreateSummary();
                long ticket=profile.ReserveDaily(definition,summary.RunId,day);
                Require(profile.DailyAttempts==attempt+1&&profile.DailyAttemptsLeft(day)==2-attempt&&profile.ValidDailySettlement(summary,ticket),"Daily reservation failed atomic attempt identity");
                int before=profile.Wallet;var settled=profile.Settle(summary,ticket);
                Require(settled.Applied&&settled.FirstClearReward==0&&profile.Wallet==before+summary.Chips&&profile.DailyReservedTicket==0&&
                    profile.LegacyBest==88&&profile.EndlessBest==0&&profile.Levels.All(level=>!level.Completed)&&!profile.Settle(summary,ticket).Applied,
                    "Actual daily abandon paid twice, refunded attempt, or mixed career/legacy/endless records");
            }
            string exhausted=profile.ToJson();
            Require(ReservationRejected(()=>profile.ReserveDaily(definition,Guid.NewGuid().ToString("N"),day))&&profile.ToJson()==exhausted&&profile.DailyAttemptsLeft(day)==0,
                "Fourth daily reservation changed profile or escaped three-attempt limit");
            Check(true,"Three genuine partial-run abandons consume persistent attempts and settle chips once without changing career/legacy/endless records; fourth reserve rejected");

            var crash=MetroProfileV2.FromJson(null,null);var unfinished=new MetroRun(route,definition){Phase=RunPhase.Running};
            crash.ReserveDaily(definition,unfinished.Id,day);string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Daily-QA-"+Guid.NewGuid().ToString("N"));
            var store=new MetroProfileStore(directory);store.Save(crash);var restart=new MetroProfileStore(directory).Load();
            Require(restart.DailyAttempts==1&&restart.DailyAttemptsLeft(day)==2&&restart.DailyReservedRunId==unfinished.Id,"Process reload refunded daily attempt or lost saved reservation");
            restart.BeginRun("normal-after-crash");Require(restart.DailyAttempts==1&&restart.DailyReservedTicket==0,"Normal ticket kept stale daily reservation or refunded crash attempt");
            store.Save(restart);var secondRestart=new MetroProfileStore(directory).Load();
            Require(secondRestart.DailyAttemptsLeft(day)==2,"Second process reload reset daily attempts");
            Check(true,"Real disk restart retains unfinished attempt; later ordinary ticket clears stale reservation without refunding it");
            var bounded=MetroProfileV2.FromJson(null,"{\"wallet\":37,\"best\":9}");
            bounded.DailyDay=day;bounded.DailyAttempts=999;bounded.DailyBestScore=-1;bounded.DailyBestDistance=float.NaN;bounded.DailyRevision=999;
            bounded.DailyReservedTicket=1;bounded.DailyReservedRunId="stale";
            var normalized=MetroProfileV2.FromJson(bounded.ToJson(),null);
            Require(normalized.Wallet==37&&normalized.LegacyBest==9&&normalized.DailyAttempts==3&&normalized.DailyBestScore==0&&normalized.DailyBestDistance==0&&normalized.DailyReservedTicket==0,
                "Malformed optional daily fields escaped bounded normalization or reset wallet/attempts for content revision");
            Check(true,"Optional daily corruption clamps attempts/record, clears invalid reservation and never refunds attempts for revision changes or resets legacy wallet");

            var reserved=MetroProfileV2.FromJson(null,"{\"wallet\":31,\"best\":77}");var actual=DailyPartial(route,day,18);var result=actual.CreateSummary();
            long reservedTicket=reserved.ReserveDaily(definition,result.RunId,day);string snapshot=reserved.ToJson();
            for(int mutation=0;mutation<8;mutation++)
            {
                var forged=JsonUtility.FromJson<MetroRunSummary>(JsonUtility.ToJson(result));long offered=reservedTicket;
                switch(mutation)
                {
                    case 0:forged.Seed++;break;case 1:forged.DefinitionId="foreign-daily";break;
                    case 2:forged.RunId="foreign-run";break;case 3:offered++;break;
                    case 4:forged.CareerIndex=0;break;case 5:forged.Mode=MetroMode.Endless;break;
                    case 6:forged.Mode=MetroMode.Career;break;default:forged.Won=true;forged.EndReason=MetroEndReason.Completed;break;
                }
                Require(!reserved.Settle(forged,offered).Applied&&reserved.ToJson()==snapshot,"Forged daily mode/seed/definition/run/ticket/result changed reserved profile: "+mutation);
            }
            Require(!MetroProfileV2.FromJson(null,null).Settle(result,1).Applied,"Unreserved daily summary settled");
            Require(reserved.Settle(result,reservedTicket).Applied,"Valid actual daily result rejected after tamper checks");
            Check(true,"Reserved daily ticket rejects forged mode/seed/ID/run/ticket/career or premature win; valid actual result still settles once");

            var midnight=MetroProfileV2.FromJson(null,null);var prior=DailyPartial(route,day,18);var priorSummary=prior.CreateSummary();
            long midnightTicket=midnight.ReserveDaily(definition,priorSummary.RunId,day);
            Require(midnight.DailyAttemptsLeft(next)==3&&midnight.DailyDay==day,"Reading next-day availability reset active prior-day run");
            Require(midnight.Settle(priorSummary,midnightTicket).Applied&&midnight.DailyDay==day&&midnight.DailyBestScoreFor(day,definition.RouteRevision)==priorSummary.Score,
                "Run crossing UTC midnight did not settle to its reserved day");
            midnight.ReserveDaily(MetroDailyRoute.Create(route,next),Guid.NewGuid().ToString("N"),next);
            Require(midnight.DailyDay==next&&midnight.DailyAttempts==1&&midnight.DailyBestScoreFor(next,2)==0&&midnight.DailyAttemptsLeft(day)==0,
                "New-day reservation failed fresh daily record or clock-rollback protection");
            string newer=midnight.ToJson();Require(ReservationRejected(()=>midnight.ReserveDaily(definition,"clock-rollback",day))&&midnight.ToJson()==newer,
                "Clock rollback reopened older attempts");
            Check(true,"Midnight result belongs to its start day; next-day reservation resets that day's local best and older clock cannot reopen attempts");

            foreach(int hz in new[]{30,60,120})
            {
                var run=new MetroRun(route,definition){Phase=RunPhase.Running};int guard=hz*180,peak=0;
                while(run.Phase!=RunPhase.Result&&guard-->0)
                {
                    if(run.Phase==RunPhase.PowerChoice)run.SelectPower(PowerKind.Double);
                    DailySafe(run);run.Step(1f/hz);peak=Math.Max(peak,run.Items.Count);
                    Require(run.Items.Count<=MetroChunkCatalog.MaxActiveItems&&run.Items.Select(item=>item.instanceId).Distinct().Count()==run.Items.Count,
                        "Finite daily route exceeded96 live items or duplicated IDs");
                }
                Require(guard>0&&run.Won&&run.GoalCompleted&&run.EndReason==MetroEndReason.Completed&&run.Distance==1440&&peak>0,
                    "Actual finite daily route failed at "+hz+"Hz z="+run.Distance+" "+run.Reason);
                var winner=MetroProfileV2.FromJson(null,null);var summary=run.CreateSummary();long ticket=winner.ReserveDaily(definition,summary.RunId,day);
                Require(winner.Settle(summary,ticket).Applied&&winner.DailyBestScoreFor(day,definition.RouteRevision)==summary.Score&&winner.DailyBestDistanceFor(day,definition.RouteRevision)==1440&&winner.EndlessBest==0&&winner.LegacyBest==0,
                    "Actual daily win failed independent local record settlement");
                Check(true,"Real seeded1440m daily route and bounded active window complete at "+hz+"Hz; true result records independent local best");
            }
        }
    }
}
