using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static MetroRoute Route(int speed){var route=Object.Instantiate(originalRoute);route.name="Isolated transfer route "+speed;route.firstSpeed=route.secondSpeed=speed;route.accelerationAt=float.MaxValue;scratch.Add(route);return route;}
  static RouteItem[] Pair(int side,float origin=0,long pair=1900)=>new[]{new RouteItem{kind=ItemKind.WallRide,lane=side,z=origin+28,height=.8f,length=32,templateIndex=-1,instanceId=pair,transferPairId=pair,transferLaunchStart=origin+36,transferLaunchEnd=origin+54},new RouteItem{kind=ItemKind.GrindRail,lane=0,z=origin+38,height=.55f,length=44,templateIndex=-1,instanceId=pair+1,transferPairId=pair,transferLaunchStart=origin+36,transferLaunchEnd=origin+54}};
  static MetroRunDefinition Definition(RouteItem[] items,float[] powers=null,float length=300)=>new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Independent real transfer fixture",MetroMode.Career,0,0,length,0,items.OrderBy(x=>x.z).ToArray(),powers??Array.Empty<float>(),routeRevision:3);
  static MetroRun Rule(MetroRoute route,RouteItem[] items,float[] powers=null)=>new MetroRun(route,Definition(items,powers)){Phase=RunPhase.Running}; // Only allowed initial Ready→Running setup.
  static void Until(MetroRun run,int hz,Func<bool> condition,float maxSeconds=20){int guard=(int)(hz*maxSeconds);while(!condition()&&run.Phase==RunPhase.Running&&guard-->0)run.Step(1f/hz);Require(condition()&&guard>0,"Real-input transfer approach stalled at "+run.Distance+" phase="+run.Phase+" reason="+run.Reason);}
  static void Approach(MetroRun run,int hz,int side,float launch=36){Require(run.Move(side),"Initial real outer-lane input rejected");Until(run,hz,()=>run.Distance>=21);Require(run.Jump(),"Real approach jump rejected");Until(run,hz,()=>run.WallRiding);Until(run,hz,()=>run.Distance>=launch);}
  static void Launch(MetroRun run,int side){float x=run.X;int target=run.Target;Require(run.Jump(),"Wall-window real Jump rejected");Require(run.TransferActive&&run.TransferState==MetroTransferState.Armed,"Valid physical source wall Jump failed to arm transfer");Require(run.X==x&&run.Target==target,"Transfer Jump auto-moved player without explicit inward input");Require(!run.TryCity180()&&!run.BeginBoardslide(),"Transfer arm allowed another conflicting trick");Require(run.Move(-side)&&run.Target==0,"Explicit inward Move did not select linked center rail");}
  static Trace Complete(MetroRun run,int hz,int side,int speed,string scenario)
  {
   var events=new List<MetroRunEvent>();run.EventRaised+=events.Add;Approach(run,hz,side);float launch=run.Distance;Launch(run,side);float time=run.Time;bool realAir=false;int guard=hz*15;
   while(!run.TransferRailAttached&&run.Phase==RunPhase.Running&&guard-->0){run.Step(1f/hz);realAir|=!run.Grounded&&!run.WallRiding&&!run.Grinding&&run.Y>.8f;Require(run.TransferBonusScore==0&&run.CleanTransfers==0,"Transfer paid before clean floor");}
   Require(guard>0&&realAir&&run.TransferRailAttached&&run.Grinding&&run.GrindLane==0&&run.TransferCatches==1,"Real ballistic gap did not catch the explicitly linked rail");float caught=run.Distance,flight=run.Time-time;
   Require(flight>.3f&&caught-launch>3&&run.WallRideBonusScore==0&&run.GrindBonusScore==0&&!run.BeginBoardslide(),"Gap was teleported/paid old skill bonus or allowed boardslide");
   while(run.CleanTransfers==0&&run.Phase==RunPhase.Running&&guard-->0){run.Step(1f/hz);if(!run.Grounded)Require(run.TransferBonusScore==0,"Transfer paid in air after rail exit");}
   Require(guard>0&&run.Grounded&&!run.Grinding&&!run.WallRiding&&run.LastGrindExit==MetroGrindExit.RailEnd&&run.CleanTransfers==1&&run.TransferBonusScore==60&&!run.TransferActive,"Natural linked rail end→real floor did not commit exactly one60-point transfer");
   Require(run.WallRideBonusScore==0&&run.GrindBonusScore==0&&run.CleanWallRideLandings==0&&run.CleanGrindLandings==0,"Linked transfer double-paid older wall30/grind25");Require(events.Count(x=>x.Kind==MetroRunEventKind.TransferStarted)==1&&events.Count(x=>x.Kind==MetroRunEventKind.TransferCaught)==1&&events.Count(x=>x.Kind==MetroRunEventKind.TransferLanded)==1&&events.All(x=>x.Kind!=MetroRunEventKind.WallRideLanded&&x.Kind!=MetroRunEventKind.GrindLanded),"Transfer event chain duplicated/omitted or revived older landing event");Require(events.Count(x=>x.Kind==MetroRunEventKind.PulseChanged)==1&&run.PulseLastAction==MetroPulseAction.TransferLanding,"Transfer floor must produce exactly one normal Pulse action");
   var trace=new Trace{scenario=scenario,hz=hz,lane=side,speed=speed,launchZ=launch,catchZ=caught,floorZ=run.Distance,flightSeconds=flight,starts=run.TransferStarts,catches=run.TransferCatches,clean=run.CleanTransfers,bonus=run.TransferBonusScore};for(int i=0;i<hz;i++)run.Step(1f/hz);Require(run.CleanTransfers==1&&run.TransferBonusScore==60,"Repeated post-floor steps paid transfer twice");return trace;
  }
  static void RuleMatrix(){foreach(int speed in new[]{12,15,18}){var route=Route(speed);foreach(int hz in new[]{30,60,120})foreach(int side in new[]{-1,1}){var run=Rule(route,Pair(side));traces.Add(Complete(run,hz,side,speed,"isolated physical chain"));Check(true,"Actual input ballistic transfer, single60/singlePulse/no30+25 at "+hz+"Hz side"+side+" speed"+speed);}}}
 }
}

