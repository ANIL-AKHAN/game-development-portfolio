using System;
using UnityEngine;

namespace MetroDrift
{
    // Presentation only: no collision, route, touch or profile mutations.
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class MetroLivingStation : MonoBehaviour
    {
        [Serializable] public sealed class Joint { public Transform Bone; public Quaternion Rest; public string Role; }
        [Serializable] public sealed class Passenger
        {
            public Transform Root,Walkway; public int ModuleIndex; public Joint[] Joints=Array.Empty<Joint>();
            public Vector3 RestPosition; public Quaternion RestRotation; public float Phase, FootOffset, FootprintRadius, MeasuredHeight;
        }
        [Serializable] public sealed class Train { public Transform Root; public int ModuleIndex; }
        public MetroGame Game;
        public MetroStationFamilies Families;
        public Passenger[] Passengers=Array.Empty<Passenger>();
        public Train[] Trains=Array.Empty<Train>();
        public AudioClip[] Announcements=new AudioClip[3];
        public AudioSource AnnouncementSource, TrainSource;
        public int AnnouncementRequests {get;private set;}
        public int LastAnnouncementFamily {get;private set;}=-1;
        public string LastAnnouncementClip {get;private set;}="";
        public float SimulationTime {get;private set;}
        public bool AudioPaused {get;private set;}
        public int SourceCount=>(AnnouncementSource?1:0)+(TrainSource?1:0);
        public int VisiblePassengers {get;private set;}
        public int VisibleTrains {get;private set;}
        string runId; int seenFamily=-1,pending=-1; float lastAnnouncement=-100;
        MetroAudioFeedback audioFeedback; MetroAccessibility accessibility;
        bool focused=true,applicationPaused,trainRequested;
        void Awake()
        {
            MetroAudioPolicy.EnforceBatchSilence();
            if(Game){audioFeedback=Game.GetComponent<MetroAudioFeedback>();accessibility=Game.GetComponent<MetroAccessibility>();}
        }
        public static void Pose(Passenger p,float time,bool reduced)
        {
            float a=(time+p.Phase)*Mathf.PI*2/1.3f;
            float walk=reduced?0:Mathf.Sin(a),breath=Mathf.Sin((time+p.Phase)*Mathf.PI*2/.7f);
            foreach(var j in p.Joints)
            {
                float sign=j.Role.EndsWith("L",StringComparison.Ordinal)?1:-1;
                Vector3 angles=Vector3.zero;
                if(j.Role.StartsWith("Thigh",StringComparison.Ordinal))angles.x=walk*12*sign;
                else if(j.Role.StartsWith("Shin",StringComparison.Ordinal))angles.x=Mathf.Max(0,-walk*sign)*9;
                else if(j.Role.StartsWith("UpperArm",StringComparison.Ordinal))angles.x=-walk*8*sign;
                else if(j.Role=="Spine")angles.x=breath*(reduced?.25f:.7f);
                else if(j.Role=="Head")angles.y=breath*(reduced?.4f:1.3f);
                if(j.Bone)j.Bone.localRotation=j.Rest*Quaternion.Euler(angles);
            }
        }
        public static void PlacePassenger(Passenger p,int family,float time,bool reduced)
        {
            float phase=(time+p.Phase)*Mathf.PI*2/9;
            float span=family==1?.18f:.42f;
            float travel=reduced?0:Mathf.Sin(phase)*span;
            float yaw=reduced?0:Mathf.Lerp(180,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.18f,Mathf.Cos(phase))));
            float sideX=family==0?-4.5f:4.5f;
            p.Root.localPosition=new Vector3(sideX,p.FootOffset+(family==1?.06f:0),(family==1?1.05f:0)+travel);
            if(p.Walkway)p.Walkway.localPosition=new Vector3(sideX,-.05f,0);
            p.Root.localRotation=p.RestRotation*Quaternion.Euler(0,yaw,0);
            Pose(p,time,reduced);
        }
        int Family(int module,MetroRun run)
        {
            if(!Families||module<0||module>=Families.Rows.Length)return -1;
            float scale=Game&&Game.presentation?Game.presentation.distanceScale:1.4f;
            MetroStationFlow.ModuleZ(module,run.Distance*scale,Families.Rows.Length,out int cycle);
            float absolute=(module+cycle*Families.Rows.Length)*MetroStationFlow.ModuleLength/scale;
            return MetroOutdoorStation.EnvironmentAt(run,absolute)==MetroOutdoorStation.Environment.Station?Families.ActiveFamilyForModule(module):-1;
        }
        public void Sync(MetroRun run)
        {
            if(run==null)return;MetroAudioPolicy.EnforceBatchSilence();SimulationTime=run.Time;
            if(runId!=run.Id){StopAudio();runId=run.Id;seenFamily=-1;pending=-1;lastAnnouncement=-100;}
            bool reduced=accessibility&&accessibility.ReducedMotion;
            VisiblePassengers=0;VisibleTrains=0;
            foreach(var p in Passengers)
            {
                if(p==null||!p.Root)continue;int family=Family(p.ModuleIndex,run);bool visible=family>=0;
                p.Root.gameObject.SetActive(visible);if(!visible)continue;
                PlacePassenger(p,family,run.Time,reduced);VisiblePassengers++;
            }
            foreach(var t in Trains)
            {
                if(t==null||!t.Root)continue;bool visible=Family(t.ModuleIndex,run)==0;
                t.Root.gameObject.SetActive(visible);if(!visible)continue;
                t.Root.localPosition=new Vector3(-5.2f,0,reduced?0:Mathf.Sin(run.Time*.4f+t.ModuleIndex)*1.5f);VisibleTrains++;
            }
            int current=MetroStationFamilies.FamilyAt(run,run.Distance);
            if(MetroOutdoorStation.EnvironmentAt(run,run.Distance)!=MetroOutdoorStation.Environment.Station)
            {StopAudio();seenFamily=-1;pending=-1;return;}
            if(current!=seenFamily){seenFamily=current;pending=current;}
            bool running=run.Phase==RunPhase.Running&&focused&&!applicationPaused;
            if(!running){PauseAudio();if(run.Phase==RunPhase.Ready||run.Phase==RunPhase.Result)StopAudio();return;}
            ResumeAudio();
            if(!audioFeedback&&Game)audioFeedback=Game.GetComponent<MetroAudioFeedback>();
            if(AnnouncementSource)AnnouncementSource.volume=(audioFeedback?audioFeedback.SfxVolume:0)*.45f;
            if(TrainSource)TrainSource.volume=(audioFeedback?audioFeedback.MusicVolume:0)*.12f;
            if(pending>=0&&run.Time-lastAnnouncement>=10&&AnnouncementSource&&pending<Announcements.Length&&Announcements[pending])
            {
                MetroAudioPolicy.EnforceBatchSilence();AnnouncementSource.clip=Announcements[pending];AnnouncementSource.Play();
                AnnouncementRequests++;LastAnnouncementFamily=pending;LastAnnouncementClip=Announcements[pending].name;lastAnnouncement=run.Time;pending=-1;
            }
            if(TrainSource)
            {
                if(VisibleTrains>0&&TrainSource.clip&&!trainRequested){TrainSource.Play();trainRequested=true;}
                else if(VisibleTrains==0){TrainSource.Stop();trainRequested=false;}
            }
        }
        void PauseAudio(){if(AudioPaused)return;if(AnnouncementSource)AnnouncementSource.Pause();if(TrainSource)TrainSource.Pause();AudioPaused=true;}
        void ResumeAudio(){if(!AudioPaused)return;if(AnnouncementSource)AnnouncementSource.UnPause();if(TrainSource)TrainSource.UnPause();AudioPaused=false;}
        void StopAudio(){if(AnnouncementSource)AnnouncementSource.Stop();if(TrainSource)TrainSource.Stop();AudioPaused=false;trainRequested=false;}
        void OnApplicationFocus(bool value){focused=value;if(!value)PauseAudio();}
        void OnApplicationPause(bool value){applicationPaused=value;if(value)PauseAudio();}
        void OnDisable(){StopAudio();}
    }
}
