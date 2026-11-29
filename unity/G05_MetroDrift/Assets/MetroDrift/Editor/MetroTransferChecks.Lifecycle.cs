using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static string FrozenScene()=>Token(game.Run).Replace("|"+game.Run.Phase+"|","|<phase>|")+"|"+game.Product.Profile.ToJson()+"|"+Files(storeRoot)+"|ghost"+(game.Ghost.Recording==null?"none":game.Ghost.Recording.Frames.Count+":"+game.Ghost.Recording.Scores.Count)+"|highlights"+game.Highlights.RecentCount+":"+game.Highlights.MarkerCount;
  static void ResumeCountdown(int hz,string frozen){game.Action();Require(game.Run.Phase==RunPhase.Countdown,"Public resume did not start countdown");int guard=hz*5;while(game.Run.Phase==RunPhase.Countdown&&guard-->0){game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();Require(FrozenScene()==frozen,"Countdown advanced accepted transfer/model/economy state");}Require(guard>0&&game.Run.Phase==RunPhase.Running,"Actual resume countdown failed");}
  static IEnumerable LifecycleScene()
  {
   photoRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));Require(game.Product.PhotoMode.UseTestDirectory(photoRoot),"E3 photo fixture must use guarded GUID Photo-QA root before capture");
   foreach(bool onRail in new[]{false,true})
   {
    SceneStart(15,Pair(1));SceneApproach(60,1);SceneLaunch(1);SceneUntil(60,()=>onRail?game.Run.TransferRailAttached:game.Run.TransferProgress>=.4f);game.Pause();foreach(var frame in Frames())yield return frame;
    string frozen=FrozenScene();var board=game.presentation.board.localRotation;for(int i=0;i<120;i++){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}foreach(var frame in Frames())yield return frame;
    Check(FrozenScene()==frozen&&Quaternion.Angle(board,game.presentation.board.localRotation)<.02f,"Actual pause freezes transfer "+(onRail?"rail":"air")+" token/time/pose/profile/ghost for2seconds");ResumeCountdown(60,frozen);
    game.Pause();foreach(var frame in Frames())yield return frame;frozen=FrozenScene();game.Product.PhotoEntryButton.onClick.Invoke();Require(game.Product.PhotoMode.IsOpen&&game.Run.TransferActive,"Real photo entry failed on paused active transfer");foreach(var frame in Frames())yield return frame;
    Check(FrozenScene()==frozen,"Actual photo mode leaves paused transfer, QA profile/ghost and live pose recording frozen");
    float clickWait=Time.unscaledTime;while(Time.unscaledTime-clickWait<.30f){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();yield return null;}int count=game.Product.PhotoMode.Store.List().Length;game.Product.PhotoSaveButton.onClick.Invoke();Require(game.Product.PhotoMode.Store.List().Length==count+1,"Actual transfer photo save did not create exactly one owned PNG");string path=game.Product.PhotoMode.LastSavedPath;
    Require(path.StartsWith(Path.Combine(photoRoot,"MetroPhotos")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&File.Exists(path),"Actual transfer photo escaped guarded QA photo root");var decoded=new Texture2D(2,2,TextureFormat.RGBA32,false);try{Require(ImageConversion.LoadImage(decoded,File.ReadAllBytes(path))&&decoded.width==720&&decoded.height==1280,"Actual transfer photo isn't a decodable720x1280 PNG");File.Copy(path,Path.Combine(Output,onRail?"e3-photo-rail.png":"e3-photo-gap.png"),true);images.Add(onRail?"e3-photo-rail.png":"e3-photo-gap.png");}finally{UnityEngine.Object.DestroyImmediate(decoded);}
    Check(FrozenScene()==frozen,"Saving genuine transfer photo cannot advance token or grant a reward");game.Product.PhotoBackButton.onClick.Invoke();Require(!game.Product.PhotoMode.IsOpen&&game.Run.Phase==RunPhase.Paused&&FrozenScene()==frozen,"Closing actual transfer photo changed paused run");ResumeCountdown(60,frozen);SceneUntil(60,()=>game.Run.CleanTransfers==1);Check(game.Run.TransferBonusScore==60,"Pause/countdown/photo continuation keeps one physical transfer and single60");
   }
   SceneStart(15,Pair(1),new[]{37f,70f});SceneApproach(60,1);SceneLaunch(1);
   for(int checkpoint=0;checkpoint<2;checkpoint++)
   {
    int guard=600;while(game.Run.Phase==RunPhase.Running&&guard-->0){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}Require(guard>0&&game.Run.Phase==RunPhase.PowerChoice&&game.Run.TransferActive&&(checkpoint==0?game.Run.TransferAirborne:game.Run.TransferRailAttached),"Actual power checkpoint didn't freeze requested transfer stage");string frozen=FrozenScene();foreach(var frame in Frames())yield return frame;for(int i=0;i<120;i++){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}Check(FrozenScene()==frozen,"Real power-card screen freezes "+(checkpoint==0?"armed air":"linked rail")+" transfer and profile/ghost state");game.ChoosePower(checkpoint==0?PowerKind.Magnet:PowerKind.Double);Require(game.Run.Phase==RunPhase.Running,"Real card choice failed to continue accepted chain");
   }
   SceneUntil(60,()=>game.Run.CleanTransfers==1);Check(game.Run.TransferBonusScore==60,"Two real card boundaries cannot duplicate transfer award");
   SceneStart(15,Pair(1));SceneApproach(60,1);game.HoldManualBegin(Vector2.zero,false,0);SceneLaunch(1);game.HoldManualUpdate(Vector2.zero,.4f);int target=game.Run.Target;game.HoldManualUpdate(new Vector2(200,0),.7f);Require(game.Run.Target==target&&game.Run.TransferActive,"Cancelled pre-transfer held pointer synthesized a lane swipe");SceneUntil(60,()=>game.Run.CleanTransfers==1);game.HoldManualUpdate(new Vector2(260,0),2);Check(game.Run.Target==0&&game.Run.TransferBonusScore==60&&!game.Run.Boardsliding&&!game.Run.Manualing,"Held pre-transfer gesture cannot carry into boardslide/manual or synthesize swipe after floor");game.HoldManualEnd();
   SceneStart(15,Pair(1));SceneApproach(60,1);SceneLaunch(1);string old=game.Run.Id;game.EndProductRun();Require(!game.Run.TransferActive&&game.Run.TransferBonusScore==0,"Public abandon retained active transfer token");SceneStart(15,Pair(-1));foreach(var frame in Frames())yield return frame;Check(game.Run.Id!=old&&!game.Run.TransferActive&&game.Run.TransferStarts==0&&game.Run.TransferBonusScore==0,"New actual run cannot resurrect old source/target IDs or transfer awards");
  }
 }
}

