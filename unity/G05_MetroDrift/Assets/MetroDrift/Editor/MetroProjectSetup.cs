using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroProjectSetup
    {
        public const string Root="Assets/MetroDrift/", ScenePath=Root+"Scenes/MetroStation.unity";
        static readonly Dictionary<string,Material> mats=new Dictionary<string,Material>();
        static Font font;
        [MenuItem("Metro Drift/Open station")]
        public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
        [MenuItem("Metro Drift/Create initial station (does not replace existing scene)")]
        public static void Create()
        {
            if(File.Exists(ScenePath)){Open();return;}
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            PlayerSettings.companyName="Demo Oyun";PlayerSettings.productName="Metro Drift";
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.defaultScreenWidth=390;PlayerSettings.defaultScreenHeight=844;
            PlayerSettings.runInBackground=false;PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.demooyun.metrodrift");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,"com.demooyun.metrodrift");
            QualitySettings.vSyncCount=0;QualitySettings.shadowDistance=45;QualitySettings.shadows=ShadowQuality.All;QualitySettings.antiAliasing=4;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.63f,.60f,.67f);
            RenderSettings.fog=true;RenderSettings.fogColor=Hex("b4a3b4");RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=40;RenderSettings.fogEndDistance=150;
            var light=new GameObject("Station daylight",typeof(Light));var l=light.GetComponent<Light>();l.type=LightType.Directional;l.intensity=1.15f;l.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(40,-25,0);
            var camera=new GameObject("Follow Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();camera.tag="MainCamera";camera.fieldOfView=57;camera.nearClipPlane=.1f;camera.farClipPlane=190;camera.backgroundColor=Hex("483552");camera.clearFlags=CameraClearFlags.SolidColor;camera.transform.position=new Vector3(-.12f,3.05f,-6.8f);camera.transform.LookAt(new Vector3(0,1.4f,11.5f));
            var scene=new GameObject("STATION — editable environment").transform;BuildStation(scene,out var modules);
            var route=ScriptableObject.CreateInstance<MetroRoute>();route.SetPrototypeRoute();AssetDatabase.CreateAsset(route,Root+"Settings/StationRoute.asset");
            var course=new GameObject("ROUTE — editable ramps and pickups").transform;var objects=new List<Transform>();
            foreach(var o in route.items){var g=CourseObject(o,course);g.name=$"{o.kind} · lane {o.lane} · {o.z}m";g.position=new Vector3(o.lane*1.872f,MetroPresentation.ItemHeight(o,1.6f),o.z*1.4f);objects.Add(g);}
            var rider=CreateRider();var presentation=new GameObject("Presentation",typeof(MetroPresentation)).GetComponent<MetroPresentation>();
            presentation.rider=rider;presentation.body=rider.Find("Body");presentation.board=rider.Find("Board pivot");presentation.shield=rider.Find("Shield");presentation.followCamera=camera;presentation.courseObjects=objects.ToArray();presentation.stationModules=modules;presentation.overheadSigns=Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Where(t=>t.text=="KADIKÖY").Select(t=>t.transform.parent).ToArray();
            var game=new GameObject("Metro Drift",typeof(MetroGame)).GetComponent<MetroGame>();game.route=route;game.presentation=presentation;BuildUI(game);
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};AssetDatabase.SaveAssets();
            Debug.Log("METRO_PROJECT_READY "+ScenePath);
        }
        public static void FinalizeImport()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Art/StationVault.asset");var updated=Vault();EditorUtility.CopySerialized(updated,old);Object.DestroyImmediate(updated);EditorUtility.SetDirty(old);
            foreach(var text in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)){text.transform.localRotation=Quaternion.identity;text.characterSize=text.transform.parent.Find("Sign case").localScale.y*.20f;}
            var view=Object.FindAnyObjectByType<MetroPresentation>();view.overheadSigns=Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Where(t=>t.text=="KADIKÖY").Select(t=>t.transform.parent).ToArray();
            foreach(var collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))Object.DestroyImmediate(collider);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        }
        [MenuItem("Metro Drift/Rebuild route from settings")]
        public static void RebuildRoute()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding the route.");
            var game=Object.FindAnyObjectByType<MetroGame>();if(!game)throw new InvalidOperationException("Open MetroStation first.");
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var parent=game.presentation.courseObjects.FirstOrDefault(t=>t)?.parent;
            if(!parent)parent=Group("ROUTE — editable ramps and pickups",null);
            foreach(var old in game.presentation.courseObjects)if(old)Object.DestroyImmediate(old.gameObject);
            var list=new List<Transform>();foreach(var o in game.route.items){var g=CourseObject(o,parent);g.name=$"{o.kind} · lane {o.lane} · {o.z}m";g.position=new Vector3(o.lane*1.872f,MetroPresentation.ItemHeight(o,1.6f),o.z*1.4f);list.Add(g);}
            game.presentation.courseObjects=list.ToArray();
            if(GameObject.Find("ART01 — approved visual direction"))MetroArtDirection.RoundRoute(game.presentation);
            if(game.presentation.neonTheme){
                MetroNeonStation.StyleRoute(game.presentation);
                MetroCityCueSetup.Apply(game.presentation,game.route);
            }
            EditorUtility.SetDirty(game.presentation);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);AssetDatabase.SaveAssets();
        }
        internal static Transform CreateRider()
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"Art/Character/metro_skater.fbx");if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Art/Character/metro_skater.fbx");if(!source)throw new Exception("FBX import failed");
            var rider=new GameObject("Skater").transform;var body=new GameObject("Body").transform;body.SetParent(rider,false);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);model.transform.SetParent(body,false);
            Bounds bounds=new Bounds();bool first=true;foreach(var r in model.GetComponentsInChildren<Renderer>()){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
            if(bounds.size.y<.01f)throw new Exception("FBX has no vertical geometry");model.transform.localScale*=2.0f/bounds.size.y;
            var pivot=new GameObject("Board pivot").transform;pivot.SetParent(rider,false);pivot.localPosition=new Vector3(0,.145f,0);
            var moving=model.GetComponentsInChildren<Transform>().Where(t=>t!=model.transform&&(t.name.StartsWith("Board_")||t.name.StartsWith("Deck_edge")||t.name.StartsWith("Truck")||t.name.StartsWith("Wheel"))).ToArray();
            foreach(var t in moving)t.SetParent(pivot,true);
            foreach(var r in rider.GetComponentsInChildren<Renderer>()){var list=r.sharedMaterials;for(int i=0;i<list.Length;i++){if(list[i])list[i]=CharacterMat(list[i].name);}r.sharedMaterials=list;if(r is SkinnedMeshRenderer sk)sk.updateWhenOffscreen=true;}
            var shield=GameObject.CreatePrimitive(PrimitiveType.Sphere);shield.name="Shield";shield.transform.SetParent(rider,false);shield.transform.localPosition=new Vector3(0,1.05f,0);shield.transform.localScale=new Vector3(1.6f,2.5f,1.7f);Object.DestroyImmediate(shield.GetComponent<Collider>());
            var shieldMat=Mat("Shield","43dce8");shieldMat.SetFloat("_Mode",3);shieldMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);shieldMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);shieldMat.SetInt("_ZWrite",0);shieldMat.EnableKeyword("_ALPHABLEND_ON");shieldMat.renderQueue=3000;var c=shieldMat.color;c.a=.12f;shieldMat.color=c;shield.GetComponent<Renderer>().sharedMaterial=shieldMat;shield.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(rider.gameObject,Root+"Prefabs/MetroSkater.prefab");return rider;
        }
        static Material CharacterMat(string n)
        {
            n=n.Replace(" (Instance)","");string color="ffffff";
            var colors=new Dictionary<string,string>{{"Jacket_Cream","d1b891"},{"Jacket_Teal","066366"},{"Jacket_Violet","4f1f6e"},{"Cargo_Indigo","131426"},{"Skin_Warm","a16642"},{"Hair_Chestnut","110603"},{"Shoes_Coral","db2b1a"},{"Sole_Cream","d9d1b0"},{"Board_Grip","0e0a1a"},{"Board_Laminate","7a3b1a"},{"Accent_Cyan","03bac7"},{"Truck_Metal","3b4552"},{"Knee_Pads","130f16"},{"Cap_Sand","ba996b"},{"Stitch_Thread","9e8c70"}};
            if(colors.ContainsKey(n))color=colors[n];var m=Mat(n,color);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/Textures/"+n+".png");if(texture){m.mainTexture=texture;m.color=Color.white;m.SetFloat("_Glossiness",.12f);}return m;
        }
        static Material Mat(string name,string hex)
        {
            if(mats.TryGetValue(name,out var existing))return existing;string path=Root+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Standard")){name=name,color=Hex(hex)};m.SetFloat("_Glossiness",.22f);AssetDatabase.CreateAsset(m,path);}mats[name]=m;return m;
        }
        static Color Hex(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        static Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static Transform Box(Transform parent,string name,Vector3 pos,Vector3 size,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());return g.transform;}
        static void BuildStation(Transform parent,out Transform[] modules)
        {
            Material cream=Mat("Station cream","ddd0ba"),teal=Mat("Station teal","087f86"),metal=Mat("Station metal","59656a"),pink=Mat("Station neon pink","e93b9d"),gold=Mat("Safety yellow","e6b52e");
            var floor=Mat("Floor tiles","ffffff");floor.mainTexture=TileTexture("FloorTiles","d2c6ba","c5b8ad",false);floor.mainTextureScale=new Vector2(10,180);
            Box(parent,"Tiled platform",new Vector3(0,-.12f,86),new Vector3(9,.24f,200),floor);
            var wall=Mat("Ceramic tiles","ffffff");wall.mainTexture=TileTexture("WallTiles","e0d7c8","c1b8ac",true);wall.mainTextureScale=new Vector2(120,8);
            Box(parent,"Ceramic wall",new Vector3(4.2f,3.2f,86),new Vector3(.18f,6.4f,200),wall);Box(parent,"Teal skirting",new Vector3(4.08f,.65f,86),new Vector3(.06f,1.3f,200),teal);Box(parent,"Neon wayfinding",new Vector3(4.04f,3.45f,86),new Vector3(.07f,.09f,200),pink);
            Box(parent,"Tactile edge",new Vector3(-3.5f,.015f,86),new Vector3(.36f,.06f,200),gold);
            var roof=Group("Vaulted ceiling",parent);MeshFilter mf=roof.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=Vault();roof.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat("Vault concrete","a995a1");AssetDatabase.CreateAsset(mf.sharedMesh,Root+"Art/StationVault.asset");
            var list=new List<Transform>();for(int i=0;i<13;i++){
                var m=Group("Peron module "+i,parent);m.localPosition=new Vector3(0,0,i*12);list.Add(m);
                Box(m,"Column",new Vector3(3.6f,3.6f,1),new Vector3(.4f,7.2f,.55f),cream);Box(m,"Column base",new Vector3(3.6f,.6f,1),new Vector3(.44f,1.2f,.59f),teal);Box(m,"Column pink band",new Vector3(3.6f,3.15f,1),new Vector3(.44f,.28f,.59f),pink);
                Box(m,"Lamp housing",new Vector3(0,7.73f,0),new Vector3(.65f,.18f,2.6f),metal);Box(m,"Lamp",new Vector3(0,7.61f,0),new Vector3(.48f,.06f,2.35f),Mat("Lamp diffuser","fff2d3"));
                Box(m,"Train carriage",new Vector3(-5,1.5f,0),new Vector3(2.7f,3.4f,11.6f),cream);Box(m,"Train teal skirt",new Vector3(-3.62f,.65f,0),new Vector3(.05f,1.25f,11.6f),teal);
                for(int j=0;j<4;j++){float z=-4+j*2.65f;Box(m,"Window trim",new Vector3(-3.61f,2.05f,z),new Vector3(.07f,1.1f,1.65f),metal);Box(m,"Train window",new Vector3(-3.56f,2.05f,z),new Vector3(.04f,.92f,1.45f),Mat("Train glass","344b59"));}
                foreach(float z in new[]{-2.8f,2.8f}){Box(m,"Door",new Vector3(-3.53f,1.52f,z),new Vector3(.035f,2.7f,.85f),cream);Box(m,"Door glass",new Vector3(-3.5f,2,z),new Vector3(.02f,.9f,.63f),Mat("Train glass","344b59"));}
                if(i%2==0){foreach(float z in new[]{-1.1f,-.35f,.35f,1.1f}){Box(m,"Bench seat",new Vector3(3.6f,.82f,z),new Vector3(.7f,.12f,.6f),Mat("Bench","a78c97"));Box(m,"Bench back",new Vector3(3.88f,1.12f,z),new Vector3(.1f,.65f,.6f),mats["Bench"]);}Box(m,"Bench leg",new Vector3(3.6f,.4f,0),new Vector3(.1f,.7f,2.8f),metal);
                    Sign(m,"KADIKÖY",new Vector3(0,6.2f,2),3.4f,.8f);}
                // Concrete arch segments are individual scene objects for direct editing.
                for(int j=0;j<24;j++){float a=j*Mathf.PI/24,b=(j+1)*Mathf.PI/24;Vector3 p=new Vector3(-.6f+5.6f*Mathf.Cos(a),5.6f+2.5f*Mathf.Sin(a),0),q=new Vector3(-.6f+5.6f*Mathf.Cos(b),5.6f+2.5f*Mathf.Sin(b),0);var rib=Box(m,"Arch segment",(p+q)*.5f,new Vector3(.14f,Vector3.Distance(p,q)+.04f,.2f),cream);rib.up=(q-p).normalized;}
            }
            modules=list.ToArray();var stair=Group("Exit staircase",parent);stair.localPosition=new Vector3(0,0,35);for(int i=0;i<11;i++)Box(stair,"Step "+i,new Vector3(3.3f,i*.075f+.075f,i*.39f),new Vector3(1.4f,i*.15f+.15f,.39f),cream);Sign(stair,"ÇIKIŞ ↑",new Vector3(3.2f,3.2f,4),1.6f,.55f);
        }
        static Texture2D TileTexture(string name,string a,string b,bool wall)
        {
            var t=new Texture2D(128,128);Color c=Hex(a),d=Hex(b);for(int y=0;y<128;y++)for(int x=0;x<128;x++){bool grout=x%32<1||y%32<1;t.SetPixel(x,y,grout?d:wall?c:((x/32+y/32)%2==0?c:d));}t.Apply();string path=Root+"Art/Textures/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Mesh Vault()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();for(int i=0;i<=40;i++){float a=i*Mathf.PI/40;for(int j=0;j<2;j++){v.Add(new Vector3(-.6f+5.6f*Mathf.Cos(a),5.6f+2.5f*Mathf.Sin(a),j==0?-15:190));uv.Add(new Vector2(i/8f,j*80));}}
            for(int i=0;i<40;i++){int k=i*2;tris.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}var m=new Mesh{name="Station vault"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static Transform CourseObject(RouteItem o,Transform parent)
        {
            var g=Group(o.kind.ToString(),parent);Material gold=Mat("Safety yellow","e6b52e"),deck=Mat("Platform deck","657b81");
            if(o.kind==ItemKind.Platform){float h=o.height*1.6f,r=o.ramp*1.4f,end=o.length*1.4f,w=1.647f;var mesh=new Mesh{name="Ramp solid"};
                mesh.vertices=new[]{new Vector3(-w/2,0,0),new Vector3(w/2,0,0),new Vector3(-w/2,h,r),new Vector3(w/2,h,r),new Vector3(-w/2,h,end),new Vector3(w/2,h,end),new Vector3(-w/2,0,end),new Vector3(w/2,0,end)};
                mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5,0,6,2,2,6,4,1,3,7,3,5,7,4,6,5,5,6,7,0,1,6,1,7,6};mesh.RecalculateNormals();mesh.RecalculateBounds();string meshPath=Root+"Art/Ramp_"+o.z+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(existing);}else AssetDatabase.CreateAsset(mesh,meshPath);g.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=deck;
                foreach(float x in new[]{-w/2+.03f,w/2-.03f})Box(g,"Safety rail",new Vector3(x,h+.025f,(r+end)/2),new Vector3(.06f,.05f,end-r),gold);
                for(float z=.7f;z<r;z+=1.2f){var rib=Box(g,"Ramp rib",new Vector3(0,z/r*h+.025f,z),new Vector3(w,.04f,.12f),gold);rib.localRotation=Quaternion.Euler(-Mathf.Atan(h/r)*Mathf.Rad2Deg,0,0);}
            }else if(o.kind==ItemKind.Coin){var c=GameObject.CreatePrimitive(PrimitiveType.Sphere);c.name="Chip";c.transform.SetParent(g,false);c.transform.localScale=new Vector3(.3f,.3f,.12f);c.GetComponent<Renderer>().sharedMaterial=Mat("Chip cyan","28eaf2");Object.DestroyImmediate(c.GetComponent<Collider>());}
            else if(o.kind==ItemKind.Power){string label=o.power==PowerKind.Magnet?"∩":o.power==PowerKind.Double?"×2":"◆";Sign(g,label,Vector3.zero,.65f,.65f);}
            else if(o.kind==ItemKind.Barrier){foreach(float x in new[]{-.55f,.55f})Box(g,"Barrier post",new Vector3(x,.5f,0),new Vector3(.12f,1,.2f),gold);Box(g,"Barrier bar",new Vector3(0,.9f,0),new Vector3(1.4f,.27f,.2f),gold);}
            else if (o.kind == ItemKind.Tunnel || o.kind == ItemKind.Overhead) BuildLowOpening(g, o);
            else if (o.kind == ItemKind.LuggageCart) BuildLuggageCart(g, o);
            else {Box(g,"Maintenance crate",new Vector3(0,o.height*.8f,0),new Vector3(1.3f,o.height*1.6f,.65f),gold);for(int i=0;i<4;i++){var stripe=Box(g,"Warning stripe",new Vector3(-.45f+i*.3f,.85f,-.34f),new Vector3(.13f,.5f,.02f),Mat("Hazard dark","3e3440"));stripe.localRotation=Quaternion.Euler(0,0,-25);}}
            return g;
        }
        static void Sign(Transform parent,string label,Vector3 pos,float w,float h)
        {
            var g=Group(label,parent);g.localPosition=pos;Box(g,"Sign case",Vector3.zero,new Vector3(w,h,.08f),Mat("Sign violet","312543"));var t=new GameObject("Label",typeof(TextMesh)).GetComponent<TextMesh>();t.transform.SetParent(g,false);t.transform.localPosition=new Vector3(0,0,-.051f);t.transform.localRotation=Quaternion.identity;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.font=font;t.fontSize=70;t.characterSize=h*.20f;t.color=Hex("f4f5ff");t.text=label;t.GetComponent<Renderer>().sharedMaterial=font.material;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=offsetMin;r.offsetMax=offsetMax;return r;}
        static Image Panel(string name,Transform p,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi,string hex){var r=Rect(name,p,min,max,lo,hi);var image=r.gameObject.AddComponent<Image>();image.color=Hex(hex);return image;}
        static Text Label(string name,Transform p,string text,int size,TextAnchor align=TextAnchor.MiddleCenter){var r=Rect(name,p,Vector2.zero,Vector2.one,new Vector2(8,4),new Vector2(-8,-4));var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=text;t.color=Hex("f4f5ff");t.alignment=align;t.raycastTarget=false;return t;}
        static Button Button(string name,Transform p,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi,string text,out Text label){var image=Panel(name,p,min,max,lo,hi,"087f86");var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;label=Label("Label",image.transform,text,18);return b;}
        static void BuildUI(MetroGame game)
        {
            var canvas=new GameObject("HUD — editable canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(390,844);scaler.matchWidthOrHeight=0;
            var safe=Rect("Safe area",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);game.safeArea=safe;
            var score=Panel("Score",safe,new Vector2(0,1),new Vector2(0,1),new Vector2(12,-78),new Vector2(99,-12),"3d294f");game.scoreText=Label("Score value",score.transform,"0",25);
            var chips=Panel("Chips",safe,new Vector2(1,1),new Vector2(1,1),new Vector2(-88,-78),new Vector2(-12,-12),"3d294f");game.chipsText=Label("Chip value",chips.transform,"0",23);
            var journey=Panel("Journey",safe,new Vector2(0,1),new Vector2(1,1),new Vector2(110,-64),new Vector2(-98,-12),"483552");game.journeyText=Label("Distance",journey.transform,"BİTİŞE 360 m",13);
            var pr=Rect("Route progress",journey.transform,new Vector2(0,0),new Vector2(1,0),new Vector2(8,4),new Vector2(-8,8));var bg=pr.gameObject.AddComponent<Image>();bg.color=Hex("75618f");var fill=Panel("Fill",pr,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,"22e0eb");fill.raycastTarget=false;game.progress=pr.gameObject.AddComponent<Slider>();game.progress.fillRect=fill.rectTransform;game.progress.interactable=false;game.progress.transition=Selectable.Transition.None;
            game.pauseButton=Button("Pause",safe,new Vector2(1,1),new Vector2(1,1),new Vector2(-60,-136),new Vector2(-12,-88),"Ⅱ",out _);
            var power=Rect("Powers",safe,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-124),new Vector2(-68,-88));game.powerText=Label("Power timers",power,"",12,TextAnchor.UpperLeft);game.powerText.color=Hex("22e0eb");
            var overlay=Panel("Menu overlay",safe,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,"241b32");var c=overlay.color;c.a=.92f;overlay.color=c;game.menu=overlay.gameObject;
            var sheet=Rect("Sheet",overlay.transform,new Vector2(0,.14f),new Vector2(1,.86f),new Vector2(28,0),new Vector2(-28,0));
            var title=Rect("Title",sheet,new Vector2(0,.64f),Vector2.one,Vector2.zero,Vector2.zero);game.titleText=Label("Title text",title,"METRO\nDRIFT.",42,TextAnchor.MiddleLeft);game.titleText.fontStyle=FontStyle.Bold;
            var message=Rect("Message",sheet,new Vector2(0,.20f),new Vector2(1,.64f),Vector2.zero,Vector2.zero);game.messageText=Label("Instructions",message,"",17,TextAnchor.MiddleLeft);
            game.actionButton=Button("Action",sheet,Vector2.zero,new Vector2(1,.16f),Vector2.zero,Vector2.zero,"KOŞUYA BAŞLA →",out game.actionText);
            BuildPowerChoice(game);
        }
    }
}
