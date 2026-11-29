using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static void SafeDrive(MetroRoute route,RouteItem[] items,int firstPattern,int secondPattern,int hz,string label)
  {
   MetroRouteFairness.Validate(route,items,18,hz);
   var definition=new MetroRunDefinition("safe-generated-r3-pair",label,MetroMode.Career,0,0,240,0,items.OrderBy(x=>x.z).ToArray(),Array.Empty<float>(),routeRevision:3);
   var run=new MetroRun(route,definition){Phase=RunPhase.Running};int guard=hz*30;
   while(run.Phase==RunPhase.Running&&guard-->0)
   {
    bool second=run.Distance>=120;float local=second?run.Distance-120:run.Distance;var descriptor=MetroChunkCatalog.Descriptor(second?secondPattern:firstPattern);
    int lane=!second&&local>=96?MetroChunkCatalog.Descriptor(secondPattern).EntryLane:descriptor.SafeLaneAt(local);
    if(run.Target!=lane)run.Move(Math.Sign(lane-run.Target));run.Step(1f/hz);
    Require(run.Y>=-.001f&&!run.TransferActive&&run.TransferBonusScore==0,"Grounded safe alternative unexpectedly acquired transfer/invalid height: "+label);
   }
   Require(guard>0&&run.Phase==RunPhase.Result&&run.Won&&run.EndReason==MetroEndReason.Completed&&run.Distance>=240-.001f&&run.CleanTransfers==0&&run.TransferBonusScore==0,"Real Move/Step safe alternative failed: "+label+" at "+run.Distance+" reason="+run.Reason);
  }
  static RouteItem[] Translate(RouteItem[] generated,float origin)
  {return generated.Select(source=>{var item=source.Copy();item.z-=origin;if(item.transferPairId>0){item.transferLaunchStart-=origin;item.transferLaunchEnd-=origin;}return item;}).ToArray();}
  static IEnumerable SafeRoutes()
  {
   var route=Route(18);int left=0,right=0;
   for(int index=0;index<1000;index++)
   {
    int seed=unchecked(index*104729^(int)0x85ebca6bu),wanted=index%2==0?16:17;long chunk=0;
    while(chunk<40&&MetroChunkCatalog.PatternAt(seed,chunk,3)!=wanted)chunk++;
    Require(chunk<40,"Normal rev3 bag lacks required transfer pattern within40 chunks: "+seed);
    var bag=Enumerable.Range(0,18).Select(indexInBag=>MetroChunkCatalog.PatternAt(seed,indexInBag,3)).ToArray();Require(bag[0]<16&&bag.Distinct().Count()==18&&bag.All(value=>value>=0&&value<18),"Normal revision3 opening is a transfer or first18bag lost a pattern: "+seed);int next=MetroChunkCatalog.PatternAt(seed,chunk+1,3);var actual=MetroChunkCatalog.Create(route,wanted,chunk,3,seed).Concat(MetroChunkCatalog.Create(route,next,chunk+1,3,seed)).ToArray();var items=Translate(actual,chunk*120);
    Require(items.Count(x=>x.transferPairId>0&&x.kind==ItemKind.WallRide)>=1,"Generated safe pair contains no actual linked transfer");
    foreach(int hz in new[]{30,60,120}){SafeDrive(route,items,wanted,next,hz,"seed"+seed+" actualchunks"+chunk+"/"+(chunk+1)+" "+hz+"Hz");safeSeedCases++;}
    if(wanted==16)right++;else left++;if(index%25==24)yield return null;
   }
   Check(safeSeedCases==3000&&left==500&&right==500,"1000 distinct rev3 seeds ×30/60/120Hz survive real finite generated-pair safe paths;500requiredleft/500right patterns, whole-pair translation only");
   for(int firstPattern=0;firstPattern<18;firstPattern++)for(int secondPattern=0;secondPattern<18;secondPattern++)
   {
    if(firstPattern<16&&secondPattern<16)continue;
    foreach(int variant in new[]{0,1})
    {
     var items=MetroChunkCatalog.CreateVariant(route,firstPattern,0,3,variant).Concat(MetroChunkCatalog.CreateVariant(route,secondPattern,1,3,variant)).ToArray();
     foreach(int hz in new[]{30,60,120}){SafeDrive(route,items,firstPattern,secondPattern,hz,"adjacent"+firstPattern+"→"+secondPattern+" variant"+variant+" "+hz+"Hz");adjacencyCases++;}
    }
    yield return null;
   }
   Check(adjacencyCases==408,"All68 adjacent pattern pairs involving16/17 ×both explicit city variants ×threeHz pass actual Move/Step safe route and fairness budgets");
  }
 }
}

