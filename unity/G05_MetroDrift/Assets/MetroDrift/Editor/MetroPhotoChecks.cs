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
 [InitializeOnLoad] public static partial class MetroPhotoChecks
 {
  const string Key="MetroDrift.QA.Photo";
  static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();
  static MetroGame game;static IEnumerator work;static double began;static int first=-1;static bool finishing;
  static string root,normalBefore,photosBefore,legacyBefore,audioBefore;static bool oldQa;
  static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
  [Serializable] sealed class Report {public bool success,physicalAndroid;public string utc,unityVersion,scope;public string[] checks,errors,images;}
  static MetroPhotoChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
  public static void RunPlay(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
  static void Attach(){began=EditorApplication.timeSinceStartup;first=-1;finishing=false;work=null;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
  static void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Assert||kind==LogType.Exception)errors.Add(text+"\n"+stack);}
  static void Require(bool value,string name){if(!value)throw new InvalidOperationException(name);}
  static void Check(bool value,string name){Require(value,name);checks.Add(name);}
  static string Files(string directory){if(!Directory.Exists(directory))return "absent";using(var hash=SHA256.Create())return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Path.GetRelativePath(directory,x)+":"+File.GetLastWriteTimeUtc(x).Ticks+":"+Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(x)))));}
  static void Tick(){if(finishing)return;if(EditorApplication.timeSinceStartup-began>420){Finish(new TimeoutException("Photo actual Play timed out"));return;}if(!EditorApplication.isPlaying)return;try{if(work==null){game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product||!game.Product.PhotoMode)return;if(first<0){oldQa=game.QaMode;game.QaMode=true;first=Time.frameCount;return;}if(Time.frameCount<first+3){EditorApplication.QueuePlayerLoopUpdate();return;}Directory.CreateDirectory(Output);normalBefore=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));photosBefore=Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"));legacyBefore=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);audioBefore=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);root=Path.Combine(Path.GetTempPath(),"MetroDrift-Photo-QA-"+Guid.NewGuid().ToString("N"));work=Cases();}if(!work.MoveNext())Finish(null);}catch(Exception error){Finish(error);}}
  static IEnumerable Frames(int count=3){int start=Time.frameCount;while(Time.frameCount<start+count){EditorApplication.QueuePlayerLoopUpdate();yield return null;}}
  static string Frozen()=>"run="+game.Run.Id+"|ticket="+typeof(MetroProductSession).GetField("ticket",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(game.Product)+"|"+JsonUtility.ToJson(game.Run)+"|score="+game.Run.Score+"|ghost="+(game.Ghost.Recording==null?"none":game.Ghost.Recording.Frames.Count+":"+game.Ghost.Recording.Scores.Count)+"|"+game.Product.Profile.ToJson()+"|"+Files(Path.Combine(root,"profile"))+"|"+Files(game.Ghost.StoreDirectoryPath)+"|"+game.Highlights.RecentCount+":"+game.Highlights.ClipCount+":"+game.Highlights.MarkerCount;
  static void StartFixture(){game.EndProductRun();game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"E2 actual photo",MetroMode.Career,0,0,180,0,Array.Empty<RouteItem>(),Array.Empty<float>()));game.Advance(.5f);game.Jump();game.Advance(.1f);Require(game.Run.Distance>0&&game.Run.Y>0&&!game.Run.Grounded,"Photo fixture did not reach actual moving midair state");game.presentation.Sync(game.Run);game.Pause();game.SendMessage("UpdateUI",SendMessageOptions.RequireReceiver);}
  static IEnumerator Cases()
  {
   Check(!Application.isBatchMode||AudioListener.volume==0,"Batch scene starts muted without changing normal sound preference");
   game.EndProductRun();game.Product.UseTestStore(Path.Combine(root,"profile"),"{\"wallet\":5000,\"best\":11}");
   Check(game.Product.PhotoMode.UseTestDirectory(root)&&!Directory.Exists(Path.Combine(root,"MetroPhotos")),"QA-only GUID photo directory override is lazy and isolated");
   StartFixture();foreach(var frame in Frames())yield return frame;
   var p=game.Product;var mode=p.PhotoMode;var camera=game.presentation.followCamera;Vector3 beforePosition=camera.transform.position;Quaternion beforeRotation=camera.transform.rotation;float beforeFov=camera.fieldOfView;
   Require(p.PhotoEntryButton.IsActive()&&p.PhotoEntryButton.IsInteractable(),"Paused photo entry unavailable");p.PhotoEntryButton.onClick.Invoke();
   Check(mode.IsOpen&&mode.OwnsCurrentRun&&p.PhotoScreen.activeInHierarchy&&game.Run.Phase==RunPhase.Paused,"Actual paused entry opens camera mode without resuming run");
   InteractiveHud();string frozen=Frozen();mode.ApplyCameraNow();Vector3 initial=camera.transform.position;
   p.PhotoYawRight.onClick.Invoke();p.PhotoZoomIn.onClick.Invoke();mode.ApplyCameraNow();
   Check(Vector3.Distance(initial,camera.transform.position)>.2f&&mode.Yaw>0&&mode.Distance<6.8f,"Real orbit and zoom buttons move actual world camera");
   DragCases();p.PhotoResetButton.onClick.Invoke();mode.ApplyCameraNow();
   Check(mode.Yaw==0&&Mathf.Abs(mode.Distance-6.8f)<.001f,"Real reset button restores default photo framing");
   var off=Capture("e2-photo-world.png");int count=mode.Store.List().Length;p.PhotoSaveButton.onClick.Invoke();Check(mode.Store.List().Length==count,"Rapid repeated real capture tap is debounced without duplicate file");p.PhotoHudButton.onClick.Invoke();float waitStart=Time.unscaledTime;while(Time.unscaledTime-waitStart<.30f){EditorApplication.QueuePlayerLoopUpdate();yield return null;}InteractiveHud();var on=Capture("e2-photo-hud.png");InteractiveHud();
   Check(PixelDifference(off,on)>100,"Actual HUD-on PNG differs from actual HUD-off world PNG");
   foreach(var frame in Frames())yield return frame;
   Check(Frozen()==frozen,"Actual multi-frame photo capture/orbit preserves run, ticket/profile SHA/mtime, ghost and highlight state");
   byte[] genuine=File.ReadAllBytes(mode.LastSavedPath);StoreCases(genuine);
   foreach(var frame in AlbumCases(genuine))yield return frame;
   foreach(var frame in RasterCases())yield return frame;
   p.PhotoBackButton.onClick.Invoke();
   Check(!mode.IsOpen&&game.Run.Phase==RunPhase.Paused&&Vector3.Distance(camera.transform.position,beforePosition)<.001f&&Quaternion.Angle(camera.transform.rotation,beforeRotation)<.01f&&camera.fieldOfView==beforeFov,"Closing photo restores exact paused camera transform/FOV without resuming");
   float ioWait=Time.unscaledTime;while(Time.unscaledTime-ioWait<.30f){EditorApplication.QueuePlayerLoopUpdate();yield return null;}BlockedIo();
   foreach(var frame in Lifecycle())yield return frame;
   Check(!Application.isBatchMode||AudioListener.volume==0,"Batch audio stays muted after real photo/album UI and captures");
  }
  static void Finish(Exception failure)
  {
   if(finishing)return;finishing=true;if(failure!=null)errors.Add(failure.ToString());
   try{RestoreRaster();if(game){game.Product.ClosePhotoMode();game.Product.PhotoMode.RestorePlayerStore();game.EndProductRun();game.Product.RestoreDefaultStore();game.StartRun();game.QaMode=Application.isBatchMode?true:oldQa;}if(normalBefore!=null)Check(Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))==normalBefore&&Files(Path.Combine(Application.persistentDataPath,"MetroPhotos"))==photosBefore&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacyBefore&&PlayerPrefs.GetString("MetroDrift.Audio.v1",null)==audioBefore,"Normal profile/photos SHA+mtime and legacy/audio preferences unchanged through cleanup");}catch(Exception error){errors.Add("Cleanup: "+error);}
   SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"e2-photo-play.json"),JsonUtility.ToJson(new Report{success=errors.Count==0,physicalAndroid=false,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,scope="Actual Unity Editor Play; real paused-world PNG capture, owned local IO, public UI, compact display-sRGB raster; not physical device touch or performance",checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray()},true));EditorApplication.Exit(errors.Count==0?0:1);
  }
 }
}




