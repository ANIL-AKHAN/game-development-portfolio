using System;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroPhotoChecks
 {
  // Independent reference: retain the transparent product root and every gameplay
  // HUD object; suppress only the explicitly excluded camera controls.
  static Color32[] WorldReference()
  {
   var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();var target=new RenderTexture(720,1280,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   var descriptor=target.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);target.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));target.Create();var image=new Texture2D(720,1280,TextureFormat.RGB24,false);
   var active=RenderTexture.active;var previous=camera.targetTexture;float aspect=camera.aspect,plane=canvas.planeDistance;bool srgb=GL.sRGBWrite,msaa=camera.allowMSAA;var renderMode=canvas.renderMode;var owner=canvas.worldCamera;bool controls=game.Product.PhotoScreen.activeSelf;
   try{var hud=typeof(MetroProductSession).GetMethod("SetGameplayHud",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);Require(hud!=null,"Independent export HUD fixture cannot find gameplay HUD setter");hud.Invoke(game.Product,new object[]{game.Product.PhotoMode.HudVisible});game.Product.PhotoScreen.SetActive(false);camera.targetTexture=target;camera.aspect=720f/1280;camera.allowMSAA=true;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,720,1280),0,0);image.Apply();return image.GetPixels32();}
   finally{typeof(MetroProductSession).GetMethod("SetGameplayHud",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game.Product,new object[]{false});game.Product.PhotoScreen.SetActive(controls);camera.targetTexture=previous;camera.aspect=aspect;camera.allowMSAA=msaa;canvas.renderMode=renderMode;canvas.worldCamera=owner;canvas.planeDistance=plane;RenderTexture.active=active;GL.sRGBWrite=srgb;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}
  }
 }
}

