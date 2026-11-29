using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static void FingerprintMetadata()
  {
   var skin=MetroGhostController.FindSkin(game.presentation);Require(skin,"No actual13-bone source for metadata fingerprint test");var original=Pair(1);var changed=Pair(1);foreach(var item in changed)item.transferPairId+=99;
   MetroRunDefinition Make(RouteItem[] items,int revision)=>new MetroRunDefinition("metadata-fingerprint-probe","Probe",MetroMode.Career,0,0,300,0,items,Array.Empty<float>(),routeRevision:revision);
   var a3=new MetroRun(originalRoute,Make(original,3));var b3=new MetroRun(originalRoute,Make(changed,3));
   Check(MetroGhostFingerprint.Build(a3,game.presentation,skin)!=MetroGhostFingerprint.Build(b3,game.presentation,skin)&&MetroGhostFingerprint.BuildCompatibility(a3,game.presentation,skin)!=MetroGhostFingerprint.BuildCompatibility(b3,game.presentation,skin),"Revision3 actual binary fingerprint/compatibility changes when explicit transfer pairing changes without altering visible geometry");
   var a2=new MetroRun(originalRoute,Make(original,2));var b2=new MetroRun(originalRoute,Make(changed,2));Check(MetroGhostFingerprint.Build(a2,game.presentation,skin)==MetroGhostFingerprint.Build(b2,game.presentation,skin)&&MetroGhostFingerprint.BuildCompatibility(a2,game.presentation,skin)==MetroGhostFingerprint.BuildCompatibility(b2,game.presentation,skin),"Revision2 binary hash ignores newly added metadata bytes while revision3 alone owns the extension");
  }
  static MetroGhostData RecordFixture(int revision,int seed,float distance)
  {
   game.Product.ClosePhotoMode();game.EndProductRun();game.route=originalRoute;game.StartProductRun(revision==3?MetroProductCatalog.Endless(game.route,seed):MetroProductCatalog.Endless(game.route,seed,revision));
   int guard=60*120;
   while(game.Run.Distance<distance&&guard-->0)
   {
    var run=game.Run;if(run.Phase==RunPhase.PowerChoice)game.ChoosePower(PowerKind.Magnet);long chunk=(long)Math.Floor(run.Distance/120);float local=run.Distance-chunk*120;int pattern=MetroChunkCatalog.PatternAt(seed,chunk,revision);int lane=local>=96?MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(seed,chunk+1,revision)).EntryLane:MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(local);if(run.Target!=lane)game.Move(Math.Sign(lane-run.Target));game.Advance(1f/60);game.presentation.Sync(run);game.SyncGhostAfterPresentation();Require(run.Phase==RunPhase.Running||run.Phase==RunPhase.PowerChoice,"Namespace fixture safe run physically failed: "+run.Reason);
   }
   Require(guard>0,"Namespace actual recording timed out");game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();Require(game.Ghost.Recording!=null&&game.Ghost.Recording.Frames.Count>2,"Namespace fixture has no genuine actual recorded poses");return game.Ghost.Recording;
  }
  static IEnumerable NamespaceScene()
  {
   FingerprintMetadata();var legacy=new MetroGhostStore(storeRoot);var old2=MetroGhostStore.ForRouteRevision(storeRoot,2);var current3=MetroGhostStore.ForRouteRevision(storeRoot,3);
   var legacyA=RecordFixture(1,771,60);Require(legacy.SaveBest(legacyA),"Cannot store genuine revision1 sample in legacy-v1 fixture");var legacyB=RecordFixture(1,771,80);Require(legacy.SaveBest(legacyB),"Cannot create genuine legacy-v1 backup fixture");
   RecordFixture(2,772,140);var r2=RecordFixture(2,772,160);
   game.EndProductRun();game.route=originalRoute;game.StartProductRun(MetroProductCatalog.Career(game.route,0));while(game.Run.Distance<25){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();var career=game.Ghost.Recording;
   Require(File.Exists(legacy.SlotPath(MetroMode.Endless,-1)),"Legacy namespace did not save");
   Require(File.Exists(legacy.SlotPath(MetroMode.Endless,-1)+".bak")&&File.Exists(old2.SlotPath(MetroMode.Endless,-1)+".bak")&&File.Exists(old2.SlotPath(MetroMode.Career,0)),"Actual old namespace/backup fixtures missing");
   string oldBefore=Files(old2.DirectoryPath),legacyBeforeFiles=Files(legacy.DirectoryPath);var r3=RecordFixture(3,773,180);
   Check(Files(old2.DirectoryPath)==oldBefore&&Files(legacy.DirectoryPath)==legacyBeforeFiles&&File.Exists(current3.SlotPath(MetroMode.Endless,-1)),"New real default content writes r3 while genuine oldr2/v1 .mghost/.bak SHA+mtime remain unchanged");
   Check(MetroGhostStore.ForDefinition(storeRoot,MetroProductCatalog.Career(originalRoute,0)).DirectoryPath==old2.DirectoryPath&&MetroGhostStore.ForDefinition(storeRoot,MetroProductCatalog.Endless(originalRoute,773)).DirectoryPath==current3.DirectoryPath,"Definition-aware factory keeps normal Career inr2 and default Endless3 inr3");
   game.Product.OpenHome();game.Product.HomeGhostButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;
   Check(game.Product.GhostRaceButtons.Length==14&&game.Product.GhostRaceButtons[0].IsInteractable()&&game.Product.GhostRaceButtons[1].IsInteractable()&&game.Product.GhostRaceButtons[MetroProductSession.PreviousEndlessGhostSlot].IsInteractable(),"Actual Ghost UI exposes normal current Endless/Career and explicit previous-route Endless slots");
   foreach(var frame in GhostUiCases())yield return frame;
   foreach(int slot in new[]{MetroProductSession.PreviousEndlessGhostSlot,0,1})
   {
    game.Product.OpenGhost();game.Product.GhostRaceButtons[slot].onClick.Invoke();bool previous=slot==MetroProductSession.PreviousEndlessGhostSlot;int expected=previous?2:slot==0?3:1;var reference=previous?r2:slot==0?r3:career;
    Check(game.Run.Phase==RunPhase.Running&&game.Run.Definition.RouteRevision==expected&&game.Ghost.Reference!=null&&game.Ghost.Reference.Fingerprint==reference.Fingerprint&&game.Ghost.StoreDirectoryPath==(expected==3?current3.DirectoryPath:old2.DirectoryPath),"Actual Ghost race button"+slot+" starts its explicitly selected revision with compatible old recorded reference");
    for(int i=0;i<60;i++){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
   }
   Check(Files(old2.DirectoryPath)==oldBefore&&Files(legacy.DirectoryPath)==legacyBeforeFiles,"Browsing/racing current and archived slots cannot overwrite/delete old r2/v1 .mghost/.bak files");
  }
 }
}


