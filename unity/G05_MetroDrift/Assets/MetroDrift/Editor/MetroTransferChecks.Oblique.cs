using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  [Serializable] sealed class Clearance{public int side;public float canonicalGap,visibleBoardBottom,visibleRailTop,worldGap,maxFootError;public string png;}
  [Serializable] sealed class Clearances{public Clearance[] actual;}
  static IEnumerable ObliquePhotos()
  {
   var proof=new List<Clearance>();photoRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));Require(game.Product.PhotoMode.UseTestDirectory(photoRoot),"Oblique capture must use guarded Photo-QA directory");
   foreach(int side in new[]{-1,1})
   {
    SceneStart(15,Pair(side));SceneApproach(60,side);var anchors=FootAnchors();SceneLaunch(side);SceneUntil(60,()=>game.Run.TransferProgress>=.45f);game.Pause();foreach(var frame in Frames())yield return frame;string frozen=FrozenScene();Vector3 bodyPosition=game.presentation.body.localPosition,boardPosition=game.presentation.board.localPosition;Quaternion bodyRotation=game.presentation.body.localRotation,boardRotation=game.presentation.board.localRotation;
    game.Product.PhotoEntryButton.onClick.Invoke();Require(game.Product.PhotoMode.IsOpen,"Oblique actual photo entry rejected");game.Product.OrbitPhoto(side*65,10);foreach(var frame in Frames())yield return frame;game.Product.PhotoMode.ApplyCameraNow();PhotoFrustum();Planted(anchors,"oblique actual transfer photo");
    var railRoot=game.presentation.transform.Find("Pooled route views").GetComponentsInChildren<Transform>(false).FirstOrDefault(t=>t.name=="Pooled Grind rail template");Require(railRoot,"Actual physical linked rail view missing");var rails=railRoot.GetComponentsInChildren<MeshRenderer>(false).Where(r=>r.name=="Rail surface"||r.name=="Rail guidance").ToArray();Require(rails.Length==2,"Actual rail surface/guidance geometry missing");float railTop=rails.Max(r=>r.bounds.max.y);float boardBottom=game.presentation.board.GetComponentsInChildren<MeshRenderer>(false).Min(r=>r.bounds.min.y);float canonical=game.Run.Y-game.Run.Items.First(x=>x.kind==ItemKind.GrindRail&&x.transferPairId==1900).height;
    Require(canonical>.8f&&boardBottom>railTop+.15f,"Actual deck is not visibly separated above rendered target rail in real transfer gap");
    float wait=Time.unscaledTime;while(Time.unscaledTime-wait<.30f){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();yield return null;}int count=game.Product.PhotoMode.Store.List().Length;game.Product.PhotoSaveButton.onClick.Invoke();string path=game.Product.PhotoMode.LastSavedPath;Require(game.Product.PhotoMode.Store.List().Length==count+1&&path.StartsWith(Path.Combine(photoRoot,"MetroPhotos")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Oblique photo did not save exactlyone PNG in QA directory");string name=side<0?"e3-gap-oblique-left.png":"e3-gap-oblique-right.png";var pixels=new Texture2D(2,2,TextureFormat.RGBA32,false);try{Require(ImageConversion.LoadImage(pixels,File.ReadAllBytes(path))&&pixels.width==720&&pixels.height==1280,"Oblique actual photo cannot decode720x1280");File.Copy(path,Path.Combine(Output,name),true);images.Add(name);}finally{Object.DestroyImmediate(pixels);}
    Check(FrozenScene()==frozen&&Vector3.Distance(bodyPosition,game.presentation.body.localPosition)<.0001f&&Vector3.Distance(boardPosition,game.presentation.board.localPosition)<.0001f&&Quaternion.Angle(bodyRotation,game.presentation.body.localRotation)<.01f&&Quaternion.Angle(boardRotation,game.presentation.board.localRotation)<.01f,"Actual free-side oblique PNG shows real separated deck/rail with frozen transfer/body/deck/profile/ghost at side"+side);
    proof.Add(new Clearance{side=side,canonicalGap=canonical,visibleBoardBottom=boardBottom,visibleRailTop=railTop,worldGap=boardBottom-railTop,maxFootError=game.presentation.MaxFootError(),png=name});game.Product.PhotoBackButton.onClick.Invoke();Require(game.Run.Phase==RunPhase.Paused&&FrozenScene()==frozen,"Oblique close changed accepted paused transfer");
   }
   File.WriteAllText(Path.Combine(Output,"e3-oblique-clearance.json"),JsonUtility.ToJson(new Clearances{actual=proof.ToArray()},true));
  }
  static void PhotoFrustum()
  {
   var view=game.presentation;var camera=view.followCamera;var projection=Matrix4x4.Perspective(camera.fieldOfView,720f/1280,camera.nearClipPlane,camera.farClipPlane)*camera.worldToCameraMatrix;int indexed=0;
   foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
   {
    if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;Mesh mesh;Vector3[] vertices;
    if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;vertices=MetroChecks.SkinnedWorldVertices(skin).ToArray();}else{var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;mesh=filter.sharedMesh;vertices=mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();}
    foreach(int index in mesh.triangles.Distinct()){Vector3 point=vertices[index];Vector4 clip=projection*new Vector4(point.x,point.y,point.z,1);float x=(clip.x/clip.w+1)*.5f,y=(clip.y/clip.w+1)*.5f,depth=Vector3.Dot(point-camera.transform.position,camera.transform.forward);Require(clip.w>0&&depth>camera.nearClipPlane+.001f&&depth<camera.farClipPlane-.001f&&x>.002f&&x<.998f&&y>.002f&&y<.998f,"Actual indexed rider/deck clips exported oblique photo frustum: "+renderer.name+" "+x+","+y);indexed++;}
   }
   Require(indexed>1000,"Oblique export framing measured no real live geometry");
  }
 }
}
