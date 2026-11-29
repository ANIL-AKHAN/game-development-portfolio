using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroArtDirection
    {
        const string Root="Assets/MetroDrift/", Art=Root+"Art/Art01/";
        static Font font;
        static readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        static Material M(string name,string color,float smooth=.25f,float metal=0,float emission=0)
        {
            string path=Root+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Standard")){name=name};AssetDatabase.CreateAsset(m,path);}
            m.color=C(color);m.SetFloat("_Glossiness",smooth);m.SetFloat("_Metallic",metal);
            if(emission>0){m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;m.SetColor("_EmissionColor",C(color).linear*emission);m.EnableKeyword("_EMISSION");}EditorUtility.SetDirty(m);return m;
        }
        [MenuItem("Metro Drift/Art/Apply approved station revision 01")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            if(GameObject.Find("ART01 — approved visual direction"))throw new InvalidOperationException("Art01 is already applied; edit the saved scene or use Tune lighting.");
            Directory.CreateDirectory(Art);font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var view=Object.FindAnyObjectByType<MetroPresentation>();var old=view.rider;
            var create=typeof(MetroProjectSetup).GetMethod("CreateRider",BindingFlags.NonPublic|BindingFlags.Static);
            var rider=(Transform)create.Invoke(null,null);Object.DestroyImmediate(old.gameObject);
            view.rider=rider;view.body=rider.Find("Body");view.board=rider.Find("Board pivot");view.shield=rider.Find("Shield");
            var cloth=NormalTexture();
            foreach(string name in new[]{"Jacket_Cream","Jacket_Teal","Jacket_Violet","Cargo_Indigo","Cap_Sand"}){
                var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/"+name+".mat");mat.SetTexture("_BumpMap",cloth);mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.18f);mat.SetFloat("_Glossiness",.16f);EditorUtility.SetDirty(mat);
            }
            M("Board_Mark","ed459f",.28f,0,.12f);M("Skin_Warm","b57b57",.19f);M("Shoes_Coral","df513c",.25f);M("Sole_Cream","eee3cd",.3f);
            PrefabUtility.SaveAsPrefabAsset(rider.gameObject,Root+"Prefabs/MetroSkater.prefab");
            var station=GameObject.Find("STATION — editable environment").transform;
            foreach(var filter in station.GetComponentsInChildren<MeshFilter>()){
                if(!filter.sharedMesh||filter.sharedMesh.name!="Cube")continue;
                var size=filter.transform.localScale;
                if(size.x<=0||size.y<=0||size.z<=0)continue;
                float radius=Mathf.Min(.12f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.24f);
                filter.sharedMesh=Rounded(size,radius);filter.transform.localScale=Vector3.one;
            }
            var detail=new GameObject("ART01 — approved visual direction").transform;
            Material cream=M("Station cream","d8cbbd",.26f),teal=M("Station teal","12858a",.34f,.18f),metal=M("Station metal","77818a",.47f,.7f);
            Material pink=M("ART01 pink emission","e443a7",.3f,.15f,1.4f),cyan=M("ART01 cyan emission","1ce7ed",.3f,.15f,1.1f),warm=M("ART01 warm diffuser","ffe1ad",.2f,0,1.7f);
            var floor=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Floor tiles.mat");floor.mainTexture=FloorTexture();floor.mainTextureScale=new Vector2(6,120);floor.SetFloat("_Glossiness",.43f);floor.SetFloat("_Metallic",.10f);EditorUtility.SetDirty(floor);
            M("Vault concrete","b9a4ad",.20f);M("Train glass","345462",.72f,.40f);M("Platform deck","63777c",.28f,.12f);
            for(int i=0;i<view.stationModules.Length;i++){
                var module=view.stationModules[i];var d=Group("ART01 details",module);
                Box(d,"Ceiling side neon",new Vector3(3.4f,5.8f,0),new Vector3(.1f,.1f,11.8f),pink);
                Box(d,"Train roof teal trim",new Vector3(-3.52f,3.08f,0),new Vector3(.06f,.14f,11.5f),teal);
                foreach(float z in new[]{-2.8f,2.8f}){
                    Box(d,"Door handle",new Vector3(-3.47f,1.35f,z+.22f),new Vector3(.035f,.35f,.025f),metal);
                    Box(d,"Door lower trim",new Vector3(-3.47f,.22f,z),new Vector3(.045f,.08f,.83f),metal);
                }
                foreach(var lamp in module.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Lamp"))lamp.sharedMaterial=warm;
                foreach(var back in module.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Bench back"))back.enabled=false;
                foreach(var seat in module.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Bench seat")){
                    // Existing rounded seat is one continuous piece with a curved back.
                    Box(d,"Seat curved back",seat.transform.localPosition+new Vector3(.26f,.29f,0),new Vector3(.12f,.68f,.6f),M("Bench","a595a1",.38f,.45f)).localRotation=Quaternion.Euler(0,0,-6);
                    Box(d,"Seat outer frame",seat.transform.localPosition+new Vector3(0,-.07f,0),new Vector3(.72f,.07f,.63f),metal);
                }
                Tactile(d);
                if(i%4==0){Map(d);Cabinet(d,metal);WarmLight(d,new Vector3(2.7f,3.9f,1),C("ffe0b7"),1.4f,8);}
                if(i%2==0){var sign=module.Find("KADIKÖY");if(sign){if(i%4!=0){Object.DestroyImmediate(sign.gameObject);}else Sign(sign,cyan);}}
            }
            view.overheadSigns=station.GetComponentsInChildren<TextMesh>().Where(t=>t.text=="KADIKÖY").Select(t=>t.transform.parent).ToArray();
            var stair=station.Find("Exit staircase");if(stair){foreach(float x in new[]{2.62f,3.98f}){
                Rail(detail,"Stair handrail",stair.TransformPoint(new Vector3(x,1,-.1f)),stair.TransformPoint(new Vector3(x,2.7f,4.1f)),.035f,teal);
                for(int k=0;k<4;k++)Rail(detail,"Handrail support",stair.TransformPoint(new Vector3(x,k*.4f+.1f,k)),stair.TransformPoint(new Vector3(x,k*.4f+1,k)),.025f,metal);
            }}
            var probe=new GameObject("Station reflection",typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();probe.transform.SetParent(detail);probe.transform.position=new Vector3(0,2,22);probe.size=new Vector3(14,12,100);probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;probe.resolution=128;probe.intensity=.4f;probe.boxProjection=true;
            Tune();EditorUtility.SetDirty(view);EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("METRO_ART01_READY");
        }
        [MenuItem("Metro Drift/Art/Tune lighting")]
        public static void Tune()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("b9adce");RenderSettings.ambientEquatorColor=C("c6b5b3");RenderSettings.ambientGroundColor=C("657a80");RenderSettings.ambientIntensity=.8f;
            RenderSettings.fogColor=C("a19aae");RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=145;
            var sun=GameObject.Find("Station daylight").GetComponent<Light>();sun.intensity=.65f;sun.color=C("ffead4");sun.shadowStrength=.28f;sun.shadowBias=.04f;sun.transform.rotation=Quaternion.Euler(65,-25,0);
            QualitySettings.pixelLightCount=6;QualitySettings.shadowResolution=ShadowResolution.High;
            var view=Object.FindAnyObjectByType<MetroPresentation>();view.followCamera.allowHDR=true;
            var finish=view.followCamera.GetComponent<MetroImageFinish>();if(!finish)finish=view.followCamera.gameObject.AddComponent<MetroImageFinish>();finish.finishShader=Shader.Find("Hidden/MetroDrift/Finish");finish.bloom=.17f;finish.exposure=1.02f;finish.vignette=.10f;
        }
        public static void Refine()
        {
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=GameObject.Find("ART01 — approved visual direction").transform;var view=Object.FindAnyObjectByType<MetroPresentation>();
            if(!root.Find("Ceiling composition v2")){
                Group("Ceiling composition v2",root);
                var station=GameObject.Find("STATION — editable environment").transform;station.Find("Vaulted ceiling").localPosition+=Vector3.down*1.2f;
                foreach(var module in view.stationModules){foreach(var t in module.GetComponentsInChildren<Transform>()){
                    if(t.name=="Arch segment"||t.name=="Lamp"||t.name=="Lamp housing"||t.name=="Ceiling side neon")t.localPosition+=Vector3.down*1.2f;
                    if(t.name=="Column"){t.localPosition+=Vector3.down*.6f;t.localScale=new Vector3(1,5f/6f,1);}
                }}
                foreach(var sign in view.overheadSigns)sign.localPosition+=Vector3.down*1.4f;
                var near=view.stationModules[4].Find("KADIKÖY");if(near){near.SetParent(view.stationModules[2],false);near.localPosition=new Vector3(0,4.8f,2);}
                foreach(float x in new[]{-3f,-1.5f,0,1.5f,3}){
                    float y=4.4f+2.5f*Mathf.Sqrt(1-Mathf.Pow((x+.6f)/5.6f,2))-.08f;
                    Box(root,"Longitudinal ceiling rib",new Vector3(x,y,85),new Vector3(.09f,.10f,200),M("ART01 ceiling rail","8c7f8c",.35f,.25f));
                }
            }
            RoundRoute(view);Tune();RenderSettings.ambientSkyColor=C("cec4da");RenderSettings.ambientEquatorColor=C("e0cbc1");RenderSettings.ambientGroundColor=C("84959b");RenderSettings.ambientIntensity=1;
            view.followCamera.GetComponent<MetroImageFinish>().exposure=1.08f;
            foreach(var pair in new[]{("Cargo_Indigo",new Color(1.65f,1.4f,1.65f)),("Jacket_Cream",new Color(1.12f,1.14f,1.18f)),("Jacket_Teal",new Color(1,1.2f,1.16f)),("Jacket_Violet",new Color(1.2f,1.1f,1.15f))}){
                var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/"+pair.Item1+".mat");mat.color=pair.Item2;EditorUtility.SetDirty(mat);
            }
            foreach(var label in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)){if(label.text=="KADIKÖY")label.characterSize=.070f;if(label.name=="Line number")label.characterSize=.043f;}
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        }
        public static void RoundRoute(MetroPresentation view)
        {
            var route=AssetDatabase.LoadAssetAtPath<MetroRoute>(Root+"Settings/StationRoute.asset");font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for(int i=0;i<view.courseObjects.Length;i++)if(route.items[i].kind==ItemKind.Power&&!view.courseObjects[i].Find("ART01 power mesh")){
                var parent=view.courseObjects[i];foreach(Transform child in parent)child.gameObject.SetActive(false);Power(parent,route.items[i].power);
            }
            foreach(var root in view.courseObjects){foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){
                if(filter.name=="Chip"){filter.sharedMesh=Rounded(new Vector3(.23f,.34f,.08f),.03f);filter.transform.localScale=Vector3.one;filter.transform.localRotation=Quaternion.Euler(0,0,-30);filter.GetComponent<Renderer>().sharedMaterial=M("Chip cyan","28eaf2",.45f,.35f,1.15f);}
                else if(filter.sharedMesh&&filter.sharedMesh.name=="Cube"){var size=filter.transform.localScale;filter.sharedMesh=Rounded(size,Mathf.Min(.06f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.24f));filter.transform.localScale=Vector3.one;}
            }
            if(root.name.StartsWith("Barrier")&&!root.Find("ART01 safety strips")){var g=Group("ART01 safety strips",root);foreach(float x in new[]{-.45f,-.15f,.15f,.45f})Box(g,"Diagonal warning",new Vector3(x,.9f,-.115f),new Vector3(.13f,.25f,.025f),M("Hazard dark","3e3440")).localRotation=Quaternion.Euler(0,0,-25);}
            }
        }
        static void Power(Transform parent,PowerKind kind)
        {
            var g=Group("ART01 power mesh",parent);var m=M("ART01 power "+kind,kind==PowerKind.Magnet?"ed459f":kind==PowerKind.Double?"e9bd52":"24dce6",.5f,.35f,.45f);
            var ring=Group("Collectible ring",g);ring.gameObject.AddComponent<MeshFilter>().sharedMesh=Ring(1);ring.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
            if(kind==PowerKind.Magnet){var u=Group("Magnet arc",g);u.gameObject.AddComponent<MeshFilter>().sharedMesh=Ring(.5f,.22f,.065f);u.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;u.localRotation=Quaternion.Euler(0,0,180);foreach(float x in new[]{-.22f,.22f}){Box(g,"Magnet pole",new Vector3(x,.1f,0),new Vector3(.13f,.23f,.13f),m);Box(g,"Magnet tip",new Vector3(x,.23f,0),new Vector3(.13f,.07f,.13f),M("ART01 white","f4f5ff"));}}
            else if(kind==PowerKind.Double)Text(g,"Multiplier","×2",new Vector3(0,0,-.08f),.08f,C("fff4cf"));
            else{var mesh=new Mesh{name="Shield icon"};var pts=new[]{new Vector2(-.23f,.25f),new Vector2(.23f,.25f),new Vector2(.18f,-.06f),new Vector2(0,-.28f),new Vector2(-.18f,-.06f)};var v=new List<Vector3>();foreach(float z in new[]{-.06f,.06f})foreach(var p in pts)v.Add(new Vector3(p.x,p.y,z));var tri=new List<int>();for(int i=1;i<4;i++){tri.AddRange(new[]{0,i,i+1,5,5+i+1,5+i});}for(int i=0;i<5;i++){int n=(i+1)%5;tri.AddRange(new[]{i,n,i+5,n,n+5,i+5});}mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();string path=Art+"ShieldIcon.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else Object.DestroyImmediate(mesh);var shield=Group("Shield icon",g);shield.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;shield.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;}
        }
        static Mesh Ring(float fraction,float radius=.40f,float tube=.025f)
        {
            string path=Art+$"Ring_{fraction}_{radius}_{tube}.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved)return saved;var v=new List<Vector3>();var tr=new List<int>();
            for(int i=0;i<=32;i++)for(int j=0;j<=8;j++){float a=i*Mathf.PI*2*fraction/32,b=j*Mathf.PI*2/8;v.Add(new Vector3(Mathf.Cos(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(b)*tube));}
            for(int i=0;i<32;i++)for(int j=0;j<8;j++){int k=i*9+j;tr.AddRange(new[]{k,k+9,k+1,k+1,k+9,k+10});}var m=new Mesh{name="Collectible ring"};m.SetVertices(v);m.SetTriangles(tr,0);m.RecalculateNormals();AssetDatabase.CreateAsset(m,path);return m;
        }
        static Transform Group(string name,Transform parent){var g=new GameObject(name).transform;g.SetParent(parent,false);return g;}
        static Transform Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat){var t=Group(name,p);t.localPosition=pos;t.gameObject.AddComponent<MeshFilter>().sharedMesh=Rounded(size,Mathf.Min(.065f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.24f));t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return t;}
        static Mesh Rounded(Vector3 size,float radius)
        {
            string key=$"R_{size.x:F3}_{size.y:F3}_{size.z:F3}_{radius:F3}".Replace(',','_');if(shapes.TryGetValue(key,out var cached))return cached;
            string path=Art+key+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){shapes[key]=existing;return existing;}
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();int n=4;Vector3 half=size*.5f,core=half-Vector3.one*radius;
            foreach(var normal in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                Vector3 a=Mathf.Abs(normal.y)>.5f?Vector3.right:Vector3.up,b=Vector3.Cross(normal,a);int start=vertices.Count;
                for(int y=0;y<=n;y++)for(int x=0;x<=n;x++){
                    Vector3 p=Vector3.Scale(normal+a*(x*2f/n-1)+b*(y*2f/n-1),half);
                    Vector3 c=new Vector3(Mathf.Clamp(p.x,-core.x,core.x),Mathf.Clamp(p.y,-core.y,core.y),Mathf.Clamp(p.z,-core.z,core.z));Vector3 dir=(p-c).normalized;
                    vertices.Add(c+dir*radius);normals.Add(dir);uv.Add(new Vector2(x/(float)n,y/(float)n));
                }
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){int k=start+y*(n+1)+x;triangles.AddRange(new[]{k,k+1,k+n+1,k+1,k+n+2,k+n+1});}
            }
            var mesh=new Mesh{name=key};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);shapes[key]=mesh;return mesh;
        }
        static void Rail(Transform p,string name,Vector3 from,Vector3 to,float radius,Material mat){var t=Box(p,name,(from+to)*.5f,new Vector3(radius*2,Vector3.Distance(from,to),radius*2),mat);t.up=(to-from).normalized;}
        static void WarmLight(Transform p,Vector3 pos,Color color,float intensity,float range){var t=Group("Warm station fill",p);t.localPosition=pos;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        static Texture2D SaveTexture(Texture2D t,string name,bool normal=false)
        {
            string path=Art+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D NormalTexture(){var t=new Texture2D(256,256);for(int y=0;y<256;y++)for(int x=0;x<256;x++){float a=Mathf.Sin(x*Mathf.PI*.5f)*.08f,b=Mathf.Sin(y*Mathf.PI*.5f)*.08f;t.SetPixel(x,y,new Color(.5f+a,.5f+b,1));}t.Apply();return SaveTexture(t,"FabricWeaveNormal",true);}
        static Texture2D FloorTexture(){var t=new Texture2D(256,256);for(int y=0;y<256;y++)for(int x=0;x<256;x++){bool grout=x%128<1||y%128<1;float g=(Mathf.PerlinNoise(x*.065f,y*.065f)-.5f)*.035f;var c=C((x/128+y/128)%2==0?"b9a7a6":"c9b8b3");t.SetPixel(x,y,grout?C("968d91"):new Color(c.r+g,c.g+g,c.b+g));}t.Apply();return SaveTexture(t,"PeronStone");}
        static void Text(Transform p,string name,string value,Vector3 pos,float size,Color color)
        {var g=Group(name,p);g.localPosition=pos;var t=g.gameObject.AddComponent<TextMesh>();t.font=font;t.fontSize=80;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.fontStyle=FontStyle.Bold;t.color=color;t.text=value;t.GetComponent<Renderer>().sharedMaterial=font.material;}
        static void Sign(Transform sign,Material cyan)
        {
            foreach(var child in sign.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            Box(sign,"Sign case",Vector3.zero,new Vector3(4.2f,.88f,.16f),M("Sign violet","312543",.35f));Box(sign,"Cyan lower edge",new Vector3(0,-.4f,-.10f),new Vector3(3.9f,.035f,.035f),cyan);
            Text(sign,"Label","KADIKÖY",new Vector3(-.15f,0,-.1f),.12f,C("f4f5ff"));Box(sign,"M5 badge",new Vector3(1.62f,0,-.12f),new Vector3(.58f,.55f,.035f),cyan);Text(sign,"Line number","M5",new Vector3(1.62f,0,-.15f),.075f,C("312543"));
            Box(sign,"Train icon",new Vector3(-1.68f,0,-.12f),new Vector3(.30f,.42f,.035f),M("ART01 white","f4f5ff"));Box(sign,"Train icon window",new Vector3(-1.68f,.06f,-.15f),new Vector3(.22f,.18f,.02f),M("Sign violet","312543"));
        }
        static void Map(Transform p)
        {
            var g=Group("Route map",p);g.localPosition=new Vector3(4.04f,2.3f,-2);Box(g,"Map frame",Vector3.zero,new Vector3(.08f,1.1f,1.8f),M("Station metal","77818a",.47f,.7f));Box(g,"Map paper",new Vector3(-.05f,0,0),new Vector3(.025f,.96f,1.65f),M("ART01 map paper","e7dfd3"));var mat=M("ART01 map line","12858a");
            for(int k=0;k<5;k++){float z=-.6f+k*.3f,y=(k%2==0?-.18f:.14f);Box(g,"Station dot",new Vector3(-.08f,y,z),new Vector3(.025f,.065f,.065f),mat);if(k<4)Rail(g,"Map route",new Vector3(-.08f,y,z),new Vector3(-.08f,k%2==0?.14f:-.18f,z+.3f),.012f,mat);}
        }
        static void Cabinet(Transform p,Material metal)
        {
            var g=Group("Service cabinet",p);g.localPosition=new Vector3(3.95f,1.12f,4);Box(g,"Steel door",Vector3.zero,new Vector3(.15f,2.24f,.8f),M("ART01 cabinet","9a9b92",.42f,.45f));for(int i=0;i<6;i++)Box(g,"Vent",new Vector3(-.09f,-.65f+i*.06f,0),new Vector3(.02f,.025f,.55f),metal);
            Box(g,"Warning diamond",new Vector3(-.09f,.35f,0),new Vector3(.02f,.24f,.24f),M("Safety yellow","e6b52e"));
        }
        static void Tactile(Transform p)
        {
            var v=new List<Vector3>();var tr=new List<int>();for(int row=0;row<48;row++)foreach(float x in new[]{-3.60f,-3.42f}){int k=v.Count;v.Add(new Vector3(x,.075f,-5.8f+row*.25f));for(int j=0;j<8;j++){float a=j*Mathf.PI/4;v.Add(new Vector3(x+Mathf.Cos(a)*.035f,.047f,-5.8f+row*.25f+Mathf.Sin(a)*.035f));}for(int j=0;j<8;j++)tr.AddRange(new[]{k,k+1+(j+1)%8,k+1+j});}
            string path=Art+"Tactile.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name="Tactile paving"};mesh.SetVertices(v);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,path);}var g=Group("Tactile paving dots",p);g.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("Safety yellow","e6b52e",.32f,.15f);
        }
    }
}
