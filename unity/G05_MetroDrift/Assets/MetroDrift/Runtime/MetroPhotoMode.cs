using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    // Owns one frozen real run and one temporary camera override. No timeScale,
    // simulation, reward or profile mutation is performed by this component.
    [DefaultExecutionOrder(500),DisallowMultipleComponent]
    public sealed class MetroPhotoMode:MonoBehaviour
    {
        public const int CaptureWidth=720,CaptureHeight=1280;
        MetroGame game;Camera camera;MetroPhotoStore store;
        Vector3 savedPosition;Quaternion savedRotation;float savedFov;
        RenderTexture captureTarget;Texture2D capturePixels;
        bool busy;
        public bool IsOpen{get;private set;}
        public string OwnedRunId{get;private set;}
        public float Yaw{get;private set;}
        public float Pitch{get;private set;}=16;
        public float Distance{get;private set;}=6.8f;
        public bool HudVisible{get;private set;}
        public string LastSavedPath{get;private set;}="";
        public bool Busy=>busy;
        public int CaptureBufferCount=>(captureTarget?1:0)+(capturePixels?1:0);
        public int CaptureSamples=>captureTarget?captureTarget.antiAliasing:0;
        public MetroPhotoStore Store=>store??(store=new MetroPhotoStore(Path.Combine(Application.persistentDataPath,"MetroPhotos")));
        public void Initialize(MetroGame target){game=target;camera=target.presentation.followCamera;}
        public bool Enter()
        {
            if(!isActiveAndEnabled||IsOpen||!game||game.Run==null||game.Run.Phase!=RunPhase.Running&&game.Run.Phase!=RunPhase.Paused)return false;
            if(game.Run.Phase==RunPhase.Running)game.Pause();
            OwnedRunId=game.Run.Id;IsOpen=true;
            savedPosition=camera.transform.position;savedRotation=camera.transform.rotation;savedFov=camera.fieldOfView;
            Yaw=0;Pitch=16;Distance=6.8f;HudVisible=false;LastSavedPath="";ApplyCameraNow();return true;
        }
        public bool OwnsCurrentRun=>IsOpen&&game&&game.Run!=null&&game.Run.Id==OwnedRunId&&game.Run.Phase==RunPhase.Paused;
        public void Close()
        {
            if(!IsOpen)return;
            bool restore=OwnsCurrentRun;
            IsOpen=false;OwnedRunId=null;
            if(restore&&camera){camera.transform.SetPositionAndRotation(savedPosition,savedRotation);camera.fieldOfView=savedFov;}
        }
        public bool UseTestDirectory(string root)
        {
            if(IsOpen||!game||!game.QaMode||!game.Product||!game.Product.UsesTestStore||string.IsNullOrWhiteSpace(root))return false;
            string temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            try{root=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
            catch(Exception e)when(e is ArgumentException||e is NotSupportedException||e is PathTooLongException){return false;}
            string name=Path.GetFileName(root);
            if(Path.GetDirectoryName(root)!=temp||!name.StartsWith("MetroDrift-Photo-QA-",StringComparison.Ordinal)||
                !Guid.TryParseExact(name.Substring("MetroDrift-Photo-QA-".Length),"N",out _))return false;
            store=new MetroPhotoStore(Path.Combine(root,"MetroPhotos"));return true;
        }
        public void RestorePlayerStore(){if(!IsOpen)store=null;}
        public void Orbit(float yawDelta,float pitchDelta)
        {
            if(!OwnsCurrentRun||busy||!float.IsFinite(yawDelta)||!float.IsFinite(pitchDelta))return;
            Yaw=Mathf.Clamp(Yaw+yawDelta,-150,150);Pitch=Mathf.Clamp(Pitch+pitchDelta,-10,45);
            // On a wall, keep the camera in the free hemisphere, not through its opaque back.
            if(game.Run.WallRiding)Yaw=game.Run.WallRideLane>0?Mathf.Clamp(Yaw,0,150):Mathf.Clamp(Yaw,-150,0);
            ApplyCameraNow();
        }
        public void SetDistance(float distance)
        {if(!OwnsCurrentRun||busy||!float.IsFinite(distance))return;Distance=Mathf.Clamp(distance,3.2f,9);ApplyCameraNow();}
        public void ToggleHud(){if(OwnsCurrentRun&&!busy)HudVisible=!HudVisible;}
        public void ResetCamera(){if(!OwnsCurrentRun||busy)return;Yaw=0;Pitch=16;Distance=6.8f;ApplyCameraNow();}
        public void ApplyCameraNow()
        {
            if(!OwnsCurrentRun||!camera)return;
            Vector3 target=game.presentation.rider.position+Vector3.up*.95f;
            Vector3 position=target+Quaternion.Euler(Pitch,Yaw,0)*Vector3.back*Distance;
            game.Run.SurfaceAt(position.x/game.presentation.laneWidth,
                game.Run.Distance+position.z/game.presentation.distanceScale,out float floor,out _,out _);
            position.y=Mathf.Max(position.y,floor*game.presentation.heightScale+.15f);
            camera.transform.position=position;
            camera.transform.LookAt(target);camera.fieldOfView=savedFov;
        }
        void LateUpdate()
        {
            if(!IsOpen)return;
            if(!OwnsCurrentRun)
            {
                // A new run/result owns the camera now. Never restore the older pose or phase into it.
                IsOpen=false;OwnedRunId=null;if(game&&game.Product)game.Product.InvalidatePhotoUI();return;
            }
            ApplyCameraNow();
            Canvas.ForceUpdateCanvases();
            if(game.Product){game.Product.RefreshPhotoLayout();game.Product.ApplyPhotoPresentationUI();}
            Canvas.ForceUpdateCanvases();
        }
        void Update(){if(IsOpen&&Input.GetKeyDown(KeyCode.Escape)&&game&&game.Product)game.Product.ClosePhotoMode();}
        public PhotoEntry CaptureAndSave()
        {
            if(!OwnsCurrentRun||busy)throw new InvalidOperationException("No paused photo session owns this run");
            busy=true;
            try
            {
                if(Store.List().Length>=MetroPhotoStore.Capacity)throw new IOException("PHOTO_ALBUM_FULL");
                byte[] png=CapturePng();
                var entry=Store.Save(png);LastSavedPath=entry.FullPath;return entry;
            }
            finally{busy=false;}
        }
        byte[] CapturePng()
        {
            if(!captureTarget)
            {
                captureTarget=new RenderTexture(CaptureWidth,CaptureHeight,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                {name="Metro photo capture buffer"};
                var descriptor=captureTarget.descriptor;descriptor.msaaSamples=Mathf.Max(1,QualitySettings.antiAliasing);
                captureTarget.antiAliasing=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));captureTarget.Create();
                capturePixels=new Texture2D(CaptureWidth,CaptureHeight,TextureFormat.RGB24,false){name="Metro photo readback buffer"};
            }
            var canvas=game.safeArea.GetComponentInParent<Canvas>();var oldMode=canvas.renderMode;var oldOwner=canvas.worldCamera;
            float oldPlane=canvas.planeDistance,oldAspect=camera.aspect,oldFov=camera.fieldOfView;
            bool oldHdr=camera.allowHDR,oldMsaa=camera.allowMSAA,oldSrgb=GL.sRGBWrite;
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
            Vector3 oldPosition=camera.transform.position;Quaternion oldRotation=camera.transform.rotation;
            bool rootVisible=game.Product.ProductRoot.activeSelf,menuVisible=game.menu.activeSelf;
            try
            {
                ApplyCameraNow();game.Product.ApplyPhotoPresentationUI(true);
                game.Product.ProductRoot.SetActive(false);game.menu.SetActive(false);
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                camera.targetTexture=captureTarget;camera.aspect=CaptureWidth/(float)CaptureHeight;camera.allowMSAA=true;
                Canvas.ForceUpdateCanvases();camera.Render();camera.Render();RenderTexture.active=captureTarget;
                capturePixels.ReadPixels(new Rect(0,0,CaptureWidth,CaptureHeight),0,0);capturePixels.Apply();
                return capturePixels.EncodeToPNG();
            }
            finally
            {
                camera.targetTexture=oldTarget;camera.aspect=oldAspect;camera.fieldOfView=oldFov;camera.allowHDR=oldHdr;camera.allowMSAA=oldMsaa;
                camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
                canvas.renderMode=oldMode;canvas.worldCamera=oldOwner;canvas.planeDistance=oldPlane;
                RenderTexture.active=oldActive;GL.sRGBWrite=oldSrgb;
                game.Product.ApplyPhotoPresentationUI();
                game.Product.ProductRoot.SetActive(rootVisible);game.menu.SetActive(menuVisible);
            }
        }
        void OnDisable(){if(IsOpen){Close();if(game&&game.Product)game.Product.InvalidatePhotoUI();}}
        void OnApplicationFocus(bool focus){if(!focus&&IsOpen&&game&&game.Product)game.Product.ClosePhotoMode();}
        void OnApplicationPause(bool paused){if(paused&&IsOpen&&game&&game.Product)game.Product.ClosePhotoMode();}
        void OnDestroy()
        {
            if(captureTarget){captureTarget.Release();Destroy(captureTarget);}
            if(capturePixels)Destroy(capturePixels);
        }
    }
}
