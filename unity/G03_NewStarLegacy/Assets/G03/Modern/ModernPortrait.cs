using UnityEngine;
using UnityEngine.Rendering;

namespace G03.Modern
{
    /// <summary>Menu portrait of the production footballer. No alternate painted face or uniform.</summary>
    public sealed class ModernPortrait : ModernArtwork
    {
        public int Outfit;
        public bool MatchKit;
        public bool Bust;
        public int ShirtNumber=10;
        public int ClubId;
        public int View; // 0 front, 1 three-quarter, 2 back; always the current canonical actor.
        public bool KitPreview;
        private ModernPortraitStage stage;
        private int preparedOutfit=-1,preparedNumber=-1,preparedClub=-1,preparedView=-1;
        private bool preparedBust,preparedKit,preparedKitPreview;
        private readonly Vector3[] renderCorners=new Vector3[4];
        public ModernFootballer3D Actor {get {Prepare3D();return stage==null?null:stage.Actor;}}
        public ModernFootballer3D CanonicalActor => Actor;
        public bool UsesCanonicalRig => Actor&&Actor.UsesSkinnedHuman;
        protected override Texture Source => stage==null?null:stage.Target;
        protected override Rect Crop => new Rect(0,0,1,1);
        public override bool HasArtwork {get {Prepare3D();return stage!=null&&stage.Target&&stage.Actor&&stage.Actor.UsesSkinnedHuman;}}
        protected override void Awake(){base.Awake();FocalPoint=new Vector2(.5f,1);}
        private void LateUpdate(){Prepare3D();}
        public override void Prepare3D()
        {
            if(!isActiveAndEnabled)return;
            int outfit=Mathf.Clamp(Outfit,0,4),number=Mathf.Clamp(ShirtNumber,1,99),club=Mathf.Clamp(ClubId,0,1),view=Mathf.Clamp(View,0,2);
            FocalPoint=KitPreview?new Vector2(.5f,.5f):new Vector2(.5f,1);
            Vector2 physical=ModernRenderQuality.PhysicalSize(rectTransform,canvas,renderCorners);
            Vector2Int size=ModernRenderQuality.PortraitTarget(physical,Bust,ModernRenderQuality.Current);
            int samples=ModernRenderQuality.SupportedSamples(size.x,size.y,RenderTextureFormat.ARGB32);
            if(stage!=null&&(stage.Target.width!=size.x||stage.Target.height!=size.y||stage.Target.antiAliasing!=samples||preparedBust!=Bust)){stage.Dispose();stage=null;preparedOutfit=-1;}
            if(stage==null)stage=new ModernPortraitStage(Bust,size.x,size.y,samples);
            if(preparedOutfit==outfit&&preparedNumber==number&&preparedClub==club&&preparedBust==Bust&&preparedKit==MatchKit&&preparedView==view&&preparedKitPreview==KitPreview)return;
            stage.Render(outfit,number,club,Bust,MatchKit,view,KitPreview);
            preparedOutfit=outfit;preparedNumber=number;preparedClub=club;preparedBust=Bust;preparedKit=MatchKit;preparedView=view;preparedKitPreview=KitPreview;
            SetAllDirty();
        }
        protected override void OnDisable(){ReleaseStage();base.OnDisable();}
        protected override void OnDestroy(){ReleaseStage();base.OnDestroy();}
        private void ReleaseStage(){if(stage!=null){stage.Dispose();stage=null;}preparedOutfit=preparedNumber=preparedClub=preparedView=-1;}
    }

