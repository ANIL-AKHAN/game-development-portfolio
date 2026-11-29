using System;
using System.Collections;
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
 [InitializeOnLoad] public static partial class MetroTransferChecks
 {
  const string Key="MetroDrift.QA.TrueTransfer";static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();static readonly List<Trace> traces=new List<Trace>();
  static MetroGame game;static MetroRoute originalRoute;static string storeRoot,normalBefore,photosBefore,legacyBefore,audioBefore;static bool oldQa;static double began;static int first=-1;static bool finishing;static IEnumerator work;
  static readonly List<MetroRoute> scratch=new List<MetroRoute>();static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
  [Serializable] sealed class Trace{public string scenario;public int hz,lane,speed;public float launchZ,catchZ,floorZ,flightSeconds;public int starts,catches,clean,bonus;}
  [Serializable] sealed class Report{public bool success,physicalAndroid;public string utc,unityVersion,scope;public int safeSeedCases,adjacencyCases;public string[] checks,errors,images;public Trace[] traces;}
  static int safeSeedCases,adjacencyCases;
  static MetroTransferChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void RunRules()=>Begin("rules"); public static void RunPlay()=>Begin("play"); public static void RunRoutes()=>Begin("routes"); public static void RunStream()=>Begin("stream"); public static void RunGhost()=>Begin("ghost"); static string Stage=>SessionState.GetString(Key+".Stage","rules"); static void Begin(string stage){SessionState.SetString(Key+".Stage",stage);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
  static void Attach(){began=EditorApplication.timeSinceStartup;first=-1;finishing=false;work=null;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
  static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(text+"\n"+stack);}
  static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
  static void Check(bool value,string message){Require(value,message);checks.Add(message);}
  static string Hash(byte[] bytes){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(bytes));}
  static string Files(string directory){if(!Directory.Exists(directory))return "absent";return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks+":"+Hash(File.ReadAllBytes(x))));}
  static IEnumerable Frames(int n=3){int start=Time.frameCount;while(Time.frameCount<start+n){EditorApplication.QueuePlayerLoopUpdate();yield return null;}}
  static void Tick(){if(finishing)return;if(EditorApplication.timeSinceStartup-began>900){Finish(new TimeoutException("Transfer actual Play exceeded900s"));return;}if(!EditorApplication.isPlaying)return;try{if(work==null){game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product||!game.presentation)return;if(first<0){oldQa=game.QaMode;game.QaMode=true;first=Time.frameCount;return;}if(Time.frameCount<first+3){EditorApplication.QueuePlayerLoopUpdate();return;}originalRoute=game.route;normalBefore=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));photosBefore=Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"));legacyBefore=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);audioBefore=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);storeRoot=Path.Combine(Path.GetTempPath(),"MetroDrift-Transfer-QA-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Output);work=Cases();}if(!work.MoveNext())Finish(null);}catch(Exception error){Finish(error);}}
  static IEnumerator Cases(){Check(!Application.isBatchMode||AudioListener.volume==0,"Actual scene batch silence survived reload");game.EndProductRun();game.Product.UseTestStore(storeRoot,"{\"wallet\":5000,\"best\":11}");if(Stage=="rules"){RuleMatrix();AdversarialRules();}else if(Stage=="play"){foreach(var frame in SceneMatrix())yield return frame;foreach(var frame in ObliquePhotos())yield return frame;foreach(var frame in LifecycleScene())yield return frame;}else if(Stage=="routes"){foreach(var frame in SafeRoutes())yield return frame;}else if(Stage=="stream"){foreach(var frame in StreamScene())yield return frame;}else if(Stage=="ghost"){foreach(var frame in NamespaceScene())yield return frame;foreach(var frame in ReplayScene())yield return frame;}else throw new InvalidOperationException("Unknown transfer QA stage");yield return null;Check(!Application.isBatchMode||AudioListener.volume==0,"Actual transfer events/presentation remain batch silent");}
  static void Finish(Exception failure){if(finishing)return;finishing=true;if(failure!=null)errors.Add(failure.ToString());try{UiRestore();if(game){game.Product.ClosePhotoMode();game.Product.PhotoMode.RestorePlayerStore();game.EndProductRun();game.route=originalRoute;game.Product.RestoreDefaultStore();game.StartRun();game.QaMode=Application.isBatchMode?true:oldQa;}foreach(var route in scratch)if(route)Object.DestroyImmediate(route);if(normalBefore!=null)Check(Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))==normalBefore&&Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"))==photosBefore&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacyBefore&&PlayerPrefs.GetString("MetroDrift.Audio.v1",null)==audioBefore,"Normal profile/old ghost/photo SHA+mtime and legacy/audio prefs preserved through transfer fixture cleanup");}catch(Exception error){errors.Add("Cleanup: "+error);}SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"e3-transfer-"+Stage+".json"),JsonUtility.ToJson(new Report{success=errors.Count==0,physicalAndroid=false,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,scope="Stage="+Stage+". Play=actual publicGame scene18matrix/lifecycle/photo; rules=isolated physical invariants; routes=3000finitegeneratedpair+408adjacency; stream=normal defaultEndless3 linkedwitness/cue/pool64+400; ghost=genuineoldnamespace/backups+all14UIrows/revisionrace+actualrecordedtransferreplay. Pure MetroRun fixtures initialize ONLY initial Ready→Running once; no midrun phase/coordinate/velocity/power/token/award writes. Not physical device/FPS.",safeSeedCases=safeSeedCases,adjacencyCases=adjacencyCases,checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray(),traces=traces.ToArray()},true));EditorApplication.Exit(errors.Count==0?0:1);}
 }
}




