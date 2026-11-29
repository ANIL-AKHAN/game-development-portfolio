using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static void Zero(MetroRun run,int hz,string label,bool suppressOld=false){int guard=hz*15;while(run.Distance<110&&run.Phase==RunPhase.Running&&guard-->0)run.Step(1f/hz);Check(guard>0&&run.TransferBonusScore==0&&run.CleanTransfers==0&&!run.TransferActive&&(!suppressOld||run.GrindBonusScore==0&&run.WallRideBonusScore==0),label+" produces no transfer award"+(suppressOld?" and cannot revive wall30/grind25":"")+" [transfer="+run.TransferBonusScore+" clean="+run.CleanTransfers+" starts="+run.TransferStarts+" catches="+run.TransferCatches+" wall="+run.WallRideBonusScore+" grind="+run.GrindBonusScore+" state="+run.TransferState+" phase="+run.Phase+" t="+run.Time+" z="+run.Distance+" shield="+run.ShieldBlocks+" invulnerable="+run.Invulnerable+" reason="+run.Reason+"]");}
  static void Catch(MetroRun run,int hz,int side){Approach(run,hz,side);Launch(run,side);Until(run,hz,()=>run.TransferRailAttached);}
  static RouteItem Shield(int side)=>new RouteItem{kind=ItemKind.Power,power=PowerKind.Shield,lane=side,z=5,y=0,instanceId=2990,templateIndex=-1};
  static void AdversarialRules()
  {
   var route=Route(12);
   foreach(int hz in new[]{30,60,120})foreach(int side in new[]{-1,1})
   {
    {var items=Pair(side);foreach(var item in items)item.transferLaunchStart=28;var run=Rule(route,items);Approach(run,hz,side,30);var source=run.Items.First(x=>x.kind==ItemKind.WallRide);Require(run.CurrentWallRideDistance<3&&run.Distance>=source.transferLaunchStart&&run.Distance<=source.transferLaunchEnd&&MetroTransferChunks.TryFindTarget(run.Items,source,out _),"Independent minimum3m fixture is outside valid window/pair or already rode3m");Require(run.Jump()&&!run.TransferActive,"Inside valid widened window, wall contact below3m incorrectly armed");Zero(run,hz,"Independent minimum3m boundary with valid pair and active launch window");}
    {var run=Rule(route,Pair(side));Approach(run,hz,side,53);while(run.Distance+run.CurrentSpeed/hz<=54.0001f)run.Step(1f/hz);Require(run.Distance<=54.0001f&&run.Distance>54-run.CurrentSpeed/hz-.001f,"Near-end fixture did not reach last legal physical frame");Launch(run,side);Until(run,hz,()=>run.TransferRailAttached);Until(run,hz,()=>run.CleanTransfers==1);Check(run.TransferBonusScore==60&&run.GrindBonusScore==0&&run.WallRideBonusScore==0&&run.Grounded,"Last real frame of launch window reaches linked rail and one clean60 at "+hz+"Hz side"+side);}
    foreach(float launch in new[]{30f,35f,55f}){var run=Rule(route,Pair(side));Approach(run,hz,side,launch);Require(run.Jump(),"Outside-window ordinary jump rejected");Check(!run.TransferActive,"Launch outside3m/window cannot arm: "+launch+" at "+hz+"Hz side"+side);Zero(run,hz,"Early/late launch "+launch);}
    {var run=Rule(route,Pair(side));Approach(run,hz,side);Require(run.Move(-side),"Pre-jump inward Move rejected");Require(!run.Jump(),"Wall lane-exit incorrectly remained jumpable");Zero(run,hz,"Move before Jump");}
    {var run=Rule(route,Pair(side));Approach(run,hz,side);Require(run.Jump()&&run.TransferActive,"Wrong-direction fixture failed to arm");Require(!run.Move(side),"Outward outer-lane Move unexpectedly accepted");Check(!run.TransferActive,"Wrong outward gesture cancels armed token");Zero(run,hz,"Wrong direction");}
    {var run=Rule(route,Pair(side));Approach(run,hz,side);float x=run.X;Require(run.Jump()&&run.TransferActive,"No-inward fixture failed to arm");Zero(run,hz,"No inward swipe / no automatic rail acquisition");Require(run.TransferCatches==0&&Mathf.Abs(run.X-x)<.001f,"Transfer automatically steered without explicit Move");}
    {var run=Rule(route,Pair(side));Approach(run,hz,side);Zero(run,hz,"Natural wall end without transfer Jump");Require(run.TransferStarts==0,"Wall end auto-started a transfer");}
    foreach(int invalid in new[]{0,1,2}){var items=Pair(side);if(invalid==0)items[1].transferPairId++;else if(invalid==1)items[0].transferPairId=items[1].transferPairId=0;else{var duplicate=items[1].Copy();duplicate.instanceId+=20;items=items.Concat(new[]{duplicate}).ToArray();}var run=Rule(route,items);Approach(run,hz,side);Require(run.Jump(),"Invalid-link ordinary jump rejected");Check(!run.TransferActive,"Missing/wrong/ambiguous explicit pair cannot arm: "+invalid);run.Move(-side);Zero(run,hz,"Invalid explicit pair "+invalid);}
    foreach(bool jump in new[]{true,false}){var run=Rule(route,Pair(side));Catch(run,hz,side);Require(run.CurrentGrindDistance<3,"Early rail exit fixture waited beyond3m");Require(jump?run.Jump():run.Move(-side),"Early linked rail exit input rejected");Zero(run,hz,jump?"Early rail Jump":"Early linked rail lane-exit",true);}
    {var run=Rule(route,Pair(side));Approach(run,hz,side);Launch(run,side);run.Abort();Check(!run.TransferActive&&run.TransferBonusScore==0&&run.Phase==RunPhase.Result,"Public Abort cancels armed transfer without award");}
    ImpactCases(route,hz,side);
    {var run=Rule(route,Pair(side),new[]{37f});Approach(run,hz,side);Launch(run,side);int guard=hz*5;while(run.Phase==RunPhase.Running&&guard-->0)run.Step(1f/hz);Require(guard>0&&run.Phase==RunPhase.PowerChoice&&run.TransferActive,"Actual card checkpoint failed to interrupt linked flight");string before=Token(run);for(int i=0;i<hz*2;i++)run.Step(1f/hz);Check(Token(run)==before,"Actual power-card phase freezes time/position/token for2seconds at "+hz+"Hz side"+side);Require(run.SelectPower(PowerKind.Magnet),"Real card selection rejected");Until(run,hz,()=>run.CleanTransfers==1);Require(run.TransferBonusScore==60,"Card continuation failed to finish existing physical chain");}
   }
   Sequential(route);
  }
  static string Token(MetroRun run)=>string.Join("|",run.Id,run.Phase,run.Time.ToString("R"),run.Distance.ToString("R"),run.X.ToString("R"),run.Y.ToString("R"),run.VelocityY.ToString("R"),run.TransferState,run.TransferPairId,run.TransferSourceWallId,run.TransferTargetRailId,run.TransferLaunchTime.ToString("R"),run.TransferLaunchDistance.ToString("R"),run.TransferStarts,run.TransferCatches,run.CleanTransfers,run.TransferBonusScore);
  static void Sequential(MetroRoute route)
  {
   foreach(int hz in new[]{30,60,120}){var items=Pair(1).Concat(Pair(-1,120,2900)).ToArray();var run=Rule(route,items);Complete(run,hz,1,12,"first of sequential pair");Until(run,hz,()=>run.Distance>=130);Require(run.Move(-1),"Second pair outward lane entry rejected");Until(run,hz,()=>Mathf.Abs(run.X+1)<.001f&&run.Distance>=141);Require(run.Jump(),"Second approach jump rejected");Until(run,hz,()=>run.WallRiding);Until(run,hz,()=>run.Distance>=156);Launch(run,-1);Until(run,hz,()=>run.CleanTransfers==2);Check(run.TransferStarts==2&&run.TransferCatches==2&&run.TransferBonusScore==120&&run.WallRideBonusScore==0&&run.GrindBonusScore==0&&!run.TransferActive,"Two distinct sequential linked pairs naturally pay exactly120 without old IDs/token contamination at "+hz+"Hz");}
  }
 }
}