    /// <summary>Short-lived isolated Built-in render stage; no game clocks, saves or audio.</summary>
    internal sealed class ModernPortraitStage
    {
        private const int Layer=29;
        private static int nextStage;
        private GameObject root;
        private Camera camera;
        private Light key,fill,rim;
        internal ModernFootballer3D Actor {get;private set;}
        internal RenderTexture Target {get;private set;}
        internal ModernPortraitStage(bool bust,int width,int height,int samples)
        {
            root=new GameObject("Canonical footballer portrait stage");root.layer=Layer;
            root.transform.position=new Vector3((++nextStage%256)*16,-1200,0);
            Actor=ModernFootballer3D.Create(root.transform,"Deniz canonical portrait",Layer,ModernFootballer3D.ShirtColor(0),ModernFootballer3D.ShortsColor(0),ModernFootballer3D.SkinColor);
            Actor.Root.localRotation=Quaternion.Euler(0,168,0);
            Actor.Pose(.7f,Vector2.zero,0,0,0,1,0,false);
            key=LightAt("Portrait soft key",new Vector3(-1.4f,2.8f,-2.4f),new Color(.96f,.98f,1),3.4f,75);
            fill=LightAt("Portrait soft fill",new Vector3(1.6f,1.8f,-1.8f),new Color(.78f,.87f,.85f),1.15f,85);
            rim=LightAt("Portrait stadium rim",new Vector3(.8f,2.5f,1.4f),new Color(.86f,.94f,.78f),2.0f,80);
            var go=new GameObject("Canonical portrait camera");go.transform.SetParent(root.transform,false);go.layer=Layer;camera=go.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<Layer;camera.nearClipPlane=.05f;camera.farClipPlane=8;camera.allowHDR=false;camera.allowMSAA=true;
            Target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="G03 canonical rig portrait",antiAliasing=samples,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};Target.Create();
        }
        internal void Render(int outfit,int number,int club,bool bust,bool matchKit,int view,bool kitPreview)
        {
            Actor.SetKit(ModernFootballer3D.ShirtColor(outfit),ModernFootballer3D.ShortsColor(outfit));Actor.SetShirtNumber(number);Actor.SetClubIdentity(club);
            Actor.Root.localRotation=Quaternion.Euler(0,view==1?132:view==2?348:168,0);
            Actor.ResetMotionPresentation();Actor.Pose(.7f,Vector2.zero,0,0,0,1,0,false);
            // Both wardrobe and match cards keep the canonical kit and recognisable face.
            // Cosmetic tint changes never substitute another photographic person.
            camera.transform.localPosition=bust?new Vector3(-.18f,1.62f,-1.62f):new Vector3(-.19f,1.38f,-2.18f);
            Vector3 target=new Vector3(0,bust?1.52f:1.23f,0);camera.transform.LookAt(root.transform.TransformPoint(target));camera.fieldOfView=bust?28:35;camera.aspect=Target.width/(float)Target.height;
            if(kitPreview)
            {
                // Derive framing from the actual rig head, rather than assuming an imported body height.
                // A current-kit view includes face/shoulders/chest so different palettes are visible.
                Vector3 head=root.transform.InverseTransformPoint(Actor.Head.position);
                Vector3 chest=new Vector3(head.x,head.y-.24f,head.z);
                camera.transform.localPosition=new Vector3(head.x-.10f,head.y-.08f,head.z-2.12f);
                camera.transform.LookAt(root.transform.TransformPoint(chest));camera.fieldOfView=30;
            }
            var ambientMode=RenderSettings.ambientMode;Color sky=RenderSettings.ambientSkyColor,equator=RenderSettings.ambientEquatorColor,ground=RenderSettings.ambientGroundColor;float intensity=RenderSettings.ambientIntensity;bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.43f,.47f,.45f);RenderSettings.ambientEquatorColor=new Color(.28f,.32f,.29f);RenderSettings.ambientGroundColor=new Color(.11f,.14f,.12f);RenderSettings.ambientIntensity=.85f;RenderSettings.fog=false;
                key.enabled=fill.enabled=rim.enabled=true;camera.targetTexture=Target;camera.Render();
            }
            finally
            {
                camera.targetTexture=null;key.enabled=fill.enabled=rim.enabled=false;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.ambientIntensity=intensity;RenderSettings.fog=fog;
            }
        }
        private Light LightAt(string name,Vector3 position,Color color,float intensity,float angle)
        {
            var go=new GameObject(name);go.layer=Layer;go.transform.SetParent(root.transform,false);go.transform.localPosition=position;go.transform.LookAt(root.transform.TransformPoint(new Vector3(0,1.35f,0)));
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.range=7;light.spotAngle=angle;light.innerSpotAngle=angle*.65f;light.color=color;light.intensity=intensity;light.cullingMask=1<<Layer;light.shadows=LightShadows.None;light.enabled=false;return light;
        }
        internal void Dispose()
        {
            if(root){root.SetActive(false);Release(root);root=null;}Actor=null;
            if(Target){Target.Release();Release(Target);Target=null;}
        }
        private static void Release(Object value){if(!value)return;if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);}
    }
}

