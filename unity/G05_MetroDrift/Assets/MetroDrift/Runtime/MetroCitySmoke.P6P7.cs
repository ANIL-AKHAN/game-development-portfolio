#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        void RevisionTwoRoutes()
        {
            Store("P6-revision2");
            int currentRevision=MetroProductCatalog.Endless(game.route,31,2).RouteRevision;
            R(MetroProductCatalog.Endless(game.route,31,2).RouteRevision==2&&MetroDailyRoute.Create(game.route,MetroDailyRoute.DayKey(DateTime.UtcNow)).RouteRevision==2,
                "Factory fixture: retained Endless revision2 and current Daily revision2 remain explicit");
            for(int chunk=0;chunk<80;chunk++)Require(MetroChunkCatalog.PatternAt(31,chunk)==MetroChunkCatalog.PatternAt(31,chunk,1),"Old two-argument selection silently changed revision");
            R(Enumerable.Range(0,16).Select(chunk=>MetroCityChunks.PatternAt(31,chunk,2)).Distinct().Count()==16,"Revision2 fixture bag contains16 distinct patterns; rev1 alias remains explicit");
            for(int pattern=10;pattern<16;pattern++)
            {
                var a=MetroCityChunks.Create(game.route,pattern,0,0);var b=MetroCityChunks.Create(game.route,pattern,0,1);
                Require(a.All(item=>item.z>=24&&item.z+item.length<=96)&&b.All(item=>item.z>=24&&item.z+item.length<=96)&&
                    a.Select(item=>item.instanceId).Distinct().Count()==a.Length&&b.Select(item=>item.instanceId).Distinct().Count()==b.Length,
                    "City variant fixture violates quiet bounds/identity");
                string layoutA=string.Join("|",a.Select(item=>item.kind+":"+item.z+":"+item.length)),layoutB=string.Join("|",b.Select(item=>item.kind+":"+item.z+":"+item.length));
                Require(layoutA!=layoutB,"City variation is only a lane mirror rather than physical layout variation");
            }
            R(true,"Twelve city variant MODEL fixtures have unique source IDs, quiet boundaries and actual z/length changes beyond lane mirroring");
            var decor=game.presentation.GetComponent<MetroCitySetpieceView>();Require(decor&&decor.CreatedRoots==9&&decor.CacheCapacity==3,"Saved city setpiece pool/cache missing");
            int roots=decor.CreatedRoots;var seen=new System.Collections.Generic.HashSet<int>();
            for(int pattern=10;pattern<16;pattern++)
            {
                int seed=1;while(seed<100000&&(MetroChunkCatalog.PatternAt(seed,0,currentRevision)!=pattern||MetroCityChunks.VariantAt(seed,0)!=0))seed++;
                Require(seed<100000,"City seed fixture search failed");game.StartProductRun(MetroProductCatalog.Endless(game.route,seed,2));Flush();
                // Genuine center-lane lower route, no position/counter assignments.
                To(40);Require(game.Run.Phase==RunPhase.Running&&game.Run.Items.Count<=96&&game.presentation.RoutePool.ActiveCount<=96,"Actual city lower route failed/live item budget overflow");
                int type=MetroCityChunks.SetpieceForPattern(pattern);seen.Add(type);
                U(decor.CreatedRoots==9&&decor.ActiveRoots<=3&&decor.Root(0,type)&&decor.Root(0,type).gameObject.activeInHierarchy&&
                    decor.Root(0,type).GetComponentsInChildren<MeshFilter>().All(filter=>filter.sharedMesh&&filter.sharedMesh.vertexCount>0)&&
                    decor.Root(0,type).GetComponentsInChildren<Collider>(true).Length==0,"Native real center route and actual collider-free setpiece render: pattern"+pattern);
                if(pattern<13)Capture("city-setpiece-"+type);To(100);End();
            }
            Require(seen.Count==3,"Actual route entries did not render all three city setpiece types");
            int upperSeed=1;while(MetroChunkCatalog.PatternAt(upperSeed,0,currentRevision)!=10||MetroCityChunks.VariantAt(upperSeed,0)!=0)Require(++upperSeed<100000,"Upper route seed search failed");
            game.StartProductRun(MetroProductCatalog.Endless(game.route,upperSeed,2));Swipe(game,1,0);Flush();
            var platform=game.Run.Items.First(item=>item.kind==ItemKind.Platform);To(platform.z+9);
            U(game.Run.Grounded&&game.Run.Surface>=0&&Mathf.Abs(game.Run.Y-1.05f)<.001f,"Native city technical alternative climbs actual1.05m ramp surface");Capture("city-upper-surface");
            To(platform.z+platform.length+.2f);Require(!game.Run.Grounded,"City platform end failed natural fall");To(platform.z+platform.length+8);
            U(game.Run.Grounded&&game.Run.Y==0,"Native upper surface edge actually falls and lands on lower route");
            float savedDistance=game.Run.Distance;long lookups=decor.CatalogLookups;
            for(int i=0;i<400;i++)decor.Sync(game.Run,game.presentation);
            U(decor.CreatedRoots==roots&&decor.CatalogLookups==lookups&&decor.ActiveRoots<=3,"Native steady-frame city pool stays9 roots/3cache slots without repeated catalog lookups");
            // Explicit PRESENTATION SEEK fixture, restored before any settlement.
            for(int i=0;i<400;i++){game.Run.Distance=i*120+.2f;decor.Sync(game.Run,game.presentation);Require(decor.CreatedRoots==9&&decor.ActiveRoots<=3,"City presentation seek grew root pool");}
            game.Run.Distance=savedDistance;decor.Sync(game.Run,game.presentation);decor.enabled=false;for(int i=0;i<120;i++)decor.Sync(game.Run,game.presentation);
            U(decor.ActiveRoots==0&&decor.CreatedRoots==9,"Disabled city component cannot reactivate nine owned roots through public Sync");decor.enabled=true;Flush();End();
            completed.Add("revision2");
        }
        void Feedback()
        {
            Store("P7-feedback");var feedback=game.GetComponent<MetroCityFeedback>();var audio=game.GetComponent<MetroAudioFeedback>();
            Require(feedback&&audio,"Saved city feedback component missing");
            var sources=game.GetComponentsInChildren<AudioSource>(true).Where(source=>source.name.StartsWith("Surface / ",StringComparison.Ordinal)||source.name=="City trick accent").ToArray();
            U(feedback.SourceCount==4&&sources.Length==4&&audio.SourceCount==7,"Native new4 owned sources remain separate from original7 source contract");
            var hashes=new System.Collections.Generic.HashSet<string>();
            foreach(string name in new[]{"Station","Metal","Pier"})
            {
                var clip=Resources.Load<AudioClip>("MetroCityAudio/"+name);Require(clip&&clip.channels==1&&clip.frequency==44100&&clip.samples==88200,"Packaged city PCM clip missing/wrong format: "+name);
                var samples=new float[clip.samples];Require(clip.GetData(samples,0)&&samples.All(x=>!float.IsNaN(x)&&!float.IsInfinity(x)&&Mathf.Abs(x)<1)&&
                    samples.Any(x=>Mathf.Abs(x)>.00001f)&&Mathf.Abs(samples[0])<.000001f&&Mathf.Abs(samples[samples.Length-1])<.000001f,"Packaged loop PCM empty/clipped/nonfinite or discontinuous endpoint: "+name);
                using(var sha=System.Security.Cryptography.SHA256.Create()){byte[] bytes=new byte[samples.Length*4];Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);hashes.Add(Convert.ToBase64String(sha.ComputeHash(bytes)));}
            }
            U(hashes.Count==3,"Native three real mono PCM loops have nonzero distinct samples and zero endpoints (no physical listening claim)");
            // Controlled component callback fixture, not an OS focus/device test.
            feedback.SendMessage("OnApplicationFocus",true);feedback.SendMessage("OnApplicationPause",false);
            float music=audio.MusicVolume,sfx=audio.SfxVolume;audio.SetVolumes(0,1,false);
            try
            {
                game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native surface audio",MetroMode.Career,0,0,1000,0,Array.Empty<RouteItem>(),Array.Empty<float>()));
                for(int i=0;i<30;i++){Tick();feedback.Sync(game.Run);}
                U(sources.Any(source=>source.loop&&source.volume>0)&&AudioListener.volume==0,"Native SFX gains run independently with music0 while batch speaker output stays0");
                foreach(float distance in new[]{270f,390f})
                {To(distance);feedback.Sync(game.Run);for(int i=0;i<30;i++){Tick();feedback.Sync(game.Run);}int wanted=distance<300?1:2;
                    U(MetroCityFeedback.Surface(game.Run)==wanted&&sources.Any(source=>source.loop&&source.volume>0),"Native actual grounded travel selects environment surface layer"+wanted);}
                Swipe(game,0,1);Tick();feedback.Sync(game.Run);U(sources.Where(source=>source.loop).All(source=>source.volume==0&&!source.isPlaying),"Native actual airborne rider stops ground loops");
                audio.SetVolumes(1,0,false);feedback.Sync(game.Run);U(sources.All(source=>!source.isPlaying),"Native SFX0 stops all new sources without using Music as a proxy");
                game.Pause();feedback.Sync(game.Run);U(sources.All(source=>!source.isPlaying)&&AudioListener.volume==0,"Native pause stops4 new sources and retains batch mute");End();
            }
            finally{audio.SetVolumes(music,sfx,false);}
            var queue=new MetroHapticQueue();queue.Allow(true);Require(queue.TryQueue(out int old)&&!queue.TryQueue(out _),"Pure haptic queue allowed more than one pending job");
            queue.Cancel();queue.Allow(true);R(!queue.Current(old),"Pure queue fixture: cancellation/reenable cannot revive stale UI token");queue.Release();
            var haptics=new MetroCityHaptics();haptics.Allow(true);
            R(!haptics.Request(MetroCityTouch.Contact)&&!haptics.Request(MetroCityTouch.Completion),"Batch haptic Request returnsfalse without JNI/hardware (Windows no-op is not Android haptic evidence)");
            R(MetroAudioPolicy.ListenerGainForProcess(.63f,false)==.63f&&MetroAudioPolicy.ListenerGainForProcess(.63f,true)==0,
                "Pure audio policy fixture preserves interactive gain separately from batch mute; normal audible launch still requires release check");
            completed.Add("feedback");
        }
    }
}
#endif
