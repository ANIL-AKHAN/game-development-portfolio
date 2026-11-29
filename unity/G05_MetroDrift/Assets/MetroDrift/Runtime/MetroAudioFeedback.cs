using UnityEngine;

namespace MetroDrift
{
    public enum MetroSound { Jump, Landing, Chip, Power, Impact, Menu, Duck, Count }

    // Presentation observer, independent of collision rules, route generation and profile rewards.
    // Headless gain-layer implementation: Music/SFX gains own every source's effective volume.
    [DisallowMultipleComponent]
    public sealed class MetroAudioFeedback : MonoBehaviour
    {
        const string PreferenceKey = "MetroDrift.Audio.v1";
        readonly AudioClip[] clips = new AudioClip[(int)MetroSound.Count];
        readonly AudioSource[] voices = new AudioSource[4];
        readonly int[] requests = new int[(int)MetroSound.Count];
        AudioSource ambient, hover, ui;
        MetroGame game;
        string runId;
        RunPhase previousPhase;
        int jumps, chips, powerCount, impacts, nextVoice;
        bool grounded, focused = true, applicationPaused, sourcesFrozen;
        float duck, previousTime;
        int observedGrinds,observedGrindLandings,observedPulseLevel=1;

        [System.Serializable] class Settings { public float music=.40f, sfx=.80f; }
        public float MusicVolume { get; private set; } = .40f;
        public float SfxVolume { get; private set; } = .80f;
        public bool GameplayPaused { get; private set; }
        public float SimulationTime { get; private set; }
        public int SourceCount => 7;
        public string LastClipRequested { get; private set; } = "";
        public float LastRequestSimulationTime { get; private set; }
        public double LastRequestDspTime { get; private set; }
        public float EffectiveMusicVolume => ambient ? ambient.volume : 0;
        public float EffectiveHoverVolume => hover ? hover.volume : 0;
        public bool HoverPlaying => hover && hover.isPlaying;
        public bool AmbientPlaying => ambient && ambient.isPlaying;
        public int PlayingSourceCount
        {
            get { int count=0;if(ambient&&ambient.isPlaying)count++;if(hover&&hover.isPlaying)count++;if(ui&&ui.isPlaying)count++;for(int i=0;i<voices.Length;i++)if(voices[i]&&voices[i].isPlaying)count++;return count; }
        }
        public bool HasAllClips
        {
            get
            {
                if (!ambient || !ambient.clip || !hover || !hover.clip) return false;
                for (int i=0;i<clips.Length;i++) if (!clips[i] || clips[i].samples<=0) return false;
                return true;
            }
        }
        public int RequestCount(MetroSound kind) => requests[(int)kind];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            var target = Object.FindAnyObjectByType<MetroGame>();
            if (target && !target.GetComponent<MetroAudioFeedback>()) target.gameObject.AddComponent<MetroAudioFeedback>();
            if(target&&!target.GetComponent<MetroCityFeedback>())target.gameObject.AddComponent<MetroCityFeedback>();
        }
        void Awake()
        {
            MetroAudioPolicy.EnforceBatchSilence();
            game=GetComponent<MetroGame>();
            ambient=Source("Station ambience / music",true,.40f);
            hover=Source("Pulse hover engine",true,.80f);
            ui=Source("Menu feedback",false,.80f);
            for(int i=0;i<voices.Length;i++) voices[i]=Source("Gameplay voice "+i,false,.80f);
            ambient.clip=Resources.Load<AudioClip>("MetroAudio/Ambient");
            hover.clip=Resources.Load<AudioClip>("MetroAudio/Hover");
            for(int i=0;i<clips.Length;i++) clips[i]=Resources.Load<AudioClip>("MetroAudio/"+((MetroSound)i));
            if(PlayerPrefs.HasKey(PreferenceKey))
            {
                try { var settings=JsonUtility.FromJson<Settings>(PlayerPrefs.GetString(PreferenceKey)); if(settings!=null)SetVolumes(settings.music,settings.sfx,false); }
                catch(System.Exception) { SetVolumes(.40f,.80f,false); }
            }
            ApplyGains();
            if(!HasAllClips)Debug.LogWarning("Metro Drift audio assets missing. Run Metro Drift/Audio/Generate original sound library.");
        }
        AudioSource Source(string label,bool loop,float gain)
        {
            var child=new GameObject(label);child.transform.SetParent(transform,false);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;
            source.spatialBlend=0;source.dopplerLevel=0;source.volume=gain;source.priority=loop?160:64;
            return source;
        }
        void LateUpdate() { MetroAudioPolicy.EnforceBatchSilence();if(game && game.Run!=null)Sync(game.Run); }

