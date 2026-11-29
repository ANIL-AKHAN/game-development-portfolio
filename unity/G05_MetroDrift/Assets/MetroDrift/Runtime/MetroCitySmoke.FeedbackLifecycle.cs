#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        static readonly BindingFlags PrivateFields=BindingFlags.Instance|BindingFlags.NonPublic;
        static MetroHapticQueue NativeQueue(MetroCityFeedback feedback)
        {
            var haptics=typeof(MetroCityFeedback).GetField("haptics",PrivateFields)?.GetValue(feedback) as MetroCityHaptics;
            var queue=haptics==null?null:typeof(MetroCityHaptics).GetField("queue",PrivateFields)?.GetValue(haptics) as MetroHapticQueue;
            Require(queue!=null,"QA observer queue fields no longer match production");return queue;
        }
        static AudioSource[] OriginalAudioSources(MetroAudioFeedback audio)
        {
            var voices=typeof(MetroAudioFeedback).GetField("voices",PrivateFields)?.GetValue(audio) as AudioSource[];Require(voices!=null,"QA original source observer changed");
            return voices.Concat(new[]{"ambient","hover","ui"}.Select(name=>typeof(MetroAudioFeedback).GetField(name,PrivateFields)?.GetValue(audio) as AudioSource)).ToArray();
        }
        static MetroRunDefinition EmptyFeedbackDefinition(float[] powers=null)=>new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native controlled queue transition",MetroMode.Career,0,0,140,0,Array.Empty<RouteItem>(),powers??Array.Empty<float>());
        void EmptyFeedbackRun(float[] powers=null)
        {game.StartProductRun(EmptyFeedbackDefinition(powers));Flush();}
        void CancelInSameCall(MetroHapticQueue queue,Action transition,string name)
        {
            // A controlled atomic queue fixture only. No JNI requests or private-field
            // writes: actual production transition must invalidate this pending token.
            queue.Allow(true);Require(queue.TryQueue(out int token),"Controlled native pending queue rejected");int frame=Time.frameCount;transition();
            Require(Time.frameCount==frame&&!queue.Current(token),"Native transition deferred token invalidation until another frame: "+name);
            queue.Allow(true);Require(!queue.Current(token),"Reenable revived stale native token: "+name);queue.Release();queue.Allow(false);
            U(true,"CONTROLLED atomic-token fixture + actual same-call transition invalidates epoch without LateUpdate: "+name+"; not physical Android haptics");
        }
        void TokenTransitions()
        {
            Store("P7-native-transitions");var feedback=game.GetComponent<MetroCityFeedback>();Require(feedback,"Native feedback missing");var queue=NativeQueue(feedback);
            EmptyFeedbackRun();CancelInSameCall(queue,game.Pause,"Pause");End();
            EmptyFeedbackRun(new[]{2f});To(1.8f);float step=(2-game.Run.Distance)/game.Run.CurrentSpeed+.001f;
            CancelInSameCall(queue,()=>game.Advance(step),"Actual power checkpoint");Require(game.Run.Phase==RunPhase.PowerChoice,"Native token test missed card checkpoint");End();
            EmptyFeedbackRun();CancelInSameCall(queue,game.EndProductRun,"Abort/EndProductRun");
            var block=new RouteItem{kind=ItemKind.Block,lane=0,z=2,height=3,instanceId=1480702,templateIndex=game.route.items.FindIndex(item=>item.kind==ItemKind.Block)};
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native real fatal boundary",MetroMode.Career,0,0,140,0,new[]{block},Array.Empty<float>()));To(1.1f);
            CancelInSameCall(queue,()=>game.Advance(.03f),"Fatal collision Result");Require(game.Run.Phase==RunPhase.Result&&game.Run.EndReason==MetroEndReason.Collision,"Native terminal token test lacked real fatal contact");
            EmptyFeedbackRun();CancelInSameCall(queue,()=>game.StartProductRun(EmptyFeedbackDefinition()),"Product new run");End();
            CancelInSameCall(queue,game.StartRun,"Legacy new run");game.Run.Abort();game.Advance(0);
            CancelInSameCall(queue,()=>Require(game.StartTrainingRun(0),"Native training boundary rejected"),"Training new run");End();game.Product.OpenHome();
            CancelInSameCall(queue,()=>Require(game.Product.SetHapticsEnabled(!game.Product.Profile.HapticsEnabled),"Native haptic setter rejected"),"Preference setter");
            CancelInSameCall(queue,()=>feedback.SendMessage("OnApplicationFocus",false),"Focus loss");feedback.SendMessage("OnApplicationFocus",true);
            CancelInSameCall(queue,()=>feedback.SendMessage("OnApplicationPause",true),"Background");feedback.SendMessage("OnApplicationPause",false);
            CancelInSameCall(queue,()=>feedback.enabled=false,"Disable");feedback.enabled=true;
            string directory=System.IO.Path.Combine(rootDirectory,"P7-native-transitions");string blocked=new MetroProfileStore(directory).PrimaryPath+".tmp";
            string before=game.Product.Profile.ToJson();bool enabled=game.Product.Profile.HapticsEnabled;System.IO.Directory.CreateDirectory(blocked);
            Require(!game.Product.SetHapticsEnabled(!enabled)&&game.Product.Profile.ToJson()==before,"Native haptic write failure did not roll back complete profile");
            Require(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(blocked))==System.IO.Path.GetFullPath(directory),"Native scoped obstruction path changed");System.IO.Directory.Delete(blocked);
            game.Product.OpenSettings();game.Product.HapticsButton.onClick.Invoke();
            U(game.Product.Profile.HapticsEnabled!=enabled&&new MetroProfileStore(directory).Load().HapticsEnabled!=enabled,"Native actual haptic setting callback retries/persists once after real IO rollback");completed.Add("tokens");
        }
        void ActualAccent180(MetroCityFeedback feedback)
        {
            int template=game.route.items.FindIndex(item=>item.kind==ItemKind.Platform);var platform=game.route.items[template].Copy();platform.templateIndex=template;platform.instanceId=1480701;
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native real accent180",MetroMode.Career,0,0,140,0,new[]{platform},Array.Empty<float>()));Flush();
            To(platform.z+platform.length-4);Swipe(game,0,1);while(game.Run.JumpElapsed<.14f)Tick();int before=feedback.AccentPlayRequests;
            Swipe(game,0,1);feedback.Sync(game.Run);Require(game.Run.City180Active&&game.Run.City180Entries==1&&feedback.AccentPlayRequests==before+1,
                "Actual native contextual input failed exactly one accent.Play request");
        }
        IEnumerator FeedbackLifecycle()
        {
            Store("P7-native-lifecycle");var original=game.GetComponent<MetroCityFeedback>();var audio=game.GetComponent<MetroAudioFeedback>();Require(original&&audio,"Native feedback lifecycle sources missing");
            original.SendMessage("OnApplicationFocus",true);original.SendMessage("OnApplicationPause",false);float music=audio.MusicVolume,sfx=audio.SfxVolume;audio.SetVolumes(music,.8f,false);
            var seven=OriginalAudioSources(audio);Require(seven.Length==7&&seven.All(source=>source)&&seven.Distinct().Count()==7,"Actual original seven voices missing");
            ActualAccent180(original);int requests=original.AccentPlayRequests;for(int i=0;i<400;i++)original.Sync(game.Run);
            U(original.AccentPlayRequests==requests&&original.OwnedSources.Count==4&&!original.OwnedSources.Intersect(seven).Any(),"Native real180 calls one accent.Play;400 Syncs retain original7/new4 ownership without duplicate request");
            var oldFour=original.OwnedSources.ToArray();Object.Destroy(original);int beforeFrame=Time.frameCount;
            for(int i=0;i<3;i++)yield return null;
            U(Time.frameCount>=beforeFrame+3&&!original&&oldFour.All(source=>!source)&&seven.All(source=>source)&&!game.GetComponent<MetroCityFeedback>(),
                "Native delayed Destroy after three real frames removes owned four voices while original seven survive");
            var replacement=game.gameObject.AddComponent<MetroCityFeedback>();replacement.SendMessage("OnApplicationFocus",true);replacement.SendMessage("OnApplicationPause",false);replacement.Sync(game.Run);beforeFrame=Time.frameCount;
            for(int i=0;i<3;i++)yield return null;
            U(Time.frameCount>=beforeFrame+3&&game.Run.City180Entries==1&&replacement.OwnedSources.Count==4&&replacement.OwnedSources.All(source=>source)&&
                replacement.AccentPlayRequests==0&&!replacement.AccentSource.isPlaying&&!replacement.OwnedSources.Intersect(seven).Any(),
                "Native re-add first Sync baselines genuine nonzero gameplay counters; three real frames create four fresh voices and no stale accent");
            for(int i=0;i<400;i++)replacement.Sync(game.Run);Require(replacement.AccentPlayRequests==0,"Re-added native observer replayed stale entry");End();
            ActualAccent180(replacement);Require(replacement.AccentPlayRequests==1,"New real input after re-add failed one actual accent.Play");
            replacement.enabled=false;replacement.enabled=true;replacement.Sync(game.Run);Require(replacement.AccentPlayRequests==1&&!replacement.AccentSource.isPlaying,"Same-run enable replayed old trick accent");
            End();var rail=new RouteItem{kind=ItemKind.GrindRail,lane=0,z=32,height=.55f,length=24,instanceId=1480703,templateIndex=-1};
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native held slide accent",MetroMode.Career,0,0,140,0,new[]{rail},Array.Empty<float>()));Flush();
            To(27.2f);Swipe(game,0,1);int guard=720;while(!game.Run.Grinding&&game.Run.Phase==RunPhase.Running&&guard-->0)Tick();Require(guard>0&&game.Run.Grinding,"Native accent slide missed actual rail catch");To(game.Run.Distance+.2f);
            int previous=replacement.AccentPlayRequests;var point=new Vector2(Screen.width*.5f,Screen.height*.4f);float clock=1000+game.Run.Time;
            game.HoldManualBegin(point,false,clock);game.HoldManualUpdate(point,clock+.221f);replacement.Sync(game.Run);
            Require(game.Run.Boardsliding&&replacement.AccentPlayRequests==previous+1,"Actual native held boardslide failed one accent.Play");requests=replacement.AccentPlayRequests;
            for(int i=0;i<400;i++)replacement.Sync(game.Run);game.HoldManualEnd(true);End();EmptyFeedbackRun();
            U(replacement.AccentPlayRequests==requests&&!replacement.AccentSource.isPlaying&&replacement.OwnedSources.Count==4&&OriginalAudioSources(audio).SequenceEqual(seven),
                "Native actual boardslide adds one accent;400 Syncs/cancel/new-run add none, all original7/fresh4 sources remain bounded");End();
            audio.SetVolumes(music,sfx,false);game.Product.OpenSettings();beforeFrame=Time.frameCount;for(int i=0;i<3;i++)yield return null;
            U(Time.frameCount>=beforeFrame+3&&game.Product.SettingsScreen.activeInHierarchy&&game.Product.HapticsButton.gameObject.activeInHierarchy,
                "Native final haptic settings UI remains active across three actual frames");Capture("native-haptic-settings");completed.Add("lifecycle");
        }
    }
}
#endif
