using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroPhotoChecks
 {
  static Canvas rasterCanvas;static CanvasScaler scaler;static Camera rasterCamera,oldOwner;static RenderTexture rasterTarget,oldTarget;static Texture2D rasterPixels;
  static RenderMode oldMode;static float oldPlane,oldAspect,oldMatch;static Vector2 oldMin,oldMax,oldOffsetMin,oldOffsetMax;static Rect safe;
  static void InitializeRaster(){rasterCanvas=game.safeArea.GetComponentInParent<Canvas>();scaler=rasterCanvas.GetComponent<CanvasScaler>();rasterCamera=game.presentation.followCamera;oldMode=rasterCanvas.renderMode;oldOwner=rasterCanvas.worldCamera;oldPlane=rasterCanvas.planeDistance;oldTarget=rasterCamera.targetTexture;oldAspect=rasterCamera.aspect;oldMatch=scaler.matchWidthOrHeight;oldMin=game.safeArea.anchorMin;oldMax=game.safeArea.anchorMax;oldOffsetMin=game.safeArea.offsetMin;oldOffsetMax=game.safeArea.offsetMax;rasterCanvas.renderMode=RenderMode.ScreenSpaceCamera;rasterCanvas.worldCamera=rasterCamera;rasterCanvas.planeDistance=.5f;}
  static void Reference(int width,int height,int top,int bottom){if(rasterTarget){rasterCamera.targetTexture=null;rasterTarget.Release();Object.DestroyImmediate(rasterTarget);Object.DestroyImmediate(rasterPixels);}rasterTarget=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var descriptor=rasterTarget.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);rasterTarget.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));rasterTarget.Create();rasterPixels=new Texture2D(width,height,TextureFormat.RGB24,false);rasterCamera.targetTexture=rasterTarget;rasterCamera.aspect=width/(float)height;scaler.matchWidthOrHeight=width/(float)height>.52f?1:0;game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;safe=new Rect(0,bottom,width,height-top-bottom);Canvas.ForceUpdateCanvases();game.Product.Render();Canvas.ForceUpdateCanvases();foreach(var text in rasterCanvas.GetComponentsInChildren<Text>(true))if(text.font){text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);text.SetAllDirty();}}
  static IEnumerable RasterCases()
  {
   InitializeRaster();var p=game.Product;
   foreach(var reference in new[]{new[]{320,568,24,24},new[]{320,568,44,44},new[]{390,844,24,30},new[]{844,390,16,16},new[]{568,320,24,24}})
   {
    Reference(reference[0],reference[1],reference[2],reference[3]);foreach(var frame in Frames())yield return frame;
    Canvas.ForceUpdateCanvases();rasterCamera.Render();SaveRaster("e2-camera-"+reference[0]+"-safe"+(reference[1]-reference[2]-reference[3])+".png");
    Require(Inside(Project(game.safeArea),safe)&&Mathf.Abs(Project(game.safeArea).height-safe.height)<.6f,"Photo raster safearea overwritten");
    InteractiveHud();var cameraButtons=new[]{p.PhotoBackButton,p.PhotoHudButton,p.PhotoSaveButton,p.PhotoAlbumButton,p.PhotoYawLeft,p.PhotoYawRight,p.PhotoResetButton,p.PhotoZoomOut,p.PhotoZoomIn};Buttons(cameraButtons,"camera");Glyph(p.PhotoStatusLabel);
    Rect viewport=Project(p.PhotoDragViewport);Require(viewport.width>80&&viewport.height>80&&Inside(viewport,safe),"Real orbit viewport clipped or unusable");foreach(var button in cameraButtons)Require(Area(Intersect(viewport,Project((RectTransform)button.transform)))<.001f,"Orbit gesture surface overlaps control "+button.name);
    Check(true,"Actual native raster orbit surface excludes48px controls at "+reference[0]+"x"+reference[1]);
    p.PhotoAlbumButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Canvas.ForceUpdateCanvases();rasterCamera.Render();SaveRaster("e2-album-"+reference[0]+"-safe"+(reference[1]-reference[2]-reference[3])+".png");
    Buttons(new[]{p.PhotoPreviousButton,p.PhotoNextButton,p.PhotoDeleteButton,p.PhotoAlbumBackButton},"album");
    Rect image=Project(p.PhotoAlbumImage.rectTransform),bounds=Project(p.PhotoAlbumFrame),count=Project(p.PhotoAlbumCountLabel.rectTransform);
    Require(image.width>1&&image.height>1&&Inside(image,bounds)&&Inside(bounds,safe)&&Area(Intersect(image,count))<.001f,"Actual album RawImage escapes bounded frame or covers counter");
    Glyph(p.PhotoAlbumCountLabel);Check(true,"Actual album PNG quad is bounded and count has real visible glyph ink at "+reference[0]+"x"+reference[1]);
    p.PhotoDeleteButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;Canvas.ForceUpdateCanvases();rasterCamera.Render();Buttons(new[]{p.PhotoDeleteCancelButton,p.PhotoDeleteConfirmButton},"confirmation");var modal=(RectTransform)p.PhotoDeleteConfirmation.transform;var question=modal.Find("Deletion confirmation question").GetComponent<Text>();Require(Inside(Project(modal),safe)&&Inside(Project(question.rectTransform),safe)&&Inside(Project(question.rectTransform),Project(modal)),"Deletion modal background/question escapes real safearea");Require(!p.PhotoPreviousButton.IsInteractable()&&!p.PhotoNextButton.IsInteractable()&&!p.PhotoDeleteButton.IsInteractable()&&!p.PhotoAlbumBackButton.IsInteractable(),"Background album controls stay active during explicit modal confirmation");Glyph(question);Check(true,"Actual confirmation background/question stays safe with stable visible glyph ink");SaveRaster("e2-delete-"+reference[0]+"-safe"+(reference[1]-reference[2]-reference[3])+".png");p.PhotoDeleteCancelButton.onClick.Invoke();p.PhotoAlbumBackButton.onClick.Invoke();
   }
   RestoreRaster();
  }
  static void Buttons(Button[] buttons,string page)
  {
   foreach(var button in buttons){var rect=Project((RectTransform)button.transform);Require(rect.width>=47.99f&&Mathf.Abs(rect.height-49f)<.75f&&Inside(rect,safe),"Actual "+page+" control width below48, height outside49±.75 raster pixels, or clipped: "+button.name+" "+rect);if(button.IsInteractable()){var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=rect.center},hits);Require(hits.Any(hit=>hit.gameObject&&hit.gameObject.transform.IsChildOf(button.transform)),"Actual center raycast misses "+button.name);}foreach(var other in buttons)if(other!=button)Require(Area(Intersect(rect,Project((RectTransform)other.transform)))<.001f,"Photo controls overlap: "+button.name+"/"+other.name);}
   Check(true,"Actual "+page+" controls meet48px width/exact49px height, safearea and center raycast gates");
  }
  static void Glyph(Text text)
  {
   var mesh=text.canvasRenderer.GetMesh();int chars=text.text.Count(x=>!char.IsWhiteSpace(x));Require(text.enabled&&text.gameObject.activeInHierarchy&&!text.canvasRenderer.cull&&mesh&&chars>0&&mesh.vertexCount>=chars*4,"Photo status has no complete current glyph mesh: "+text.name);
   rasterCamera.Render();var shown=ReadRaster();Color32[] hidden;try{text.enabled=false;Canvas.ForceUpdateCanvases();rasterCamera.Render();hidden=ReadRaster();}finally{text.enabled=true;Canvas.ForceUpdateCanvases();rasterCamera.Render();}
   Rect rect=Intersect(Project(text.rectTransform),safe);int changed=0;for(int y=Mathf.CeilToInt(rect.yMin);y<Mathf.FloorToInt(rect.yMax);y++)for(int x=Mathf.CeilToInt(rect.xMin);x<Mathf.FloorToInt(rect.xMax);x++){int index=y*rasterTarget.width+x;if(Math.Max(Math.Abs(shown[index].r-hidden[index].r),Math.Max(Math.Abs(shown[index].g-hidden[index].g),Math.Abs(shown[index].b-hidden[index].b)))>20)changed++;}Check(changed>chars*2,"Photo status contributes real visible display raster ink: "+text.name);
  }
  static Color32[] ReadRaster(){var active=RenderTexture.active;try{RenderTexture.active=rasterTarget;rasterPixels.ReadPixels(new Rect(0,0,rasterTarget.width,rasterTarget.height),0,0);rasterPixels.Apply();return rasterPixels.GetPixels32();}finally{RenderTexture.active=active;}}
  static void SaveRaster(string name){ReadRaster();File.WriteAllBytes(Path.Combine(Output,name),rasterPixels.EncodeToPNG());images.Add(name);}
  static Rect Project(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);var p=corners.Select(rasterCamera.WorldToViewportPoint).ToArray();return Rect.MinMaxRect(p.Min(x=>x.x)*rasterTarget.width,p.Min(x=>x.y)*rasterTarget.height,p.Max(x=>x.x)*rasterTarget.width,p.Max(x=>x.y)*rasterTarget.height);}
  static Rect Intersect(Rect a,Rect b){float x=Mathf.Max(a.xMin,b.xMin),y=Mathf.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Mathf.Max(x,Mathf.Min(a.xMax,b.xMax)),Mathf.Max(y,Mathf.Min(a.yMax,b.yMax)));}
  static float Area(Rect rect)=>rect.width*rect.height;
  static bool Inside(Rect value,Rect bounds)=>value.xMin>=bounds.xMin-.5f&&value.xMax<=bounds.xMax+.5f&&value.yMin>=bounds.yMin-.5f&&value.yMax<=bounds.yMax+.5f;
  static void RestoreRaster(){if(!rasterCanvas)return;rasterCanvas.renderMode=oldMode;rasterCanvas.worldCamera=oldOwner;rasterCanvas.planeDistance=oldPlane;rasterCamera.targetTexture=oldTarget;rasterCamera.aspect=oldAspect;scaler.matchWidthOrHeight=oldMatch;game.safeArea.anchorMin=oldMin;game.safeArea.anchorMax=oldMax;game.safeArea.offsetMin=oldOffsetMin;game.safeArea.offsetMax=oldOffsetMax;if(rasterTarget){rasterTarget.Release();Object.DestroyImmediate(rasterTarget);}if(rasterPixels)Object.DestroyImmediate(rasterPixels);rasterCanvas=null;rasterTarget=null;rasterPixels=null;}
 }
}



