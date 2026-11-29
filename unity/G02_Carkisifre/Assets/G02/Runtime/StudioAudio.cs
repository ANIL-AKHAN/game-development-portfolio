using UnityEngine;
namespace G02
{
    public sealed class StudioAudio:MonoBehaviour
    {
        private AudioSource source;private AudioClip tick,reveal,win,turn;
        public bool Enabled=true;
        private void Awake(){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.volume=.18f;tick=Tone("Çark",240,.035f);reveal=Tone("Harf",660,.12f);win=Tone("Tur",880,.35f);turn=Tone("Sıra",330,.12f);}
        private static AudioClip Tone(string name,float hz,float duration){int length=(int)(44100*duration);var data=new float[length];for(int i=0;i<length;i++){float t=i/44100f;data[i]=Mathf.Sin(t*hz*Mathf.PI*2)*Mathf.Min(1,t/.008f)*Mathf.Pow(1-i/(float)length,2);}var c=AudioClip.Create(name,length,1,44100,false);c.SetData(data,0);return c;}
        public void Cue(string kind){if(!Enabled)return;source.PlayOneShot(kind=="win"?win:kind=="reveal"?reveal:kind=="turn"?turn:tick);}
        private void OnDestroy(){foreach(var clip in new[]{tick,reveal,win,turn})if(clip!=null)Destroy(clip);}
    }
}
