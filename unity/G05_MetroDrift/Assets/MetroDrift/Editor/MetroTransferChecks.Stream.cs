using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  [Serializable] sealed class StreamObservation{public int warmupChunks,measuredSeams,createdBefore,createdAfter,sceneObjectsBefore,sceneObjectsAfter,meshesBefore,meshesAfter,materialsBefore,materialsAfter,maxItems,maxViews,maxCuePairs;public float distance,time;public int cleanTransfers,transferBonus;public bool leftWitness,rightWitness;public float minimumCueWarning=9999;}
  static int SceneObjects()=>game.gameObject.scene.GetRootGameObjects().Sum(root=>root.GetComponentsInChildren<Transform>(true).Length);
  static void StreamSafeStep(int hz,int seed,HashSet<int> successfulSides,HashSet<long> seenCues,StreamObservation observation,bool allowWitness)
  {
   var run=game.Run;if(run.Phase==RunPhase.PowerChoice)game.ChoosePower(PowerKind.Magnet);
   long chunk=(long)Math.Floor(run.Distance/120);float local=run.Distance-chunk*120;int pattern=MetroChunkCatalog.PatternAt(seed,chunk,3);int side=pattern==16?1:pattern==17?-1:0;
   bool witness=allowWitness&&side!=0&&!successfulSides.Contains(side);
   if(!run.TransferActive&&!run.Grinding&&!run.WallRiding)
   {
    int lane=witness?side:local>=96?MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(seed,chunk+1,3)).EntryLane:MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(local);
    if(run.Target!=lane)game.Move(Math.Sign(lane-run.Target));
    if(witness&&local>=21&&local<27&&run.Grounded&&Mathf.Abs(run.X-side)<.001f)game.Jump();
   }
   if(witness&&run.WallRiding&&local>=36&&local<=54&&run.CurrentWallRideDistance>=3){game.Jump();Require(run.TransferAirborne,"Normal generated transfer source failed to arm");game.Move(-side);}
   int priorClean=run.CleanTransfers;game.Advance(1f/hz);game.presentation.Sync(run);game.SyncGhostAfterPresentation();
   if(run.CleanTransfers>priorClean){Require(witness&&run.CleanTransfers==priorClean+1,"Normal stream emitted unexpected transfer award");successfulSides.Add(side);}
   Require(run.Phase==RunPhase.Running||run.Phase==RunPhase.PowerChoice,"Normal streamed safe/witness path collided: "+run.Reason+" seed="+seed+" chunk="+chunk+" local="+local);
   Require(run.ShieldBlocks==0,"Normal stream safe path silently consumed a shield");
   var cues=game.presentation.TransferCues;for(int i=0;i<cues.VisiblePairs;i++)if(seenCues.Add(cues.PairAt(i))){var wall=run.Items.First(item=>item.kind==ItemKind.WallRide&&item.transferPairId==cues.PairAt(i));float warning=wall.transferLaunchStart-run.Distance;Require(warning>=60,"New normal transfer cue appeared with less than60m warning: "+warning);observation.minimumCueWarning=Math.Min(observation.minimumCueWarning,warning);}
   observation.maxItems=Math.Max(observation.maxItems,run.Items.Count);observation.maxViews=Math.Max(observation.maxViews,game.presentation.RoutePool.ActiveCount);observation.maxCuePairs=Math.Max(observation.maxCuePairs,cues.VisiblePairs);
   Require(run.Items.Count<=96&&game.presentation.RoutePool.ActiveCount<=96&&cues.VisiblePairs<=4&&cues.CreatedRendererCount==12,"Normal stream exceeded item/view/cue budget");
  }
  static IEnumerable StreamScene()
  {
   game.Product.ClosePhotoMode();game.EndProductRun();game.route=originalRoute;const int seed=1491503,hz=30;var definition=MetroProductCatalog.Endless(game.route,seed);Require(definition.RouteRevision==3&&MetroChunkCatalog.PatternAt(seed,0,3)<16,"Normal default Endless3 opening isn't safe pre-transfer content");game.StartProductRun(definition);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
   var observation=new StreamObservation{warmupChunks=64,measuredSeams=400};var successful=new HashSet<int>();var seen=new HashSet<long>();int guard=hz*5000;long next=1;
   while(next<=464)
   {
    float seam=next*120+.1f;while(game.Run.Distance<seam&&guard-->0)StreamSafeStep(hz,seed,successful,seen,observation,true);Require(guard>0,"Normal stream long witness timed out");foreach(var frame in Frames())yield return frame;
    if(next==64){observation.createdBefore=game.presentation.RoutePool.CreatedCount;observation.sceneObjectsBefore=SceneObjects();observation.meshesBefore=Resources.FindObjectsOfTypeAll<Mesh>().Length;observation.materialsBefore=Resources.FindObjectsOfTypeAll<Material>().Length;Require(successful.Count==2,"Warm normal stream never completed real left+right transfer witnesses");}
    if(next>64){Require(game.presentation.RoutePool.CreatedCount==observation.createdBefore&&SceneObjects()==observation.sceneObjectsBefore&&Resources.FindObjectsOfTypeAll<Mesh>().Length==observation.meshesBefore&&Resources.FindObjectsOfTypeAll<Material>().Length==observation.materialsBefore,"Actual three-frame-end normal seam allocated additional route/world/cue object/mesh/material at seam"+next);}
    if(next==2||next==18||next==64)CapturePose("e3-normal-stream-seam"+next+".png");next++;
   }
   observation.createdAfter=game.presentation.RoutePool.CreatedCount;observation.sceneObjectsAfter=SceneObjects();observation.meshesAfter=Resources.FindObjectsOfTypeAll<Mesh>().Length;observation.materialsAfter=Resources.FindObjectsOfTypeAll<Material>().Length;observation.distance=game.Run.Distance;observation.time=game.Run.Time;observation.cleanTransfers=game.Run.CleanTransfers;observation.transferBonus=game.Run.TransferBonusScore;observation.leftWitness=successful.Contains(-1);observation.rightWitness=successful.Contains(1);
   Check(successful.Count==2&&game.Run.CleanTransfers==2&&game.Run.TransferBonusScore==120&&seen.Count>20,"Normal unmodified Endless3 stream completes both generated real input transfers, eachonce; all further safe paths survive464seams without shield masking");
   Check(observation.createdAfter==observation.createdBefore&&observation.sceneObjectsAfter==observation.sceneObjectsBefore&&observation.meshesAfter==observation.meshesBefore&&observation.materialsAfter==observation.materialsBefore,"Actual normal64warmup+400measuredseams stay within fixed item/view/cue/world mesh/material pools afterthreeactualframeends each");
   Require(game.Ghost.Recording!=null&&game.Ghost.Recording.Frames.Count<=MetroGhostData.MaxFrames&&game.Ghost.Recording.Scores.Count<=MetroGhostData.MaxEvents&&game.Highlights.RecentCount<=MetroRunHighlights.RingCapacity&&game.Highlights.ClipCount<=MetroRunHighlights.ClipCapacity,"Long stream replay/highlight recording exceeded explicit bound");
   File.WriteAllText(Path.Combine(Output,"e3-stream-observations.json"),JsonUtility.ToJson(observation,true));
  }
 }
}
