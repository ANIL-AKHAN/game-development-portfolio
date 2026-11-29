#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift
{
    // Explicit packaged-player QA. Normal launch never constructs this component.
    public sealed partial class MetroCitySmoke:MonoBehaviour
    {
        readonly List<string> rules=new List<string>(),unity=new List<string>(),images=new List<string>(),errors=new List<string>(),pending=new List<string>();
        readonly HashSet<string> completed=new HashSet<string>();
        readonly string[] Required={"training","context","mastery","revision2","migration","feedback","tokens","lifecycle","clarity","move-styles","photo","transfer"};
        MetroGame game;string reportPath,rootDirectory;float simulatedSeconds;
        string protectedProfile,protectedPhotos,protectedLegacy,protectedAudio;
        [Serializable] sealed class Report
        {
            public bool success,batchMode,beforeSceneMuteApplied;
            public string utc,unityVersion,applicationVersion,platform,gpu,graphicsApi,isolatedProfileDirectory,scope;
            public float simulatedSeconds;
            public string[] ruleFixtureChecks,unityModelInputChecks,captures,errors,pending,notExecuted;
            public string[] requiredWindowsGates,completedWindowsGates;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            // BOTH guards precede QaMode, new objects, profile I/O or background settings.
            if(!Application.isBatchMode)return;
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--metro-city-smoke-report");
            if(index<0||index+1>=args.Length||string.IsNullOrWhiteSpace(args[index+1]))return;
            string path=Path.GetFullPath(args[index+1]);var target=Object.FindAnyObjectByType<MetroGame>();
            if(target)target.QaMode=true;
            var runner=new GameObject("Explicit Metro City native QA").AddComponent<MetroCitySmoke>();
            runner.game=target;runner.reportPath=path;Application.runInBackground=true;
        }
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;for(int frame=0;frame<4;frame++)yield return null;
            try
            {
                rootDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-City-Native-QA-"+Guid.NewGuid().ToString("N"));
                U(game&&game.Product&&game.presentation,"Native saved scene/product load");
                U(Application.version=="1.5.0","Native acceptance runs the intended1.5.0 package");
                U(Application.isBatchMode&&MetroAudioPolicy.BatchBeforeSceneLoadApplied&&AudioListener.volume==0,"Native batch listener muted before runtime audio");
                protectedProfile=ProtectedProfile();protectedLegacy=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);protectedAudio=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);
                protectedPhotos=FlowProtectedFiles(Path.Combine(Application.persistentDataPath,"MetroPhotos"));
                Training();ContextTricks();Clarity();Mastery();
                RevisionTwoRoutes();Migration();Feedback();TokenTransitions();
                U(AudioListener.volume==0,"Normal-mode fixture and new UI retain batch-only silence");
            }
            catch(Exception error){errors.Add(error.ToString());}
            if(errors.Count==0)
            {
                var lifecycle=FeedbackLifecycle();
                while(true)
                {
                    bool more=false;object value=null;
                    try{more=lifecycle.MoveNext();if(more)value=lifecycle.Current;}catch(Exception error){errors.Add(error.ToString());}
                    if(errors.Count>0||!more)break;yield return value;
                }
            }
            if(errors.Count==0)
            {
                var flow=FlowChecks();
                try
                {
                    while(true)
                    {
                        bool more=false;object value=null;
                        try{more=flow.MoveNext();if(more)value=flow.Current;}catch(Exception error){errors.Add(error.ToString());}
                        if(errors.Count>0||!more)break;yield return value;
                    }
                }
                finally{(flow as IDisposable)?.Dispose();}
            }
            foreach(string gate in Required)if(!completed.Contains(gate))pending.Add("Required Windows gate did not complete: "+gate);
            if(protectedPhotos!=null&&FlowProtectedFiles(Path.Combine(Application.persistentDataPath,"MetroPhotos"))!=protectedPhotos)errors.Add("Native QA altered normal player photo bytes or mtimes");
            if(protectedProfile!=null&&(ProtectedProfile()!=protectedProfile||PlayerPrefs.GetString("MetroDrift.Unity.v1",null)!=protectedLegacy||PlayerPrefs.GetString("MetroDrift.Audio.v1",null)!=protectedAudio))errors.Add("Native QA altered normal player profile/mtime or saved audio/legacy preferences");
            Application.logMessageReceived-=Log;bool success=errors.Count==0&&pending.Count==0;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,JsonUtility.ToJson(new Report{success=success,batchMode=Application.isBatchMode,
                    beforeSceneMuteApplied=MetroAudioPolicy.BatchBeforeSceneLoadApplied,utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,applicationVersion=Application.version,
                    platform=Application.platform.ToString(),gpu=SystemInfo.graphicsDeviceName,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),
                    isolatedProfileDirectory=rootDirectory,simulatedSeconds=simulatedSeconds,
                    scope="1.5 flow package opt-in Windows checks; model fixtures are separately labelled; code presence is not execution evidence",
                    ruleFixtureChecks=rules.ToArray(),unityModelInputChecks=unity.ToArray(),captures=images.ToArray(),errors=errors.ToArray(),pending=pending.ToArray(),
                    requiredWindowsGates=Required,completedWindowsGates=completed.OrderBy(value=>value).ToArray(),
                    notExecuted=new[]{"Physical Android swipe/hold/cards/haptics", "Android FPS/p95/GC/thermal/battery", "iOS build/device", "Physical speaker listening / OS haptic cancellation"}},true));
            }
            catch(Exception error){Debug.LogError("City native report failed: "+error);success=false;}
            Application.Quit(success?0:1); // Retain GUID stores; quit callbacks still own them.
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        void U(bool value,string message){Require(value,message);unity.Add(message);}
        void R(bool value,string message){Require(value,message);rules.Add(message);}
        void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        string Store(string name,int wallet=5000)
        {
            if(game.Run!=null&&game.Run.Mode!=MetroMode.Legacy&&game.Run.Phase!=RunPhase.Result)game.EndProductRun();
            string directory=Path.Combine(rootDirectory,name);game.Product.UseTestStore(directory,"{\"wallet\":"+wallet+",\"best\":11}");game.Product.OpenHome();return directory;
        }
        void Flush(){game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();game.SendMessage("UpdateUI");var feedback=game.GetComponent<MetroCityFeedback>();if(feedback)feedback.Sync(game.Run);Canvas.ForceUpdateCanvases();}
        void Tick(int hz=120){float time=game.Run.Time;game.Advance(1f/hz);simulatedSeconds+=Mathf.Max(0,game.Run.Time-time);Flush();}
        void To(float distance){int guard=120*30;while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<distance&&guard-->0)Tick();Require(guard>0&&game.Run.Phase==RunPhase.Running,"Native approach failed: "+game.Run.Reason);}
        void End(){game.EndProductRun();Flush();}
        static string Files(string directory)
        {if(!Directory.Exists(directory))return "";using(var sha=SHA256.Create())return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal).Select(path=>Path.GetRelativePath(directory,path)+":"+Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)))));}
        static long Ticket(MetroProductSession product)=>(long)typeof(MetroProductSession).GetField("ticket",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(product);
        static string ProtectedProfile()
        {string directory=Path.Combine(Application.persistentDataPath,"MetroDriftProfile");if(!Directory.Exists(directory))return "absent";return Files(directory)+"\nMTIME\n"+string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(path=>path,StringComparer.Ordinal).Select(path=>Path.GetRelativePath(directory,path)+":"+File.GetLastWriteTimeUtc(path).Ticks));}
        static void Swipe(MetroGame game,int x,int y)
        {
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(MetroGame).GetField("pointerStart",flags).SetValue(game,point);typeof(MetroGame).GetField("consumed",flags).SetValue(game,false);
            game.SendMessage("Swipe",point+new Vector2(x,y)*Mathf.Max(100,Screen.width*.2f),SendMessageOptions.RequireReceiver);
        }
        void Capture(string name,RenderTexture privateTexture=null)
        {
            Flush();var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
            RenderTexture target=privateTexture?privateTexture:new RenderTexture(430,860,24);var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                if(!privateTexture){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;camera.targetTexture=target;camera.aspect=430f/860;Flush();camera.Render();}
                RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                string path=Path.Combine(Path.GetDirectoryName(reportPath),"city-"+name+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,pixels.EncodeToPNG());images.Add(path);
            }
            finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.targetTexture=oldTarget;camera.aspect=aspect;RenderTexture.active=oldActive;if(!privateTexture){target.Release();Destroy(target);}Destroy(pixels);Flush();}
        }
    }
}
#endif
