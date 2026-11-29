using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static class MetroBetaChecks
    {
        static void Require(bool value,string message) { if(!value)throw new Exception(message); }
        public static IEnumerable<string> Rules(MetroRoute route)
        {
            var profile=MetroProfileV2.FromJson(null,null);
            Require(profile.TargetFrameRate==60&&!profile.ReducedMotion&&!profile.ReducedEffects,"Fresh beta settings are not valid defaults.");
            profile.TargetFrameRate=30;profile.ReducedMotion=profile.ReducedEffects=true;
            var loaded=MetroProfileV2.FromJson(profile.ToJson(),null);
            Require(loaded.TargetFrameRate==30&&loaded.ReducedMotion&&loaded.ReducedEffects,"Beta settings JSON roundtrip failed.");
            Require(Mathf.Approximately(MetroAudioPolicy.ListenerGainForProcess(.63f,false),.63f)&&
                MetroAudioPolicy.ListenerGainForProcess(.63f,true)==0,
                "Batch audio policy changed normal listening gain or failed to silence batch.");
            Require(!MetroAudioPolicy.ShouldPersistUserAudioPreferences(true,true,false)&&
                !MetroAudioPolicy.ShouldPersistUserAudioPreferences(false,true,true)&&
                MetroAudioPolicy.ShouldPersistUserAudioPreferences(false,true,false),"Batch/QA audio preferences may overwrite user listening settings.");
            return new[]{"Beta settings roundtrip preserves 30FPS and reduced motion/effects", "Audio policy preserves normal gain and prevents batch/QA preference writes"};
        }
        static float LineEnergy(MetroPowerVisuals visuals)
        {
            var root=visuals.transform.Find("Board power fields");
            Require(root,"Actual power field root is missing.");
            return root.GetComponentsInChildren<LineRenderer>(true).Where(line=>line.enabled)
                .Sum(line=>line.widthMultiplier*(line.startColor.a+line.endColor.a));
        }
        static void Bounds(MetroPresentation view)
        {
            void Point(Vector3 world,string name)
            {
                Vector3 p=view.followCamera.WorldToViewportPoint(world);
                Require(p.z>0&&p.x>.005f&&p.x<.995f&&p.y>.005f&&p.y<.995f,"Reduced-motion software camera clips "+name+" at "+p+" aspect="+view.followCamera.aspect);
            }
            foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>())
            {
                if(!renderer.enabled||renderer.transform==view.shield)continue;
                if(renderer is SkinnedMeshRenderer skin)foreach(var p in MetroChecks.SkinnedWorldVertices(skin))Point(p,renderer.name);
                else {var filter=renderer.GetComponent<MeshFilter>();if(filter&&filter.sharedMesh)foreach(var p in filter.sharedMesh.vertices)Point(filter.transform.TransformPoint(p),renderer.name);}
            }
        }
        static void CheckPortraitSettings(MetroGame game, Selectable[] controls)
        {
            var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var scaler=canvas.GetComponent<CanvasScaler>();
            float priorMatch=scaler?scaler.matchWidthOrHeight:0;
            var camera=game.presentation.followCamera;
            var mode=canvas.renderMode;var worldCamera=canvas.worldCamera;float plane=canvas.planeDistance;
            var target=camera.targetTexture;float aspect=camera.aspect;
            var min=game.safeArea.anchorMin;var max=game.safeArea.anchorMax;
            var offsetMin=game.safeArea.offsetMin;var offsetMax=game.safeArea.offsetMax;
            try
            {
                foreach(var size in new[]{new Vector2Int(390,844),new Vector2Int(360,800),new Vector2Int(412,915),new Vector2Int(640,480)})
                {
                    var portrait=new RenderTexture(size.x,size.y,24);
                    try
                    {
                        camera.targetTexture=portrait;camera.aspect=(float)size.x/size.y;
                        if(scaler)scaler.matchWidthOrHeight=size.x>size.y?1:0;
                        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
                        // Deliberate software cutout/gesture padding, not a claim about a physical phone.
                        game.safeArea.anchorMin=new Vector2(.025f,.05f);game.safeArea.anchorMax=new Vector2(.975f,.95f);
                        game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;
                        if(scaler)scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);
                        Canvas.ForceUpdateCanvases();camera.Render();
                        if(scaler)scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);
                        Canvas.ForceUpdateCanvases();
                        foreach(var selectable in controls)
                        {
                            var rect=(RectTransform)selectable.transform;var corners=new Vector3[4];rect.GetWorldCorners(corners);
                            string context=" control="+selectable.name+" rect="+rect.rect+" canvas="+((RectTransform)canvas.transform).rect+
                                " safe="+game.safeArea.rect+" scale="+canvas.scaleFactor+" portrait="+size;
                            Require(rect.rect.width>=48&&rect.rect.height>=48,"Settings target smaller than48 logical UI units;"+context);
                            foreach(var point in corners)
                            {
                                var local=game.safeArea.InverseTransformPoint(point);
                                Require(game.safeArea.rect.Contains(new Vector2(local.x,local.y)),"Settings target outside portrait software safe area;"+context);
                            }
                        }
                    }
                    finally {camera.targetTexture=target;portrait.Release();UnityEngine.Object.DestroyImmediate(portrait);}
                }
            }
            finally
            {
                camera.targetTexture=target;camera.aspect=aspect;canvas.renderMode=mode;canvas.worldCamera=worldCamera;canvas.planeDistance=plane;
                game.safeArea.anchorMin=min;game.safeArea.anchorMax=max;game.safeArea.offsetMin=offsetMin;game.safeArea.offsetMax=offsetMax;
                if(scaler)scaler.matchWidthOrHeight=priorMatch;
                if(scaler)scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);Canvas.ForceUpdateCanvases();
            }
        }
        public static IEnumerable<string> Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();
            var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            int previousFrameRate=Application.targetFrameRate;
            float previousAspect=game.presentation.followCamera.aspect;
            var audio=game.GetComponent<MetroAudioFeedback>();float music=audio.MusicVolume,sfx=audio.SfxVolume;
            const string audioKey="MetroDrift.Audio.v1";
            bool hadAudioPrefs=PlayerPrefs.HasKey(audioKey);string audioPrefs=PlayerPrefs.GetString(audioKey,"");
            try
            {
                product.UseTestStore(directory);product.OpenHome();product.HomeSettingsButton.onClick.Invoke();
                product.Fps30Button.onClick.Invoke();
                Require(Application.targetFrameRate==30&&new MetroProfileStore(directory).Load().TargetFrameRate==30,"Actual 30FPS setting was not applied and persisted.");
                product.Fps60Button.onClick.Invoke();
                Require(Application.targetFrameRate==60&&new MetroProfileStore(directory).Load().TargetFrameRate==60,"Actual 60FPS setting was not applied and persisted.");
                string blocked=new MetroProfileStore(directory).PrimaryPath+".tmp";Directory.CreateDirectory(blocked);
                Require(!product.SetTargetFrameRate(30)&&product.Profile.TargetFrameRate==60&&Application.targetFrameRate==60,"Failed FPS save did not retain the previous profile/runtime setting.");
                Directory.Delete(blocked);
                CheckPortraitSettings(game,new Selectable[]{product.Fps30Button,product.Fps60Button,product.ReducedMotionButton,product.ReducedEffectsButton,product.SettingsBackButton,product.MusicSlider,product.SfxSlider});
                capture("m5-settings.png");
                checks.Add("Actual30/60FPS buttons persist, failed save rolls back, and settings targets retain48 logical UI units in three portrait and one landscape RenderTexture layouts with software safe-area padding");
                product.ReducedMotionButton.onClick.Invoke();product.ReducedEffectsButton.onClick.Invoke();
                var settings=new MetroProfileStore(directory).Load();
                Require(settings.ReducedMotion&&settings.ReducedEffects,"Actual accessibility buttons did not persist their settings.");
                game.StartRun();game.Run.Distance=10;game.presentation.Sync(game.Run);
                float groundCameraY=game.presentation.followCamera.transform.position.y;
                game.Jump();for(int i=0;i<40;i++)game.Advance(1f/120);game.presentation.Sync(game.Run);
                Require(game.Run.Y>.5f&&Mathf.Abs(game.presentation.followCamera.transform.position.y-groundCameraY)<.01f,
                    "Reduced-motion jump camera follows airborne rider height instead of the surface.");
                foreach(float aspect in new[]{390f/844,360f/800,412f/915})
                foreach(int lane in new[]{-1,0,1})
                {
                    game.presentation.followCamera.aspect=aspect;game.StartRun();game.Run.Distance=10;game.Run.X=game.Run.Target=lane;
                    game.presentation.Sync(game.Run);Bounds(game.presentation);
                    game.Jump();for(int tick=0;tick<40;tick++)game.Advance(1f/120);game.presentation.Sync(game.Run);Bounds(game.presentation);
                }
                game.StartRun();game.Run.Distance=10;game.Jump();for(int tick=0;tick<40;tick++)game.Advance(1f/120);
                game.presentation.followCamera.aspect=previousAspect;game.presentation.Sync(game.Run);
                capture("m5-reduced-motion.png");
                checks.Add("Reduced-motion jump camera stays at surface height and character/board fit three software screen ratios in all lanes");
                game.Run.Effects[0]=8;game.Run.Effects[1]=8;
                product.SetReducedEffects(false);game.presentation.Sync(game.Run);
                float fullEnergy=LineEnergy(game.presentation.PowerVisuals),time=game.Run.Time,magnet=game.Run.Effects[0],doubled=game.Run.Effects[1];
                var finish=game.presentation.followCamera.GetComponent<MetroImageFinish>();float fullBloom=finish.bloom;
                product.SetReducedEffects(true);game.presentation.Sync(game.Run);
                Require(LineEnergy(game.presentation.PowerVisuals)<fullEnergy&&finish.bloom<fullBloom&&game.Run.Time==time&&game.Run.Effects[0]==magnet&&game.Run.Effects[1]==doubled,
                    "Reduced effects did not reduce actual line/bloom output or changed gameplay clocks/power strengths.");
                checks.Add("Reduced effects lower actual power-line energy and bloom without changing powers or simulation time");
                game.StartRun();game.Run.Effects[0]=8;
                var finger=typeof(MetroGame).GetField("finger",BindingFlags.Instance|BindingFlags.NonPublic);finger.SetValue(game,7);
                game.SendMessage("OnApplicationFocus",false);time=game.Run.Time;magnet=game.Run.Effects[0];
                for(int i=0;i<30;i++)game.Advance(1f/30);
                Require(game.Run.Phase==RunPhase.Paused&&(int)finger.GetValue(game)==-1&&game.Run.Time==time&&game.Run.Effects[0]==magnet,"Focus loss did not clear gesture and pause gameplay/power time.");
                game.SendMessage("OnApplicationFocus",true);game.Action();game.Advance(1);game.Advance(1);
                Require(game.Run.Phase==RunPhase.Countdown&&game.Run.Time==time,"Resume skipped the three-second countdown.");game.Advance(1);
                Require(game.Run.Phase==RunPhase.Running&&game.Run.Time==time,"Resume countdown advanced the active run clock.");
                finger.SetValue(game,8);game.SendMessage("OnApplicationPause",true);
                Require(game.Run.Phase==RunPhase.Paused&&(int)finger.GetValue(game)==-1,"Application pause did not cancel the active gesture.");
                game.SendMessage("OnApplicationPause",false);game.Action();game.Advance(3);
                game.Run.Distance=104.9f;game.Advance(1f/30);
                Require(game.Run.Phase==RunPhase.PowerChoice,"Lifecycle test did not reach an actual power card gate.");
                time=game.Run.Time;magnet=game.Run.Effects[0];game.SendMessage("OnApplicationFocus",false);game.Advance(1);
                Require(game.Run.Phase==RunPhase.PowerChoice&&game.Run.Time==time&&game.Run.Effects[0]==magnet,"Backgrounding a power-card selection advanced clocks or dismissed the choice.");
                game.SendMessage("OnApplicationFocus",true);game.powerButtons[0].onClick.Invoke();
                checks.Add("Actual focus/pause callbacks clear gestures, freeze active/power clocks, preserve cards and require three-second resume");
                audio.SetVolumes(.12f,.34f,true);audio.PlayMenu();
                if(Application.isBatchMode)
                    Require(AudioListener.volume==0&&MetroAudioPolicy.BatchBeforeSceneLoadApplied&&PlayerPrefs.HasKey(audioKey)==hadAudioPrefs&&PlayerPrefs.GetString(audioKey,"")==audioPrefs,
                        "Batch settings/events unmuted the listener or persisted user audio preferences.");
                checks.Add("Batch listener stays silent through setting/event callbacks and existing user audio preferences remain untouched (no physical audition claim)");
            }
            finally
            {
                game.SendMessage("OnApplicationFocus",true);game.SendMessage("OnApplicationPause",false);
                product.RestoreDefaultStore();game.StartRun();audio.SetVolumes(music,sfx,false);
                Application.targetFrameRate=previousFrameRate;game.presentation.followCamera.aspect=previousAspect;
                string full=Path.GetFullPath(directory),temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
                if(!full.StartsWith(temp,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(full).StartsWith("MetroDrift-QA-",StringComparison.Ordinal))throw new InvalidOperationException("Unexpected beta QA cleanup path.");
                if(Directory.Exists(full))Directory.Delete(full,true);
            }
            return checks;
        }
    }
}
