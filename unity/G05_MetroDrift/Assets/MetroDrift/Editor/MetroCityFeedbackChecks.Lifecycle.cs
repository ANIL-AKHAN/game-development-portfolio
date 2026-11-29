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
    public static partial class MetroCityFeedbackChecks
    {
        public static void RunFeedbackLifecycle()=>FeedbackLifecycle.Start();
        [InitializeOnLoad] static class FeedbackLifecycle
        {
            const string Key="MetroDrift.QA.P7.FeedbackLifecycle";
            static MetroGame game;static MetroCityFeedback original,replacement;static AudioSource[] oldOwned,originalSeven;
            static bool initialized,oldQa;static int stage,preparedFrame;static double began;
            static readonly List<string> checks=new List<string>(),errors=new List<string>();
            [Serializable] sealed class Report{public bool success;public string utc,unityVersion,scope;public string[] checks,errors;}
            static string PathRoot=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
            static FeedbackLifecycle(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
            public static void Start(){checks.Clear();errors.Clear();initialized=false;stage=0;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();}
            static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;}
            static void Log(string value,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(value+"\n"+stack);}
            static void Tick()
            {
                if(EditorApplication.timeSinceStartup-began>180){Finish(new TimeoutException("P7 lifecycle actual-frame timeout"));return;}
                if(!EditorApplication.isPlaying)return;
                try
                {
                    if(!initialized)
                    {
                        game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product)return;
                        oldQa=game.QaMode;game.QaMode=true;game.EndProductRun();
                        game.Product.UseTestStore(Path.Combine(Path.GetTempPath(),"MetroDrift-P7-Lifecycle-"+Guid.NewGuid().ToString("N")),"{\"wallet\":73,\"best\":11}");game.Product.OpenHome();
                        original=game.GetComponent<MetroCityFeedback>();Require(original,"Saved feedback missing for lifecycle acceptance");
                        original.SendMessage("OnApplicationFocus",true);original.SendMessage("OnApplicationPause",false);
                        originalSeven=OriginalSources(game.GetComponent<MetroAudioFeedback>());oldOwned=original.OwnedSources.ToArray();
                        Require(oldOwned.Length==4&&originalSeven.Length==7&&!oldOwned.Intersect(originalSeven).Any(),"Lifecycle initial ownership invalid");
                        Accent180Entry(game,original);Require(game.Run.City180Entries==1&&original.AccentPlayRequests>0,"Lifecycle did not begin with a genuine nonzero accepted trick");
                        Object.Destroy(original);preparedFrame=Time.frameCount;stage=1;initialized=true;return;
                    }
                    if(Time.frameCount<preparedFrame+3)return;
                    if(stage==1)
                    {
                        Require(!original&&oldOwned.All(source=>!source)&&OwnedSources(game).Length==0&&originalSeven.All(source=>source),
                            "Destroyed feedback leaked owned AudioSource children after three real frames or removed original audio sources");
                        checks.Add("Destroy genuine active feedback →"+(Time.frameCount-preparedFrame)+" actual frames removes exactly its four sources and preserves original seven");
                        replacement=game.gameObject.AddComponent<MetroCityFeedback>();replacement.SendMessage("OnApplicationFocus",true);replacement.SendMessage("OnApplicationPause",false);
                        replacement.Sync(game.Run);Require(game.Run.City180Entries==1,"QaMode frozen actual trick counter changed between lifecycle stages");
                        preparedFrame=Time.frameCount;stage=2;return;
                    }
                    if(stage==2)
                    {
                        var fresh=replacement.OwnedSources.ToArray();
                        Require(fresh.Length==4&&fresh.All(source=>source)&&fresh.Distinct().Count()==4&&OwnedSources(game).Length==4&&
                            !fresh.Intersect(originalSeven).Any()&&originalSeven.All(source=>source)&&replacement.AccentPlayRequests==0&&!replacement.AccentSource.isPlaying,
                            "Fresh re-added component cloned voices or replayed stale already-accepted trick on first Sync");
                        for(int i=0;i<400;i++)replacement.Sync(game.Run);
                        Require(replacement.AccentPlayRequests==0,"Fresh same-run baseline generated stale accent during repeated Sync");
                        checks.Add("Re-add → three actual frames owns four fresh sources, keeps old seven and baselines real nonzero run counters without stale accent across400Syncs");
                        game.EndProductRun();Accent180Entry(game,replacement);int requests=replacement.AccentPlayRequests;
                        Require(requests==1,"A genuine NEW trick after re-add did not call actual accent.Play once");
                        for(int i=0;i<400;i++)replacement.Sync(game.Run);
                        Require(replacement.AccentPlayRequests==requests,"Fresh trick accent repeated without new accepted input");
                        replacement.enabled=false;replacement.enabled=true;replacement.Sync(game.Run);
                        Require(replacement.AccentPlayRequests==requests&&!replacement.AccentSource.isPlaying,"Disable/re-enable on same accepted run replayed old entry");
                        game.EndProductRun();game.StartProductRun(AudioFixture());replacement.Sync(game.Run);
                        Require(replacement.AccentPlayRequests==requests&&!replacement.AccentSource.isPlaying&&OwnedSources(game).Length==4&&
                            OriginalSources(game.GetComponent<MetroAudioFeedback>()).SequenceEqual(originalSeven),"New run reused stale accent or changed11-source ownership");
                        checks.Add("One new actual180 calls fresh component accent.Play exactly once; repeatedSync/disable-enable/new-run add no stale request and preserve original7+new4");
                        if(Application.isBatchMode)Require(AudioListener.volume==0,"Lifecycle leaked batch sound");
                        checks.Add("Actual destroy/re-add lifecycle preserves batch listener0; gain/normal preferences remain separately tested");Finish(null);
                    }
                }
                catch(Exception error){Finish(error);}
            }
            static void Finish(Exception error)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(error!=null)errors.Add(error.ToString());
                if(initialized&&game){game.QaMode=oldQa;game.Product.RestoreDefaultStore();game.StartRun();}
                Directory.CreateDirectory(PathRoot);File.WriteAllText(Path.Combine(PathRoot,"p7-feedback-lifecycle-results.json"),JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                    scope="Actual Play frames, delayed Destroy/re-add and genuine trick Play request observations; no hardware haptic claim",success=errors.Count==0,checks=checks.ToArray(),errors=errors.ToArray()},true));
                if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
            }
        }
    }
}
