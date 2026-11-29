using System;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static void ImpactCases(MetroRoute route,int hz,int side)
  {
   float floor=traces.First(x=>x.scenario=="isolated physical chain"&&x.hz==hz&&x.lane==side&&x.speed==12).floorZ;
   foreach(bool shield in new[]{false,true}){var obstacle=new RouteItem{kind=ItemKind.Block,lane=0,z=floor+.63f,height=2.5f,instanceId=2801,templateIndex=-1};var items=Pair(side).Concat(new[]{obstacle}).ToList();if(shield)items.Add(Shield(side));var run=Rule(route,items.ToArray());Catch(run,hz,side);var actualObstacle=run.Items.First(x=>x.instanceId==2801);Zero(run,hz,shield?"Shield hit on actual clean-floor step":"Static collision on actual clean-floor step",true);Require(actualObstacle.hit&&(shield?run.ShieldBlocks==1:run.Phase==RunPhase.Result),"Floor collision fixture did not physically hit its authored block");}
   {var first=new RouteItem{kind=ItemKind.Block,lane=side,z=27,height=4,instanceId=2802,templateIndex=-1};var second=new RouteItem{kind=ItemKind.Block,lane=0,z=37.5f,height=4,instanceId=2803,templateIndex=-1};var run=Rule(route,Pair(side).Concat(new[]{Shield(side),first,second}).ToArray());var events=new System.Collections.Generic.List<MetroRunEvent>();run.EventRaised+=events.Add;Approach(run,hz,side);Require(run.ShieldBlocks==1&&run.Invulnerable>0,"Masked-hit fixture did not earn real shield invulnerability before arm");Launch(run,side);Until(run,hz,()=>run.Items.Any(x=>x.instanceId==2803&&x.hit));Require(run.Invulnerable>0&&run.ShieldBlocks==1&&!run.TransferActive,"Actual masked hit failed to cancel active armed token");float maskedTime=run.Time;Zero(run,hz,"Real invulnerable masked collision before any linked catch");Check(run.TransferCatches==0&&run.WallRideBonusScore==0&&run.CleanGrindLandings==1&&run.GrindBonusScore==25&&events.Count(x=>x.Kind==MetroRunEventKind.GrindStarted&&x.Time>maskedTime)==1&&events.Count(x=>x.Kind==MetroRunEventKind.GrindLanded&&x.Time>maskedTime)==1,"After pre-catch masked cancellation, a genuinely new later ordinary rail catch/landing pays its own25 exactly once; no transfer/wall revival");}
   {var first=new RouteItem{kind=ItemKind.Block,lane=0,z=52,height=3,instanceId=2820,templateIndex=-1};var second=new RouteItem{kind=ItemKind.Block,lane=0,z=54,height=3,instanceId=2821,templateIndex=-1};var run=Rule(route,Pair(side).Concat(new[]{Shield(side),first,second}).ToArray());Catch(run,hz,side);var a=run.Items.First(x=>x.instanceId==2820);var b=run.Items.First(x=>x.instanceId==2821);Until(run,hz,()=>b.hit);Require(run.TransferCatches==1&&run.ShieldBlocks==1&&a.hit&&b.hit&&run.Invulnerable>0&&!run.TransferActive,"Post-linkedcatch real shield+masked collision fixture failed to hit both bodies");Zero(run,hz,"Real shield then masked damage after linked catch",true);}
   {var item=new RouteItem{kind=ItemKind.TimedGate,lane=0,z=floor+.30f,height=1.8f,length=.3f,instanceId=2810,templateIndex=-1};var probe=Rule(route,Pair(side));while(MetroDynamicCatalog.Pose(probe,item,floor/12).Bottom>.01f&&item.instanceId<12810)item.instanceId++;Require(item.instanceId<12810,"Cannot find deterministic closed gate fixture");var run=Rule(route,Pair(side).Concat(new[]{item}).ToArray());Catch(run,hz,side);var actualGate=run.Items.First(x=>x.instanceId==item.instanceId);Zero(run,hz,"Dynamic closed gate at clean-floor step",true);Require(run.Phase==RunPhase.Result&&actualGate.hit,"Dynamic floor fixture never physically collided");}
   {var divider=new RouteItem{kind=ItemKind.BranchDivider,lane=0,z=32,height=2.8f,length=15,instanceId=2811,templateIndex=-1};var run=Rule(route,Pair(1).Concat(new[]{divider}).ToArray());Approach(run,hz,1);Launch(run,1);Zero(run,hz,"Real divider swept crossing during linked flight",true);Require(run.Phase==RunPhase.Result&&run.Items.Any(x=>x.instanceId==2811&&x.hit),"Divider negative case did not actually hit its body");}
  }
 }
}


