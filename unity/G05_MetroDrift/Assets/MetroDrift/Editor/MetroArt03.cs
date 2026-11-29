using System;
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
 public static class MetroArt03
 {
  const string Root="Assets/MetroDrift/",Folder=Root+"Art/Art03/";
  static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
  static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/"+name+".mat");
  public static void Apply()
  {
   EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);Directory.CreateDirectory(Folder);var view=Object.FindAnyObjectByType<MetroPresentation>();
   if(!GameObject.Find("ART03 — character and lighting")){
    var marker=new GameObject("ART03 — character and lighting").transform;
    var halo=view.multiplierHalo;Vector3 hp=halo.localPosition,hs=halo.localScale;Quaternion hr=halo.localRotation;halo.SetParent(null,false);
    var old=view.rider;var rider=(Transform)typeof(MetroProjectSetup).GetMethod("CreateRider",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);Object.DestroyImmediate(old.gameObject);
    view.rider=rider;view.body=rider.Find("Body");view.board=rider.Find("Board pivot");view.shield=rider.Find("Shield");halo.SetParent(rider,false);halo.localPosition=hp;halo.localRotation=hr;halo.localScale=hs;view.multiplierHalo=halo;
    var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);shadow.name="Board contact shadow";Object.DestroyImmediate(shadow.GetComponent<Collider>());shadow.transform.SetParent(marker);shadow.transform.rotation=Quaternion.Euler(90,0,0);
    var sm=new Material(Shader.Find("Sprites/Default")){name="Art03 contact"};AssetDatabase.CreateAsset(sm,Root+"Materials/Art03 contact.mat");sm.mainTexture=MakeTexture("Contact",(x,y)=>{float r=new Vector2((x-128)/128f,(y-128)/128f).magnitude;return new Color(0,0,0,Mathf.Pow(Mathf.Clamp01(1-r),1.8f)*.6f);});shadow.GetComponent<Renderer>().sharedMaterial=sm;shadow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;view.contactShadow=shadow.transform;
    foreach(var module in view.stationModules.Where((m,i)=>i%2==0)){
     var l=new GameObject("Warm ceiling pool",typeof(Light)).GetComponent<Light>();l.transform.SetParent(module,false);l.transform.localPosition=new Vector3(0,6.18f,0);l.transform.localRotation=Quaternion.Euler(90,0,0);l.type=LightType.Spot;l.spotAngle=112;l.innerSpotAngle=75;l.range=13;l.intensity=2.3f;l.color=C("ffe5c0");l.shadows=LightShadows.None;
    }
    var rim=new GameObject("Cool character fill",typeof(Light)).GetComponent<Light>();rim.transform.SetParent(marker);rim.transform.rotation=Quaternion.Euler(25,155,0);rim.type=LightType.Directional;rim.color=C("9bd5e5");rim.intensity=.20f;rim.shadows=LightShadows.None;
    foreach(var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.name=="Bench seat"))filter.sharedMesh=Bench();
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.name=="Seat curved back"))r.enabled=false;
   }
   Tune(view);EditorUtility.SetDirty(view);EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("METRO_ART03_READY");
  }
  public static void Tune(MetroPresentation view)
  {
   foreach(var name in new[]{"Jacket_Cream","Jacket_Teal","Jacket_Violet","Cargo_Indigo","Cap_Sand"}){var m=Mat(name);m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/Art01/FabricWeaveNormal.png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.22f);m.SetFloat("_Glossiness",.20f);m.color=name=="Cargo_Indigo"?new Color(1.65f,1.40f,1.65f):name=="Jacket_Cream"?new Color(1.12f,1.14f,1.18f):name=="Jacket_Teal"?new Color(1,1.2f,1.16f):Color.white;EditorUtility.SetDirty(m);}
   Mat("Board_Mark").color=C("ed459f");Mat("Skin_Warm").color=C("b07a57");
   Mat("Knee_Pads").color=C("403847");Mat("Knee_Pads").SetFloat("_Glossiness",.30f);EditorUtility.SetDirty(Mat("Knee_Pads"));
   Mat("Floor tiles").SetFloat("_Glossiness",.60f);Mat("Floor tiles").SetFloat("_Metallic",.12f);
   Func<int,int,float> tileHeight=(x,y)=>{x=(x+256)%256;y=(y+256)%256;float edge=Mathf.Min(x%128,128-x%128,y%128,128-y%128);return Mathf.SmoothStep(0,1,edge/4);};
   var normal=MakeTexture("StoneTileNormal",(x,y)=>new Color(.5f-(tileHeight(x+1,y)-tileHeight(x-1,y))*.25f,.5f-(tileHeight(x,y+1)-tileHeight(x,y-1))*.25f,1));var ni=(TextureImporter)AssetImporter.GetAtPath(Folder+"StoneTileNormal.png");ni.textureType=TextureImporterType.NormalMap;ni.SaveAndReimport();normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"StoneTileNormal.png");Mat("Floor tiles").SetTexture("_BumpMap",normal);Mat("Floor tiles").SetFloat("_BumpScale",.35f);Mat("Floor tiles").EnableKeyword("_NORMALMAP");
   var ceiling=Mat("Vault concrete");ceiling.mainTexture=MakeTexture("CeilingPanels",(x,y)=>{float shade=((x/64+y/64)%2==0?1f:.96f);if(x%64<2||y%64<2)shade=.78f;return C("c5b7b4")*shade;});ceiling.color=Color.white;ceiling.SetFloat("_Glossiness",.24f);
   var glass=Mat("Train glass");glass.mainTexture=MakeTexture("WarmTrainGlass",(x,y)=>{float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(105,220,x));var c=Color.Lerp(C("203f4c"),C("b98c53"),t);float band=y%84<6?.55f:1;c*=band;return c;});glass.color=Color.white;glass.SetFloat("_Glossiness",.77f);glass.SetFloat("_Metallic",.28f);glass.SetTexture("_EmissionMap",glass.mainTexture);glass.SetColor("_EmissionColor",Color.white*.22f);
   foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{Root+"Materials"})){var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));if(!m||!m.HasProperty("_EmissionColor"))continue;Color e=m.GetColor("_EmissionColor");if(Mathf.Max(e.r,Mathf.Max(e.g,e.b))>.01f){m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);}}
   foreach(string name in new[]{"ART01 warm diffuser","Lamp diffuser"}){var m=Mat(name);m.color=C("fff1d8");m.SetColor("_EmissionColor",C("ffe9c4").linear*2.8f);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);}
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("a79caf");RenderSettings.ambientEquatorColor=C("a99a99");RenderSettings.ambientGroundColor=C("59666e");RenderSettings.ambientIntensity=1;
   var sun=GameObject.Find("Station daylight").GetComponent<Light>();sun.intensity=.48f;sun.shadowStrength=.48f;sun.color=C("fff0dc");QualitySettings.pixelLightCount=8;QualitySettings.shadows=ShadowQuality.All;
   var finish=view.followCamera.GetComponent<MetroImageFinish>();finish.exposure=1.05f;finish.bloom=.24f;finish.vignette=.08f;
   foreach(string name in new[]{"Skin_Warm","Board_Mark","Floor tiles","Vault concrete","Train glass"})EditorUtility.SetDirty(Mat(name));
  }
  static Texture2D MakeTexture(string name,Func<int,int,Color> pixel)
  {
   var t=new Texture2D(256,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<256;x++)t.SetPixel(x,y,pixel(x,y));t.Apply();string path=Folder+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.wrapMode=name=="Contact"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  }
  static Mesh Bench()
  {
   string path=Folder+"CurvedSeat.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
   var p=new[]{new Vector2(-.34f,0),new Vector2(.20f,0),new Vector2(.28f,.02f),new Vector2(.31f,.08f),new Vector2(.32f,.65f),new Vector2(.24f,.65f),new Vector2(.23f,.15f),new Vector2(.20f,.11f),new Vector2(-.34f,.10f)};
   var v=new System.Collections.Generic.List<Vector3>();foreach(float z in new[]{-.3f,.3f})foreach(var point in p)v.Add(new Vector3(point.x,point.y,z));var tr=new System.Collections.Generic.List<int>();int n=p.Length;
   for(int i=1;i<n-1;i++)tr.AddRange(new[]{0,i+1,i,n,n+i,n+i+1});for(int i=0;i<n;i++){int j=(i+1)%n;tr.AddRange(new[]{i,j,i+n,j,j+n,i+n});}
   mesh=new Mesh{name="Curved metal seat"};mesh.SetVertices(v);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
  }
 }
}
