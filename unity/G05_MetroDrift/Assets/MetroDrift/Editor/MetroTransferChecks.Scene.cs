using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static string photoRoot;
  static void SceneStart(int speed,RouteItem[] items,float[] powers=null){game.Product.ClosePhotoMode();game.EndProductRun();game.route=Route(speed);game.StartProductRun(Definition(items,powers));Require(game.Run.Phase==RunPhase.Running,"Public product fixture did not start real run");game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
  static void SceneStep(int hz){game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();Require(game.Run.Phase==RunPhase.Running,"Actual scene transfer ended unexpectedly: "+game.Run.Reason);Require(game.presentation.MaxFootError()<.01f,"Actual source13-bone IK foot target error exceeds0.01m");}
  static void SceneUntil(int hz,Func<bool> condition){int guard=hz*25;while(!condition()&&guard-->0)SceneStep(hz);Require(guard>0&&condition(),"Actual scene public input path failed to reach requested physical stage");}
  static void SceneApproach(int hz,int side){game.Move(side);SceneUntil(hz,()=>game.Run.Distance>=21);game.Jump();SceneUntil(hz,()=>game.Run.WallRiding);SceneUntil(hz,()=>game.Run.Distance>=36);}
  static void SceneLaunch(int side){float x=game.Run.X;int target=game.Run.Target;game.Jump();Require(game.Run.TransferAirborne&&game.Run.X==x&&game.Run.Target==target,"Real scene Jump failed to arm or auto-steered without input");game.Move(-side);Require(game.Run.Target==0,"Real scene inward Move rejected");game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
  static Dictionary<Transform,Vector3> FootAnchors(){var view=game.presentation;var feet=view.body.GetComponentsInChildren<Transform>(true).Where(x=>x.name=="FootL"||x.name=="FootR").ToArray();Require(feet.Length==2,"Real13-bone source has no two actual foot bones");return feet.ToDictionary(x=>x,x=>view.board.InverseTransformPoint(x.position));}
  static void Planted(Dictionary<Transform,Vector3> feet,string label){var view=game.presentation;Require(view.MaxFootError()<.01f,"IK target error at "+label);foreach(var foot in feet)Require(Vector3.Distance(foot.Key.position,view.board.TransformPoint(foot.Value))<.02f,"Actual foot escaped its physical wall-contact deck anchor at "+label);}
  static IEnumerable SceneMatrix()
  {
   foreach(int speed in new[]{12,15,18})foreach(int hz in new[]{30,60,120})foreach(int side in new[]{-1,1})
   {
    SceneStart(speed,Pair(side));var events=new List<MetroRunEvent>();game.Run.EventRaised+=events.Add;SceneApproach(hz,side);var anchors=FootAnchors();foreach(var frame in Frames())yield return frame;
    string prefix=hz==60&&speed==15?"e3-real-side"+side:null;CapturePose(prefix==null?null:prefix+"-wall.png");float launchZ=game.Run.Distance,launchTime=game.Run.Time;SceneLaunch(side);SceneUntil(hz,()=>game.Run.TransferProgress>=.45f);Require(game.Run.TransferAirborne,"Real transfer missed actual air phase before preview sample");foreach(var frame in Frames())yield return frame;
    Planted(anchors,"real transfer airborne");Require(game.presentation.TransferPoseEnvelope>.7f,"Actual rider/deck does not show transfer weight-shift envelope");CapturePose(prefix==null?null:prefix+"-gap.png");
    Require(game.Product.CareerObjectiveLabel.text.Contains("TRANSFER")&&game.Product.CareerObjectiveLabel.text.Contains("RAYA"),"Real single context HUD omitted transfer airborne cue");
    SceneUntil(hz,()=>game.Run.TransferRailAttached);float catchZ=game.Run.Distance,flightTime=game.Run.Time-launchTime;foreach(var frame in Frames())yield return frame;Planted(anchors,"linked rail catch");Require(game.Run.TransferBonusScore==0&&game.Run.GrindBonusScore==0&&game.Run.WallRideBonusScore==0,"Actual scene paid before clean floor");CapturePose(prefix==null?null:prefix+"-catch.png");
    SceneUntil(hz,()=>game.Run.CleanTransfers==1);foreach(var frame in Frames())yield return frame;CapturePose(prefix==null?null:prefix+"-floor.png");
    traces.Add(new Trace{scenario="actual Play scene",hz=hz,lane=side,speed=speed,launchZ=launchZ,catchZ=catchZ,floorZ=game.Run.Distance,flightSeconds=flightTime,starts=game.Run.TransferStarts,catches=game.Run.TransferCatches,clean=game.Run.CleanTransfers,bonus=game.Run.TransferBonusScore});Check(game.Run.TransferBonusScore==60&&game.Run.CleanTransfers==1&&game.Run.TransferStarts==1&&game.Run.TransferCatches==1&&game.Run.GrindBonusScore==0&&game.Run.WallRideBonusScore==0&&events.Count(x=>x.Kind==MetroRunEventKind.TransferLanded)==1&&events.Count(x=>x.Kind==MetroRunEventKind.PulseChanged)==1,"Actual Play scene publicJump/Move, real13-bone/deck/frame, single60+Pulse at "+hz+"Hz side"+side+" speed"+speed);
    Require(game.Highlights.MarkerCount>0&&Enumerable.Range(0,game.Highlights.MarkerCount).Count(i=>game.Highlights.RecentMarker(i).Action==MetroPulseAction.TransferLanding)==1,"Actual transfer did not create exactly one transfer highlight marker");
   }
  }
  static void CapturePose(string name)
  {
   var view=game.presentation;var camera=view.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();var oldTarget=camera.targetTexture;float oldAspect=camera.aspect,plane=canvas.planeDistance;var mode=canvas.renderMode;var owner=canvas.worldCamera;var active=RenderTexture.active;
   var target=new RenderTexture(430,860,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var descriptor=target.descriptor;descriptor.msaaSamples=Math.Max(1,QualitySettings.antiAliasing);target.antiAliasing=Math.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));target.Create();var pixels=new Texture2D(430,860,TextureFormat.RGB24,false);
   try
   {
    camera.targetTexture=target;camera.aspect=.5f;view.Sync(game.Run);game.SyncGhostAfterPresentation();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,430,860),0,0);pixels.Apply();
    if(name!=null){File.WriteAllBytes(Path.Combine(Output,name),pixels.EncodeToPNG());images.Add(name);}
    int indexed=0;
    foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
    {
     if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;Mesh mesh;Vector3[] vertices;
     if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;vertices=MetroChecks.SkinnedWorldVertices(skin).ToArray();}
     else{var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;mesh=filter.sharedMesh;vertices=mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();}
     foreach(int index in mesh.triangles.Distinct()){var point=camera.WorldToViewportPoint(vertices[index]);indexed++;Require(point.z>camera.nearClipPlane+.001f&&point.z<camera.farClipPlane-.001f&&point.x>.002f&&point.x<.998f&&point.y>.002f&&point.y<.998f,"Actual indexed live body/deck geometry clipped by physical portrait frame: "+renderer.name+" "+point+" "+name);}
    }
    Require(indexed>1000,"No actual live source body/deck vertices were measured");
    var colors=pixels.GetPixels32();int min=255,max=0;for(int i=0;i<colors.Length;i+=97){min=Math.Min(min,colors[i].r);max=Math.Max(max,colors[i].r);}Require(max-min>50,"Real neon transfer Play raster is blank/black");
    var cues=view.TransferCues;Require(cues&&cues.CreatedRendererCount==12&&cues.CueRoot.GetComponentsInChildren<Collider>(true).Length==0&&cues.CueRoot.GetComponentsInChildren<LineRenderer>(true).Length==12,"Transfer guidance leaked collider or renderer pool count");
   }
   catch{if(name==null){string failed="e3-failed-live-frame.png";File.WriteAllBytes(Path.Combine(Output,failed),pixels.EncodeToPNG());images.Add(failed);}throw;}
   finally{camera.targetTexture=oldTarget;camera.aspect=oldAspect;canvas.renderMode=mode;canvas.worldCamera=owner;canvas.planeDistance=plane;RenderTexture.active=active;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);view.Sync(game.Run);game.SyncGhostAfterPresentation();}
  }
 }
}

