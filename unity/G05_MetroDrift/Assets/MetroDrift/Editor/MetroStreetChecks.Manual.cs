using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S2 draft: promote only after S1 gate and production API agree.
    public static partial class MetroStreetChecks
    {
        static MetroRun ManualWallLanding(MetroRoute route,int hz,RouteItem[] items=null,float[] powers=null)
        {
            var run=WallRun(route,items,powers);
            if(powers!=null&&powers.Length>0)
            {Travel(run,powers[0]+1,hz);Require(run.SelectPower(PowerKind.Shield),"Manual shield fixture failed");}
            CatchWall(run,hz,"manual eligibility");WallLand(run,hz,"manual eligibility");
            Require(run.CleanWallRideLandings==1&&run.ManualAvailable&&run.ManualEntryRemaining>0,
                "Real clean wall landing did not grant manual entry window");
            return run;
        }
        static void ManualCollision(MetroRoute route,int hz,bool shield)
        {
            var block=new RouteItem{kind=ItemKind.Block,lane=1,z=52,height=0,instanceId=927001};
            var run=ManualWallLanding(route,hz,new[]{Wall(),block},shield?new[]{10f}:null);
            Require(run.BeginManual(),"Collision fixture manual rejected");
            int guard=hz*5;
            while(run.Phase==RunPhase.Running&&run.Distance+run.CurrentSpeed/hz<block.z-.65f&&guard-->0)run.Step(1f/hz);
            Require(guard>0&&run.Manualing&&run.CurrentManualDistance>=3,"Manual collision did not exercise qualified live contact");
            run.EndManual();Require(run.ManualBonusScore==0,"Release paid before collision validation");run.Step(1f/hz);
            Require((shield?run.ShieldBlocks==1:run.EndReason==MetroEndReason.Collision)&&run.ManualBonusScore==0&&run.CleanManuals==0&&!run.Manualing,
                "Same-step shield/fatal collision paid a queued manual: "+shield+" Hz="+hz);
        }
        public static void ManualRules(MetroRoute source)
        {
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        string context=speed+"m/s "+hz+"Hz";
                        var empty=WallRun(route,Array.Empty<RouteItem>());
                        Require(!empty.BeginManual(),"Empty floor began manual");
                        Require(empty.Jump(),"Empty jump fixture rejected");WallLand(empty,hz,"empty jump");
                        Require(!empty.ManualAvailable&&!empty.BeginManual()&&empty.ManualBonusScore==0,"Empty jump farmed a manual window: "+context);
                        var run=ManualWallLanding(route,hz);int oldPulse=run.PulseChain;
                        Require(run.BeginManual()&&!run.BeginManual()&&run.ManualEntries==1,"Manual entry duplicated");
                        Travel(run,run.Distance+3.2f,hz);run.EndManual();
                        Require(!run.Manualing&&run.ManualBonusScore==0&&run.CleanManuals==0,"Manual release skipped deferred collision gate");
                        run.Step(1f/hz);
                        Require(run.CleanManuals==1&&run.ManualBonusScore==20&&run.ManualEntries==1&&run.PulseChain==oldPulse+1&&run.Chips==0,
                            "Clean manual release failed one score-only Pulse reward: "+context);
                        Require(!run.BeginManual(),"Consumed landing window allowed repeat manual");
                        int bonus=run.ManualBonusScore;Travel(run,run.Distance+8,hz);
                        Require(run.ManualBonusScore==bonus&&run.CleanManuals==1,"Manual award repeated");

                        var shortRun=ManualWallLanding(route,hz);Require(shortRun.BeginManual(),"Short manual entry failed");
                        Travel(shortRun,shortRun.Distance+1,hz);shortRun.EndManual();shortRun.Step(1f/hz);
                        Require(shortRun.CleanManuals==0&&shortRun.ManualBonusScore==0&&!shortRun.BeginManual(),"Short manual earned reward or refunded window");
                        var capped=ManualWallLanding(route,hz);Require(capped.BeginManual(),"Capped manual entry failed");
                        Travel(capped,capped.Distance+25,hz);
                        Require(!capped.Manualing&&capped.LastManualExit==MetroManualExit.DistanceLimit&&Mathf.Abs(capped.CurrentManualDistance-20)<.001f&&
                            Mathf.Abs(capped.ManualDistance-20)<.001f&&capped.CleanManuals==1&&capped.ManualBonusScore==20&&!capped.BeginManual(),
                            "Held manual exceeded 20m or restarted from the same landing: "+context);
                        var expired=ManualWallLanding(route,hz);Travel(expired,expired.Distance+speed*1.3f,hz);
                        Require(!expired.ManualAvailable&&!expired.BeginManual(),"Expired 1.2s manual window remained usable");
                        var jumpSpent=ManualWallLanding(route,hz);Require(jumpSpent.Jump(),"Manual-window empty jump rejected");WallLand(jumpSpent,hz,"empty jump after qualified landing");
                        Require(!jumpSpent.BeginManual(),"A later empty jump carried an older manual right");
                        Check(true,"Manual real landing eligibility, empty-jump rejection, min3/max20, single-use active window, deferred score/Pulse at "+context);
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }
            foreach(var reason in new[]{MetroManualExit.Jump,MetroManualExit.LaneExit,MetroManualExit.Duck,MetroManualExit.FocusLost,MetroManualExit.Interrupted})
            {
                var run=ManualWallLanding(source,120);Require(run.BeginManual(),"Cancellation fixture rejected");Travel(run,run.Distance+4,120);
                bool accepted=reason==MetroManualExit.Jump?run.Jump():reason==MetroManualExit.LaneExit?run.Move(-1):reason==MetroManualExit.Duck?run.Duck():true;
                if(reason==MetroManualExit.FocusLost||reason==MetroManualExit.Interrupted)run.EndManual(reason);
                run.Step(1f/120);
                Require(accepted&&!run.Manualing&&run.ManualBonusScore==0&&run.CleanManuals==0&&run.LastManualExit==reason,
                    "Non-rewarding exit did not cancel manual: "+reason);
            }
            Check(true,"Accepted jump/lane/duck, focus loss and interruption cancel manual without payment");
            var frozen=ManualWallLanding(source,120);float remaining=frozen.ManualEntryRemaining;
            foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
            {frozen.Phase=phase;float time=frozen.Time;frozen.Step(3);Require(frozen.Time==time&&frozen.ManualEntryRemaining==remaining,"Stopped phase consumed manual entry deadline");}
            frozen.Phase=RunPhase.Running;Require(frozen.BeginManual(),"Frozen manual window failed after resume");
            foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
            {frozen.Phase=phase;float distance=frozen.ManualDistance;frozen.Step(3);Require(frozen.ManualDistance==distance,"Stopped phase advanced manual distance");}
            frozen.Phase=RunPhase.Running;frozen.Abort();Require(!frozen.Manualing&&frozen.ManualBonusScore==0,"Abort retained manual");
            Check(true,"Pure simulation stopped phases freeze window/distance; abort cancels active manual");
            var collisionRoute=Object.Instantiate(source);collisionRoute.firstSpeed=collisionRoute.secondSpeed=12;
            try{foreach(int hz in new[]{30,60,120}){ManualCollision(collisionRoute,hz,false);ManualCollision(collisionRoute,hz,true);}}
            finally{Object.DestroyImmediate(collisionRoute);}
            Check(true,"Qualified release followed by the actual next-step fatal/shield collision earns no manual award at 30/60/120Hz");
            var legacy=new MetroRun(source){Phase=RunPhase.Running};Require(!legacy.BeginManual(),"Legacy accepted manual without new-system eligibility");
            Check(true,"Legacy mode retains original input eligibility");
            var rail=new RouteItem{kind=ItemKind.GrindRail,lane=1,z=20,height=.55f,length=24,instanceId=927002,templateIndex=-1};
            var grind=WallRun(source,new[]{rail});Travel(grind,20-grind.CurrentSpeed*.15f,120);Require(grind.Jump(),"Manual grind fixture jump rejected");
            int guard=720;bool caught=false;
            do{grind.Step(1f/120);caught|=grind.Grinding;}while(grind.Phase==RunPhase.Running&&(grind.Grinding||!grind.Grounded)&&guard-->0);
            Require(caught&&grind.CleanGrindLandings==1&&grind.ManualAvailable&&grind.BeginManual(),"Genuine clean grind landing did not grant manual");
            var hazard=new RouteItem{kind=ItemKind.Barrier,lane=1,z=20,height=.65f,instanceId=927003};
            var risk=WallRun(source,new[]{hazard});Travel(risk,20-risk.CurrentSpeed*.28f,120);Require(risk.Jump(),"Manual hazard fixture jump rejected");
            WallLand(risk,120,"hazard jump");
            Require(risk.HazardClears==1&&risk.ManualAvailable&&risk.BeginManual(),"Genuine cleared-hazard landing did not grant manual");
            Check(true,"Actual clean grind and hazard-qualified trick landings independently grant manual entry");
        }
    }
}
