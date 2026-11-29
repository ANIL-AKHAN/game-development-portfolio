using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace G03.Modern
{
    /// <summary>Presentation-only stadium. Physics, input rules and career saves stay in ModernMatch.</summary>
    public sealed partial class ModernStadium3D : MonoBehaviour
    {
        public const int RenderLayer=30;
        public const float WorldWidthScale=6f,WorldDepthScale=14f,WorldHeightScale=8.133333f,BallRadius=.115f;
        public RenderTexture TargetTexture {get;private set;}
        public Camera SceneCamera {get;private set;}
        public ModernFootballer3D Player {get;private set;}
        public ModernFootballer3D Keeper {get;private set;}
        public Transform Ball {get;private set;}
        public int ActorCount {get{return actors==null?0:actors.Length;}}
        public bool FramingLocked {get;set;}
        private static int nextInstance;
        private readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        private readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        private readonly List<Light> lights=new List<Light>();
        private ModernMatch match;private ModernProfile profile;
        private ModernFootballer3D[] actors;
        private Transform sceneRoot,weatherRoot;
        private Light keyLight,fillLight,rimLight;
        private Light foregroundKey,foregroundRim,goalLeftPool,goalRightPool,middlePool;
        private Material precipitationMaterial;
        private Material grassMaterial,crowdMaterial;
        private ModernStadiumGrade grade;
        private Transform[] flakes;
        private WeatherKind configuredWeather=(WeatherKind)(-1);
        private int configuredOutfit=-1;
        private bool built,rendering;
        private float lastDive,faceSign=1,lastTime,lastVisualTime,resultDiveStart,resultElapsed;
        private bool presentationReady,presentationReset,cameraReady;
        private float presentationStep,framingAspect,keeperDiveBlend,cameraFovVelocity;
        private bool keeperDirectionCommitted;
        private float diveFacing=1;
        private float depthShoulderSide=1;
        private Vector3 cameraVelocity,cameraLook,cameraLookVelocity;
        private readonly Vector2[] actorPoints=new Vector2[5],actorVelocity=new Vector2[5];
        private ModernPhase lastPhase;
        public void Bind(ModernMatch model,ModernProfile playerProfile)
        {
            if(!ReferenceEquals(match,model))
            {StopReplay();depthShoulderSide=1;lastTime=lastVisualTime=lastDive=resultElapsed=resultDiveStart=0;lastPhase=ModernPhase.Home;presentationReady=cameraReady=false;keeperDiveBlend=0;keeperDirectionCommitted=false;}
            match=model;profile=playerProfile??(model==null?null:model.Profile);if(!built)Build();
        }
        public Vector3 ModelToWorld(double x,double z,double height=0)
        {return sceneRoot.TransformPoint(new Vector3((float)x*WorldWidthScale,(float)height*WorldHeightScale,(float)z*WorldDepthScale));}
        public Vector2 WorldToViewport(double x,double z,double height=0)
        {if(!built)Build();Vector3 p=SceneCamera.WorldToViewportPoint(ModelToWorld(x,z,height));return new Vector2(p.x,p.y);}
        public void EnsureTarget(int width,int height)
        {
            if(!built)Build();width=Mathf.Clamp(width,32,1440);height=Mathf.Clamp(height,32,2160);
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
            int samples=ModernRenderQuality.SupportedSamples(width,height,format);
            if(TargetTexture&&TargetTexture.width==width&&TargetTexture.height==height&&TargetTexture.antiAliasing==samples)return;
            if(TargetTexture){SceneCamera.targetTexture=null;TargetTexture.Release();Release(TargetTexture);}
            TargetTexture=new RenderTexture(width,height,24,format){name="G03 Modern Pro cinematic stadium",antiAliasing=samples,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            TargetTexture.Create();SceneCamera.targetTexture=TargetTexture;SceneCamera.aspect=width/(float)height;
        }
        public void RenderFrame(float visualTime,bool reducedMotion)
        {
            if(rendering)return;if(!built)Build();if(!TargetTexture)EnsureTarget(640,960);
            var weather=match==null?WeatherKind.Sunny:match.Weather;
            if(configuredWeather!=weather)ConfigureWeather(weather);
            float clock=match!=null&&match.OnPitch?(float)match.MotionTime:visualTime;
            presentationReset=!presentationReady||clock<lastTime-.0001f;
            presentationStep=presentationReset?0:Mathf.Clamp(match!=null&&match.Phase==ModernPhase.Result?visualTime-lastVisualTime:clock-lastTime,0,.10f);
            if(presentationReset)
            {cameraReady=false;keeperDiveBlend=0;keeperDirectionCommitted=false;cameraVelocity=cameraLookVelocity=Vector3.zero;cameraFovVelocity=0;if(actors!=null)foreach(var actor in actors)actor.ResetMotionPresentation();}
            presentationReady=true;
            ConfigureKit();
            if(IsReplayPlaying)ApplyReplay();
            else {UpdateActors(visualTime,reducedMotion);ConfigureFraming();ObserveReplay();}
            UpdateLocalLighting();UpdateWeather(visualTime,reducedMotion);UpdateGoalPresentation();
            AmbientMode previousAmbient=RenderSettings.ambientMode;
            Color sky=RenderSettings.ambientSkyColor,equator=RenderSettings.ambientEquatorColor,ground=RenderSettings.ambientGroundColor;
            float intensity=RenderSettings.ambientIntensity;bool fog=RenderSettings.fog;
            rendering=true;
            try
            {
                RenderSettings.ambientMode=AmbientMode.Trilight;
                bool night=MatchWeather.Night(configuredWeather);
                RenderSettings.ambientSkyColor=C(night?0x344B56u:0x526D77u);RenderSettings.ambientEquatorColor=C(night?0x263C35u:0x34423Bu);RenderSettings.ambientGroundColor=C(night?0x142019u:0x182018u);RenderSettings.ambientIntensity=night?.35f:.40f;RenderSettings.fog=false;
                foreach(var light in lights)light.enabled=true;
                SceneCamera.Render();
            }
            finally
            {
                foreach(var light in lights)light.enabled=false;
                RenderSettings.ambientMode=previousAmbient;RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;RenderSettings.ambientIntensity=intensity;RenderSettings.fog=fog;rendering=false;
            }
        }
        private void Build()
        {
            built=true;var world=new GameObject("Modern Pro Stadium World");world.layer=RenderLayer;world.transform.SetParent(transform,false);
            world.transform.position=new Vector3(++nextInstance*220,-500,0);sceneRoot=world.transform;
            Vector3 scale=transform.lossyScale;sceneRoot.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(scale.x)),1/Mathf.Max(.001f,Mathf.Abs(scale.y)),1/Mathf.Max(.001f,Mathf.Abs(scale.z)));sceneRoot.rotation=Quaternion.identity;
            var cam=new GameObject("Modern Pro Perspective Camera");cam.layer=RenderLayer;cam.transform.SetParent(sceneRoot,false);
            SceneCamera=cam.AddComponent<Camera>();SceneCamera.enabled=false;SceneCamera.clearFlags=CameraClearFlags.SolidColor;SceneCamera.cullingMask=1<<RenderLayer;
            SceneCamera.nearClipPlane=.06f;SceneCamera.farClipPlane=100;SceneCamera.fieldOfView=52;SceneCamera.allowHDR=true;SceneCamera.allowMSAA=true;SceneCamera.backgroundColor=C(0x0D1B20);
            grade=cam.AddComponent<ModernStadiumGrade>();
            keyLight=MakeLight("Stadium cross key",new Vector3(39,-32,0),C(0xE8EEE2),1.05f);keyLight.shadows=LightShadows.Soft;keyLight.shadowStrength=.72f;keyLight.shadowBias=.035f;keyLight.shadowNormalBias=.1f;
            fillLight=MakeLight("Stadium cool bounce",new Vector3(25,145,0),C(0x9DB8CF),.28f);
            rimLight=MakeLight("Pitch side rim",new Vector3(22,-145,0),C(0xD3EDE3),.4f);
            BuildPitch();BuildGoal();BuildStands();BuildFloodlights();BuildActors();BuildWeather();
            foregroundKey=MakeSpot("Foreground cool flood pool",new Color(.82f,.91f,1.0f),4.6f,13,46,25,true);
            foregroundRim=MakeSpot("Foreground rim flood",new Color(.70f,.94f,1.0f),5.1f,12,42,24,false);
            goalLeftPool=MakeSpot("Goal white flood pool left",new Color(.96f,.98f,1),6.2f,19,56,30,true);
            goalRightPool=MakeSpot("Goal white flood pool right",new Color(.88f,.95f,1),5.2f,19,56,30,false);
            middlePool=MakeSpot("Midfield stadium pool",new Color(.83f,.93f,.96f),2.4f,17,75,42,false);
        }
        private void BuildPitch()
        {
            var shader=Shader.Find("G03/ProTurf");if(!shader)throw new InvalidOperationException("Modern Pro turf shader missing");
            grassMaterial=new Material(shader){name="G03 physical living turf",color=Color.white};owned.Add(grassMaterial);
            var turf=RequiredTexture("grass");turf.wrapMode=TextureWrapMode.Repeat;turf.filterMode=FilterMode.Trilinear;turf.anisoLevel=8;grassMaterial.mainTexture=turf;grassMaterial.SetTexture("_BumpMap",TurfNormal());grassMaterial.SetFloat("_TileMeters",1.35f);
            var ground=Box("Textured football turf",new Vector3(0,-.065f,8),new Vector3(36,.12f,46),grassMaterial);ground.GetComponent<Renderer>().receiveShadows=true;
            var markings=new Batch();const float y=.004f;float half=6.9f,back=14.28f;
            markings.Beam(new Vector3(-half,y,-12),new Vector3(-half,y,back),.045f);markings.Beam(new Vector3(half,y,-12),new Vector3(half,y,back),.045f);markings.Beam(new Vector3(-half,y,back),new Vector3(half,y,back),.045f);
            FieldBox(markings,-6,8.54f,6,back);FieldBox(markings,-4.86f,12.04f,4.86f,back);
            for(int i=0;i<48;i++){float a=Mathf.PI+i*Mathf.PI/48,b=Mathf.PI+(i+1)*Mathf.PI/48;markings.Beam(new Vector3(Mathf.Cos(a)*2.52f,y,8.4f+Mathf.Sin(a)*1.96f),new Vector3(Mathf.Cos(b)*2.52f,y,8.4f+Mathf.Sin(b)*1.96f),.04f);}
            markings.Cylinder(new Vector3(0,y,10.22f),new Vector3(0,y+.006f,10.22f),.055f,12);
            Finish(markings,"Pitch chalk markings",Mat("Aged white chalk",C(0xD2D8BE),.04f));
        }
        private Texture2D TurfNormal()
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="G03 turf fibre normal",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {float a=Hash(x,y),b=Hash(x+1,y),c=Hash(x,y+1);Vector3 normal=new Vector3((a-b)*.32f,(a-c)*.32f,1).normalized;pixels[y*size+x]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);}
            texture.SetPixels(pixels);texture.Apply(true,true);owned.Add(texture);return texture;
        }
        private static float Hash(int x,int y){uint h=(uint)(x*374761393+y*668265263);h=(h^(h>>13))*1274126177;return (h&65535)/65535f;}
        private static void FieldBox(Batch batch,float x1,float z1,float x2,float z2)
        {batch.Beam(new Vector3(x1,.005f,z2),new Vector3(x1,.005f,z1),.045f);batch.Beam(new Vector3(x1,.005f,z1),new Vector3(x2,.005f,z1),.045f);batch.Beam(new Vector3(x2,.005f,z1),new Vector3(x2,.005f,z2),.045f);}
        private void BuildGoal()
        {
            float w=(float)ModernMatch.GoalHalfWidth*WorldWidthScale,h=(float)ModernMatch.GoalHeight*WorldHeightScale,z=WorldDepthScale;
            var posts=new Batch();posts.Cylinder(new Vector3(-w,.05f,z),new Vector3(-w,h,z),.06f,20);posts.Cylinder(new Vector3(w,.05f,z),new Vector3(w,h,z),.06f,20);posts.Cylinder(new Vector3(-w,h,z),new Vector3(w,h,z),.06f,20);
            posts.Cylinder(new Vector3(-w,h,z),new Vector3(-w,h-.16f,z+1.5f),.028f,12);posts.Cylinder(new Vector3(w,h,z),new Vector3(w,h-.16f,z+1.5f),.028f,12);
            posts.Cylinder(new Vector3(-w,h-.16f,z+1.5f),new Vector3(-w,0,z+1.5f),.028f,12);posts.Cylinder(new Vector3(w,h-.16f,z+1.5f),new Vector3(w,0,z+1.5f),.028f,12);
            Finish(posts,"Regulation model goal frame",Mat("Powder coated goal steel",C(0xEDF0DE),.44f),true);
            var net=new Batch();const float cell=.175f,rope=.0045f;
            for(float x=-w;x<=w+.01f;x+=cell){net.Cylinder(new Vector3(x,0,z+1.5f),new Vector3(x,h-.16f,z+1.5f),rope,4);net.Cylinder(new Vector3(x,h,z),new Vector3(x,h-.16f,z+1.5f),rope,4);}
            for(float y=.03f;y<=h;y+=cell){net.Cylinder(new Vector3(-w,y,z+1.5f),new Vector3(w,y,z+1.5f),rope,4);net.Cylinder(new Vector3(-w,y,z),new Vector3(-w,y,z+1.5f),rope,4);net.Cylinder(new Vector3(w,y,z),new Vector3(w,y,z+1.5f),rope,4);}
            for(float zz=z;zz<=z+1.5f;zz+=cell)net.Cylinder(new Vector3(-w,h-(zz-z)*.106f,zz),new Vector3(w,h-(zz-z)*.106f,zz),rope,4);
            Finish(net,"Tensioned woven goal net",Mat("Weathered net cord",C(0xB3C0B7),.04f));
            var clips=new Batch();for(int i=-16;i<=16;i++){float x=i*w/16;clips.Cube(new Vector3(x,.035f,z+1.5f),new Vector3(.035f,.055f,.07f),Quaternion.identity);}Finish(clips,"Net ground anchors",Mat("Net pegs",C(0x687974),.5f));
        }
        private void BuildStands()
        {
            var shader=Shader.Find("G03/ProCrowd");if(!shader)throw new InvalidOperationException("Modern Pro crowd shader missing");
            crowdMaterial=new Material(shader){name="G03 supporters panoramic tier"};var crowdTexture=RequiredTexture("crowd");crowdTexture.wrapMode=TextureWrapMode.Repeat;crowdTexture.filterMode=FilterMode.Trilinear;crowdMaterial.mainTexture=crowdTexture;owned.Add(crowdMaterial);
            CrowdTier("Close supporters lower tier",17.6f,.72f,5.9f,24,crowdMaterial,false);
            CrowdTier("Upper home end",21.7f,7.0f,11.2f,31,crowdMaterial,true);
            var concrete=Mat("Brushed concrete terraces",C(0x1B2A2D),.12f);var darkSteel=Mat("Stadium structural steel",C(0x17272D),.42f);var fascia=Mat("Stand tier fascia",C(0x122720),.24f);
            Box("Lower stand plinth",new Vector3(0,.32f,18),new Vector3(49,.64f,1.8f),concrete);
            Box("Cantilever second tier edge",new Vector3(0,6.55f,21.2f),new Vector3(62,.70f,1.3f),fascia);
            var rails=new Batch();for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)rails.Cylinder(new Vector3(side*9,1.1f+i*.18f,16.7f),new Vector3(side*22,1.1f+i*.18f,16.7f),.018f,6);
            for(int x=-22;x<=22;x+=2)rails.Cylinder(new Vector3(x,.3f,17.05f),new Vector3(x,1.6f,17.05f),.024f,6);
            Finish(rails,"Pitch perimeter guardrails",Mat("Brushed rail steel",C(0x82928D),.65f));
            var roof=new Batch();
            for(int x=-32;x<32;x+=4)
            {
                roof.Beam(new Vector3(x,6.8f,17.6f),new Vector3(x,11.8f,28),.13f);
                roof.Beam(new Vector3(x,6.1f,17.6f),new Vector3(x,11.3f,28),.09f);
                for(int j=0;j<5;j++){float z=17.6f+j*2.08f;roof.Beam(new Vector3(x,6.8f+(z-17.6f)*.48f,z),new Vector3(x,6.1f+(z+2.08f-17.6f)*.50f,z+2.08f),.048f);}
                roof.Beam(new Vector3(x,6.8f,17.6f),new Vector3(x+4,6.8f,17.6f),.10f);
            }
            Finish(roof,"Cantilever roof lattice",darkSteel);Box("Home end roof canopy",new Vector3(0,12.6f,23.2f),new Vector3(67,.22f,12),Mat("Roof underside",C(0x0D191E),.08f));
            var boards=Mat("Dark pitchside sponsor board",C(0x0E2A23),.15f);Box("Pitchside LED board",new Vector3(0,.43f,16.6f),new Vector3(46,.86f,.14f),boards);
            for(int i=-3;i<=3;i++)Label(i%2==0?"NEW STAR LEGACY":"MARTI SPOR",new Vector3(i*6.7f,.48f,16.50f),.022f,C(0xC4D9B2));
            var accent=new Batch();accent.Beam(new Vector3(-23,.12f,16.45f),new Vector3(23,.12f,16.45f),.025f);accent.Beam(new Vector3(-23,.82f,16.45f),new Vector3(23,.82f,16.45f),.018f);Finish(accent,"LED board edge",Emissive("LED perimeter",C(0x6CA78E),.30f));
        }
        private void CrowdTier(string name,float z,float bottom,float top,float half,Material material,bool reverse)
        {
            const int divisions=24;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<=divisions;i++)
            {
                float t=i/(float)divisions,x=Mathf.Lerp(-half,half,t),curve=x*x*.006f;
                vertices.Add(new Vector3(x,bottom,z+curve));vertices.Add(new Vector3(x,top,z+curve));
                const float verticalRepeat=2;
                float repeat=Mathf.Round((half*2)/(3*(top-bottom)/verticalRepeat));float u=(reverse?1-t:t)*Mathf.Max(1,repeat);uv.Add(new Vector2(u,0));uv.Add(new Vector2(u,verticalRepeat));
                if(i<divisions){int j=i*2;triangles.Add(j);triangles.Add(j+1);triangles.Add(j+2);triangles.Add(j+1);triangles.Add(j+3);triangles.Add(j+2);}
            }
            var mesh=new Mesh{name="G03 "+name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);MeshObject(name,mesh,material);
        }
        private void BuildFloodlights()
        {
            var steel=Mat("Floodlight housing",C(0x1F3037),.5f);var led=Emissive("Floodlight diodes",C(0xCCE2DF),3.2f);var frame=new Batch();var lamps=new Batch();
            for(int bank=0;bank<5;bank++)
            {
                float x=(bank-2)*8.3f;
                frame.Beam(new Vector3(x-1.45f,6.2f,17.3f),new Vector3(x+1.45f,6.2f,17.3f),.12f);
                for(int row=0;row<3;row++)for(int col=0;col<10;col++)
                {Vector3 p=new Vector3(x-1.30f+col*.29f,6.10f-row*.19f,17.2f);frame.Cube(p,new Vector3(.24f,.15f,.22f),Quaternion.Euler(-18,0,0));lamps.Cube(p+new Vector3(0,-.025f,-.125f),new Vector3(.19f,.105f,.014f),Quaternion.Euler(-18,0,0));}
            }
            Finish(frame,"Professional floodlight racks",steel);Finish(lamps,"Stadium lamp arrays",led);
        }
        private void BuildActors()
        {
            actors=new ModernFootballer3D[5];
            actors[0]=ModernFootballer3D.Create(sceneRoot,"Deniz",RenderLayer,C(0xEFF0E7),C(0x123B2F),C(0xB18466));Player=actors[0];
            actors[1]=ModernFootballer3D.Create(sceneRoot,"Efe",RenderLayer,C(0xEFF0E7),C(0x123B2F),C(0xAD7F60),false,9);
            actors[2]=ModernFootballer3D.Create(sceneRoot,"Defender 1",RenderLayer,C(0x203842),C(0x203842),C(0xC19472),false,4);
            actors[3]=ModernFootballer3D.Create(sceneRoot,"Defender 2",RenderLayer,C(0x203842),C(0x203842),C(0xA8795C),false,5);
            actors[4]=ModernFootballer3D.Create(sceneRoot,"Goalkeeper",RenderLayer,C(0xC7B85C),C(0x263B30),C(0xB28668),true,1);Keeper=actors[4];
            var ballObject=GameObject.CreatePrimitive(PrimitiveType.Sphere);ballObject.name="Physical match ball";ballObject.layer=RenderLayer;ballObject.transform.SetParent(sceneRoot,false);ballObject.transform.localScale=Vector3.one*(BallRadius*2);var collider=ballObject.GetComponent<Collider>();if(collider)Release(collider);
            ballObject.GetComponent<Renderer>().sharedMaterial=Mat("Fine leather ball",C(0xE5E7DD),.24f);Ball=ballObject.transform;
            var patch=Mat("Black stitched ball panels",C(0x15252B),.15f);
            for(int i=0;i<12;i++){float y=1-2*(i+.5f)/12,angle=i*2.399963f;Vector3 normal=new Vector3(Mathf.Cos(angle)*Mathf.Sqrt(1-y*y),y,Mathf.Sin(angle)*Mathf.Sqrt(1-y*y));var panel=Disc("Football pentagonal panel",Ball,normal*.502f,.17f,patch,5);panel.localRotation=Quaternion.FromToRotation(Vector3.up,normal);}
        }
        private void BuildWeather()
        {
            var obj=new GameObject("Weather particles");obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);weatherRoot=obj.transform;flakes=new Transform[160];
            var rainShader=Shader.Find("G03/ProRain");if(!rainShader)throw new InvalidOperationException("Modern Pro rain shader missing");
            var material=new Material(rainShader){name="G03 fine rain trails"};material.color=new Color(.62f,.80f,.89f,.68f);precipitationMaterial=material;owned.Add(material);
            for(int i=0;i<flakes.Length;i++){flakes[i]=Box("Rain streak",Vector3.zero,new Vector3(.0035f,.18f,.0035f),material).transform;flakes[i].SetParent(weatherRoot,false);}
        }
        private void ConfigureWeather(WeatherKind weather)
        {
            configuredWeather=weather;bool night=MatchWeather.Night(weather);
            SceneCamera.backgroundColor=C(night?0x061015u:weather==WeatherKind.Sunset?0x5A4950u:0x6B8990u);
            keyLight.color=C(night?0xC9DCDCu:weather==WeatherKind.Sunset?0xFFD8ACu:0xF0EEE0u);keyLight.intensity=night?.95f:1.10f;
            fillLight.color=C(night?0x8CABBEu:0xADC6CBu);fillLight.intensity=night?.30f:.22f;rimLight.intensity=night?.45f:.28f;
            grassMaterial.color=C(weather==WeatherKind.Snow?0xA7BBA6u:night?0x3D7546u:0x9FB69Bu);grassMaterial.SetFloat("_Wetness",weather==WeatherKind.Rain?.78f:weather==WeatherKind.Snow?.28f:.08f);grassMaterial.SetFloat("_Snow",weather==WeatherKind.Snow?.72f:0);
            crowdMaterial.color=C(night?0x73827Du:weather==WeatherKind.Sunset?0xAE9C8Cu:0x9AA79Eu);
            precipitationMaterial.color=weather==WeatherKind.Snow?new Color(.87f,.93f,.98f,.82f):new Color(.62f,.80f,.89f,.68f);
            grade.Configure(weather);
            weatherRoot.gameObject.SetActive(weather==WeatherKind.Rain||weather==WeatherKind.Snow);
            for(int i=0;i<flakes.Length;i++)flakes[i].localScale=weather==WeatherKind.Snow?Vector3.one*.025f:new Vector3(.0035f,.20f,.0035f);
        }
        private void ConfigureKit()
        {
            actors[0].SetShirtNumber(IsReplayPlaying&&playback!=null?playback.shirtNumber:profile==null?10:profile.shirtNumber);
            actors[0].SetCelebrationStyle(profile==null?0:profile.playerArchetype);
            int club=IsReplayPlaying&&playback!=null&&playback.identityVersion==1?playback.clubId:profile==null?0:profile.clubId;
            actors[0].SetClubIdentity(club);
            actors[1].SetClubIdentity(club);
            int outfit=IsReplayPlaying&&playback!=null?playback.outfit:profile==null?0:Mathf.Clamp(profile.outfit,0,4);if(configuredOutfit==outfit)return;configuredOutfit=outfit;
            Color top=ModernFootballer3D.ShirtColor(outfit),bottom=ModernFootballer3D.ShortsColor(outfit);
            actors[0].SetKit(top,bottom);actors[1].SetKit(top,bottom);
        }
        private void ConfigureFraming()
        {
            bool roleGroup=RolePassGroup;
            bool locked=FramingLocked||(match!=null&&match.Phase==ModernPhase.Contact);
            if(locked&&cameraReady&&Mathf.Abs(framingAspect-SceneCamera.aspect)<.001f&&roleGroup==lastRolePassGroup)return;
            bool live=match!=null&&match.OnPitch;double x=0,z=.11,height=0;
            if(live)
            {
                switch(match.Phase)
                {
                    case ModernPhase.Receive:x=match.ReceiveX;z=match.PlayerZ+.055;break;
                    case ModernPhase.Defend:x=match.PlayerX;z=match.PlayerZ;break;
                    case ModernPhase.Result:
                        if(match.IsExpansion&&(match.Result.StartsWith("TOP KAYBI",StringComparison.Ordinal)||match.Result.StartsWith("Süre doldu",StringComparison.Ordinal)))
                        {x=match.BallX;z=match.BallZ;height=match.BallHeight;}
                        else{x=match.LaunchX;z=match.LaunchZ;}
                        break;
                    case ModernPhase.Contact:case ModernPhase.Kick:case ModernPhase.Flight:case ModernPhase.ReturnPass:x=match.LaunchX;z=match.LaunchZ;break;
                    default:x=match.BallX;z=match.BallZ;height=match.BallHeight;break;
                }
                if(match.Phase==ModernPhase.Flight||match.Phase==ModernPhase.ReturnPass)
                {x+=Math.Max(-.35,Math.Min(.35,match.BallX-x))*.18;z+=Math.Max(0,Math.Min(.07,(match.BallZ-z)*.08));}
            }
            float focusX=Mathf.Clamp((float)x,-.90f,.90f)*WorldWidthScale,focusZ=(float)z*WorldDepthScale;
            float remaining=Mathf.Max(5f,WorldDepthScale-focusZ);
            float behind=live&&match.Phase==ModernPhase.Defend?5.4f:3.2f;
            float cameraZ=Mathf.Min(focusZ-behind,4f);
            float actorX=live?(float)match.PlayerX*WorldWidthScale:focusX;
            float shoulder=.40f;
            if(live&&match.IsStationarySetPiece&&(match.Phase==ModernPhase.Receive||match.Phase==ModernPhase.Aim))
                shoulder=match.StrikingLeftFoot?-.95f:.95f;
            if(live&&match.IsFootballDepth&&match.SelectedFinish==FootballFinish.Volley)
                shoulder=match.StrikingLeftFoot?-.40f:.40f;
            if(live&&match.IsFootballDepth&&(match.Phase==ModernPhase.Flight||match.Phase==ModernPhase.Rebound))
            {
                double side=match.BallX+match.BallVelocityX*.16-match.PlayerX;
                if(side<-.025)depthShoulderSide=-1;else if(side>.025)depthShoulderSide=1;
                shoulder=depthShoulderSide*.95f;
            }
            Vector3 desired=new Vector3(actorX*(1+behind/remaining)+shoulder,2.1f,cameraZ);
            // Keep the action in the lower half rather than filling the frame with empty foreground turf.
            // The physical actor/ball/goal fit below still takes priority over this composition target.
            Vector3 look=new Vector3(focusX*.35f,.35f,focusZ+5.3f);
            if(roleGroup)
            {
                Quaternion groupRotation=Quaternion.LookRotation(look-desired,Vector3.up);
                desired-=groupRotation*Vector3.forward*RolePassRetreat(desired,groupRotation);
            }
            bool snap=!cameraReady;
            if(snap){SceneCamera.transform.localPosition=desired;cameraLook=look;cameraVelocity=cameraLookVelocity=Vector3.zero;}
            else if(!locked&&presentationStep>0)
            {
                bool obscured=live&&match.IsFootballDepth&&(match.Phase==ModernPhase.Flight||match.Phase==ModernPhase.Rebound)&&OwnBodyOccludesBall();
                SceneCamera.transform.localPosition=Vector3.SmoothDamp(SceneCamera.transform.localPosition,desired,ref cameraVelocity,obscured?.055f:.16f,obscured?16:12,presentationStep);
                cameraLook=Vector3.SmoothDamp(cameraLook,look,ref cameraLookVelocity,.19f,12,presentationStep);
            }
            SceneCamera.transform.LookAt(sceneRoot.TransformPoint(cameraLook));
            if(roleGroup)
            {
                // Widen immediately for a newly selected physical receiver, then
                // keep that frame locked throughout the pull/contact gesture.
                float retreat=RolePassRetreat(SceneCamera.transform.localPosition,SceneCamera.transform.localRotation);
                if(retreat>0)SceneCamera.transform.localPosition-=SceneCamera.transform.localRotation*Vector3.forward*retreat;
            }
            float previous=SceneCamera.fieldOfView;
            SceneCamera.fieldOfView=52;
            while(SceneCamera.fieldOfView<72&&!FramingFits(x,z,height))SceneCamera.fieldOfView+=.5f;
            float required=SceneCamera.fieldOfView;
            // Widen immediately only to preserve a physical target; settle inward gently.
            SceneCamera.fieldOfView=snap?required:Mathf.Max(required,presentationStep>0?Mathf.SmoothDamp(previous,required,ref cameraFovVelocity,.32f,90,presentationStep):previous);
            framingAspect=SceneCamera.aspect;cameraReady=true;lastRolePassGroup=roleGroup;
        }
        private bool FramingFits(double x,double z,double height)
        {
            bool actorVisible=true,passVisible=true;
            if(match!=null&&match.OnPitch)
            {
                actorVisible=ActorInFrame(actors[0],.025f);
                if(RolePassGroup)passVisible=ActorInFrame(actors[1],.035f);
                else if(match.PassSelected)passVisible=InFrame(match.TeammateX,match.TeammateZ,0,.02f);
            }
            return actorVisible&&passVisible&&InFrame(x,z,height,.025f)&&InFrame(-ModernMatch.GoalHalfWidth,1,0,.025f)&&InFrame(ModernMatch.GoalHalfWidth,1,0,.025f)&&InFrame(-ModernMatch.GoalHalfWidth,1,ModernMatch.GoalHeight,.025f)&&InFrame(ModernMatch.GoalHalfWidth,1,ModernMatch.GoalHeight,.025f);
        }
        private bool OwnBodyOccludesBall()
        {
            Vector3 eye=sceneRoot.InverseTransformPoint(SceneCamera.transform.position),ball=sceneRoot.InverseTransformPoint(Ball.position);
            Vector3 hips=sceneRoot.InverseTransformPoint((Player.LeftThigh.position+Player.RightThigh.position)*.5f);
            Vector3 chest=Vector3.Lerp(hips,sceneRoot.InverseTransformPoint(Player.Head.position),.55f),ray=ball-eye;
            float length=ray.sqrMagnitude;if(length<.001f)return false;
            float t=Mathf.Clamp01(Vector3.Dot(chest-eye,ray)/length);
            if((eye+ray*t-chest).sqrMagnitude<.34f*.34f)return true;
            t=Mathf.Clamp01(Vector3.Dot(hips-eye,ray)/length);
            return (eye+ray*t-hips).sqrMagnitude<.25f*.25f;
        }
        private bool InFrame(double x,double z,double height,float margin)
        {Vector3 p=SceneCamera.WorldToViewportPoint(ModelToWorld(x,z,height));return p.z>0&&p.x>margin&&p.x<1-margin&&p.y>margin&&p.y<1-margin;}
        private bool ActorInFrame(ModernFootballer3D actor,float margin)
        {
            Bounds bounds=actor.PresentationBounds;Vector3 min=bounds.min,max=bounds.max;
            for(int i=0;i<8;i++)
            {
                Vector3 p=SceneCamera.WorldToViewportPoint(new Vector3((i&1)==0?min.x:max.x,(i&2)==0?min.y:max.y,(i&4)==0?min.z:max.z));
                if(p.z<=0||p.x<=margin||p.x>=1-margin||p.y<=margin||p.y>=1-margin)return false;
            }
            return true;
        }
        private void UpdateActors(float visualTime,bool reducedMotion)
        {
            bool live=match!=null&&match.OnPitch;float simulationTime=live?(float)match.MotionTime:visualTime;
            bool result=live&&match.Phase==ModernPhase.Result;
            if(!result){resultElapsed=0;resultDiveStart=0;}
            else if(lastPhase!=ModernPhase.Result||simulationTime<lastTime)
            {resultElapsed=0;resultDiveStart=lastDive;}
            else resultElapsed+=Mathf.Max(0,visualTime-lastVisualTime);
            // Logical result time is intentionally frozen. Presentation keeps breathing and lands/recoveries finish.
            float time=simulationTime+(result?resultElapsed:0);
            float kick=live&&match.Phase==ModernPhase.Kick?.48f*Mathf.Clamp01((float)match.Time/.30f):live&&match.Phase==ModernPhase.Flight?Mathf.Lerp(.48f,1,Mathf.Clamp01((float)match.Time/.3f)):0;
            var points=actorPoints;var velocity=actorVelocity;
            points[0]=new Vector2(0,.06f);points[1]=new Vector2(-.72f,.40f);points[2]=new Vector2(-.58f,.61f);points[3]=new Vector2(.59f,.68f);points[4]=new Vector2(0,1);
            Array.Clear(velocity,0,velocity.Length);
            if(live)
            {
                points[0]=new Vector2((float)match.PlayerX,(float)match.PlayerZ);points[1]=new Vector2((float)match.TeammateX,(float)match.TeammateZ);
                points[2]=new Vector2((float)match.Defender1X,(float)match.Defender1Z);points[3]=new Vector2((float)match.Defender2X,(float)match.Defender2Z);points[4]=new Vector2((float)match.KeeperX,(float)match.KeeperZ);
                velocity[0]=new Vector2((float)match.PlayerVelocityX,(float)match.PlayerVelocityZ);velocity[1]=new Vector2((float)match.TeammateVelocityX,(float)match.TeammateVelocityZ);
                velocity[2]=new Vector2((float)match.Defender1VelocityX,(float)match.Defender1VelocityZ);velocity[3]=new Vector2((float)match.Defender2VelocityX,(float)match.Defender2VelocityZ);velocity[4]=new Vector2((float)match.KeeperVelocity,(float)match.KeeperVelocityZ);
                if(Mathf.Abs((float)match.KeeperVelocity)>.015f)faceSign=Mathf.Sign((float)match.KeeperVelocity);
            }
            float dive=live&&match.KeeperDiving?Mathf.Clamp01((float)Math.Abs(match.KeeperVelocity)/.4f+.22f):0;
            if(live&&match.KeeperDiving&&!keeperDirectionCommitted){diveFacing=faceSign;keeperDirectionCommitted=true;}
            if(result)dive=Mathf.Lerp(resultDiveStart,0,Mathf.SmoothStep(0,1,resultElapsed/1.2f));
            if(presentationReset||result)keeperDiveBlend=dive;
            else if(presentationStep>0)keeperDiveBlend=Mathf.Lerp(keeperDiveBlend,dive,1-Mathf.Exp(-presentationStep/(result?.075f:.055f)));
            dive=keeperDiveBlend;
            if(dive<.01f&&(!live||!match.KeeperDiving))keeperDirectionCommitted=false;
            lastDive=dive;
            bool keeperHolding=live&&result&&match.Result.StartsWith("KURTARIŞ",StringComparison.Ordinal);
            for(int i=0;i<actors.Length;i++)
            {
                bool active=i!=2&&i!=3||!live||(i==2?match.Defender1Active:match.Defender2Active);actors[i].gameObject.SetActive(active);if(!active)continue;
                actors[i].Root.position=ModelToWorld(points[i].x,points[i].y);
                float yaw=i>=2?180:0;
                if(i<4&&velocity[i].sqrMagnitude>.0004f)yaw=Mathf.Clamp(Mathf.Atan2(velocity[i].x,Mathf.Max(.15f,Mathf.Abs(velocity[i].y)))*Mathf.Rad2Deg,-45,45)+(i>=2?180:0);
                var direction=Quaternion.Euler(0,yaw,0);
                if(presentationReset)actors[i].Root.localRotation=direction;
                else if(presentationStep>0)actors[i].Root.localRotation=Quaternion.Slerp(actors[i].Root.localRotation,direction,1-Mathf.Exp(-presentationStep/.09f));
                float landing=result?Mathf.Clamp01(1-resultElapsed/.65f):1;
                if(i==4&&live)actors[i].Root.localPosition+=Vector3.up*Mathf.Max(0,(float)match.KeeperHeight*WorldHeightScale-.75f)*.45f*landing;
                if(live&&(i==2||i==3)&&match.ScenarioId=="set-free-kick")actors[i].Root.localPosition+=Vector3.up*(float)match.WallJumpHeight*WorldHeightScale;
                // Reduced motion removes decorative movement, never the running/kicking action needed to read play.
                Vector2 poseVelocity=velocity[i]*(result?Mathf.Clamp01(1-resultElapsed/.25f):1);
                if(i==0)actors[i].SetKickingFoot(live?match.StrikingLeftFoot:profile!=null&&profile.strongFoot==1);
                if(i==0&&live&&(match.Phase==ModernPhase.Kick||match.Phase==ModernPhase.Flight))
                    actors[i].SetKickStanceTarget(ModelToWorld(match.LaunchX,match.LaunchZ)+Vector3.up*BallRadius,BallRadius);
                bool header=i==0&&live&&match.SelectedFinish==FootballFinish.Header;
                actors[i].Pose(time+i*.77f,poseVelocity,i==0&&!header?kick:0,i==0&&live&&match.Controlling?1:0,i==4?dive:0,-(keeperDirectionCommitted?diveFacing:faceSign),i==4&&live?Mathf.Clamp01((float)match.KeeperHeight/.18f)*landing:0,i==0&&result&&match.Result.StartsWith("GOOOL",StringComparison.Ordinal),i==4&&keeperHolding);
                if(i==0&&live)
                {
                    float contact=match.Phase==ModernPhase.Kick?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.285f,(float)match.Time)):
                        match.Phase==ModernPhase.Flight?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((float)match.Time/.065f)):0;
                    Vector3 launchBall=ModelToWorld(match.LaunchX,match.LaunchZ,match.LaunchBallHeight)+Vector3.up*BallRadius;
                    if(match.SelectedFinish==FootballFinish.Header||match.SelectedFinish==FootballFinish.Volley)actors[i].PoseAerialFinish(kick,match.SelectedFinish,launchBall);
                    if(contact>0&&!header)actors[i].AlignKickToBall(launchBall,contact,BallRadius);
                    if(match.Dribbling)actors[i].PoseDribble((float)match.DribbleProgress,match.DribbleSide);
                }
                if(i==4)actors[i].ConstrainKeeperToFloor(ModelToWorld(points[i].x,points[i].y).y,BallRadius);
            }
            double bx=live?match.BallX:0,bz=live?match.BallZ:.11,bh=live?match.BallHeight:0;
            Ball.position=ModelToWorld(bx,bz,bh)+Vector3.up*BallRadius;Ball.localRotation=Quaternion.Euler(time*160,(float)(live?match.Spin:0)*90,time*31);
            if(live&&match.Phase==ModernPhase.Result&&match.Result.StartsWith("KURTARIŞ",StringComparison.Ordinal))
                Ball.position=Keeper.HeldBallAnchor;
            lastTime=simulationTime;lastVisualTime=visualTime;lastPhase=live?match.Phase:ModernPhase.Home;
        }
        private void UpdateLocalLighting()
        {
            bool night=MatchWeather.Night(configuredWeather);float value=night?1:configuredWeather==WeatherKind.Sunset?.18f:0;
            foregroundKey.intensity=3.2f*value;foregroundRim.intensity=3.6f*value;
            goalLeftPool.intensity=3.8f*value;goalRightPool.intensity=3.5f*value;middlePool.intensity=1.8f*value;
            Vector3 player=Player.Root.localPosition;
            AimSpot(foregroundKey,player+new Vector3(-3.3f,4.8f,-2.0f),player+new Vector3(0,.9f,.1f));
            AimSpot(foregroundRim,player+new Vector3(3.0f,4.4f,2.8f),player+new Vector3(0,1.0f,0));
            AimSpot(goalLeftPool,new Vector3(-5.2f,6.3f,8.4f),new Vector3(.45f,.65f,14));
            AimSpot(goalRightPool,new Vector3(5.2f,6.3f,8.4f),new Vector3(-.45f,.65f,14));
            AimSpot(middlePool,new Vector3(0,7.2f,10),new Vector3(0,.05f,7.1f));
        }
        private void AimSpot(Light light,Vector3 origin,Vector3 target)
        {light.transform.localPosition=origin;light.transform.LookAt(sceneRoot.TransformPoint(target));}
        private void UpdateWeather(float time,bool reducedMotion)
        {
            if(!weatherRoot||!weatherRoot.gameObject.activeSelf)return;if(reducedMotion)time=0;
            bool snow=configuredWeather==WeatherKind.Snow;float speed=snow?.75f:9;
            float focusX=match!=null&&match.OnPitch?(float)match.PlayerX*WorldWidthScale:0;
            float focusZ=match!=null&&match.OnPitch?(float)match.PlayerZ*WorldDepthScale:1;
            Vector3 camera=SceneCamera.transform.localPosition;
            float viewTangent=Mathf.Tan(SceneCamera.fieldOfView*.5f*Mathf.Deg2Rad);
            for(int i=0;i<flakes.Length;i++)
            {
                bool near=i%3==0;
                float x=(near?camera.x:focusX)+Mathf.Sin(i*17.17f)*(near?4.3f:8f);
                float z=near?camera.z+1.8f+((i*47)%191)/191f*5.5f:focusZ-1+((i*47)%191)/191f*18;
                float y=.1f+Mathf.Repeat(i*.817f-time*speed,6);
                flakes[i].localPosition=new Vector3(x+(snow?Mathf.Sin(time+i)*.08f:0),y,z);
                if(snow){flakes[i].localScale=Vector3.one*.025f;flakes[i].rotation=SceneCamera.transform.rotation*Quaternion.Euler(0,0,45);}
                else
                {
                    float depth=Mathf.Max(.7f,SceneCamera.WorldToViewportPoint(flakes[i].position).z);
                    // Camera-facing soft strokes keep a rain trail around 9–15 final portrait pixels.
                    float length=2*depth*viewTangent*Mathf.Lerp(9,15,Hash(i,71))/560f;
                    flakes[i].localScale=new Vector3(length/14,length,.004f);
                    flakes[i].rotation=SceneCamera.transform.rotation*Quaternion.Euler(0,0,12);
                }
            }
        }
        private Texture2D RequiredTexture(string name)
        {var texture=Resources.Load<Texture2D>("G03ProArt/"+name);if(!texture)throw new InvalidOperationException("Modern Pro production texture missing: "+name);return texture;}
        private Light MakeLight(string name,Vector3 angles,Color color,float intensity)
        {var obj=new GameObject(name);obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);obj.transform.localRotation=Quaternion.Euler(angles);var light=obj.AddComponent<Light>();light.type=LightType.Directional;light.color=color;light.intensity=intensity;light.cullingMask=1<<RenderLayer;light.enabled=false;lights.Add(light);return light;}
        private Light MakeSpot(string name,Color color,float intensity,float range,float angle,float innerAngle,bool shadows)
        {
            var obj=new GameObject(name);obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);
            var light=obj.AddComponent<Light>();light.type=LightType.Spot;light.color=color;light.intensity=intensity;
            light.range=range;light.spotAngle=angle;light.innerSpotAngle=innerAngle;light.renderMode=LightRenderMode.ForcePixel;
            light.cullingMask=1<<RenderLayer;light.enabled=false;light.shadows=shadows?LightShadows.Soft:LightShadows.None;
            light.shadowStrength=.66f;light.shadowBias=.025f;light.shadowNormalBias=.10f;
            lights.Add(light);return light;
        }
        private Material Mat(string name,Color color,float gloss)
        {if(materials.TryGetValue(name,out var found))return found;var material=new Material(Shader.Find("Standard")){name="G03 "+name,color=color};material.SetFloat("_Glossiness",gloss);materials.Add(name,material);owned.Add(material);return material;}
        private Material Emissive(string name,Color color,float intensity)
        {var material=Mat(name,color,.16f);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*intensity);return material;}
        private GameObject Box(string name,Vector3 position,Vector3 size,Material material)
        {var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);obj.transform.localPosition=position;obj.transform.localScale=size;var collider=obj.GetComponent<Collider>();if(collider)Release(collider);obj.GetComponent<Renderer>().sharedMaterial=material;return obj;}
        private void Finish(Batch batch,string name,Material material,bool shadows=false)
        {var mesh=batch.Mesh(name);owned.Add(mesh);var renderer=MeshObject(name,mesh,material).GetComponent<MeshRenderer>();renderer.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;}
        private GameObject MeshObject(string name,Mesh mesh,Material material)
        {var obj=new GameObject(name);obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj;}
        private Transform Disc(string name,Transform parent,Vector3 position,float radius,Material material,int segments=24)
        {var vertices=new List<Vector3>{Vector3.zero};var triangles=new List<int>();for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;vertices.Add(new Vector3(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius));}for(int i=0;i<segments;i++){triangles.Add(0);triangles.Add(i+1);triangles.Add(i+2);}var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();owned.Add(mesh);var obj=new GameObject(name);obj.layer=RenderLayer;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj.transform;}
        private void Label(string text,Vector3 position,float size,Color color)
        {var obj=new GameObject("LED club lettering");obj.layer=RenderLayer;obj.transform.SetParent(sceneRoot,false);obj.transform.localPosition=position;var label=obj.AddComponent<TextMesh>();label.text=text;label.anchor=TextAnchor.MiddleCenter;label.fontSize=96;label.characterSize=size;label.color=color;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");obj.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;}
        private static Color C(uint value){return new Color(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f);}
        private static void Release(UnityEngine.Object obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
        private void OnDestroy()
        {if(SceneCamera)SceneCamera.targetTexture=null;if(TargetTexture){TargetTexture.Release();Release(TargetTexture);TargetTexture=null;}foreach(var obj in owned)if(obj)Release(obj);owned.Clear();materials.Clear();}
        private sealed class Batch
        {
            readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> triangles=new List<int>();
            public void Cube(Vector3 center,Vector3 size,Quaternion rotation)
            {Vector3[] v={new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};int[] faces={0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};for(int f=0;f<6;f++){int start=vertices.Count;for(int j=0;j<4;j++)vertices.Add(center+rotation*Vector3.Scale(v[faces[f*4+j]],size*.5f));Triangle(start,start+1,start+2);Triangle(start,start+2,start+3);}}
            public void Beam(Vector3 a,Vector3 b,float width){Vector3 d=b-a;Cube((a+b)*.5f,new Vector3(width,width,d.magnitude),Quaternion.FromToRotation(Vector3.forward,d.normalized));}
            public void Cylinder(Vector3 a,Vector3 b,float radius,int segments)
            {
                Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius,v=Vector3.Cross(axis,u).normalized*radius;int start=vertices.Count;
                for(int i=0;i<=segments;i++){float t=i*Mathf.PI*2/segments;Vector3 n=u*Mathf.Cos(t)+v*Mathf.Sin(t);vertices.Add(a+n);vertices.Add(b+n);}
                for(int i=0;i<segments;i++){int j=start+i*2;Triangle(j,j+2,j+1);Triangle(j+1,j+2,j+3);}
            }
            void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            public Mesh Mesh(string name){var mesh=new Mesh{name="G03 "+name};if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
        }
    }
}
