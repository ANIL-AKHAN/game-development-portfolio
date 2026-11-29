using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Focused, actual Play Mode acceptance. Invocation belongs to the root agent.
    [InitializeOnLoad] public static partial class MetroClarityChecks
    {
        const string Key="MetroDrift.QA.Clarity";
        static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();
        static readonly List<RenderFact> renders=new List<RenderFact>();
        static double started;
        static int firstFrame=-1;
        static bool busy;
        static MetroSkateEffectKind observed;
        static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
        [Serializable] sealed class RenderFact
        {
            public string name,targetGraphicsFormat,colorSpace,renderPipeline,cameraRenderingPath;
            public int width,height,samples,requestedSamples,supportedSamples;
            public float detail;public bool targetSRGB,cameraHDR;
        }
        [Serializable] sealed class Report
        {
            public string utc,unityVersion,scope;public bool success,physicalAndroid;
            public string[] checks,errors,images;public RenderFact[] renders;public int observedCategoryMask;
        }
        static MetroClarityChecks()
        {if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void RunPlay()
        {
            checks.Clear();errors.Clear();images.Clear();renders.Clear();observed=MetroSkateEffectKind.None;
            firstFrame=-1;busy=false;SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();
        }
        static void Attach()
        {
            started=EditorApplication.timeSinceStartup;firstFrame=-1;busy=false;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
        }
        static void Log(string text,string stack,LogType kind)
        {if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors.Add(text+"\n"+stack);}
        static void Require(bool value,string name){if(!value)throw new InvalidOperationException(name);}
        static void Check(bool value,string name){Require(value,name);checks.Add(name);}
        static string Files(string directory)
        {
            if(!Directory.Exists(directory))return "<absent>";
            using(var hash=SHA256.Create())
                return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal)
                    .Select(path=>Path.GetRelativePath(directory,path)+":"+File.GetLastWriteTimeUtc(path).Ticks+":"+
                        Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)))));
        }
        static void Tick()
        {
            if(busy)return;
            if(EditorApplication.timeSinceStartup-started>150){Finish(new TimeoutException("Clarity Play startup timed out"));return;}
            if(!EditorApplication.isPlaying)return;
            var game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product||!game.presentation)return;
            game.QaMode=true;
            if(firstFrame<0){firstFrame=Time.frameCount;return;}
            if(Time.frameCount<firstFrame+3)return;
            busy=true;
            string normalDirectory=Path.Combine(Application.persistentDataPath,"MetroDriftProfile");
            string beforeFiles=Files(normalDirectory),legacy=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);
            string isolated=Path.Combine(Path.GetTempPath(),"MetroDrift-Clarity-"+Guid.NewGuid().ToString("N"));
            float aspect=game.presentation.followCamera.aspect;
            bool reduced=game.presentation.ReducedCameraMotion;
            try
            {
                Check(Time.frameCount>=firstFrame+3,"Actual Play loop advanced at least three rendered frames before acceptance");
                Check(!Application.isBatchMode||AudioListener.volume==0,"Batch listener remains muted after Editor Play domain reload");
                game.Product.UseTestStore(isolated,"{\"wallet\":5000,\"best\":11}");game.Product.OpenHome();
                Require(game.presentation.GetComponent<MetroSkateEffects>(),"Integrated skateboard effect component missing");
                // Deterministic fixture focus baseline; not a claim about physical
                // desktop/phone focus delivery while batch windows are hidden.
                game.presentation.GetComponent<MetroSkateEffects>().SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);
                ShaderBounds();ClarityImages(game);WallStyles(game);EffectScenarios(game);
                Check(!Application.isBatchMode||AudioListener.volume==0,"Batch listener stays muted after real moves, image passes and lifecycle checks");
                Check(Files(normalDirectory)==beforeFiles&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacy,
                    "Focused Play checks preserve normal profile bytes/mtime and legacy preference key; fixtures use isolated Temp store");
            }
            catch(Exception exception){errors.Add(exception.ToString());}
            finally
            {
                try{game.EndProductRun();game.presentation.followCamera.aspect=aspect;game.presentation.ReducedCameraMotion=reduced;
                    game.Product.RestoreDefaultStore();game.StartRun();}
                catch(Exception exception){errors.Add("Fixture cleanup: "+exception);}
            }
            try{Check(Files(normalDirectory)==beforeFiles&&PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacy,
                "Normal profile bytes/mtime and legacy preference remain unchanged including fixture store restoration");}
            catch(Exception exception){errors.Add(exception.ToString());}
            Finish(null);
        }
        static void Finish(Exception failure)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            if(failure!=null)errors.Add(failure.ToString());Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"n3-clarity-play.json"),JsonUtility.ToJson(new Report{
                utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,success=errors.Count==0,
                scope="Actual Unity Editor Play, real articulated rig/contact and fixed-size GPU render targets; not Android touch/haptic/FPS acceptance",
                physicalAndroid=false,checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray(),renders=renders.ToArray(),observedCategoryMask=(int)observed},true));
            if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
        }
        static void Fresh(MetroGame game,RouteItem[] items=null,float[] powers=null)
        {
            game.EndProductRun();game.Product.OpenHome();
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Clarity actual motion",MetroMode.Career,
                0,0,180,0,items??Array.Empty<RouteItem>(),powers??Array.Empty<float>()));
            game.presentation.Sync(game.Run);
        }
        static void Step(MetroGame game,int hz)
        {
            game.Advance(1f/hz);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            Require(game.Run.Phase!=RunPhase.Result,"Controlled clarity route ended: "+game.Run.Reason);
            float error=game.presentation.MaxFootError();
            Require(!float.IsNaN(error)&&error<.01f,"Actual articulated foot/deck solve error="+error);
            Observe(game);
        }
        static void To(MetroGame game,float z,int hz=120)
        {
            int guard=hz*30;
            while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<z&&guard-->0)Step(game,hz);
            Require(guard>0&&game.Run.Phase==RunPhase.Running,"Actual approach timed out/paused at "+z);
        }
        static void Swipe(MetroGame game,int x,int y)
        {
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(MetroGame).GetField("pointerStart",flags).SetValue(game,point);
            typeof(MetroGame).GetField("consumed",flags).SetValue(game,false);
            game.SendMessage("Swipe",point+new Vector2(x,y)*Mathf.Max(100,Screen.width*.2f),SendMessageOptions.RequireReceiver);
            game.presentation.Sync(game.Run);Observe(game);
        }
        static void Observe(MetroGame game)
        {
            var effects=game.presentation.GetComponent<MetroSkateEffects>();if(!effects)return;
            observed|=effects.VisibleKinds;
            Require(effects.RendererCount==MetroSkateEffects.PoolSize&&effects.ActiveRendererCount<=MetroSkateEffects.PoolSize,
                "Movement effect pool exceeded its fixed renderer budget");
        }
    }
}
