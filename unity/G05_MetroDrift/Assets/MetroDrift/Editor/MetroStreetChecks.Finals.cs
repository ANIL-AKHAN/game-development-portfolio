using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS. Real input/state driver; never writes progress, position or physics counters.
    public static partial class MetroStreetChecks
    {
        static readonly string[] originalCareerIds={"kadikoy-01","kadikoy-02","kadikoy-03","ayrilik-01","ayrilik-02","ayrilik-03","unalan-01","unalan-02","unalan-03"};
        static void FinalLane(MetroRun run,int lane)
        {if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)run.Move(lane>run.Target?1:-1);}
        static void FinalSafe(MetroRun run)
        {
            var patterns=MetroProductCatalog.CareerPatterns(run.Definition.CareerIndex);
            int chunk=Math.Min(patterns.Count-1,(int)(run.Distance/MetroChunkCatalog.Length));
            int lane=MetroChunkCatalog.Descriptor(patterns[chunk]).SafeLaneAt(run.Distance%MetroChunkCatalog.Length);
            FinalLane(run,lane);
            foreach(var item in run.Items)
            {
                if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=run.CurrentSpeed*.20f&&ahead>run.CurrentSpeed*.20f-.6f)run.Duck();
                if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=run.CurrentSpeed*.30f&&ahead>.9f)run.Jump();
            }
        }
        sealed class FinalInput
        {
            public int Stage;
            public bool Caught;
            public void Drive(MetroRun run,int index)
            {
                if(index==9)Wall(run);
                else if(index==10)Manual(run);
                else Pulse(run);
            }
            void Wall(MetroRun run)
            {
                if(Stage==0)
                {
                    FinalLane(run,1);
                    if(run.Distance>=25&&run.Distance<28)run.Duck();
                    if(run.Distance>=33.8f){Require(run.Jump(),"Final-wall duck-to-jump rejected");Stage=1;}
                }
                else if(Stage==1)
                {
                    Caught|=run.WallRiding;
                    if(run.CleanWallRideLandings>0){Require(Caught&&run.WallRideDistance>=6,"Wall final lacked real >=6m ride");Stage=2;}
                    else Require(run.Distance<61,"Wall final missed catch/landing before next barrier");
                }
                else FinalSafe(run);
            }
            void Manual(MetroRun run)
            {
                if(Stage==0)
                {
                    FinalLane(run,-1);
                    if(run.Distance>=20){Require(run.Jump(),"Final-manual rail approach jump rejected");Stage=1;}
                }
                else if(Stage==1)
                {
                    Caught|=run.Grinding;
                    if(run.CleanGrindLandings>0){Require(Caught&&run.BeginManual(),"Final-manual real grind landing did not begin manual");Stage=2;}
                    else Require(run.Distance<60,"Manual final missed real grind landing");
                }
                else if(Stage==2)
                {if(run.CurrentManualDistance>=3.3f){run.EndManual();Stage=3;}}
                else if(Stage==3)
                {if(run.CleanManuals>0)Stage=4;else Require(run.Distance<65,"Manual final failed deferred release award");}
                else FinalSafe(run);
            }
            void Pulse(MetroRun run)
            {
                switch(Stage)
                {
                    case 0:
                        FinalLane(run,1);
                        if(run.Distance>=48){Require(run.Jump(),"Pulse final ramp-to-rail jump rejected");Stage=1;}
                        break;
                    case 1:
                        Caught|=run.Grinding;
                        if(run.Distance>=65){Require(Caught&&run.Grinding&&run.Jump(),"Pulse final did not jump from actual high rail");Stage=2;}
                        break;
                    case 2:
                        if(run.CleanGrindLandings>0){Require(run.Grounded&&run.BeginManual(),"Pulse final clean grind landing manual rejected");Stage=3;}
                        else Require(run.Distance<83,"Pulse final first real landing missed");
                        break;
                    case 3:
                        if(run.CurrentManualDistance>=3.3f){run.EndManual();Stage=4;}
                        break;
                    case 4:
                        if(run.Distance>=85.3f){Require(run.CleanManuals==1&&run.Jump(),"Pulse final upper-platform exit jump rejected");Stage=5;}
                        break;
                    case 5:
                        if(run.Grounded){Require(run.Surface<0&&run.BeginManual(),"Pulse final true platform-to-floor landing manual rejected");Stage=6;}
                        else Require(run.Distance<103,"Pulse final floor landing missed");
                        break;
                    case 6:
                        // The real105m power gate interrupts a held manual. Release
                        // deliberately before it; paused card time preserves Pulse.
                        if(run.Manualing&&run.Distance>=102.5f)run.EndManual();
                        if(run.CleanManuals>=2){Require(!run.Manualing&&run.LastManualExit==MetroManualExit.Release,"Pulse final second manual did not finish before the real card gate");Stage=7;}
                        break;
                    case 7:
                        FinalLane(run,-1);
                        if(run.Distance>=151.5f){Require(run.Target==-1&&Mathf.Abs(run.X+1)<.001f&&run.Jump(),"Pulse final second-chunk hazard jump rejected");Stage=8;}
                        break;
                    case 8:
                        if(run.Grounded){Require(run.PulseBest>=5,"Pulse final genuine series failed5-link target");Stage=9;}
                        else Require(run.Distance<168,"Pulse final last hazard landing missed");
                        break;
                    default:FinalSafe(run);break;
                }
            }
        }
        public static MetroRunSummary CompleteFinal(MetroRoute route,int index,int hz)
        {
            var run=new MetroRun(route,MetroProductCatalog.Career(route,index)){Phase=RunPhase.Running};
            var input=new FinalInput();int guard=hz*180;
            while(run.Phase!=RunPhase.Result&&guard-->0)
            {
                if(run.Phase==RunPhase.PowerChoice)Require(run.SelectPower(PowerKind.Double),"Final power selection rejected");
                input.Drive(run,index);run.Step(1f/hz);
            }
            Require(guard>0&&run.Won&&run.GoalCompleted&&run.EndReason==MetroEndReason.Completed&&run.Distance==run.FinishDistance,
                "Actual final failed: index="+index+" Hz="+hz+" stage="+input.Stage+" z="+run.Distance+" goal="+run.GoalProgress+"/"+run.GoalTarget+" reason="+run.Reason);
            return run.CreateSummary();
        }
        static MetroProfileV2 OldNineProfile()
        {
            var old=new MetroProfileV2{Wallet=19,LegacyBest=11};
            for(int i=0;i<9;i++)old.Levels.Add(new MetroLevelProgress{LevelId=originalCareerIds[i],Completed=true,Unlocked=true,Stars=2,BestScore=100+i});
            for(int i=0;i<9;i++)old.RewardClaims.Add("first-clear:"+originalCareerIds[i]);
            return MetroProfileV2.FromJson(JsonUtility.ToJson(old),null);
        }
        public static void FinalsRules(MetroRoute route)
        {
            Require(MetroProductCatalog.CareerCount==12,"Expanded career must expose12 definitions");
            for(int i=0;i<9;i++)Require(MetroProductCatalog.LevelId(i)==originalCareerIds[i]&&MetroProductCatalog.FirstClearReward(i)==100+i*50,"Original career ID/reward changed: "+i);
            var ids=Enumerable.Range(0,12).Select(MetroProductCatalog.LevelId).ToArray();
            Require(ids.Distinct().Count()==12&&ids[9]=="final-wall"&&ids[10]=="final-manual"&&ids[11]=="final-pulse","Final catalog IDs collide or changed");
            foreach(int invalid in new[]{-1,12})
            {bool rejected=false;try{MetroProductCatalog.LevelId(invalid);}catch(ArgumentOutOfRangeException){rejected=true;}Require(rejected,"Career catalog accepted invalid index "+invalid);}
            var migrated=OldNineProfile();
            Require(migrated.Levels.Count==12&&migrated.IsUnlocked(9)&&!migrated.IsUnlocked(10)&&migrated.Wallet==19&&migrated.Level(8).BestScore==108,
                "Old nine-level v2 failed optional final migration/preserved balance");
            Check(true,"Twelve unique career IDs append three finals while preserving old nine IDs/rewards and v2 progress/balance");
            foreach(int hz in new[]{30,60,120})
            {
                var profile=OldNineProfile();
                for(int index=9;index<12;index++)
                {
                    var summary=CompleteFinal(route,index,hz);long ticket=profile.BeginRun(summary.RunId);
                    int balance=profile.Wallet;var payment=profile.Settle(summary,ticket);
                    Require(payment.Applied&&payment.FirstClearReward==MetroProductCatalog.FirstClearReward(index)&&profile.Level(index).Completed&&
                        profile.Wallet==balance+summary.Chips+payment.FirstClearReward&&!profile.Settle(summary,ticket).Applied,
                        "Actual final settlement/unlock/once-only reward failed: "+index+" "+hz);
                    Require(index==11||profile.IsUnlocked(index+1),"Final win did not unlock next actual definition");
                    Check(true,"Real input-driven final "+index+" wins its genuine skill objective at "+hz+"Hz and settles canonical first-clear once");
                }
                string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Finals-QA-"+Guid.NewGuid().ToString("N"));
                var store=new MetroProfileStore(directory);store.Save(profile);var reloaded=new MetroProfileStore(directory).Load();
                Require(reloaded.Levels.Count==12&&reloaded.Level(11).Completed&&reloaded.Wallet==profile.Wallet,"Final progression failed actual disk reload");
                var again=CompleteFinal(route,9,hz);int before=reloaded.Wallet;var second=reloaded.Settle(again,reloaded.BeginRun(again.RunId));
                Require(second.Applied&&second.FirstClearReward==0&&reloaded.Wallet==before+again.Chips&&reloaded.RewardClaims.Count(claim=>claim=="first-clear:final-wall")==1,
                    "Second real final clear duplicated first reward after disk reload");
                Check(true,"Actual final progression survives disk reload; another real wall-final run pays only run chips at "+hz+"Hz");
            }
            for(int index=9;index<12;index++)
            {
                var run=new MetroRun(route,MetroProductCatalog.Career(route,index)){Phase=RunPhase.Running};int guard=120*180;
                while(run.Phase!=RunPhase.Result&&guard-->0){if(run.Phase==RunPhase.PowerChoice)run.SelectPower(PowerKind.Double);FinalSafe(run);run.Step(1f/120);}
                Require(guard>0&&run.Distance==run.FinishDistance&&!run.Won&&!run.GoalCompleted&&run.EndReason==MetroEndReason.ObjectiveFailed,
                    "Safe arrival without final skill incorrectly won: "+index+" "+run.Reason);
            }
            Check(true,"All three finals reject safe arrival without their real skill objective");
            var collision=new MetroRun(route,MetroProductCatalog.Career(route,9)){Phase=RunPhase.Running};var wallInput=new FinalInput();int collisionGuard=120*10;
            while(collision.Phase==RunPhase.Running&&!collision.GoalCompleted&&collisionGuard-->0){wallInput.Drive(collision,9);collision.Step(1f/120);}
            Require(collision.GoalCompleted,"Goal-before-collision fixture never met actual wall target");
            // Keep the same outer lane: the authored barrier64 supplies a real fatal impact.
            while(collision.Phase==RunPhase.Running&&collisionGuard-->0)collision.Step(1f/120);
            Check(collision.Phase==RunPhase.Result&&!collision.Won&&collision.EndReason==MetroEndReason.Collision,
                "Meeting real final objective does not grant invulnerability before arrival");
        }
    }
}
