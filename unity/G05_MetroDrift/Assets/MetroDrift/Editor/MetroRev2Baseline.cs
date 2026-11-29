using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 // DRAFT outside Assets. Root installs only after E2 gate, BEFORE E3 Runtime edits.
 [InitializeOnLoad] public static class MetroRev2Baseline
 {
  const string Key="MetroDrift.QA.PreE3Oracle";static double began;static int frame=-1;static bool busy;
  static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA","e3-prechange-baseline"));
  [Serializable] public sealed class ItemDto
  {public int kind,power,lane,z,y,height,length,ramp,templateIndex;public long instanceId;public bool collected,passed,hit,grindUsed,wallRideUsed;}
  [Serializable] public sealed class ChunkDto
  {public int revision,seed,pattern,variant;public long chunk;public string bytesBase64,sha256;public ItemDto[] items;}
  [Serializable] public sealed class DefinitionDto
  {public string origin,id,title,hash,compatibility,payloadGzipBase64,compatibilityGzipBase64,itemBytesBase64;public int mode,revision,seed,career,family,length,speedCap,firstPower,interval,reward,goal,goalTarget;public int[] powers;}
  [Serializable] public sealed class DailyDto{public int key,revision,seed;public string id;}
  [Serializable] public sealed class SourceDto{public string path,sha256;}
  [Serializable] public sealed class Baseline
  {public bool success;public string utc,unityVersion,normalProfileBefore,normalProfileAfter,contentRevision;public int chunkCount,definitionCount,seedCount,chunksPerSeed,currentGhostNamespace;public string legacyGhostDirectory,currentGhostDirectory,legacyEndlessSlot,currentEndlessSlot;public int[] seeds;public string[] errors;public SourceDto[] sources;public ChunkDto[] chunks;public DefinitionDto[] definitions;public DailyDto[] daily;}
  static MetroRev2Baseline(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void Capture(){if(Directory.Exists(Output))throw new IOException("Prechange oracle output already exists; never overwrite it with E3 sources");SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
  static void Attach(){began=EditorApplication.timeSinceStartup;frame=-1;busy=false;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
  static void Tick(){if(busy)return;if(EditorApplication.timeSinceStartup-began>300){Done(null,new TimeoutException("Prechange oracle startup timed out"));return;}if(!EditorApplication.isPlaying)return;var game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.presentation)return;game.QaMode=true;if(frame<0){frame=Time.frameCount;return;}if(Time.frameCount<frame+3){EditorApplication.QueuePlayerLoopUpdate();return;}busy=true;Baseline baseline=null;try{baseline=Export(game);Done(baseline,null);}catch(Exception error){Done(baseline,error);}}
  static void Require(bool value,string message){if(!value)throw new InvalidDataException(message);}
  static int Bits(float value)=>BitConverter.SingleToInt32Bits(value);
  static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  static string Gzip(byte[] bytes){using(var memory=new MemoryStream()){using(var zip=new GZipStream(memory,System.IO.Compression.CompressionLevel.Optimal,true))zip.Write(bytes,0,bytes.Length);return Convert.ToBase64String(memory.ToArray());}}
  static string Files(string directory){if(!Directory.Exists(directory))return "absent";return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks+":"+Hash(File.ReadAllBytes(x))));}
  public static ItemDto Item(RouteItem i)=>new ItemDto{kind=(int)i.kind,power=(int)i.power,lane=i.lane,z=Bits(i.z),y=Bits(i.y),height=Bits(i.height),length=Bits(i.length),ramp=Bits(i.ramp),templateIndex=i.templateIndex,instanceId=i.instanceId,collected=i.collected,passed=i.passed,hit=i.hit,grindUsed=i.grindUsed,wallRideUsed=i.wallRideUsed};
  public static byte[] Items(RouteItem[] items)
  {
   using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){writer.Write(items.Length);foreach(var i in items){writer.Write((int)i.kind);writer.Write((int)i.power);writer.Write(i.lane);writer.Write(i.z);writer.Write(i.y);writer.Write(i.height);writer.Write(i.length);writer.Write(i.ramp);writer.Write(i.templateIndex);writer.Write(i.instanceId);writer.Write(i.collected);writer.Write(i.passed);writer.Write(i.hit);writer.Write(i.grindUsed);writer.Write(i.wallRideUsed);}writer.Flush();return stream.ToArray();}
  }
  static MetroRunDefinition Copy(MetroRunDefinition d,int seed,int revision)=>new MetroRunDefinition(d.Id,d.Title,d.Mode,d.CareerIndex,d.Family,d.Length,d.FirstClearReward,d.Items,d.PowerDistances,seed,d.FirstPowerDistance,d.PowerInterval,d.SpeedCap,d.Goal,d.GoalTarget,revision);
  static MetroRunDefinition Daily(MetroRoute route,int key,int revision)
  {
   int seed=MetroDailyRoute.Seed(key,revision);var items=new List<RouteItem>();for(int chunk=0;chunk<12;chunk++)items.AddRange(MetroChunkCatalog.Create(route,MetroChunkCatalog.PatternAt(seed,chunk,revision),chunk,revision,seed));items.Sort((a,b)=>a.z.CompareTo(b.z));var powers=new List<float>();for(float gate=105;gate<=1440-60;gate+=240)powers.Add(gate);return new MetroRunDefinition(MetroDailyRoute.Id(key,revision),"Günlük Hat",MetroMode.Daily,-1,0,1440,0,items.ToArray(),powers.ToArray(),seed,speedCap:18,routeRevision:revision);
  }
  static DefinitionDto Definition(MetroGame game,MetroRunDefinition d,string origin,SkinnedMeshRenderer skin)
  {
   var run=new MetroRun(game.route,d);byte[] payload=MetroRev2FrozenPayload.Build(run,game.presentation,skin),compatible=MetroRev2FrozenPayload.BuildCompatibility(run,game.presentation,skin);
   string hash=Hash(payload),compatibility=Hash(compatible);Require(hash==MetroGhostFingerprint.Build(run,game.presentation,skin)&&compatibility==MetroGhostFingerprint.BuildCompatibility(run,game.presentation,skin),"Independent frozen binary payload differs from production fingerprint before E3: "+d.Id);
   return new DefinitionDto{origin=origin,id=d.Id,title=d.Title,hash=hash,compatibility=compatibility,payloadGzipBase64=Gzip(payload),compatibilityGzipBase64=Gzip(compatible),itemBytesBase64=Convert.ToBase64String(Items(d.Items)),mode=(int)d.Mode,revision=d.RouteRevision,seed=d.Seed,career=d.CareerIndex,family=d.Family,length=Bits(d.Length),speedCap=Bits(d.SpeedCap),firstPower=Bits(d.FirstPowerDistance),interval=Bits(d.PowerInterval),reward=d.FirstClearReward,goal=(int)d.Goal,goalTarget=Bits(d.GoalTarget),powers=d.PowerDistances.Select(Bits).ToArray()};
  }
  static Baseline Export(MetroGame game)
  {
   Require(MetroCityChunks.Revision==2&&MetroGhostStore.CurrentNamespaceRevision==2,"Capture MUST precede E3 source changes");Require(!Application.isBatchMode||AudioListener.volume==0,"Batch not muted");
   var baseline=new Baseline{success=false,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,contentRevision=MetroGhostFingerprint.ContentRevision,seedCount=100,chunksPerSeed=40,currentGhostNamespace=MetroGhostStore.CurrentNamespaceRevision,normalProfileBefore=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))};
   var skin=game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.bones.Length==13);Require(skin,"Actual source13-bone skin absent");
   baseline.seeds=Enumerable.Range(0,100).Select(i=>i==0?0:i==1?1:i==2?-1:i==3?int.MinValue:i==4?int.MaxValue:unchecked(i*104729^(int)0xa341316cu)).ToArray();
   var chunks=new List<ChunkDto>();foreach(int revision in new[]{1,2})foreach(int seed in baseline.seeds)for(int chunk=0;chunk<40;chunk++){int pattern=MetroChunkCatalog.PatternAt(seed,chunk,revision);var items=MetroChunkCatalog.Create(game.route,pattern,chunk,revision,seed);byte[] bytes=Items(items);chunks.Add(new ChunkDto{revision=revision,seed=seed,pattern=pattern,variant=MetroCityChunks.VariantAt(seed,chunk),chunk=chunk,bytesBase64=Convert.ToBase64String(bytes),sha256=Hash(bytes),items=items.Select(Item).ToArray()});}
   var definitions=new List<DefinitionDto>();for(int career=0;career<MetroProductCatalog.CareerCount;career++){var d=MetroProductCatalog.Career(game.route,career);definitions.Add(Definition(game,d,"actual Career catalog",skin));definitions.Add(Definition(game,Copy(d,d.Seed,2),"explicit revision2 metadata compatibility probe; not an authored Career mode",skin));}
   var endless=MetroProductCatalog.Endless(game.route,0);foreach(int revision in new[]{1,2})foreach(int seed in baseline.seeds)definitions.Add(Definition(game,Copy(endless,seed,revision),revision==2?"actual preE3 Endless revision2":"explicit retained Endless revision1 contract",skin));
   var days=new List<DailyDto>();for(int offset=-49;offset<=50;offset++){int key=MetroDailyRoute.DayKey(new DateTime(2026,11,27,0,0,0,DateTimeKind.Utc).AddDays(offset));foreach(int revision in new[]{1,2}){var d=Daily(game.route,key,revision);days.Add(new DailyDto{key=key,revision=revision,seed=d.Seed,id=d.Id});if(revision==2)Require(Convert.ToBase64String(Items(d.Items))==Convert.ToBase64String(Items(MetroDailyRoute.Create(game.route,key).Items)),"Explicit Daily2 export differs from actual Daily.Create");definitions.Add(Definition(game,d,revision==2?"actual Daily2 contract, checked against Create":"explicit historical Daily1 Id/Seed/generation contract; no current Create revision overload",skin));}}
   string ghostRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Oracle-QA-"+Guid.NewGuid().ToString("N"));var oldStore=new MetroGhostStore(ghostRoot);var currentStore=MetroGhostStore.ForCurrentContent(ghostRoot);baseline.legacyGhostDirectory=Path.GetFileName(oldStore.DirectoryPath);baseline.currentGhostDirectory=Path.GetFileName(currentStore.DirectoryPath);baseline.legacyEndlessSlot=Path.GetRelativePath(ghostRoot,oldStore.SlotPath(MetroMode.Endless,-1));baseline.currentEndlessSlot=Path.GetRelativePath(ghostRoot,currentStore.SlotPath(MetroMode.Endless,-1));Require(!Directory.Exists(ghostRoot),"Read-only ghost namespace inspection created files");
   baseline.sources=new[]{"MetroChunkCatalog.cs","MetroCityChunks.cs","MetroGhostFingerprint.cs","MetroProductCatalog.cs","MetroDailyRoute.cs","MetroCareerFinals.cs","MetroRunDefinition.cs","MetroGhostStore.cs","MetroRoute.cs","MetroDynamicCatalog.cs","MetroBranchCatalog.cs"}.Select(name=>new SourceDto{path="Assets/MetroDrift/Runtime/"+name,sha256=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"MetroDrift","Runtime",name)))}).ToArray();
   baseline.chunks=chunks.ToArray();baseline.chunkCount=chunks.Count;baseline.definitions=definitions.ToArray();baseline.definitionCount=definitions.Count;baseline.daily=days.ToArray();baseline.normalProfileAfter=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));Require(baseline.normalProfileBefore==baseline.normalProfileAfter,"Read-only oracle changed normal profile/ghost files");baseline.errors=Array.Empty<string>();baseline.success=true;return baseline;
  }
  static void Done(Baseline baseline,Exception error){busy=true;SessionState.SetBool(Key,false);EditorApplication.update-=Tick;if(baseline==null)baseline=new Baseline{utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion};if(error!=null){baseline.success=false;baseline.errors=new[]{error.ToString()};}Directory.CreateDirectory(Output);string path=Path.Combine(Output,"rev1-rev2-oracle.json");File.WriteAllText(path,JsonUtility.ToJson(baseline,false));File.WriteAllText(path+".sha256",Hash(File.ReadAllBytes(path)));EditorApplication.Exit(baseline.success?0:1);}
 }
}
