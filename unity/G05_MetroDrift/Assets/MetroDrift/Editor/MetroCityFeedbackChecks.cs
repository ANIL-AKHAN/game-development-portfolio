// OFF-ASSETS P7 independent acceptance. Root owns promotion and Unity invocation.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static partial class MetroCityFeedbackChecks
    {
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        public static IEnumerable<string> Rules()
        {
            var checks=new List<string>();
            var queue=new MetroHapticQueue();Require(!queue.TryQueue(out _),"Unallowed haptic queue accepted a job");queue.Allow(true);
            int accepted=0,token=-1;
            Parallel.For(0,100,_=>{if(queue.TryQueue(out int value)){Interlocked.Increment(ref accepted);Interlocked.Exchange(ref token,value);}});
            Require(accepted==1&&queue.Current(token)&&!queue.TryQueue(out _),"Atomic haptic queue did not bound concurrent producers to one pending job");
            queue.Cancel();Require(!queue.Current(token),"Cancelled epoch remained current");queue.Allow(true);Require(!queue.Current(token),"Reenable revived old queued epoch");
            queue.Release();Require(queue.TryQueue(out int next)&&queue.Current(next)&&next!=token,"Released queue failed fresh epoch");queue.Allow(false);
            Require(!queue.Current(next)&&!queue.TryQueue(out _),"False preference left stale/current token");queue.Release();
            checks.Add("Pure thread-safe queue:100 simultaneous producers permit one pending job; cancel/false/reenable never revive old epochs; release permits a fresh token");
            var hardware=new MetroCityHaptics();hardware.Allow(true);
            if(Application.isBatchMode)Require(!hardware.Request(MetroCityTouch.Contact)&&!hardware.Request(MetroCityTouch.Selection)&&!hardware.Request(MetroCityTouch.Completion),"Batch haptic request reached hardware/JNI path");
            checks.Add("Batch request guard returnsfalse before platform path; this is not physical Android haptic evidence");

            const string oldJson="{\"Version\":2,\"Wallet\":73,\"LegacyBest\":11,\"IssuedSequence\":0,\"SettledSequence\":0,\"Levels\":[]}";
            var migrated=MetroProfileV2.FromJson(oldJson,null);
            Require(migrated.HapticPreferenceRevision==1&&migrated.HapticsEnabled&&migrated.Wallet==73&&migrated.LegacyBest==11,"Missing marker0 did not migrate to enabled without financial reset");
            migrated.HapticsEnabled=false;string explicitFalse=migrated.ToJson();
            var restored=MetroProfileV2.FromJson(explicitFalse,null);
            Require(restored.HapticPreferenceRevision==1&&!restored.HapticsEnabled&&restored.ToJson()==explicitFalse,"Marker1 explicitfalse was reset on reload/normalization");
            checks.Add("Optional settings migration: missing marker0 defaults true, saved marker1false persists idempotently with wallet/legacy best unchanged");
            Require(MetroAudioPolicy.ListenerGainForProcess(.63f,true)==0&&MetroAudioPolicy.ListenerGainForProcess(.63f,false)==.63f&&
                !MetroAudioPolicy.ShouldPersistUserAudioPreferences(true,true,false)&&MetroAudioPolicy.ShouldPersistUserAudioPreferences(false,true,false),
                "Pure audio policy mixed batch mute and interactive gain/persistence");
            checks.Add("Pure policy separates batch listener0/nonpersistence from preserved normal gain and requested normal preference writes; interactive audio remains a separate release check");

            var fingerprints=new HashSet<string>();int total=0;
            foreach(string name in new[]{"Station","Metal","Pier"})
            {
                var clip=Resources.Load<AudioClip>("MetroCityAudio/"+name);
                Require(clip&&clip.channels==1&&clip.frequency==44100&&clip.samples==88200,"Actual packaged PCM resource missing/wrong format: "+name);
                var samples=new float[clip.samples];Require(clip.GetData(samples,0),"PCM read failed: "+name);double energy=0;float peak=0;
                foreach(float sample in samples){Require(!float.IsNaN(sample)&&!float.IsInfinity(sample),"Nonfinite PCM");energy+=sample*sample;peak=Mathf.Max(peak,Mathf.Abs(sample));}
                double rms=Math.Sqrt(energy/samples.Length);
                Require(rms>.0001&&rms<.5&&peak<.99f&&Mathf.Abs(samples[0])<.000001f&&Mathf.Abs(samples[samples.Length-1])<.000001f,
                    "Actual PCM energy/clipping/zero endpoints invalid: "+name+" rms="+rms+" peak="+peak);
                float leading=samples[1]-samples[0],trailing=samples[samples.Length-1]-samples[samples.Length-2];
                Require(Mathf.Abs(leading)<4f/32768&&Mathf.Abs(trailing)<4f/32768,"Loop wrap endpoint derivative/taper exceeds4 PCM units: "+name);
                var bytes=new byte[samples.Length*4];Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);
                using(var sha=SHA256.Create())fingerprints.Add(Convert.ToBase64String(sha.ComputeHash(bytes)));total+=samples.Length;
                checks.Add("Actual PCM "+name+": mono44100/88200 samples, nonzero RMS="+rms.ToString("0.000000")+", peak="+peak.ToString("0.000000")+", zero/tapered wrap endpoints");
            }
            Require(fingerprints.Count==3&&total==264600,"Surface clips are duplicated or exceed sample budget");
            checks.Add("Three real decoded PCM fingerprints differ; total264600 mono samples (529200 raw16-bit bytes), not a device memory/FPS or listening result");
            return checks;
        }
    }
}
