using UnityEngine;
using System.Collections.Generic;

namespace MetroDrift
{
    // Four bounded feedback sources, separate from the seven original audio sources.
    [DisallowMultipleComponent]
    public sealed class MetroCityFeedback:MonoBehaviour
    {
        readonly AudioSource[] surfaces=new AudioSource[3];
        readonly AudioSource[] ownedSources=new AudioSource[4];
        readonly float[] gains=new float[3];
        readonly MetroCityHaptics haptics=new MetroCityHaptics();
        AudioSource accent;AudioClip accentClip;
        MetroGame game;MetroAudioFeedback existing;
        string runId;
        bool focused=true,background;
        float previousTime;
        int entries180,entriesSlide,clean180,cleanSlide,landings,powers;
        public int SourceCount=>4;
        public IReadOnlyList<AudioSource> OwnedSources=>ownedSources;
        public AudioSource SurfaceSource(int index)=>surfaces[index];
        public AudioSource AccentSource=>accent;
        // Lifetime request counts; new runs baseline gameplay counters without erasing evidence.
        public int AccentPlayRequests {get;private set;}
        public int SurfacePlayRequests {get;private set;}
        public int AccentPlayCount=>AccentPlayRequests;
        public int SurfacePlayCount=>SurfacePlayRequests;

        void Awake()
        {
            game=GetComponent<MetroGame>();existing=GetComponent<MetroAudioFeedback>();
            string[] names={"Station","Metal","Pier"};
            for(int i=0;i<3;i++)
            {
                surfaces[i]=Source("Surface / "+names[i],true);
                ownedSources[i]=surfaces[i];
                surfaces[i].clip=Resources.Load<AudioClip>("MetroCityAudio/"+names[i]);
            }
            accent=Source("City trick accent",false);
            ownedSources[3]=accent;
            accentClip=Resources.Load<AudioClip>("MetroAudio/Power");
            MetroAudioPolicy.EnforceBatchSilence();
        }
        AudioSource Source(string name,bool loop)
        {
            var child=new GameObject(name);child.transform.SetParent(transform,false);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;
            source.spatialBlend=0;source.dopplerLevel=0;source.volume=0;source.priority=loop?190:72;
            return source;
        }
        void OnEnable(){runId=null;}
        void LateUpdate()
        {MetroAudioPolicy.EnforceBatchSilence();if(game&&game.Run!=null)Sync(game.Run);}
        public void Sync(MetroRun run)
        {
            if(run==null)return;
            if(!existing)existing=GetComponent<MetroAudioFeedback>();
            bool fresh=runId!=run.Id;
            if(fresh)
            {
                StopSources();haptics.Cancel();runId=run.Id;previousTime=run.Time;
                entries180=run.City180Entries;entriesSlide=run.BoardslideEntries;
                clean180=run.CleanCity180s;cleanSlide=run.CleanBoardslides;
                landings=run.Landings;powers=run.Pickups[0]+run.Pickups[1]+run.Pickups[2];
            }
            float dt=Mathf.Max(0,run.Time-previousTime);previousTime=run.Time;
            bool active=isActiveAndEnabled&&focused&&!background&&run.Phase==RunPhase.Running;
            bool preference=game&&game.Product&&game.Product.Profile!=null&&game.Product.Profile.HapticsEnabled;
            haptics.Allow(active&&preference&&!Application.isBatchMode);
            float sfx=existing?existing.SfxVolume:0;
            bool audible=active&&sfx>0;
            int surface=Surface(run);
            if(!audible)StopSources();
            else if(!run.Grounded||run.WallRiding)StopSurfaceSources();
            else for(int i=0;i<3;i++)
            {
                bool selected=run.Grounded&&!run.WallRiding&&surface==i;
                gains[i]=Mathf.MoveTowards(gains[i],selected?1:0,dt/.12f);
                var source=surfaces[i];source.volume=sfx*.19f*gains[i];
                source.pitch=Mathf.Lerp(.88f,1.12f,Mathf.Clamp01(run.CurrentSpeed/18));
                if(selected&&!source.isPlaying&&source.clip){source.Play();SurfacePlayRequests++;}
                else if(!selected&&gains[i]<=0&&source.isPlaying)source.Stop();
            }
            int picked=run.Pickups[0]+run.Pickups[1]+run.Pickups[2];
            if(active)
            {
                if(run.City180Entries>entries180||run.BoardslideEntries>entriesSlide)
                {
                    if(audible&&accentClip){accent.Stop();accent.clip=accentClip;accent.volume=sfx*.44f;accent.pitch=run.City180Entries>entries180?1.15f:.76f;accent.Play();AccentPlayRequests++;}
                }
                if(run.CleanCity180s>clean180||run.CleanBoardslides>cleanSlide)haptics.Request(MetroCityTouch.Completion);
                else if(picked>powers)haptics.Request(MetroCityTouch.Selection);
                else if(run.City180Entries>entries180||run.BoardslideEntries>entriesSlide||run.Landings>landings)
                    haptics.Request(MetroCityTouch.Contact);
            }
            entries180=run.City180Entries;entriesSlide=run.BoardslideEntries;
            clean180=run.CleanCity180s;cleanSlide=run.CleanBoardslides;landings=run.Landings;powers=picked;
        }
        public static int Surface(MetroRun run)
        {
            if(run.Grinding||run.Surface>=0)return 1;
            var environment=MetroOutdoorStation.EnvironmentAt(run,run.Distance);
            return environment==MetroOutdoorStation.Environment.Pier?2:environment==MetroOutdoorStation.Environment.Viaduct?1:0;
        }
        void StopSources()
        {StopSurfaceSources();if(accent){accent.Stop();accent.volume=0;}}
        void StopSurfaceSources()
        {for(int i=0;i<3;i++){gains[i]=0;if(surfaces[i]){surfaces[i].Stop();surfaces[i].volume=0;}}}
        public void CancelHaptics()=>haptics.Cancel();
        public void Suspend(){StopSources();haptics.Cancel();}
        void OnApplicationFocus(bool focus){focused=focus;if(!focus){StopSources();haptics.Cancel();}}
        void OnApplicationPause(bool paused){background=paused;if(paused){StopSources();haptics.Cancel();}}
        void OnDisable(){StopSources();haptics.Cancel();}
        void OnDestroy()
        {haptics.Cancel();for(int i=0;i<3;i++)if(surfaces[i])Destroy(surfaces[i].gameObject);if(accent)Destroy(accent.gameObject);}
    }
}
