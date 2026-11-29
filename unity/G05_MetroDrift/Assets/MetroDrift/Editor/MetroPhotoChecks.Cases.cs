using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroPhotoChecks
 {
  sealed class CaptureState
  {
   readonly System.Collections.Generic.Dictionary<GameObject,bool> canvasStates;readonly bool canvasEnabled;readonly int cullingMask;readonly Rect cameraRect;readonly Camera camera;readonly Canvas canvas;readonly RenderTexture active,target;readonly bool srgb,hdr,msaa,rootVisible,menuVisible;
   readonly Vector3 position;readonly Quaternion rotation;readonly float fov,aspect,plane;readonly RenderMode renderMode;readonly Camera owner;
   public CaptureState(){camera=game.presentation.followCamera;canvas=game.safeArea.GetComponentInParent<Canvas>();canvasStates=canvas.GetComponentsInChildren<Transform>(true).ToDictionary(x=>x.gameObject,x=>x.gameObject.activeSelf);canvasEnabled=canvas.enabled;cullingMask=camera.cullingMask;cameraRect=camera.rect;active=RenderTexture.active;target=camera.targetTexture;srgb=GL.sRGBWrite;hdr=camera.allowHDR;msaa=camera.allowMSAA;position=camera.transform.position;rotation=camera.transform.rotation;fov=camera.fieldOfView;aspect=camera.aspect;plane=canvas.planeDistance;renderMode=canvas.renderMode;owner=canvas.worldCamera;rootVisible=game.Product.ProductRoot.activeSelf;menuVisible=game.menu.activeSelf;}
   public void Assert(string context){Check(canvas.enabled==canvasEnabled&&camera.cullingMask==cullingMask&&camera.rect==cameraRect&&canvasStates.All(x=>x.Key&&x.Key.activeSelf==x.Value)&&camera.targetTexture==target&&RenderTexture.active==active&&GL.sRGBWrite==srgb&&camera.allowHDR==hdr&&camera.allowMSAA==msaa&&camera.fieldOfView==fov&&camera.aspect==aspect&&Vector3.Distance(camera.transform.position,position)<.0001f&&Quaternion.Angle(camera.transform.rotation,rotation)<.01f&&canvas.renderMode==renderMode&&canvas.worldCamera==owner&&canvas.planeDistance==plane&&game.Product.ProductRoot.activeSelf==rootVisible&&game.menu.activeSelf==menuVisible,"Camera/full Canvas active states/HUD/culling/active RT/sRGB restore after "+context);}
  }
  static Color32[] Capture(string evidence)
  {
   var oldActive=RenderTexture.active;bool oldSrgb=GL.sRGBWrite;var sentinel=new RenderTexture(8,8,0);sentinel.Create();
   try{RenderTexture.active=sentinel;GL.sRGBWrite=!oldSrgb;var state=new CaptureState();game.Product.PhotoSaveButton.onClick.Invoke();state.Assert("actual successful PNG save");Require(!string.IsNullOrEmpty(game.Product.PhotoMode.LastSavedPath),"Save button produced no actual path");Check(!game.Product.PhotoMode.Busy&&game.Product.PhotoMode.CaptureBufferCount==2,"Successful capture releases busy state and reuses one RT/readback pair");var actual=ActualPng(game.Product.PhotoMode.LastSavedPath,720,1280,evidence);var reference=WorldReference();int changed=PixelDifference(actual,reference,10);Check(changed<actual.Length/50,"Saved PNG matches independently rendered world/HUD with only own photo controls excluded; changed="+changed);return actual;}
   finally{RenderTexture.active=oldActive;GL.sRGBWrite=oldSrgb;sentinel.Release();Object.DestroyImmediate(sentinel);}
  }
  static void InteractiveHud()
  {
   var hud=new[]{game.scoreText.transform.parent.gameObject,game.chipsText.transform.parent.gameObject,game.journeyText.transform.parent.gameObject,game.powerText.transform.parent.gameObject,game.pauseButton.gameObject,game.stationText.gameObject,game.pickupText.gameObject};
   Check(hud.All(x=>!x.activeInHierarchy),"Interactive photo camera hides gameplay HUD for either PNG HUD export choice");
   string label=game.Product.PhotoHudButton.GetComponentInChildren<UnityEngine.UI.Text>().text;
   Check(label.Contains("PNG HUD")&&label.Contains(game.Product.PhotoMode.HudVisible?"KAPA":"AÇ"),"Actual HUD button explicitly describes PNG export choice, not interactive overlay");
  }
  static void DragCases()
  {
   var viewport=game.Product.PhotoDragViewport.gameObject;var mode=game.Product.PhotoMode;var eventSystem=Object.FindAnyObjectByType<EventSystem>();Require(eventSystem,"Actual event system unavailable");
   var pointer=new PointerEventData(eventSystem){pointerId=41,delta=new Vector2(24,-8)};
   ExecuteEvents.Execute(viewport,pointer,ExecuteEvents.beginDragHandler);float before=mode.Yaw;
   var wrong=new PointerEventData(eventSystem){pointerId=42,delta=new Vector2(90,0)};ExecuteEvents.Execute(viewport,wrong,ExecuteEvents.dragHandler);
   Check(mode.Yaw==before,"Orbit surface ignores another finger while drag owns first pointer");
   ExecuteEvents.Execute(viewport,pointer,ExecuteEvents.dragHandler);Check(mode.Yaw>before,"Actual uGUI gesture surface orbits paused camera");
   ExecuteEvents.Execute(viewport,new BaseEventData(eventSystem),ExecuteEvents.cancelHandler);before=mode.Yaw;ExecuteEvents.Execute(viewport,pointer,ExecuteEvents.dragHandler);
   Check(mode.Yaw==before,"Cancelled photo drag cannot keep orbiting");
   ExecuteEvents.Execute(game.Product.PhotoSaveButton.gameObject,pointer,ExecuteEvents.dragHandler);Check(mode.Yaw==before,"Dragging a photo control button does not orbit the world");
  }
  static void StoreCases(byte[] genuine)
  {
   string directory=Path.Combine(root,"store-contract");var store=new MetroPhotoStore(directory);
   Check(!Directory.Exists(directory)&&store.List().Length==0&&!Directory.Exists(directory),"Reading missing photo album never creates a directory");
   var valid=store.Save(genuine);string outside=Path.Combine(root,"unowned.png");File.WriteAllText(outside,"outside-owned-root sentinel; must never be decoded");
   var spoof=new PhotoEntry{Name=valid.Name,FullPath=outside};var loaded=store.TryLoad(spoof);
   Check(loaded&&loaded.width==720&&loaded.height==1280,"Owned photo loading derives filename locally despite untrusted FullPath");if(loaded)Object.DestroyImmediate(loaded);
   Check(!store.Delete("../unowned.png")&&!store.Delete(outside)&&!store.Delete("unowned.png")&&File.Exists(outside),"Delete rejects traversal, absolute and unowned filenames");
   byte[] broken=(byte[])genuine.Clone();broken[broken.Length/2]^=64;File.WriteAllBytes(valid.FullPath,broken);
   Check(!store.TryLoad(valid),"Corrupted owned PNG CRC is rejected before native decode");
   File.WriteAllBytes(valid.FullPath,genuine.Take(genuine.Length-8).ToArray());Check(!store.TryLoad(valid),"Truncated owned PNG is rejected before native decode");byte[] oversized=(byte[])genuine.Clone();oversized[16]=0;oversized[17]=0;oversized[18]=16;oversized[19]=1;File.WriteAllBytes(valid.FullPath,oversized);Check(!store.TryLoad(valid),"Oversized PNG IHDR rejects allocation before native decode");
   File.WriteAllBytes(valid.FullPath,new byte[33]);Check(store.List().Length==1&&!store.List()[0].Valid&&!store.TryLoad(valid),"Malformed owned PNG remains visible/deletable with zero decoded textures");
   for(int i=1;i<24;i++)store.Save(genuine);string prior=Files(directory);bool full=false;try{store.Save(genuine);}catch(IOException){full=true;}
   Check(store.IsFull&&full&&Files(directory)==prior,"Capacity counts malformed owned photos and blocks25th write without eviction");
   Check(store.Delete(valid.Name)&&store.List().Length==23&&File.Exists(outside),"Explicit owned deletion removes only selected malformed file");
  }
  static IEnumerable AlbumCases(byte[] genuine)
  {
   var p=game.Product;var mode=p.PhotoMode;while(!mode.Store.IsFull)mode.Store.Save(genuine);
   string prior=Files(mode.Store.DirectoryPath);Check(!p.SavePhoto()&&Files(mode.Store.DirectoryPath)==prior&&p.PhotoStatusLabel.text.Contains("DOLU"),"Full real album rejects capture with visible capacity result and unchanged photos");
   p.PhotoAlbumButton.onClick.Invoke();Check(p.PhotoAlbumScreen.activeInHierarchy&&p.PhotoEntries.Length==24&&p.PhotoAlbumImage.texture&&p.PhotoAlbumTextureCount==1,"Actual album button decodes one selected real PNG among24 entries");
   p.PhotoNextButton.onClick.Invoke();Check(p.AlbumIndex==1&&p.PhotoAlbumCountLabel.text.StartsWith("2 /"),"Actual Next button changes selected saved photograph and counter");
   string selected=p.PhotoEntries[p.AlbumIndex].FullPath;p.PhotoDeleteButton.onClick.Invoke();Check(p.PhotoDeleteConfirmation.activeInHierarchy&&File.Exists(selected)&&!p.PhotoNextButton.IsInteractable(),"Request delete shows explicit confirmation without deleting or allowing selection changes");
   p.PhotoDeleteCancelButton.onClick.Invoke();Check(File.Exists(selected)&&p.PendingPhotoDeleteName==null&&mode.Store.List().Length==24,"Cancel confirmation preserves every owned photo");
   p.PhotoDeleteButton.onClick.Invoke();p.PhotoDeleteConfirmButton.onClick.Invoke();Check(!File.Exists(selected)&&mode.Store.List().Length==23&&p.PendingPhotoDeleteName==null,"Actual confirm button deletes only selected photo and frees capacity");
   p.PhotoAlbumBackButton.onClick.Invoke();
   for(int i=0;i<12;i++){p.PhotoAlbumButton.onClick.Invoke();p.PhotoNextButton.onClick.Invoke();p.PhotoAlbumBackButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Require(p.PhotoAlbumTextureCount==0,"Closed album retains selected texture");}
   Check(Resources.FindObjectsOfTypeAll<Texture2D>().Count(x=>x.name.StartsWith("Owned photo ",StringComparison.Ordinal))==0&&mode.CaptureBufferCount==2,"Repeated real album open/navigation/close releases decoded images and keeps capture buffers bounded");
  }
  static void BlockedIo()
  {
   var p=game.Product;var mode=p.PhotoMode;string blocked=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(blocked);File.WriteAllText(Path.Combine(blocked,"MetroPhotos"),"owned QA blocker");
   Require(mode.UseTestDirectory(blocked),"Blocked IO directory override rejected");Require(p.OpenPhotoMode(),"Blocked IO photo entry rejected");mode.ApplyCameraNow();var state=new CaptureState();string frozen=Frozen();p.PhotoSaveButton.onClick.Invoke();state.Assert("actual blocked-directory save IO");
   Check(mode.IsOpen&&!mode.Busy&&mode.LastSavedPath==""&&p.PhotoStatusLabel.text.Contains("KAYDEDİLEMEDİ")&&Frozen()==frozen,"Real blocked photo IO produces retry feedback and preserves paused run/profile");p.PhotoBackButton.onClick.Invoke();Require(mode.UseTestDirectory(root),"Valid photo directory restore rejected");
  }
  static IEnumerable Lifecycle()
  {
   var p=game.Product;var mode=p.PhotoMode;
   foreach(string callback in new[]{"OnApplicationFocus","OnApplicationPause"})
   {Require(p.OpenPhotoMode(),"Lifecycle photo open rejected");mode.SendMessage(callback,callback=="OnApplicationPause",SendMessageOptions.RequireReceiver);Check(!mode.IsOpen&&!p.PhotoScreen.activeSelf&&game.Run.Phase==RunPhase.Paused,"Lifecycle "+callback+" closes photo ownership without unpausing run");}
   Require(p.OpenPhotoMode(),"New-run photo fixture rejected");string old=game.Run.Id;game.EndProductRun();game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"E2 replacement",MetroMode.Career,0,0,180,0,Array.Empty<RouteItem>(),Array.Empty<float>()));foreach(var frame in Frames())yield return frame;
   Check(game.Run.Id!=old&&game.Run.Phase==RunPhase.Running&&!mode.IsOpen&&!p.PhotoScreen.activeSelf&&!p.SavePhoto(),"New run invalidates old photo session and rejects stale capture without changing new run phase");
   game.Pause();Require(p.OpenPhotoMode(),"Disable fixture photo entry rejected");mode.enabled=false;Check(!mode.IsOpen&&!p.PhotoScreen.activeSelf&&game.Run.Phase==RunPhase.Paused,"Disabling photo component restores paused camera/UI ownership");mode.enabled=true;
  }
 }
}



