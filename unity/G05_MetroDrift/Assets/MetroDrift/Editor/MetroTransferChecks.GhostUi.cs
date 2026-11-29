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
 public static partial class MetroTransferChecks
 {
  static Canvas uiCanvas;static CanvasScaler uiScaler;static Camera uiCamera,uiOldOwner;static RenderTexture uiTarget,uiOldTarget;static Texture2D uiPixels;static RenderMode uiOldMode;static float uiOldPlane,uiOldAspect,uiOldMatch;static Vector2 uiMin,uiMax,uiOffsetMin,uiOffsetMax;static Rect uiSafe;
  static void UiBegin(){uiCanvas=game.safeArea.GetComponentInParent<Canvas>();uiScaler=uiCanvas.GetComponent<CanvasScaler>();uiCamera=game.presentation.followCamera;uiOldMode=uiCanvas.renderMode;uiOldOwner=uiCanvas.worldCamera;uiOldPlane=uiCanvas.planeDistance;uiOldTarget=uiCamera.targetTexture;uiOldAspect=uiCamera.aspect;uiOldMatch=uiScaler.matchWidthOrHeight;uiMin=game.safeArea.anchorMin;uiMax=game.safeArea.anchorMax;uiOffsetMin=game.safeArea.offsetMin;uiOffsetMax=game.safeArea.offsetMax;uiCanvas.renderMode=RenderMode.ScreenSpaceCamera;uiCanvas.worldCamera=uiCamera;uiCanvas.planeDistance=.5f;}
  static void UiReference(int width,int height,int top,int bottom){if(uiTarget){uiCamera.targetTexture=null;uiTarget.Release();Object.DestroyImmediate(uiTarget);Object.DestroyImmediate(uiPixels);}uiTarget=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var descriptor=uiTarget.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);uiTarget.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));uiTarget.Create();uiPixels=new Texture2D(width,height,TextureFormat.RGB24,false);uiCamera.targetTexture=uiTarget;uiCamera.aspect=width/(float)height;uiScaler.matchWidthOrHeight=width/(float)height>.52f?1:0;game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;uiSafe=new Rect(0,bottom,width,height-top-bottom);Canvas.ForceUpdateCanvases();foreach(var text in uiCanvas.GetComponentsInChildren<Text>(true))if(text.font){text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);text.SetAllDirty();}}
  static IEnumerable GhostUiCases()
  {
   UiBegin();var p=game.Product;
   foreach(var reference in new[]{new[]{320,568,24,24},new[]{320,568,44,44},new[]{390,844,24,30},new[]{568,320,24,24}})
   {
    UiReference(reference[0],reference[1],reference[2],reference[3]);foreach(var frame in Frames())yield return frame;var reached=new HashSet<int>();
    for(int index=0;index<14;index++)
    {
     float total=UiProject(p.GhostContent).height,viewport=UiProject(p.GhostViewport).height,travel=Math.Max(0,total-viewport);p.GhostScroll.verticalNormalizedPosition=travel>.001f?1-Mathf.Clamp(index*57,0,travel)/travel:1;foreach(var frame in Frames())yield return frame;Canvas.ForceUpdateCanvases();uiCamera.Render();
     var button=p.GhostRaceButtons[index];Rect row=UiProject((RectTransform)button.transform),clip=UiProject(p.GhostViewport);Require(row.width>=48&&Mathf.Abs(row.height-49)<.75f&&UiInside(row,clip)&&UiInside(row,uiSafe),"Actual archive row"+index+" is not reachable as49px safe-area target: "+row+" viewport="+clip);reached.Add(index);
     var label=button.GetComponentInChildren<Text>();Require(!string.IsNullOrEmpty(label.text)&&(index!=13||label.text.Contains("ÖNCEKİ ROTA")),"Archive14th row lost previous-route identity");UiGlyph(label);
     if(button.IsInteractable()){var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=row.center},hits);Require(hits.Any(hit=>hit.gameObject&&hit.gameObject.transform.IsChildOf(button.transform)),"Reachable archive row cannot receive its real center raycast: "+index);}
     if(index==0||index==13)UiSave("e3-ghost-"+reference[0]+"x"+reference[1]+"-safe"+(reference[1]-reference[2]-reference[3])+"-row"+index+".png");
    }
    Rect back=UiProject((RectTransform)p.GhostBackButton.transform),status=UiProject(p.GhostStatus.rectTransform),list=UiProject(p.GhostViewport);Require(reached.Count==14&&Mathf.Abs(back.height-49)<.75f&&UiInside(back,uiSafe)&&UiInside(status,uiSafe)&&UiInside(list,uiSafe)&&UiArea(UiIntersection(status,list))<.001f&&UiArea(UiIntersection(back,list))<.001f,"Archive list/status/back layout escaped safearea or overlapped");UiGlyph(p.GhostStatus);Check(true,"All14 real current/Career/previous-route rows reached by publicScrollRect with49px/raycast/glyph raster gates at "+reference[0]+"x"+reference[1]+" safe"+(reference[1]-reference[2]-reference[3]));
   }
   UiRestore();
  }
  static Rect UiProject(RectTransform transform){var corners=new Vector3[4];transform.GetWorldCorners(corners);var points=corners.Select(uiCamera.WorldToViewportPoint).ToArray();return Rect.MinMaxRect(points.Min(p=>p.x)*uiTarget.width,points.Min(p=>p.y)*uiTarget.height,points.Max(p=>p.x)*uiTarget.width,points.Max(p=>p.y)*uiTarget.height);}
  static bool UiInside(Rect value,Rect bounds)=>value.xMin>=bounds.xMin-.5f&&value.xMax<=bounds.xMax+.5f&&value.yMin>=bounds.yMin-.5f&&value.yMax<=bounds.yMax+.5f;
  static Rect UiIntersection(Rect a,Rect b){float x=Math.Max(a.xMin,b.xMin),y=Math.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Math.Max(x,Math.Min(a.xMax,b.xMax)),Math.Max(y,Math.Min(a.yMax,b.yMax)));}
  static float UiArea(Rect value)=>value.width*value.height;
  static Color32[] UiRead(){var active=RenderTexture.active;try{RenderTexture.active=uiTarget;uiPixels.ReadPixels(new Rect(0,0,uiTarget.width,uiTarget.height),0,0);uiPixels.Apply();return uiPixels.GetPixels32();}finally{RenderTexture.active=active;}}
  static void UiSave(string name){UiRead();File.WriteAllBytes(Path.Combine(Output,name),uiPixels.EncodeToPNG());images.Add(name);}
  static void UiGlyph(Text label)
  {
   var mesh=label.canvasRenderer.GetMesh();int chars=label.text.Count(c=>!char.IsWhiteSpace(c));Require(label.enabled&&label.gameObject.activeInHierarchy&&!label.canvasRenderer.cull&&mesh&&mesh.vertexCount>=chars*4&&chars>0,"Actual archive text is hidden/culled/truncated glyph geometry: "+label.name);uiCamera.Render();var shown=UiRead();Color32[] hidden;try{label.enabled=false;Canvas.ForceUpdateCanvases();uiCamera.Render();hidden=UiRead();}finally{label.enabled=true;Canvas.ForceUpdateCanvases();uiCamera.Render();}Rect clip=UiIntersection(UiProject(label.rectTransform),uiSafe);int changed=0;for(int y=Mathf.CeilToInt(clip.yMin);y<Mathf.FloorToInt(clip.yMax);y++)for(int x=Mathf.CeilToInt(clip.xMin);x<Mathf.FloorToInt(clip.xMax);x++){int i=y*uiTarget.width+x;if(Math.Max(Math.Abs(shown[i].r-hidden[i].r),Math.Max(Math.Abs(shown[i].g-hidden[i].g),Math.Abs(shown[i].b-hidden[i].b)))>20)changed++;}Require(changed>chars*2,"Actual archive text contributes no visible raster ink: "+label.name);
  }
  static void UiRestore(){if(!uiCanvas)return;uiCanvas.renderMode=uiOldMode;uiCanvas.worldCamera=uiOldOwner;uiCanvas.planeDistance=uiOldPlane;uiCamera.targetTexture=uiOldTarget;uiCamera.aspect=uiOldAspect;uiScaler.matchWidthOrHeight=uiOldMatch;game.safeArea.anchorMin=uiMin;game.safeArea.anchorMax=uiMax;game.safeArea.offsetMin=uiOffsetMin;game.safeArea.offsetMax=uiOffsetMax;if(uiTarget){uiTarget.Release();Object.DestroyImmediate(uiTarget);}if(uiPixels)Object.DestroyImmediate(uiPixels);uiCanvas=null;uiTarget=null;uiPixels=null;}
 }
}

