using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    // Original generated mono PCM; no external recording, composition or licence dependency.
    public static class MetroAudioAssets
    {
        const string Folder="Assets/MetroDrift/Resources/MetroAudio/";
        const int Rate=44100;
        [Serializable] class ClipRecord { public string name; public float seconds, peak, rms; public int samples; }
        [Serializable] class Report { public string utc,provenance; public ClipRecord[] clips; }
        static double Sine(double frequency,double t)=>Math.Sin(2*Math.PI*frequency*t);
        static double Envelope(double t,double duration)=>Math.Min(1,t/.005)*Math.Min(1,(duration-t)/.005);
        static double Noise(int sample)
        {
            uint x=(uint)sample+0x9e3779b9u;x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;
            return (x&65535)/32767.5-1;
        }

        [MenuItem("Metro Drift/Audio/Generate original sound library")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            var clips=new[] {
                Write("Hover",2,t=>.42*Sine(55,t)+.18*Sine(110,t)+.06*Sine(440,t)*(1+.3*Sine(2,t))),
                Write("Ambient",16,t=>(.30*Sine(65.375,t)+.16*Sine(98,t)+.10*Sine(146.8125,t)+.07*Sine(196,t))*(.7+.20*Sine(.0625,t))),
                Write("Jump",.29,t=>Math.Exp(-t*9)*(.68*Sine(180*t/.29+160,t)+.10*Noise((int)(t*Rate)))),
                Write("Landing",.24,t=>Math.Exp(-t*19)*(.62*Sine(75+90*Math.Exp(-t*22),t)+.22*Noise((int)(t*Rate)))),
                Write("Chip",.105,t=>Math.Exp(-t*26)*(.72*Sine(880+440*t/.105,t)+.14*Sine(1760,t))),
                Write("Power",.46,t=>Sting(t)),
                Write("Impact",.33,t=>Math.Exp(-t*13)*(.48*Noise((int)(t*Rate))+.43*Sine(54,t)+.12*Sine(137,t))),
                Write("Menu",.045,t=>Math.Exp(-t*90)*(.50*Noise((int)(t*Rate))+.35*Sine(1450,t))),
                Write("Duck",.20,t=>Math.Exp(-t*17)*(.32*Noise((int)(t*Rate))+.25*Sine(230-130*t/.20,t)))
            };
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var clip in clips)
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(Folder+clip.name+".wav");
                importer.forceToMono=true;importer.loadInBackground=false;
                var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.PCM;
                settings.preloadAudioData=true;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            }
            string qa=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));Directory.CreateDirectory(qa);
            File.WriteAllText(Path.Combine(qa,"m0-audio-assets.json"),JsonUtility.ToJson(new Report {
                utc=DateTime.UtcNow.ToString("o"),provenance="Original deterministic PCM synthesis; mono 44100Hz; five-millisecond edge fades; no external assets",clips=clips },true));
            Debug.Log("METRO_AUDIO_LIBRARY_READY clips="+clips.Length);
        }
        static double Sting(double t)
        {
            double value=0;double[] notes={523.25,659.25,783.99};
            for(int i=0;i<notes.Length;i++)
            {
                double local=t-i*.115;
                if(local>=0 && local<.22)value+=Math.Min(1,local/.005)*Math.Exp(-local*18)*(.48*Sine(notes[i],local)+.10*Sine(notes[i]*2,local));
            }
            return value;
        }
        static ClipRecord Write(string name,double duration,Func<double,double> signal)
        {
            int count=(int)(Rate*duration);var samples=new double[count];double peak=0,sum=0;
            for(int i=0;i<count;i++){double t=i/(double)Rate;double sample=signal(t)*Envelope(t,duration);samples[i]=sample;peak=Math.Max(peak,Math.Abs(sample));}
            double gain=peak>0?.72/peak:0;
            using(var file=new BinaryWriter(File.Create(Folder+name+".wav")))
            {
                file.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));file.Write(36+count*2);file.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);file.Write((short)1);file.Write((short)1);file.Write(Rate);file.Write(Rate*2);file.Write((short)2);file.Write((short)16);
                file.Write(System.Text.Encoding.ASCII.GetBytes("data"));file.Write(count*2);
                for(int i=0;i<count;i++){double sample=samples[i]*gain;sum+=sample*sample;file.Write((short)Math.Round(sample*32767));}
            }
            return new ClipRecord{name=name,seconds=count/(float)Rate,samples=count,peak=(float)(peak*gain),rms=(float)Math.Sqrt(sum/count)};
        }
    }
}
