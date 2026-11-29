using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static partial class MetroCityFeedbackChecks
    {
        static readonly BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;
        static MetroHapticQueue Queue(MetroCityFeedback feedback)
        {
            // Observation adapter ONLY. Never writes private fields, changes counters,
            // bypasses Application.isBatchMode or introduces production success hooks.
            var haptics=typeof(MetroCityFeedback).GetField("haptics",PrivateInstance)?.GetValue(feedback) as MetroCityHaptics;
            var queue=haptics==null?null:typeof(MetroCityHaptics).GetField("queue",PrivateInstance)?.GetValue(haptics) as MetroHapticQueue;
            Require(queue!=null,"P7 private queue layout changed: update Editor-only observation adapter");return queue;
        }
        static int Pending(MetroHapticQueue queue)
        {queue.Allow(true);Require(queue.TryQueue(out int token),"Controlled pure queue fixture could not enqueue token");return token;}
        static void CancelledNow(MetroHapticQueue queue,int token,Action transition,string label)
        {
            int frame=Time.frameCount;transition();
            Require(Time.frameCount==frame&&!queue.Current(token),"Transition waited for LateUpdate instead of same-call cancellation: "+label);
            queue.Allow(true);Require(!queue.Current(token),"Reenable revived transition's stale epoch: "+label);queue.Release();queue.Allow(false);
        }
        static MetroRunDefinition AudioFixture(float[] powers=null)=>new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P7 actual audio fixture",MetroMode.Career,0,0,1000,0,Array.Empty<RouteItem>(),powers??Array.Empty<float>());
        static void AudioTick(MetroGame game,MetroCityFeedback feedback)
        {game.Advance(1f/120);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();feedback.Sync(game.Run);}
        static AudioSource[] OwnedSources(MetroGame game)=>game.GetComponentsInChildren<AudioSource>(true)
            .Where(source=>source.name.StartsWith("Surface / ",StringComparison.Ordinal)||source.name=="City trick accent").ToArray();
        static AudioSource[] OriginalSources(MetroAudioFeedback audio)
        {
            var voices=typeof(MetroAudioFeedback).GetField("voices",PrivateInstance)?.GetValue(audio) as AudioSource[];
            Require(voices!=null,"Original audio ownership adapter changed");
            return voices.Concat(new[]{"ambient","hover","ui"}.Select(name=>typeof(MetroAudioFeedback).GetField(name,PrivateInstance)?.GetValue(audio) as AudioSource)).ToArray();
        }
        public static IEnumerable<string> Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;bool oldQa=game.QaMode;
            var feedback=game.GetComponent<MetroCityFeedback>();var audio=game.GetComponent<MetroAudioFeedback>();
            Require(feedback&&audio,"P7 actual feedback/original audio component missing");float music=audio.MusicVolume,sfx=audio.SfxVolume;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-P7-Scene-"+Guid.NewGuid().ToString("N"));
            string audioPreference=PlayerPrefs.GetString("MetroDrift.Audio.v1",null);
            try
            {
                game.EndProductRun();game.QaMode=true;product.UseTestStore(directory,"{\"wallet\":73,\"best\":11}");product.OpenHome();
                feedback.SendMessage("OnApplicationFocus",true);feedback.SendMessage("OnApplicationPause",false);
                var sources=OwnedSources(game);var ids=sources.Select(source=>source.GetInstanceID()).ToArray();
                var originalSources=OriginalSources(audio);
                Require(sources.Length==4&&feedback.SourceCount==4&&sources.Count(source=>source.loop)==3&&audio.SourceCount==7&&
                    originalSources.Length==7&&originalSources.All(source=>source)&&originalSources.Distinct().Count()==7&&!originalSources.Intersect(sources).Any(),
                    "P7 actual owned four sources overlap/replace original seven");
                checks.Add("Real component owns three loop sources and one accent; original7-source audio contract remains separate");
                audio.SetVolumes(0,1,false);game.StartProductRun(AudioFixture());
                for(int i=0;i<30;i++)AudioTick(game,feedback);
                Require(sources.Where(source=>source.loop).Count(source=>source.volume>.01f)==1&&sources.Single(source=>source.name=="Surface / Station").volume>.18f,
                    "Actual Station loop gain failed with Music0/SFX1");
                foreach(float distance in new[]{270f,390f})
                {
                    int guard=120*60;while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<distance&&guard-->0)AudioTick(game,feedback);
                    Require(guard>0&&game.Run.Phase==RunPhase.Running,"Actual surface travel failed");for(int i=0;i<30;i++)AudioTick(game,feedback);
                    int expected=distance<300?1:2;string name=expected==1?"Surface / Metal":"Surface / Pier";
                    Require(MetroCityFeedback.Surface(game.Run)==expected&&sources.Single(source=>source.name==name).volume>.18f&&sources.Where(source=>source.loop).Count(source=>source.volume>.01f)==1,
                        "Actual grounded travel selected wrong crossfaded loop: "+name);
                }
                Require(game.Run.Jump(),"P7 airborne fixture jump rejected");AudioTick(game,feedback);
                Require(sources.Where(source=>source.loop).All(source=>source.volume==0&&!source.isPlaying),"Actual airborne rider kept ground loop");
                audio.SetVolumes(1,0,false);feedback.Sync(game.Run);Require(sources.All(source=>!source.isPlaying),"SFX0 did not stop new4sources independently of Music1");
                checks.Add("Actual Station→Viaduct→Pier travel crossfades exactly one ground loop; airborne stops ground audio; Music0/SFX1 and Music1/SFX0 remain independent");
                game.Pause();feedback.Sync(game.Run);Require(sources.All(source=>!source.isPlaying),"Paused sources did not stop");
                game.actionButton.onClick.Invoke();for(int i=0;i<120;i++)AudioTick(game,feedback);
                Require(game.Run.Phase==RunPhase.Countdown&&sources.All(source=>!source.isPlaying),"Countdown reactivated new sources");game.EndProductRun();feedback.Sync(game.Run);
                Require(sources.All(source=>!source.isPlaying),"Result source reset failed");
                audio.SetVolumes(.3f,.6f,false);game.StartProductRun(AudioFixture(new[]{2f}));
                while(game.Run.Phase==RunPhase.Running)AudioTick(game,feedback);
                Require(game.Run.Phase==RunPhase.PowerChoice&&sources.All(source=>!source.isPlaying),"Card state did not stop new sources");game.powerButtons[0].onClick.Invoke();
                for(int i=0;i<30;i++)AudioTick(game,feedback);feedback.SendMessage("OnApplicationFocus",false);
                Require(sources.All(source=>!source.isPlaying),"Focus loss did not stop sources");feedback.SendMessage("OnApplicationFocus",true);feedback.SendMessage("OnApplicationPause",true);
                Require(sources.All(source=>!source.isPlaying),"Background callback did not stop sources");feedback.SendMessage("OnApplicationPause",false);game.EndProductRun();
                game.StartProductRun(AudioFixture());feedback.Sync(game.Run);
                Require(sources.Where(source=>source.loop).All(source=>source.volume==0)&&OwnedSources(game).Select(source=>source.GetInstanceID()).SequenceEqual(ids),"New run carried old gains or recreated owned sources");
                checks.Add("Actual pause/countdown/card/result/focus/background/new-run callbacks stop/reset owned sources with stable instance IDs");
                game.EndProductRun();
                var rail=new RouteItem{kind=ItemKind.GrindRail,lane=0,z=32,height=.55f,length=24,instanceId=147001,templateIndex=-1};
                game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P7 true rail audio",MetroMode.Career,0,0,140,0,new[]{rail},Array.Empty<float>()));
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<27.2f)AudioTick(game,feedback);game.Jump();int railGuard=720;
                while(game.Run.Phase==RunPhase.Running&&!game.Run.Grinding&&railGuard-->0)AudioTick(game,feedback);
                Require(railGuard>0&&game.Run.Grinding,"Actual metal surface fixture missed rail catch");
                for(int i=0;i<30;i++)AudioTick(game,feedback);
                Require(MetroCityFeedback.Surface(game.Run)==1&&sources.Single(source=>source.name=="Surface / Metal").volume>.1f,
                    "Actual grind contact failed metal loop routing");game.EndProductRun();
                checks.Add("Real airborne-to-rail catch routes grounded grind contact to metal layer; original7 and new4 source ownership remains distinct");
                checks.AddRange(AccentScene(game,feedback));
                game.StartProductRun(AudioFixture());feedback.Sync(game.Run);

                var queue=Queue(feedback);
                CancelledNow(queue,Pending(queue),game.Pause,"Pause");game.EndProductRun();
                game.StartProductRun(AudioFixture(new[]{2f}));while(game.Run.Distance<1.8f)AudioTick(game,feedback);
                int token=Pending(queue);float dt=(2-game.Run.Distance)/game.Run.CurrentSpeed+.001f;
                CancelledNow(queue,token,()=>game.Advance(dt),"Running→PowerChoice");Require(game.Run.Phase==RunPhase.PowerChoice,"Same-call card fixture missed actual gate");game.EndProductRun();
                game.StartProductRun(AudioFixture());CancelledNow(queue,Pending(queue),game.EndProductRun,"EndProductRun/Abort");
                int blockTemplate=game.route.items.FindIndex(item=>item.kind==ItemKind.Block);
                var block=new RouteItem{kind=ItemKind.Block,lane=0,z=2,height=3,instanceId=147002,templateIndex=blockTemplate};
                game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P7 same-call fatal result",MetroMode.Career,0,0,140,0,new[]{block},Array.Empty<float>()));
                while(game.Run.Distance<1.1f)AudioTick(game,feedback);
                CancelledNow(queue,Pending(queue),()=>game.Advance(.03f),"Real fatal collision→Result");
                Require(game.Run.Phase==RunPhase.Result&&game.Run.EndReason==MetroEndReason.Collision,"P7 same-call Result fixture missed actual fatal collision");
                game.StartProductRun(AudioFixture());CancelledNow(queue,Pending(queue),()=>game.StartProductRun(AudioFixture()),"Product run replacement");game.EndProductRun();
                CancelledNow(queue,Pending(queue),game.StartRun,"Legacy run replacement");game.Run.Abort();game.Advance(0);
                CancelledNow(queue,Pending(queue),()=>Require(game.StartTrainingRun(0),"Training transition fixture rejected"),"Training run replacement");game.EndProductRun();
                product.OpenHome();CancelledNow(queue,Pending(queue),()=>Require(product.SetHapticsEnabled(!product.Profile.HapticsEnabled),"Actual toggle rejected"),"Settings setter");
                CancelledNow(queue,Pending(queue),()=>feedback.SendMessage("OnApplicationFocus",false),"Focus callback");feedback.SendMessage("OnApplicationFocus",true);
                CancelledNow(queue,Pending(queue),()=>feedback.SendMessage("OnApplicationPause",true),"Background callback");feedback.SendMessage("OnApplicationPause",false);
                CancelledNow(queue,Pending(queue),()=>feedback.enabled=false,"Component disable");feedback.enabled=true;
                checks.Add("Editor-only pure pending token + actual Pause/card/abort/product/legacy/training/toggle/focus/disable transition invalidates epoch synchronously without advancing a frame; not Android motor cancellation");

                game.QaMode=false;product.OpenSettings();string before=product.Profile.ToJson();bool enabled=product.Profile.HapticsEnabled;
                string blocked=new MetroProfileStore(directory).PrimaryPath+".tmp";Directory.CreateDirectory(blocked);
                Require(!product.SetHapticsEnabled(!enabled)&&product.Profile.ToJson()==before&&product.Profile.HapticsEnabled==enabled,"Real IO failure did not roll back haptic preference");
                Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(directory),"Unexpected scoped IO fixture path");Directory.Delete(blocked);
                product.HapticsButton.onClick.Invoke();Require(product.Profile.HapticsEnabled!=enabled&&new MetroProfileStore(directory).Load().HapticsEnabled!=enabled,"Actual preference callback retry failed disk persistence");
                Require(PlayerPrefs.GetString("MetroDrift.Audio.v1",null)==audioPreference,"Batch fixtures wrote normal audio preferences");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"P7 scene leaked batch audio");
                capture("p7-haptic-settings.png");checks.Add("QaMode=false real toggle transaction rolls back on IOException, callback retry persists once, existing audio preferences remain unchanged and batch listener stays0");
            }
            finally{game.QaMode=oldQa;feedback.enabled=true;feedback.SendMessage("OnApplicationFocus",true);feedback.SendMessage("OnApplicationPause",false);audio.SetVolumes(music,sfx,false);product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
