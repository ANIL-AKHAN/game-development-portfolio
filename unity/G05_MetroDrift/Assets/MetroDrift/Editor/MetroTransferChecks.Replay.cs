using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static partial class MetroTransferChecks
 {
  static IEnumerable ReplayScene()
  {
   SceneStart(18,Pair(1));SceneApproach(60,1);SceneLaunch(1);SceneUntil(60,()=>game.Run.TransferProgress>=.45f);float airTime=game.Run.Time;SceneUntil(60,()=>game.Run.CleanTransfers==1);float floorTime=game.Run.Time;SceneUntil(60,()=>game.Run.Time>=floorTime+3.2f);game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();foreach(var frame in Frames())yield return frame;
   Require(game.Highlights.Available&&game.Highlights.BestAction==MetroPulseAction.TransferLanding&&game.Product.ResultHighlightButton.IsInteractable(),"Actual transfer highlight not finalized/available from real recording");string frozen=FrozenScene();var liveBoard=game.presentation.board.localToWorldMatrix;game.Product.ResultHighlightButton.onClick.Invoke();foreach(var frame in Frames())yield return frame;
   var replay=game.Product.HighlightView;Require(replay.Playing&&replay.Bones.Length==13&&game.Product.HighlightTitle.text.Contains("TRANSFER"),"Real result replay button omitted transfer identity or13-bone pose");
   int best=Enumerable.Range(0,game.Highlights.ClipCount).OrderBy(i=>Math.Abs(game.Highlights.ClipSample(i).Time-airTime)).First();var sample=game.Highlights.ClipSample(best);Require(Math.Abs(sample.Time-airTime)<.12f,"Actual6second highlight clip excludes real linked air pose");replay.ApplySample(sample.Time);replay.RenderNow();
   Require(Vector3.Distance(replay.Rider.localPosition,sample.Rider.Position)<.0001f&&Quaternion.Angle(replay.Rider.localRotation,sample.Rider.Rotation)<.02f&&Vector3.Distance(replay.Body.localPosition,sample.Body.Position)<.0001f&&Quaternion.Angle(replay.Body.localRotation,sample.Body.Rotation)<.02f&&Vector3.Distance(replay.Board.localPosition,sample.Board.Position)<.0001f&&Quaternion.Angle(replay.Board.localRotation,sample.Board.Rotation)<.02f,"Private replay did not apply actual recorded rider/body/deck transforms");
   for(int i=0;i<13;i++)Require(Vector3.Distance(replay.Bones[i].localPosition,sample.Bones[i].Position)<.0001f&&Quaternion.Angle(replay.Bones[i].localRotation,sample.Bones[i].Rotation)<.02f,"Private replay synthesized/changed actual13-bone recorded pose");
   int vertices=0;foreach(var renderer in replay.Rider.GetComponentsInChildren<Renderer>(true))
   {
    if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;Mesh mesh;Vector3[] points;if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;points=MetroChecks.SkinnedWorldVertices(skin).ToArray();}else{var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;mesh=filter.sharedMesh;points=mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();}
    foreach(int index in mesh.triangles.Distinct()){var point=replay.ReplayCamera.WorldToViewportPoint(points[index]);Require(point.z>replay.ReplayCamera.nearClipPlane+.001f&&point.z<replay.ReplayCamera.farClipPlane-.001f&&point.x>.002f&&point.x<.998f&&point.y>.002f&&point.y<.998f,"Real transfer replay mesh clipped private fitted camera");vertices++;}
   }
   Require(vertices>1000,"Replay frame gate inspected no genuine character/deck geometry");
   var previous=RenderTexture.active;var picture=new Texture2D(replay.Texture.width,replay.Texture.height,TextureFormat.RGB24,false);try{RenderTexture.active=replay.Texture;picture.ReadPixels(new Rect(0,0,replay.Texture.width,replay.Texture.height),0,0);picture.Apply();var colors=picture.GetPixels32();Require(colors.Max(x=>(int)x.r)-colors.Min(x=>(int)x.r)>60,"Actual transfer replay image is blank/black");File.WriteAllBytes(Path.Combine(Output,"e3-recorded-transfer-replay.png"),picture.EncodeToPNG());images.Add("e3-recorded-transfer-replay.png");}finally{RenderTexture.active=previous;Object.DestroyImmediate(picture);}
   Check(FrozenScene()==frozen&&game.presentation.board.localToWorldMatrix==liveBoard,"Actual private transfer replay preserves live run/economy/files/ghost and cannot grant another award");game.Product.HighlightCloseButton.onClick.Invoke();Check(!replay.Playing&&game.Product.CurrentPage=="Result"&&FrozenScene()==frozen,"Actual replay close returns Result without modifying recorded transfer reward");
  }
 }
}
