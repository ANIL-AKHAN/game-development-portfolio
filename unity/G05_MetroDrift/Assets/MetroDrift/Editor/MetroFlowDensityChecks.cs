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
 [InitializeOnLoad] public static partial class MetroFlowDensityChecks
 {
  const string Key="MetroDrift.QA.FlowDensity";static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();static MetroGame game;static IEnumerator work;static double began;static int first=-1;static bool finishing,oldQa;static string root,normalBefore,photoBefore,legacyBefore,audioBefore;
  static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
  [Serializable] sealed class Report{public bool success,physicalAndroid;public string utc,unityVersion,scope;public string[] checks,errors,images;}
  static MetroFlowDensityChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void RunPlay(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
  static void Attach(){began=EditorApplication.timeSinceStartup;first=-1;work=null;finishing=false;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
  static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
  static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
  static void Check(bool value,string message){Require(value,message);checks.Add(message);}
  static string Hash(byte[] bytes){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(bytes));}
  static string Files(string directory){if(!Directory.Exists(directory))return "absent";return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks+":"+Hash(File.ReadAllBytes(x))));}
  static IEnumerable Frames(int n=3){int start=Time.frameCount;while(Time.frameCount<start+n){EditorApplication.QueuePlayerLoopUpdate();yield return null;}}
  static void Tick(){if(finishing)return;if(EditorApplication.timeSinceStartup-began>420){Finish(new TimeoutException("Controlled density actual-raster QA timed out"));return;}if(!EditorApplication.isPlaying)return;try{if(work==null){game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product||!game.Product.PhotoMode)return;if(first<0){oldQa=game.QaMode;game.QaMode=true;first=Time.frameCount;return;}if(Time.frameCount<first+3){EditorApplication.QueuePlayerLoopUpdate();return;}normalBefore=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));photoBefore=Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"));legacyBefore=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);audioBefore=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);root=Path.Combine(Path.GetTempPath(),"MetroDrift-Density-QA-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Output);work=Cases();}if(!work.MoveNext())Finish(null);}catch(Exception error){Finish(error);}}
  static IEnumerator Cases()
  {
   var p=game.Product;Check(!p.UseFlowTouchDensityForTests(3)&&p.MenuTouchDensity==1,"Controlled density override rejects normal profile; desktop default remains1");game.EndProductRun();p.UseTestStore(root,"{\"wallet\":5000,\"best\":11}");foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,0f,-1f,17f})Check(!p.UseFlowTouchDensityForTests(invalid)&&p.MenuTouchDensity==1,"Invalid controlled density rejected without changing desktop metric: "+invalid);
   game.QaMode=false;bool accepted;try{accepted=p.UseFlowTouchDensityForTests(3);}finally{game.QaMode=true;}Check(!accepted,"Controlled density override requires actual QA mode");
   game.StartProductRun(MetroProductCatalog.Endless(game.route,514,2));while(game.Run.Distance<20){game.Advance(1f/60);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();Require(File.Exists(MetroGhostStore.ForRouteRevision(root,2).SlotPath(MetroMode.Endless,-1)),"Actual old-route ghost fixture was not recorded");
   BeginRaster();foreach(var reference in new[]{new[]{320,568,44,44,1},new[]{1080,2160,60,60,3},new[]{720,1440,40,40,2},new[]{1920,1080,60,60,3}})
   {
    game.Product.ClosePhotoMode();game.EndProductRun();p.OpenHome();Require(p.UseFlowTouchDensityForTests(reference[4]),"Valid controlled density rejected");Reference(reference[0],reference[1],reference[2],reference[3]);foreach(var frame in Frames())yield return frame;
    Check(Mathf.Abs(p.MenuTouchDensity-reference[4])<.0001f,"Actual renderer uses explicit controlled density"+reference[4]+" at"+reference[0]+"x"+reference[1]);foreach(var frame in Styles())yield return frame;foreach(var frame in Photos())yield return frame;foreach(var frame in Ghosts())yield return frame;
   }
   p.ClearFlowTouchDensityForTests();Check(p.MenuTouchDensity==1,"Controlled density cleared; desktop/runtime metric and no player preferences remain");Check(!Application.isBatchMode||AudioListener.volume==0,"Dense UI/menu/capture tests remain batch silent");RestoreRaster();
  }
  static void Finish(Exception failure){if(finishing)return;finishing=true;if(failure!=null){errors.Add(failure.ToString());try{if(target)Save("failed");}catch(Exception capture){errors.Add("Failure raster: "+capture.Message);}}try{RestoreRaster();if(game){game.Product.ClosePhotoMode();game.Product.PhotoMode.RestorePlayerStore();game.Product.ClearFlowTouchDensityForTests();game.EndProductRun();game.Product.RestoreDefaultStore();game.StartRun();game.QaMode=Application.isBatchMode?true:oldQa;}if(normalBefore!=null)Check(Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))==normalBefore&&Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"))==photoBefore&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacyBefore&&PlayerPrefs.GetString("MetroDrift.Audio.v1",null)==audioBefore,"Normal profile/photo SHA+mtime and legacy/audio preferences unchanged through controlled-density cleanup");}catch(Exception error){errors.Add("Cleanup: "+error);}SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"e4-flow-density-play.json"),JsonUtility.ToJson(new Report{success=errors.Count==0,physicalAndroid=false,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,scope="Actual Unity Editor render/raycast/glyph/PNG under guarded controlled1/2/3density, not Android JNI/device/dp physical touch certification",checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray()},true));EditorApplication.Exit(errors.Count==0?0:1);}
 }
}

