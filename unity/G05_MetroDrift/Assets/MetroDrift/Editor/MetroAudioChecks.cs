using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroAudioChecks
    {
        [Serializable] class Diagnostics
        {
            public string utc,method;
            public int outputSampleRate,playingSources,sourceCount;
            public string[] clips;
            public int[] requests;
            public double dspTime;
            public bool heardOnPhysicalDevice;
        }
        public static string[] Play(MetroGame game)
        {
            var results=new List<string>();
            var audio=game.GetComponent<MetroAudioFeedback>();
            if(!audio)audio=game.gameObject.AddComponent<MetroAudioFeedback>();
            float music=audio.MusicVolume,sfx=audio.SfxVolume;
            var route=ScriptableObject.CreateInstance<MetroRoute>();
            route.finish=40;route.powerDistances=Array.Empty<float>();
            try
            {
                Check(audio.HasAllClips,"Nine original PCM audio clips are loaded for runtime playback",results);
                foreach(string name in new[]{"Hover","Ambient","Jump","Landing","Chip","Power","Impact","Menu","Duck"})
                {
                    var clip=Resources.Load<AudioClip>("MetroAudio/"+name);
                    var samples=new float[64];bool read=clip.GetData(samples,Mathf.Min(clip.samples-64,clip.samples/3));
                    float energy=0;foreach(float sample in samples)energy+=sample*sample;
                    if(!read||energy<=.000001f)throw new Exception("Audio PCM is unavailable/silent: "+name);
                }
                results.Add("Generated clip PCM contains non-zero audio data, not silent asset references");
                audio.SetVolumes(0,.6f,false);
                Check(audio.EffectiveMusicVolume==0 && Mathf.Abs(audio.EffectiveHoverVolume-.12f)<.0001f,"Music mute preserves independent SFX gain",results);
                audio.SetVolumes(.5f,0,false);
                Check(audio.EffectiveHoverVolume==0 && audio.EffectiveMusicVolume>0,"SFX mute preserves independent music gain",results);
                audio.SetVolumes(music,sfx,false);

                var run=Fresh(route);audio.Sync(run);
                int jump=audio.RequestCount(MetroSound.Jump),land=audio.RequestCount(MetroSound.Landing);
                run.Jump();audio.Sync(run);
                Check(audio.RequestCount(MetroSound.Jump)==jump+1 && audio.LastClipRequested=="Jump","Accepted jump requests the actual Jump AudioClip immediately from rule change",results);
                for(int i=0;i<120;i++){run.Step(1f/120);audio.Sync(run);}
                Check(run.Grounded && audio.RequestCount(MetroSound.Landing)==land+1,"Ground contact after a real jump requests exactly one landing sound",results);
                run.Duck();int duck=audio.RequestCount(MetroSound.Duck);audio.Sync(run);
                Check(audio.RequestCount(MetroSound.Duck)==duck+1,"Accepted duck requests the tunnel whoosh",results);

                route.items.Add(new RouteItem{kind=ItemKind.Coin,lane=0,z=1.2f});
                route.powerDistances=new[]{2f};run=Fresh(route);audio.Sync(run);
                int chips=audio.RequestCount(MetroSound.Chip);run.Step(.1f);audio.Sync(run);
                Check(run.Chips==1 && audio.RequestCount(MetroSound.Chip)==chips+1,"Actual collected chip requests pickup audio",results);
                run.Step(.1f);audio.Sync(run);
                Check(run.Phase==RunPhase.PowerChoice && audio.GameplayPaused,"Power choice pauses hover, music and gameplay voices",results);
                int powers=audio.RequestCount(MetroSound.Power);run.SelectPower(PowerKind.Magnet);audio.Sync(run);
                Check(!audio.GameplayPaused && audio.RequestCount(MetroSound.Power)==powers+1,"Selecting a power card requests activation sting and resumes sound",results);
                run.Phase=RunPhase.Paused;audio.Sync(run);float time=audio.SimulationTime;run.Step(1);audio.Sync(run);
                Check(audio.GameplayPaused && audio.SimulationTime==time,"Pause freezes gameplay sound clock",results);
                run.Phase=RunPhase.Countdown;run.Step(1);audio.Sync(run);
                Check(audio.GameplayPaused && audio.SimulationTime==time,"Resume countdown keeps gameplay sound paused",results);

                route.items.Clear();route.items.Add(new RouteItem{kind=ItemKind.LuggageCart,lane=0,z=1.2f,height=.6f,length=1.4f});
                route.powerDistances=Array.Empty<float>();run=Fresh(route);audio.Sync(run);
                int impact=audio.RequestCount(MetroSound.Impact);run.Step(.1f);audio.Sync(run);
                Check(run.Phase==RunPhase.Result && audio.RequestCount(MetroSound.Impact)==impact+1,"Real fatal obstacle collision requests impact sound once",results);
                int count=audio.RequestCount(MetroSound.Impact);audio.Sync(run);
                Check(audio.RequestCount(MetroSound.Impact)==count && audio.SourceCount==7,"Repeat observation does not replay impact or grow the seven-source pool",results);
                var requestCounts=new int[(int)MetroSound.Count];for(int i=0;i<requestCounts.Length;i++)requestCounts[i]=audio.RequestCount((MetroSound)i);
                string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"m0-audio-runtime.json"),JsonUtility.ToJson(new Diagnostics{
                    utc=DateTime.UtcNow.ToString("o"),method="Actual PlayOneShot requests from deterministic rule observation; source playback state sampled. No physical listening claim.",
                    outputSampleRate=AudioSettings.outputSampleRate,playingSources=audio.PlayingSourceCount,sourceCount=audio.SourceCount,
                    clips=new[]{"Jump","Landing","Chip","Power","Impact","Menu","Duck"},requests=requestCounts,dspTime=AudioSettings.dspTime,heardOnPhysicalDevice=false},true));
            }
            finally
            {
                audio.SetVolumes(music,sfx,false);
                audio.Sync(game.Run);
                UnityEngine.Object.DestroyImmediate(route);
            }
            return results.ToArray();
        }
        static MetroRun Fresh(MetroRoute route)=>new MetroRun(route){Phase=RunPhase.Running};
        static void Check(bool success,string name,List<string> results){if(!success)throw new Exception(name);results.Add(name);}
    }
}
