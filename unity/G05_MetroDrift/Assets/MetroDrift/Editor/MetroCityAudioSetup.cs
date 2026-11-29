using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    // Original deterministic surface-loop synthesis; no external audio dependencies.
    public static class MetroCityAudioSetup
    {
        const string Folder="Assets/MetroDrift/Resources/MetroCityAudio/";
        const int Rate=44100,Samples=Rate*2;
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            string[] names={"Station","Metal","Pier"};
            for(int surface=0;surface<3;surface++)
            {
                string path=Folder+names[surface]+".wav";
                using(var stream=File.Create(path))using(var writer=new BinaryWriter(stream))
                {
                    writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+Samples*2);
                    writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);
                    writer.Write((short)1);writer.Write(Rate);writer.Write(Rate*2);writer.Write((short)2);writer.Write((short)16);
                    writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(Samples*2);
                    for(int n=0;n<Samples;n++)
                    {
                        double t=n/(double)Rate;
                        // Integer cycles over the2s period; deterministic broad-band rolling texture.
                        double rough=0;
                        for(int harmonic=1;harmonic<=24;harmonic++)
                        {
                            double frequency=(37+harmonic*47+(harmonic*harmonic%19)*11)*.5;
                            rough+=Math.Sin(2*Math.PI*frequency*t+harmonic*1.61803398875)/24;
                        }
                        double sound;
                        if(surface==0)
                            sound=.15*rough*(.8+.2*Math.Sin(2*Math.PI*6*t))+.023*Math.Sin(2*Math.PI*96*t);
                        else if(surface==1)
                            sound=.11*rough+.035*Math.Sin(2*Math.PI*293.5*t)+.019*Math.Sin(2*Math.PI*587*t);
                        else
                        {
                            double joint=Math.Pow(Math.Max(0,Math.Sin(2*Math.PI*4*t)),12);
                            sound=.10*rough+(.018+.045*joint)*Math.Sin(2*Math.PI*81*t);
                        }
                        // Endpoint value and derivative taper to zero; no raw PCM wrap step.
                        double edge=Math.Min(n/(Rate*.005),(Samples-1-n)/(Rate*.005));
                        double fade=Math.Sin(Math.Min(1,Math.Max(0,edge))*Math.PI*.5);
                        writer.Write((short)Math.Round(Math.Max(-.95,Math.Min(.95,sound*fade*fade))*32767));
                    }
                }
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);
                var settings=importer.defaultSampleSettings;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;
                settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;settings.quality=1;settings.preloadAudioData=true;
                importer.defaultSampleSettings=settings;importer.forceToMono=true;
                importer.loadInBackground=false;importer.SaveAndReimport();
            }
        }
    }
}
