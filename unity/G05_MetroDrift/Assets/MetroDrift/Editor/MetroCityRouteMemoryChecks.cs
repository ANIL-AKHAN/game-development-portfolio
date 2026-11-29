// P6 real-frame resource lifetime gate. Run only through the root's Unity process.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 [InitializeOnLoad] public static class MetroCityRouteMemoryChecks
 {
  const string Key="MetroDrift.QA.P6Memory";
  [Serializable] sealed class Entry {public int id;public string name,owners;}
  [Serializable] sealed class Sample
  {
   public float distance;public long chunk,catalogLookups;public string environment;
   public int meshes,materials,gameObjects,routePoolCreated,setpieceChildren;
   public Entry[] addedMeshes,removedMeshes,addedMaterials,removedMaterials;
  }
  [Serializable] sealed class Report
  {
   public string utc,unityVersion,error,scope="64 real warm-up chunks; three actual frame ends before baseline/every measured seam;400 real measured seams. No device/FPS claim.";
   public bool success;public Sample baseline;public Sample[] samples;public string[] errors;
  }
  static MetroGame game;static MetroCitySetpieceView pieces;static bool oldQa;
  static int stage,waitFrame,advanceFrame=-1;static float checkpoint,finish;static double began;
  static readonly HashSet<MetroOutdoorStation.Environment> warmedEnvironments=new HashSet<MetroOutdoorStation.Environment>();
  static Dictionary<int,Entry> baseMeshes,baseMaterials;
  static int[] roots;static Sample baseline;static readonly List<Sample> samples=new List<Sample>();static readonly List<string> errors=new List<string>();
  static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));
  static MetroCityRouteMemoryChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void Run()
  {
   stage=0;advanceFrame=-1;samples.Clear();errors.Clear();warmedEnvironments.Clear();game=null;baseline=null;
   SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();
  }
  static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
  static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
  static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
  static void Tick()
  {
   try
   {
    if(EditorApplication.timeSinceStartup-began>1200)throw new TimeoutException("P6 actual-frame memory gate exceeded1200seconds");
    if(!EditorApplication.isPlaying)return;
    if(stage==0)
    {
     game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.presentation)return;
     oldQa=game.QaMode;game.QaMode=true;
     Need(!Application.isBatchMode||AudioListener.volume==0,"P6 batch initialization audio leaked");
     game.Product.UseTestStore(Path.Combine(Path.GetTempPath(),"MetroDrift-P6-memory-"+Guid.NewGuid().ToString("N")),"{\"wallet\":0,\"best\":0}");
     game.Product.OpenHome();game.StartProductRun(MetroCityRouteRules.Definition(12345,120000,2));
     game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
     pieces=game.presentation.GetComponent<MetroCitySetpieceView>();Need(pieces&&pieces.CreatedRoots==9,"P6 memory requires actual serialized nine roots");
     roots=Enumerable.Range(0,9).Select(i=>pieces.Root(i/3,i%3).GetInstanceID()).ToArray();
     checkpoint=64*120;finish=(64+400)*120;stage=1;
    }
    if(stage==1||stage==3)
    {
     if(Time.frameCount==advanceFrame)return;
     if(stage==1&&advanceFrame>=0)warmedEnvironments.Add(MetroOutdoorStation.EnvironmentAt(game.Run,game.Run.Distance));
     advanceFrame=Time.frameCount;
     int budget=300;
     while(game.Run.Distance<checkpoint&&budget-->0)
     {
      var previous=Window(game.Run.Distance);long lookup=pieces.CatalogLookups;
      MetroCityRouteRules.Drive(game.Run);game.Advance(1f/30);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
      Need(game.Run.Phase==RunPhase.Running,"P6 memory real route ended at"+game.Run.Distance+": "+game.Run.Reason);
      Need(pieces.CatalogLookups-lookup==Window(game.Run.Distance).Count(c=>!previous.Contains(c)),"P6 actual cache misses differ from new absolute chunk entries");
      Need(pieces.CreatedRoots==9&&pieces.ActiveRoots<=3,"P6 actual root budget changed at chunk"+(long)(game.Run.Distance/120));
     }
     if(game.Run.Distance<checkpoint)return;
     Canvas.ForceUpdateCanvases();waitFrame=Time.frameCount;stage=stage==1?2:4;return;
    }
    if(Time.frameCount-waitFrame<3)return;
    if(stage==2)
    {
     // All four environments and complete rev2 bags have really rendered before
     // the baseline. Deferred Destroy is allowed to finish; no forced GC/unload.
     baseMeshes=Entries<Mesh>();baseMaterials=Entries<Material>();baseline=Snapshot();
     Need(warmedEnvironments.Count==4,"Warm-up did not actually render all four existing environments");
     checkpoint+=120;stage=3;return;
    }
    if(stage==4)
    {
     var sample=Snapshot();samples.Add(sample);
     Need(sample.meshes==baseline.meshes&&sample.materials==baseline.materials&&sample.gameObjects==baseline.gameObjects&&
      sample.setpieceChildren==baseline.setpieceChildren&&sample.routePoolCreated==baseline.routePoolCreated,
      "P6 post-frame resource count changed at chunk="+sample.chunk+" environment="+sample.environment+
      " meshes="+baseline.meshes+"→"+sample.meshes+" materials="+baseline.materials+"→"+sample.materials+
      " gameObjects="+baseline.gameObjects+"→"+sample.gameObjects+" routePool="+baseline.routePoolCreated+"→"+sample.routePoolCreated+
      " children="+baseline.setpieceChildren+"→"+sample.setpieceChildren+"; added meshes="+
      string.Join(" | ",sample.addedMeshes.Select(e=>e.id+":"+e.name+" owners="+e.owners))+"; added materials="+
      string.Join(" | ",sample.addedMaterials.Select(e=>e.id+":"+e.name+" owners="+e.owners)));
     for(int i=0;i<9;i++)Need(pieces.Root(i/3,i%3).GetInstanceID()==roots[i],"P6 setpiece root instance replaced");
     if(game.Run.Distance>=finish){Finish(null);return;}
     checkpoint=Mathf.Min(finish,checkpoint+120);stage=3;
    }
   }
   catch(Exception e){Finish(e);}
  }
  static HashSet<long> Window(float distance)
  {var set=new HashSet<long>();long first=(long)Math.Floor(Math.Max(0,distance-MetroRouteStream.Behind)/120),last=(long)Math.Floor((distance+125)/120);for(long c=first;c<=last;c++)set.Add(c);return set;}
  static Dictionary<int,Entry> Entries<T>() where T:Object
  {return Resources.FindObjectsOfTypeAll<T>().ToDictionary(o=>o.GetInstanceID(),o=>new Entry{id=o.GetInstanceID(),name=o.name,owners=AssetDatabase.GetAssetPath(o)});}
  static Entry[] Added<T>(Dictionary<int,Entry> current,Dictionary<int,Entry> previous) where T:Object
  {
   var added=current.Where(kv=>!previous.ContainsKey(kv.Key)).Select(kv=>kv.Value).ToArray();
   if(added.Length==0)return added;
   var objects=Resources.FindObjectsOfTypeAll<T>().ToDictionary(o=>o.GetInstanceID());
   foreach(var entry in added)if(objects.TryGetValue(entry.id,out var resource))entry.owners=Owners(resource);
   return added;
  }
  static string PathOf(Transform t){string s=t.name;while(t.parent){t=t.parent;s=t.name+"/"+s;}return s;}
  static string Owners(Object resource)
  {
   var names=new List<string>();string asset=AssetDatabase.GetAssetPath(resource);if(!string.IsNullOrEmpty(asset))names.Add("asset:"+asset);
   if(resource is Mesh mesh)
   {
    foreach(var f in Resources.FindObjectsOfTypeAll<MeshFilter>())if(f.sharedMesh==mesh)names.Add("MeshFilter:"+PathOf(f.transform));
    foreach(var skin in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>())if(skin.sharedMesh==mesh)names.Add("SkinnedMeshRenderer:"+PathOf(skin.transform));
   }
   if(resource is Material material)
   {
    foreach(var renderer in Resources.FindObjectsOfTypeAll<Renderer>())if(renderer.sharedMaterials.Contains(material))names.Add("Renderer:"+PathOf(renderer.transform));
    foreach(var graphic in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Graphic>())if(graphic.material==material)names.Add("Graphic:"+PathOf(graphic.transform));
   }
   return names.Count==0?"No serialized renderer/graphic/asset owner found":string.Join(";",names.Distinct());
  }
  static Sample Snapshot()
  {
   var meshes=Entries<Mesh>();var materials=Entries<Material>();
   return new Sample{distance=game.Run.Distance,chunk=(long)Math.Floor(game.Run.Distance/120),environment=MetroOutdoorStation.EnvironmentAt(game.Run,game.Run.Distance).ToString(),
    catalogLookups=pieces.CatalogLookups,meshes=meshes.Count,materials=materials.Count,gameObjects=Resources.FindObjectsOfTypeAll<GameObject>().Length,
    routePoolCreated=game.presentation.RoutePool.CreatedCount,setpieceChildren=Enumerable.Range(0,9).Sum(i=>pieces.Root(i/3,i%3).GetComponentsInChildren<Transform>(true).Length),
    addedMeshes=Added<Mesh>(meshes,baseMeshes),removedMeshes=baseMeshes.Where(kv=>!meshes.ContainsKey(kv.Key)).Select(kv=>kv.Value).ToArray(),
    addedMaterials=Added<Material>(materials,baseMaterials),removedMaterials=baseMaterials.Where(kv=>!materials.ContainsKey(kv.Key)).Select(kv=>kv.Value).ToArray()};
  }
  static void Finish(Exception exception)
  {
   SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
   if(exception!=null)errors.Add(exception.ToString());
   if(game){if(Application.isBatchMode&&AudioListener.volume!=0)errors.Add("P6 memory final batch audio leaked");game.QaMode=oldQa;}
   Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"p6-route-memory-results.json"),JsonUtility.ToJson(new Report
    {utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,success=errors.Count==0,error=exception?.ToString(),baseline=baseline,samples=samples.ToArray(),errors=errors.ToArray()},true));
   if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
  }
 }
}
#endif
