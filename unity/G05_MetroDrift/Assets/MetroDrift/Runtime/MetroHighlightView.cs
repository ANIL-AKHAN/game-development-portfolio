using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Private render stage. UI owns Result -> Replay -> Result, not RunPhase/rules.
    public sealed class MetroHighlightView : MonoBehaviour
    {
        public const int TextureWidth=512,TextureHeight=768;
        public int ReplayLayer=30;
        public bool Playing {get;private set;}
        public RenderTexture Texture=>texture;
        public float PlaybackTime {get;private set;}
        public Transform Rider=>rider;
        public Transform Body=>body;
        public Transform Board=>board;
        public Transform[] Bones=>bones;
        public Camera ReplayCamera=>replayCamera;
        public event Action Closed;
        MetroRunHighlights recording;
        GameObject stage;
        Camera replayCamera;
        RenderTexture texture;
        Mesh floorMesh;Material floorMaterial;
        Transform rider,body,board;
        Transform[] bones;
        int frameIndex;
        Vector3 focus;
        sealed class ReplayGeometry
        {
            public Renderer Renderer;
            public Transform Transform;
            public Vector3[] Vertices;
            public BoneWeight[] Weights;
            public Matrix4x4[] Bindposes, Matrices;
            public Transform[] Bones;
        }
        ReplayGeometry[] fittedGeometry=Array.Empty<ReplayGeometry>();
        static readonly Vector3 StageOrigin=new Vector3(1000,0,0);
        static readonly Vector3 CameraOrbit=new Vector3(3.7f,1.6f,-6.2f).normalized;

        public bool Build(MetroPresentation source)
        {
            if(!source||!source.rider||!source.body||!source.board||ReplayLayer<0||ReplayLayer>31)return false;
            var skin=MetroGhostController.FindSkin(source);if(!skin||skin.bones.Length!=MetroRunHighlights.BoneCount)return false;
            DisposeStage();
            stage=new GameObject("Private highlight render stage");stage.transform.position=StageOrigin;stage.SetActive(false);
            rider=MetroRiderClone.BuildClone(source.rider,stage.transform,out var map,ReplayLayer);body=map[source.body];board=map[source.board];
            if(source.shield&&map.TryGetValue(source.shield,out var shield))shield.gameObject.SetActive(false);
            BuildFloor();
            if(source.followCamera)source.followCamera.cullingMask&=~(1<<ReplayLayer);
            bones=new Transform[skin.bones.Length];
            for(int i=0;i<bones.Length;i++)
            {if(!map.TryGetValue(skin.bones[i],out bones[i])){DisposeStage();return false;}}
            CacheReplayGeometry();
            var cameraObject=new GameObject("Private highlight camera");cameraObject.transform.SetParent(stage.transform,false);
            replayCamera=cameraObject.AddComponent<Camera>();replayCamera.cullingMask=1<<ReplayLayer;
            replayCamera.clearFlags=CameraClearFlags.SolidColor;replayCamera.backgroundColor=new Color(.025f,.017f,.06f);
            replayCamera.fieldOfView=43;replayCamera.nearClipPlane=.05f;replayCamera.farClipPlane=35;
            replayCamera.aspect=TextureWidth/(float)TextureHeight;
            replayCamera.allowHDR=false;replayCamera.allowMSAA=false;
            texture=new RenderTexture(TextureWidth,TextureHeight,24,RenderTextureFormat.ARGB32){name="Metro local movement replay"};
            texture.Create();replayCamera.targetTexture=texture;
            // Local lights only affect this layer; no AudioListener, AudioSource or gameplay scripts.
            AddLight("Replay key",new Vector3(0,4,-3),new Color(.78f,.86f,1),1.4f,14);
            AddLight("Replay magenta rim",new Vector3(3,2,1),new Color(.85f,.12f,.6f),.8f,10);
            return true;
        }
        void AddLight(string name,Vector3 position,Color color,float intensity,float range)
        {
            var go=new GameObject(name);go.transform.SetParent(stage.transform,false);go.transform.localPosition=position;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.cullingMask=1<<ReplayLayer;light.shadows=LightShadows.None;
        }
        void BuildFloor()
        {
            floorMesh=new Mesh{name="Replay ground reference"};
            floorMesh.vertices=new[]{new Vector3(-5,-.02f,-5),new Vector3(-5,-.02f,5),new Vector3(5,-.02f,5),new Vector3(5,-.02f,-5)};
            floorMesh.triangles=new[]{0,1,2,0,2,3};floorMesh.RecalculateNormals();floorMesh.RecalculateBounds();
            floorMaterial=new Material(Shader.Find("Standard")){name="Replay dark platform",color=new Color(.045f,.035f,.075f)};floorMaterial.SetFloat("_Glossiness",.18f);
            var go=new GameObject("Replay ground reference"){layer=ReplayLayer};go.transform.SetParent(stage.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=floorMesh;go.AddComponent<MeshRenderer>().sharedMaterial=floorMaterial;
        }
        public bool Play(MetroRunHighlights clip)
        {
            if(!stage||clip==null||!clip.Available)return false;
            recording=clip;PlaybackTime=clip.StartTime;frameIndex=0;Playing=true;
            stage.SetActive(true);ApplySample(PlaybackTime);return true;
        }
        public void Tick(float unscaledDelta)
        {
            if(!Playing||recording==null)return;
            float nextTime=Mathf.Min(recording.EndTime,PlaybackTime+Mathf.Clamp(unscaledDelta,0,.1f));
            if(nextTime==PlaybackTime)return;
            ApplySample(nextTime);
            // Hold the last real pose until the explicit back/close action.
        }
        public void ApplySample(float time)
        {
            if(recording==null||recording.ClipCount==0)return;
            time=Mathf.Clamp(time,recording.StartTime,recording.EndTime);PlaybackTime=time;
            while(frameIndex>0&&recording.ClipSample(frameIndex).Time>time)frameIndex--;
            while(frameIndex+1<recording.ClipCount&&recording.ClipSample(frameIndex+1).Time<=time)frameIndex++;
            var a=recording.ClipSample(frameIndex);var b=recording.ClipSample(Math.Min(frameIndex+1,recording.ClipCount-1));
            float t=b.Time>a.Time?Mathf.Clamp01((time-a.Time)/(b.Time-a.Time)):0;
            MetroGhostTransform.Lerp(a.Rider,b.Rider,t).Apply(rider);
            MetroGhostTransform.Lerp(a.Body,b.Body,t).Apply(body);
            MetroGhostTransform.Lerp(a.Board,b.Board,t).Apply(board);
            for(int i=0;i<bones.Length;i++)MetroGhostTransform.Lerp(a.Bones[i],b.Bones[i],t).Apply(bones[i]);
            FitReplayCamera();
        }
        void CacheReplayGeometry()
        {
            // Cache renderers/filters once; the floor is outside Rider and never
            // participates in framing. Shared geometry and materials stay shared.
            var entries=new List<ReplayGeometry>();
            foreach(var renderer in rider.GetComponentsInChildren<Renderer>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(renderer,rider))continue;
                var entry=new ReplayGeometry{Renderer=renderer,Transform=renderer.transform};
                Mesh mesh;
                if(renderer is SkinnedMeshRenderer skin)
                {
                    if(!skin.sharedMesh)continue;
                    mesh=skin.sharedMesh;
                    entry.Bones=skin.bones;entry.Bindposes=mesh.bindposes;
                    entry.Matrices=new Matrix4x4[entry.Bindposes.Length];
                }
                else
                {
                    var filter=renderer.GetComponent<MeshFilter>();
                    if(!filter||!filter.sharedMesh)continue;
                    mesh=filter.sharedMesh;
                }
                // Imported meshes may retain vertices not referenced by any drawn
                // triangle. Those must not inflate this camera's framing volume.
                var vertices=mesh.vertices;var used=new bool[vertices.Length];
                int count=0;foreach(int index in mesh.triangles)if(!used[index]){used[index]=true;count++;}
                entry.Vertices=new Vector3[count];
                var weights=entry.Bones!=null?mesh.boneWeights:null;
                if(weights!=null)entry.Weights=new BoneWeight[count];
                int next=0;
                for(int i=0;i<used.Length;i++)
                {
                    if(!used[i])continue;entry.Vertices[next]=vertices[i];
                    if(weights!=null)entry.Weights[next]=weights[i];
                    next++;
                }
                entries.Add(entry);
            }
            fittedGeometry=entries.ToArray();
        }
        void FitReplayCamera()
        {
            bool found=false;Bounds world=default;
            foreach(var entry in fittedGeometry)
            {
                if(!entry.Renderer||!entry.Renderer.enabled||!entry.Renderer.gameObject.activeInHierarchy)continue;
                if(entry.Bones!=null)
                {
                    // World-space skinning avoids applying the imported renderer's
                    // scale a second time to a baked snapshot. Buffers are reused.
                    for(int bone=0;bone<entry.Matrices.Length;bone++)
                        entry.Matrices[bone]=entry.Bones[bone].localToWorldMatrix*entry.Bindposes[bone];
                }
                var matrix=entry.Transform.localToWorldMatrix;
                for(int i=0;i<entry.Vertices.Length;i++)
                {
                    Vector3 vertex=entry.Vertices[i],point;
                    if(entry.Weights!=null)
                    {
                        var weight=entry.Weights[i];point=Vector3.zero;
                        if(weight.weight0>0)point+=entry.Matrices[weight.boneIndex0].MultiplyPoint3x4(vertex)*weight.weight0;
                        if(weight.weight1>0)point+=entry.Matrices[weight.boneIndex1].MultiplyPoint3x4(vertex)*weight.weight1;
                        if(weight.weight2>0)point+=entry.Matrices[weight.boneIndex2].MultiplyPoint3x4(vertex)*weight.weight2;
                        if(weight.weight3>0)point+=entry.Matrices[weight.boneIndex3].MultiplyPoint3x4(vertex)*weight.weight3;
                    }
                    else point=matrix.MultiplyPoint3x4(vertex);
                    if(!found){world=new Bounds(point,Vector3.zero);found=true;}
                    else world.Encapsulate(point);
                }
            }
            if(!found)return;
            focus=world.center;
            Quaternion rotation=Quaternion.LookRotation(-CameraOrbit,Vector3.up);
            Quaternion inverse=Quaternion.Inverse(rotation);
            // Keep nine percent padding on every side, using the actual RT aspect.
            float vertical=Mathf.Tan(replayCamera.fieldOfView*Mathf.Deg2Rad*.5f)*.82f;
            float horizontal=vertical*replayCamera.aspect;
            float distance=2.6f,furthest=0;
            for(int corner=0;corner<8;corner++)
            {
                Vector3 offset=inverse*Vector3.Scale(world.extents,
                    new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));
                distance=Mathf.Max(distance,Mathf.Abs(offset.x)/horizontal-offset.z);
                distance=Mathf.Max(distance,Mathf.Abs(offset.y)/vertical-offset.z);
                distance=Mathf.Max(distance,replayCamera.nearClipPlane+.08f-offset.z);
                furthest=Mathf.Max(furthest,offset.z);
            }
            replayCamera.farClipPlane=Mathf.Max(35,distance+furthest+1);
            replayCamera.transform.SetPositionAndRotation(focus+CameraOrbit*distance,rotation);
        }
        public void Close()
        {
            if(!Playing)return;Playing=false;recording=null;if(stage)stage.SetActive(false);Closed?.Invoke();
        }
        public void RenderNow()
        {if(stage&&stage.activeInHierarchy&&replayCamera&&texture)replayCamera.Render();}
        void OnApplicationFocus(bool focused){if(!focused)Close();}
        void OnApplicationPause(bool paused){if(paused)Close();}
        void OnDisable(){Close();}
        void DisposeStage()
        {
            Playing=false;recording=null;
            fittedGeometry=Array.Empty<ReplayGeometry>();
            if(replayCamera)replayCamera.targetTexture=null;
            if(texture){texture.Release();Destroy(texture);texture=null;}
            if(floorMesh){Destroy(floorMesh);floorMesh=null;}if(floorMaterial){Destroy(floorMaterial);floorMaterial=null;}
            if(stage){stage.SetActive(false);Destroy(stage);stage=null;}
        }
        void OnDestroy(){DisposeStage();}
    }
}
