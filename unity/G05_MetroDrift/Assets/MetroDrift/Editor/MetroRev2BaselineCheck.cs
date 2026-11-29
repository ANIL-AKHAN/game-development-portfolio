using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 [InitializeOnLoad] public static class MetroRev2BaselineCheck
 {
  const string Key="MetroDrift.QA.CheckPreE3Oracle";static double began;static int first=-1;static bool busy;static int chunkCount,definitionCount,dailyCount,careerCount;
  static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
  static readonly List<string> checks=new List<string>(),errors=new List<string>();
  [Serializable] sealed class Report{public bool success;public string utc,unityVersion,baselineSha256,scope;public int chunks,definitions,daily,career;public string[] checks,errors;}
  static string baselineHash;
  static MetroRev2BaselineCheck(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void RunPlay(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
  static void Attach(){began=EditorApplication.timeSinceStartup;first=-1;busy=false;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
  static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
  static void Require(bool value,string message){if(!value)throw new InvalidDataException(message);}
  static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  static string Files(string directory){if(!Directory.Exists(directory))return "absent";return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks+":"+Hash(File.ReadAllBytes(x))));}
  static void Tick(){if(busy)return;if(EditorApplication.timeSinceStartup-began>300){Finish(new TimeoutException("Old revision compatibility startup timed out"));return;}if(!EditorApplication.isPlaying)return;var game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.presentation)return;game.QaMode=true;if(first<0){first=Time.frameCount;return;}if(Time.frameCount<first+3){EditorApplication.QueuePlayerLoopUpdate();return;}busy=true;try{Verify(game);Finish(null);}catch(Exception error){Finish(error);}}
  // Full gzip payloads stay immutable in the SHA-verified oracle. Verification
  // consumes their prechange SHA, not a second half-gigabyte managed copy.
  static string ReadLightweightOracle(string path)
  {
   var output=new System.Text.StringBuilder(64*1024*1024);bool skipNext=false;
   using(var reader=new StreamReader(path))
   {
    int raw;
    while((raw=reader.Read())>=0)
    {
     char current=(char)raw;
     if(current!='"'){output.Append(current);continue;}
     if(skipNext){output.Append("\"\"");bool escape=false;while((raw=reader.Read())>=0){char c=(char)raw;if(c=='"'&&!escape)break;escape=c=='\\'&&!escape;}Require(raw>=0,"Oracle has unterminated compressed payload");skipNext=false;continue;}
     var token=new System.Text.StringBuilder();bool escaped=false;
     while((raw=reader.Read())>=0){char c=(char)raw;if(c=='"'&&!escaped)break;token.Append(c);escaped=c=='\\'&&!escaped;}
     Require(raw>=0,"Oracle has unterminated JSON token");string value=token.ToString();output.Append('"').Append(value).Append('"');
     if(value=="payloadGzipBase64"||value=="compatibilityGzipBase64")skipNext=true;
    }
   }
   return output.ToString();
  }
  static RouteItem[] ReadItems(string encoded)
  {
   using(var stream=new MemoryStream(Convert.FromBase64String(encoded)))using(var reader=new BinaryReader(stream)){int length=reader.ReadInt32();Require(length>=0&&length<20000,"Oracle item count outside bound");var items=new RouteItem[length];for(int i=0;i<length;i++)items[i]=new RouteItem{kind=(ItemKind)reader.ReadInt32(),power=(PowerKind)reader.ReadInt32(),lane=reader.ReadInt32(),z=reader.ReadSingle(),y=reader.ReadSingle(),height=reader.ReadSingle(),length=reader.ReadSingle(),ramp=reader.ReadSingle(),templateIndex=reader.ReadInt32(),instanceId=reader.ReadInt64(),collected=reader.ReadBoolean(),passed=reader.ReadBoolean(),hit=reader.ReadBoolean(),grindUsed=reader.ReadBoolean(),wallRideUsed=reader.ReadBoolean()};Require(stream.Position==stream.Length,"Oracle has trailing item bytes");return items;}
  }
  static float Float(int bits)=>BitConverter.Int32BitsToSingle(bits);
  static MetroRunDefinition ReadDefinition(MetroRev2Baseline.DefinitionDto d)=>new MetroRunDefinition(d.id,d.title,(MetroMode)d.mode,d.career,d.family,Float(d.length),d.reward,ReadItems(d.itemBytesBase64),d.powers.Select(Float).ToArray(),d.seed,Float(d.firstPower),Float(d.interval),Float(d.speedCap),(MetroCareerGoal)d.goal,Float(d.goalTarget),d.revision);
  static void Verify(MetroGame game)
  {
   string path=Path.Combine(Output,"e3-prechange-baseline","rev1-rev2-oracle.json");Require(File.Exists(path)&&File.Exists(path+".sha256"),"Frozen PRE-E3 baseline missing");using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())baselineHash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();Require(baselineHash=="f56c845e8115f161f13539053a863c268781805dca10fe15b8ef11629b87ef2d"&&File.ReadAllText(path+".sha256").Trim()==baselineHash,"Prechange baseline SHA differs from immutable receipt");var baseline=JsonUtility.FromJson<MetroRev2Baseline.Baseline>(ReadLightweightOracle(path));Require(baseline.success&&baseline.chunkCount==8000&&baseline.definitionCount==424&&baseline.seedCount==100&&baseline.chunksPerSeed==40,"Prechange baseline incomplete");Require(baseline.chunks.Length==8000&&baseline.definitions.Length==424&&baseline.daily.Length==200,"Baseline DTO recordcounts incomplete");
   string normal=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));Require(normal==baseline.normalProfileAfter,"Normal profile/old ghosts changed since preE3 oracle capture");
   foreach(var c in baseline.chunks){Require(c.revision==1||c.revision==2,"Old-revision baseline contains unexpected new content");int pattern=MetroChunkCatalog.PatternAt(c.seed,c.chunk,c.revision);Require(pattern==c.pattern,"Old bag sequence changed: revision="+c.revision+" seed="+c.seed+" chunk="+c.chunk);var actual=MetroChunkCatalog.Create(game.route,pattern,c.chunk,c.revision,c.seed);byte[] actualBytes=MetroRev2Baseline.Items(actual);Require(Hash(actualBytes)==c.sha256&&Convert.ToBase64String(actualBytes)==c.bytesBase64,"Old ordered full geometry/IDs/flags changed: revision="+c.revision+" seed="+c.seed+" chunk="+c.chunk);Require(actual.All(x=>x.transferPairId==0),"Old chunks gained transfer metadata");chunkCount++;}
   checks.Add("All8000 prechange revision1/2 pattern sequences and exact binary item geometry/IDs/flags remain equal");
   var skin=game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.bones.Length==13);Require(skin,"Actual source13-bone skin absent");
   foreach(var d in baseline.definitions){var definition=ReadDefinition(d);var run=new MetroRun(game.route,definition);Require(MetroGhostFingerprint.Build(run,game.presentation,skin)==d.hash&&MetroGhostFingerprint.BuildCompatibility(run,game.presentation,skin)==d.compatibility,"Old production binary fingerprint changed: "+d.origin+"/"+d.id+" seed="+d.seed+" revision="+d.revision);definitionCount++;
    if(d.origin=="actual Career catalog"){var actual=MetroProductCatalog.Career(game.route,d.career);Require(actual.Id==d.id&&actual.RouteRevision==d.revision&&actual.Seed==d.seed&&BitConverter.SingleToInt32Bits(actual.Length)==d.length&&Convert.ToBase64String(MetroRev2Baseline.Items(actual.Items))==d.itemBytesBase64&&actual.PowerDistances.Select(BitConverter.SingleToInt32Bits).SequenceEqual(d.powers),"Actual old Career metadata/items/powers changed: "+d.id);var realRun=new MetroRun(game.route,actual);Require(MetroGhostFingerprint.Build(realRun,game.presentation,skin)==d.hash,"Actual Career hash differs despite reconstructed definition passing");careerCount++;}}
   checks.Add("All424 prechange production fingerprint/compatibility hashes preserved from frozen binary payloads; actual12 Career catalogs separately reconstructed");
   foreach(var d in baseline.daily){Require(MetroDailyRoute.Id(d.key,d.revision)==d.id&&MetroDailyRoute.Seed(d.key,d.revision)==d.seed,"Old Daily Id/seed contract changed: "+d.key+"/r"+d.revision);if(d.revision==2){var actual=MetroDailyRoute.Create(game.route,d.key);var expected=baseline.definitions.First(x=>x.id==d.id&&x.revision==2);Require(actual.RouteRevision==2&&Convert.ToBase64String(MetroRev2Baseline.Items(actual.Items))==expected.itemBytesBase64,"Actual Daily2 item byte contract changed: "+d.key);Require(MetroGhostFingerprint.Build(new MetroRun(game.route,actual),game.presentation,skin)==expected.hash,"Actual Daily2 fingerprint changed: "+d.key);}dailyCount++;}
   checks.Add("100 UTC days preserve both Daily1/2 IDs/seeds and actual Daily2 catalogs/fingerprints");
   string temp=Path.Combine(Path.GetTempPath(),"MetroDrift-Oracle-Check-"+Guid.NewGuid().ToString("N"));var legacy=new MetroGhostStore(temp);var old2=MetroGhostStore.ForRouteRevision(temp,2);var old1=MetroGhostStore.ForRouteRevision(temp,1);Require(Path.GetFileName(legacy.DirectoryPath)==baseline.legacyGhostDirectory&&Path.GetFileName(old2.DirectoryPath)==baseline.currentGhostDirectory&&old1.DirectoryPath==old2.DirectoryPath,"Legacy/v1 or retained r1/r2 ghost namespace changed");Require(Path.GetRelativePath(temp,legacy.SlotPath(MetroMode.Endless,-1))==baseline.legacyEndlessSlot&&Path.GetRelativePath(temp,old2.SlotPath(MetroMode.Endless,-1))==baseline.currentEndlessSlot&&!Directory.Exists(temp),"Read-only old ghost slot path contract changed or created disk files");checks.Add("Legacy v1 and explicit route revisions1/2 retain prechange r2 slot paths without directory writes");
   Require(Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))==normal,"Compatibility verifier changed normal profile/ghost SHA+mtime");Require(!Application.isBatchMode||AudioListener.volume==0,"Background compatibility verifier is audible");checks.Add("Normal profile/old ghost SHA+mtime unchanged; batch stays silent");
  }
  static void Finish(Exception error){busy=true;if(error!=null)errors.Add(error.ToString());SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"e3-baseline-check.json"),JsonUtility.ToJson(new Report{success=errors.Count==0,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,baselineSha256=baselineHash,chunks=chunkCount,definitions=definitionCount,daily=dailyCount,career=careerCount,scope="Actual Editor Play old-revision compatibility against immutable PRE-E3 binary/DTO oracle; not device test",checks=checks.ToArray(),errors=errors.ToArray()},true));EditorApplication.Exit(errors.Count==0?0:1);}
 }
}


