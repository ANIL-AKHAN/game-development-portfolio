using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroFlowDensityChecks
 {
  static Canvas canvas;static CanvasScaler scaler;static Camera camera,oldOwner;static RenderTexture target,oldTarget;static Texture2D pixels;static RenderMode oldMode;static float oldPlane,oldAspect,oldMatch;static Vector2 oldMin,oldMax,oldOffsetMin,oldOffsetMax;static Rect safe;
  static float Density=>game.Product.MenuTouchDensity;static string Tag=>target.width+"x"+target.height+"-d"+Mathf.RoundToInt(Density);
  static void BeginRaster(){canvas=game.safeArea.GetComponentInParent<Canvas>();scaler=canvas.GetComponent<CanvasScaler>();camera=game.presentation.followCamera;oldMode=canvas.renderMode;oldOwner=canvas.worldCamera;oldPlane=canvas.planeDistance;oldTarget=camera.targetTexture;oldAspect=camera.aspect;oldMatch=scaler.matchWidthOrHeight;oldMin=game.safeArea.anchorMin;oldMax=game.safeArea.anchorMax;oldOffsetMin=game.safeArea.offsetMin;oldOffsetMax=game.safeArea.offsetMax;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
  static void Reference(int width,int height,int top,int bottom){if(target){camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);}target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var descriptor=target.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);target.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));target.Create();pixels=new Texture2D(width,height,TextureFormat.RGB24,false);camera.targetTexture=target;camera.aspect=width/(float)height;scaler.matchWidthOrHeight=width/(float)height>.52f?1:0;game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;safe=new Rect(0,bottom,width,height-top-bottom);Canvas.ForceUpdateCanvases();foreach(var text in canvas.GetComponentsInChildren<Text>(true))if(text.font){text.font.RequestCharactersInTexture(text.text,text.fontSize,text.fontStyle);text.SetAllDirty();}}
  static Rect Project(RectTransform transform){var corners=new Vector3[4];transform.GetWorldCorners(corners);var points=corners.Select(camera.WorldToViewportPoint).ToArray();return Rect.MinMaxRect(points.Min(p=>p.x)*target.width,points.Min(p=>p.y)*target.height,points.Max(p=>p.x)*target.width,points.Max(p=>p.y)*target.height);}
  static bool Inside(Rect value,Rect bounds)=>value.xMin>=bounds.xMin-.5f&&value.xMax<=bounds.xMax+.5f&&value.yMin>=bounds.yMin-.5f&&value.yMax<=bounds.yMax+.5f;
  static Rect Intersect(Rect a,Rect b){float x=Math.Max(a.xMin,b.xMin),y=Math.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Math.Max(x,Math.Min(a.xMax,b.xMax)),Math.Max(y,Math.Min(a.yMax,b.yMax)));}
  static float Area(Rect value)=>value.width*value.height;
  static Rect Clip(Transform transform){Rect bounds=safe;foreach(var mask in transform.GetComponentsInParent<RectMask2D>(true))if(mask.enabled&&mask.gameObject.activeInHierarchy)bounds=Intersect(bounds,Project(mask.rectTransform));return bounds;}
  static void Target(Button button,float fontDp=12)
  {
   Rect rect=Project((RectTransform)button.transform);Require(button.gameObject.activeInHierarchy&&rect.width/Density>=47.99f&&Math.Abs(rect.height/Density-49)<.75f&&Inside(rect,Clip(button.transform)),"Actual touch target below48dp/exact49dp or clipped: "+button.name+" pixels="+rect+" density="+Density);
   var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=rect.center},hits);Require(hits.Any(hit=>hit.gameObject&&hit.gameObject.transform.IsChildOf(button.transform)),"Actual physical raster center raycast misses "+button.name+" "+Tag);Glyph(button.GetComponentInChildren<Text>(),fontDp);
  }
  static Color32[] Read(){var active=RenderTexture.active;try{RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();return pixels.GetPixels32();}finally{RenderTexture.active=active;}}
  static void Save(string page){Canvas.ForceUpdateCanvases();camera.Render();Read();string name="e4-dp-"+Tag+"-"+page+".png";File.WriteAllBytes(Path.Combine(Output,name),pixels.EncodeToPNG());images.Add(name);}
  static void Glyph(Text label,float fontDp)
  {
   Require(label&&label.enabled&&label.gameObject.activeInHierarchy&&!label.canvasRenderer.cull&&label.rectTransform.rect.height>0,"Density text inactive/culled: "+(label?label.name:"missing"));var mesh=label.canvasRenderer.GetMesh();int chars=label.text.Count(c=>!char.IsWhiteSpace(c));Require(chars>0&&mesh&&mesh.vertexCount>=chars*4,"Density text has incomplete real glyph mesh: "+label.name+" "+label.text);
   float physicalScale=Project(label.rectTransform).height/label.rectTransform.rect.height;Require(label.fontSize*physicalScale/Density>=fontDp-.15f,"Actual font raster scale below promised logical dp: "+label.name+" actual="+(label.fontSize*physicalScale/Density)+" expected="+fontDp);
   camera.Render();var shown=Read();Color32[] hidden;try{label.enabled=false;Canvas.ForceUpdateCanvases();camera.Render();hidden=Read();}finally{label.enabled=true;Canvas.ForceUpdateCanvases();camera.Render();}Rect clip=Intersect(Project(label.rectTransform),Clip(label.transform));int changed=0;for(int y=Mathf.Max(0,Mathf.CeilToInt(clip.yMin));y<Mathf.Min(target.height,Mathf.FloorToInt(clip.yMax));y++)for(int x=Mathf.Max(0,Mathf.CeilToInt(clip.xMin));x<Mathf.Min(target.width,Mathf.FloorToInt(clip.xMax));x++){int i=y*target.width+x;if(Math.Max(Math.Abs(shown[i].r-hidden[i].r),Math.Max(Math.Abs(shown[i].g-hidden[i].g),Math.Abs(shown[i].b-hidden[i].b)))>20)changed++;}Require(changed>chars*2*Density*Density,"Logical font contributes no adequately scaled visible raster ink: "+label.name);
  }
  static void RestoreRaster(){if(!canvas)return;canvas.renderMode=oldMode;canvas.worldCamera=oldOwner;canvas.planeDistance=oldPlane;camera.targetTexture=oldTarget;camera.aspect=oldAspect;scaler.matchWidthOrHeight=oldMatch;game.safeArea.anchorMin=oldMin;game.safeArea.anchorMax=oldMax;game.safeArea.offsetMin=oldOffsetMin;game.safeArea.offsetMax=oldOffsetMax;if(target){target.Release();Object.DestroyImmediate(target);}if(pixels)Object.DestroyImmediate(pixels);canvas=null;target=null;pixels=null;}
 }
}