        public void Sync(MetroRun run)
        {
            if(!ambient || run==null)return;
            bool fresh=runId!=run.Id;
            SimulationTime=run.Time;
            if(fresh)
            {
                StopGameplayVoices();
                runId=run.Id;jumps=chips=powerCount=impacts=0;observedGrinds=observedGrindLandings=0;observedPulseLevel=1;duck=0;grounded=run.Grounded;
                previousPhase=RunPhase.Ready;previousTime=run.Time;
                if(run.Phase==RunPhase.Running)Request(MetroSound.Menu);
            }
            bool frozen=run.Phase==RunPhase.Paused || run.Phase==RunPhase.Countdown || run.Phase==RunPhase.PowerChoice || !focused || applicationPaused;
            SetFrozen(frozen);
            if(!fresh && run.Phase!=previousPhase && (run.Phase==RunPhase.Paused || run.Phase==RunPhase.Countdown || run.Phase==RunPhase.PowerChoice)) Request(MetroSound.Menu);
            bool advanced=run.Time>previousTime;
            if(!frozen)
            {
                if(run.Jumps>jumps)Request(MetroSound.Jump);
                if(!grounded && run.Grounded && advanced)Request(MetroSound.Landing);
                if(run.Chips>chips)Request(MetroSound.Chip, run.Effects[(int)PowerKind.Double]>0?1.09f:1);
                int powers=run.Pickups[0]+run.Pickups[1]+run.Pickups[2];
                if(powers>powerCount)Request(MetroSound.Power);
                if(run.ShieldBlocks>impacts || run.Phase==RunPhase.Result && previousPhase!=RunPhase.Result && !run.Won)Request(MetroSound.Impact);
                if(run.DuckRemaining>duck+.001f)Request(MetroSound.Duck);
                if(run.GrindEntries>observedGrinds)Request(MetroSound.Power,.72f);
                if(run.CleanGrindLandings>observedGrindLandings)Request(MetroSound.Power,1.20f);
                if(run.PulseMultiplier>observedPulseLevel&&run.CleanGrindLandings==observedGrindLandings)Request(MetroSound.Power,1.35f);
            }
            if(!frozen)
            {
                if(!ambient.isPlaying && ambient.clip)ambient.Play();
                if(run.Phase==RunPhase.Running)
                {
                    if(!hover.isPlaying && hover.clip)hover.Play();
                    float speed=run.CurrentSpeed;
                    hover.pitch=.88f+Mathf.Clamp01(speed/24)*.24f+(run.Grinding?.05f:run.Grounded?0:.07f);
                }
                else hover.Stop();
            }
            jumps=run.Jumps;chips=run.Chips;grounded=run.Grounded;duck=run.DuckRemaining;
            powerCount=run.Pickups[0]+run.Pickups[1]+run.Pickups[2];impacts=run.ShieldBlocks;
            observedGrinds=run.GrindEntries;observedGrindLandings=run.CleanGrindLandings;
            observedPulseLevel=run.PulseMultiplier;
            previousTime=run.Time;previousPhase=run.Phase;
        }

        void SetFrozen(bool frozen)
        {
            GameplayPaused=frozen;
            if(sourcesFrozen==frozen)return;
            sourcesFrozen=frozen;
            if(frozen)
            {
                ambient.Pause();hover.Pause();for(int i=0;i<voices.Length;i++)voices[i].Pause();
            }
            else
            {
                ambient.UnPause();hover.UnPause();for(int i=0;i<voices.Length;i++)voices[i].UnPause();
            }
        }
        void Request(MetroSound kind,float pitch=1)
        {
            MetroAudioPolicy.EnforceBatchSilence();
            if(!focused||applicationPaused)return;
            var clip=clips[(int)kind];if(!clip)return;
            AudioSource voice=kind==MetroSound.Menu?ui:voices[nextVoice++%voices.Length];
            voice.pitch=pitch;voice.PlayOneShot(clip,kind==MetroSound.Impact?.82f:kind==MetroSound.Chip?.60f:.72f);
            requests[(int)kind]++;LastClipRequested=clip.name;LastRequestSimulationTime=SimulationTime;LastRequestDspTime=AudioSettings.dspTime;
        }
        public void PlayMenu() => Request(MetroSound.Menu);
        public void SetMusicVolume(float volume,bool persist=true)=>SetVolumes(volume,SfxVolume,persist);
        public void SetSfxVolume(float volume,bool persist=true)=>SetVolumes(MusicVolume,volume,persist);
        public void SetVolumes(float music,float sfx,bool persist=true)
        {
            MusicVolume=float.IsNaN(music)?0:Mathf.Clamp01(music);
            SfxVolume=float.IsNaN(sfx)?0:Mathf.Clamp01(sfx);
            ApplyGains();
            MetroAudioPolicy.EnforceBatchSilence();
            if(MetroAudioPolicy.ShouldPersistUserAudioPreferences(Application.isBatchMode,persist,game&&game.QaMode)) {PlayerPrefs.SetString(PreferenceKey,JsonUtility.ToJson(new Settings{music=MusicVolume,sfx=SfxVolume}));PlayerPrefs.Save();}
        }
        void ApplyGains()
        {
            if(ambient)ambient.volume=MusicVolume*.24f;
            if(hover)hover.volume=SfxVolume*.20f;
            if(ui)ui.volume=SfxVolume;
            for(int i=0;i<voices.Length;i++)if(voices[i])voices[i].volume=SfxVolume;
        }
        void StopGameplayVoices(){for(int i=0;i<voices.Length;i++)voices[i].Stop();hover.Stop();}
        void OnApplicationPause(bool paused){applicationPaused=paused;if(paused)SetFrozen(true);}
        void OnApplicationFocus(bool focus){focused=focus;if(!focus)SetFrozen(true);}
        void OnDisable(){if(ambient)ambient.Stop();if(hover)hover.Stop();for(int i=0;i<voices.Length;i++)if(voices[i])voices[i].Stop();if(ui)ui.Stop();}
    }
}
