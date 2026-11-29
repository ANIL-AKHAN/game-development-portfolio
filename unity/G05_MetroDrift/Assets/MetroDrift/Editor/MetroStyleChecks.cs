using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Independent E1 actual-scene checks. Only the root invokes this runner.
    [InitializeOnLoad] public static partial class MetroStyleChecks
    {
        const string Key="MetroDrift.QA.SelectableStyles";
        static readonly List<string> checks=new List<string>(),errors=new List<string>(),images=new List<string>();
        static double began;static int firstFrame=-1;static IEnumerator work;static bool finishing;
        static MetroGame game;static string storeDirectory,normalBefore,legacyBefore,audioBefore;
        static bool originalQa;static float originalAspect;
        static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
        [Serializable] sealed class Report
        {public bool success,physicalAndroid;public string utc,unityVersion,scope;public string[] checks,errors,images;}
        static MetroStyleChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void RunPlay()
        {
            checks.Clear();errors.Clear();images.Clear();firstFrame=-1;work=null;finishing=false;
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            EditorApplication.EnterPlaymode();Attach();
        }
        static void Attach()
        {
            began=EditorApplication.timeSinceStartup;firstFrame=-1;work=null;finishing=false;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
        }
        static void Log(string text,string stack,LogType kind)
        {if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors.Add(text+"\n"+stack);}
        static void Require(bool value,string name){if(!value)throw new InvalidOperationException(name);}
        static void Check(bool value,string name){Require(value,name);checks.Add(name);}
        static string Digest(string path)
        {using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
        static string Files(string directory)
        {
            if(!Directory.Exists(directory))return "absent";
            return string.Join("\n",Directory.GetFiles(directory,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal)
                .Select(path=>Path.GetRelativePath(directory,path)+":"+File.GetLastWriteTimeUtc(path).Ticks+":"+Digest(path)));
        }
        static void Tick()
        {
            if(finishing)return;
            if(EditorApplication.timeSinceStartup-began>300){Finish(new TimeoutException("Selectable style actual Play timed out"));return;}
            if(!EditorApplication.isPlaying)return;
            try
            {
                if(work==null)
                {
                    game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.Product||!game.presentation)return;
                    if(firstFrame<0){originalQa=game.QaMode;game.QaMode=true;firstFrame=Time.frameCount;return;}
                    if(Time.frameCount<firstFrame+3)return;
                    normalBefore=Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));
                    legacyBefore=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);audioBefore=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);
                    originalAspect=game.presentation.followCamera.aspect;
                    storeDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-Style-QA-"+Guid.NewGuid().ToString("N"));
                    work=RunCases();
                }
                if(!work.MoveNext())Finish(null);
            }
            catch(Exception error){Finish(error);}
        }
        static IEnumerator RunCases()
        {
            Check(Time.frameCount>=firstFrame+3,"Actual Editor Play advanced at least three real frames");
            Check(!Application.isBatchMode||AudioListener.volume==0,"Batch audio remains muted after domain reload");
            MigrationRules();
            game.EndProductRun();game.Product.UseTestStore(storeDirectory,"{\"wallet\":5000,\"best\":11}");game.Product.OpenHome();
            Require(game.Product.HomeGarageButton&&game.Product.GarageMoveStyleButton,"Real Garage/Style entry buttons missing");
            // Exercise the deferred-destruction decoration case before FIRST lazy style clone.
            game.Product.HomeGarageButton.onClick.Invoke();game.Product.GarageWardrobeButton.onClick.Invoke();
            Require(game.Product.BuyOrEquipWardrobe("head-helmet"),"Fixture could not buy/equip real PULSE helmet");
            game.Product.WardrobeBackButton.onClick.Invoke();game.Product.GarageMoveStyleButton.onClick.Invoke();
            Check(game.Product.CurrentPage=="MoveStyle"&&game.Product.MoveStylePreview&&game.Product.MoveStylePreview.Visible,
                "Real Garage, Wardrobe and HAREKET buttons open the independent style preview");
            int helmetFrame=Time.frameCount;
            while(Time.frameCount<helmetFrame+3){EditorApplication.QueuePlayerLoopUpdate();yield return null;}
            game.Product.MoveStylePreview.Tick(.73f);
            Check(game.Product.MoveStylePreview.MaxFootError<.01f,
                "Helmet-equipped first lazy preview survives deferred frame destruction and keeps foot IK below0.01m");
            UiPersistence();
            IoRollback();
            ActualStyles();
            BlockedModes();
            foreach(var ignored in CompactCases())yield return ignored;
            game.EndProductRun();game.Product.OpenHome();
            Check(!game.Product.MoveStylePreview.Visible,"Leaving the style page hides its private preview stage");
            Check(!Application.isBatchMode||AudioListener.volume==0,"Batch audio remains muted after actual styles, IO and UI checks");
        }
        static void Finish(Exception failure)
        {
            if(finishing)return;finishing=true;
            if(failure!=null)errors.Add(failure.ToString());
            try
            {
                RestoreRaster();
                if(game){game.EndProductRun();game.Product.RestoreDefaultStore();game.StartRun();game.presentation.followCamera.aspect=originalAspect;game.QaMode=Application.isBatchMode?true:originalQa;}
                if(normalBefore!=null)Check(Files(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"))==normalBefore&&
                    PlayerPrefs.GetString("MetroDrift.Unity.v1",null)==legacyBefore&&PlayerPrefs.GetString("MetroDrift.Audio.v1",null)==audioBefore,
                    "Normal profile SHA/mtime and saved legacy/audio preferences remain unchanged including fixture cleanup");
            }
            catch(Exception error){errors.Add("Cleanup: "+error);}
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"e1-style-play.json"),JsonUtility.ToJson(new Report{
                success=errors.Count==0,physicalAndroid=false,utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,
                scope="Actual Unity Editor Play, isolated profile/IO, real13-bone preview and wall catches, fixed-size display-sRGB raster; not device touch/FPS",
                checks=checks.ToArray(),errors=errors.ToArray(),images=images.ToArray()},true));
            EditorApplication.Exit(errors.Count==0?0:1);
        }
    }
}
