using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift.Editor
{
 public static partial class MetroFlowDensityChecks
 {
  static void ScrollTo(ScrollRect scroll,RectTransform content,RectTransform viewport,int index,float step)
  {float travel=Mathf.Max(0,Project(content).height-Project(viewport).height);scroll.verticalNormalizedPosition=travel>.001f?1-Mathf.Clamp(index*step*Density,0,travel)/travel:1;}
  static IEnumerable Styles()
  {
   var p=game.Product;p.HomeGarageButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Target(p.GarageBackButton,11);Target(p.GarageWardrobeButton,11);Target(p.GarageMoveStyleButton,11);p.GarageMoveStyleButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;
   for(int index=0;index<4;index++)
   {
    ScrollTo(p.MoveStyleScroll,p.MoveStyleContent,p.MoveStyleViewport,index,58);foreach(var frame in Frames())yield return frame;Canvas.ForceUpdateCanvases();camera.Render();Target(p.MoveStyleButtons[index],13);if(p.MoveStyleButtons[index].IsInteractable()){p.MoveStyleButtons[index].onClick.Invoke();foreach(var frame in Frames())yield return frame;Require(p.Profile.SelectedMoveStyle==MetroMoveStyleCatalog.Id(index),"Actual dense style choice failed to commit stable ID");}
   }
   Rect image=Project(p.MoveStyleImage.rectTransform),bounds=Project(p.MoveStylePreviewFrame),list=Project(p.MoveStyleViewport),status=Project(p.MoveStyleSelectedLabel.rectTransform);Require(image.width>1&&image.height>1&&Inside(image,bounds)&&Inside(bounds,safe)&&Area(Intersect(image,list))<.001f&&Area(Intersect(image,status))<.001f,"Dense style RawImage escaped frame or covered list/status");Target(p.MoveStyleBackButton,13);Glyph(p.MoveStyleSelectedLabel,12);Save("style");Check(true,"Actual all4 style/garage targets ≥48dp width/49dp height,13dp fonts, glyph/raycast/preview bounded at "+Tag);p.MoveStyleBackButton.onClick.Invoke();p.GarageBackButton.onClick.Invoke();
  }
  static IEnumerable Photos()
  {
   var p=game.Product;string photoRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));Require(p.PhotoMode.UseTestDirectory(photoRoot),"Controlled density capture must use own guarded Photo-QA root");game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Density photo",MetroMode.Career,0,0,180,0,Array.Empty<RouteItem>(),Array.Empty<float>()));game.Pause();foreach(var frame in Frames())yield return frame;Target(p.PhotoEntryButton,12);p.PhotoEntryButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Require(p.PhotoMode.IsOpen,"Actual dense paused photo entry rejected");
   foreach(var button in new[]{p.PhotoBackButton,p.PhotoHudButton,p.PhotoSaveButton,p.PhotoAlbumButton,p.PhotoYawLeft,p.PhotoYawRight,p.PhotoResetButton,p.PhotoZoomOut,p.PhotoZoomIn})Target(button,12);
   float start=Time.unscaledTime;while(Time.unscaledTime-start<.30f){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();yield return null;}p.PhotoSaveButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Require(p.PhotoStatusLabel.text.Contains("KAYDEDİLDİ"),"Dense actual capture has no successful status");Glyph(p.PhotoStatusLabel,11);Save("photo");
   string path=p.PhotoMode.LastSavedPath;Require(path.StartsWith(Path.Combine(photoRoot,"MetroPhotos")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Dense photo escaped own test directory");var decoded=new Texture2D(2,2,TextureFormat.RGBA32,false);try{Require(ImageConversion.LoadImage(decoded,File.ReadAllBytes(path))&&decoded.width==720&&decoded.height==1280,"Density photo didn't create a genuine720x1280 PNG");}finally{UnityEngine.Object.DestroyImmediate(decoded);}
   p.PhotoAlbumButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Target(p.PhotoPreviousButton,12);Target(p.PhotoNextButton,12);Target(p.PhotoDeleteButton,12);Target(p.PhotoAlbumBackButton,12);Rect image=Project(p.PhotoAlbumImage.rectTransform),bounds=Project(p.PhotoAlbumFrame),count=Project(p.PhotoAlbumCountLabel.rectTransform);Require(image.width>1&&image.height>1&&Inside(image,bounds)&&Inside(bounds,safe)&&Area(Intersect(image,count))<.001f,"Dense album photo escaped bounded frame or counter");Glyph(p.PhotoAlbumCountLabel,12);Save("album");
   p.PhotoDeleteButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Target(p.PhotoDeleteCancelButton,12);Target(p.PhotoDeleteConfirmButton,12);var modal=(RectTransform)p.PhotoDeleteConfirmation.transform;var question=modal.Find("Deletion confirmation question").GetComponent<Text>();Require(Inside(Project(modal),safe)&&Inside(Project(question.rectTransform),Project(modal))&&Inside(Project(question.rectTransform),safe),"Dense deletion modal/question escaped safearea");Glyph(question,13);Save("delete");p.PhotoDeleteCancelButton.onClick.Invoke();p.PhotoAlbumBackButton.onClick.Invoke();p.PhotoBackButton.onClick.Invoke();Check(!p.PhotoMode.IsOpen&&game.Run.Phase==RunPhase.Paused,"Dense photo camera/album/modal entry/exit preserves pause at "+Tag);game.EndProductRun();p.OpenHome();
  }
  static IEnumerable Ghosts()
  {
   var p=game.Product;p.HomeGhostButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Require(p.GhostRaceButtons.Length==14&&p.GhostRaceButtons[13].IsInteractable(),"Dense archive fixture lacks actual previous-route record");
   for(int index=0;index<14;index++){ScrollTo(p.GhostScroll,p.GhostContent,p.GhostViewport,index,57);foreach(var frame in Frames())yield return frame;Canvas.ForceUpdateCanvases();camera.Render();Target(p.GhostRaceButtons[index],12);if(index==0||index==13)Save("ghost-row"+index);}
   Target(p.GhostBackButton,12);Glyph(p.GhostStatus,11);Check(true,"Actual all14 ghost rows including old-route archive remain49dp/raycast/12dp glyph reachable at "+Tag);p.GhostBackButton.onClick.Invoke();
  }
 }
}
