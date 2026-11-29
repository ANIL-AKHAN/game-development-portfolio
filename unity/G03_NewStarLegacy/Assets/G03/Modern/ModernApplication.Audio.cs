using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private AudioSource audioSource, ambience;
        private AudioLowPassFilter ambienceFilter;
        private AudioClip kickSound, goalSound, touchSound, heartbeatSound, crowdSound;
        private bool sound=true;
        private float goalCrowdElapsed;

        private void InitializeAudio()
        {
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.volume=.20f;
            kickSound=Tone("Kick",.13f,110,35,true);goalSound=Tone("Goal",.40f,520,780,false);touchSound=Tone("Touch",.06f,280,160,false);
            heartbeatSound=Tone("Heartbeat",.22f,62,44,false);
            var crowd=new GameObject("Stadium ambience");crowd.transform.SetParent(transform,false);
            ambience=crowd.AddComponent<AudioSource>();ambienceFilter=crowd.AddComponent<AudioLowPassFilter>();ambienceFilter.cutoffFrequency=1800;
            crowdSound=Tone("Soft crowd",2,78,82,true);ambience.clip=crowdSound;ambience.loop=true;ambience.volume=.025f;ambience.Play();
        }

        private static AudioClip Tone(string name,float duration,float f0,float f1,bool noise)
        {
            int rate=22050;float[] data=new float[(int)(duration*rate)];uint rng=42;
            for(int i=0;i<data.Length;i++) {float t=i/(float)rate,f=Mathf.Lerp(f0,f1,i/(float)data.Length);rng=1664525*rng+1013904223;float n=(rng%65536)/32768f-1;data[i]=(Mathf.Sin(2*Mathf.PI*f*t)*.65f+(noise?n*.35f:0))*Mathf.Exp(-t/duration*5);}
            var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        private void Play(AudioClip clip) { if(sound&&audioSource) audioSource.PlayOneShot(clip); }

        private void UpdateAmbience()
        {
            bool goal=Match.Phase==ModernPhase.Result&&Match.Result.StartsWith("GOOOL",System.StringComparison.Ordinal);
            if(goal)goalCrowdElapsed+=Time.unscaledDeltaTime;else goalCrowdElapsed=0;
            float volume=Match.Phase==ModernPhase.Kick?.006f:goal?.025f+.035f*Mathf.Exp(-goalCrowdElapsed*1.6f):Match.Phase==ModernPhase.Rebound?.038f:Match.Phase==ModernPhase.Flight&&Match.BallZ>.6?.032f:.025f;
            if(ambience){ambience.volume=sound&&Match.OnPitch&&!Match.Paused?volume:0;ambienceFilter.cutoffFrequency=Match.Phase==ModernPhase.Kick?350:1800;}
        }

        private void OnDestroy(){if(kickSound)Destroy(kickSound);if(goalSound)Destroy(goalSound);if(touchSound)Destroy(touchSound);if(heartbeatSound)Destroy(heartbeatSound);if(crowdSound)Destroy(crowdSound);}
    }
}
