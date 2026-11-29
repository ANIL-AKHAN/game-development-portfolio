using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace MetroDrift
{
    // Two recoverable snapshots. Integrity is for accidental truncation, not anti-cheat.
    public sealed class MetroProfileStore
    {
        [Serializable] sealed class Envelope { public int format=2; public long generation; public string payload,checksum; }
        public string PrimaryPath { get; }
        public string BackupPath { get; }
        public string LastLoadSource { get; private set; }="new";
        long generation;
        public MetroProfileStore(string directory)
        {
            if(string.IsNullOrWhiteSpace(directory))throw new ArgumentException("Profile directory required");
            directory=Path.GetFullPath(directory);Directory.CreateDirectory(directory);
            PrimaryPath=Path.Combine(directory,"profile-v2.json");BackupPath=Path.Combine(directory,"profile-v2.backup.json");
        }
        public MetroProfileV2 Load(string legacyJson=null)
        {
            var primary=Read(PrimaryPath);var backup=Read(BackupPath);
            var best=primary!=null&&(backup==null||primary.generation>=backup.generation)?primary:backup;
            if(best!=null){generation=best.generation;LastLoadSource=ReferenceEquals(best,primary)?"primary":"backup";return MetroProfileV2.FromJson(best.payload,legacyJson);}
            generation=0;LastLoadSource=string.IsNullOrEmpty(legacyJson)?"new":"legacy";
            return MetroProfileV2.FromJson(null,legacyJson);
        }
        public void Save(MetroProfileV2 profile)
        {
            if(profile==null)throw new ArgumentNullException(nameof(profile));
            var payload=profile.ToJson();var envelope=new Envelope{generation=++generation,payload=payload,checksum=Hash(payload)};
            string temp=PrimaryPath+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(envelope),new UTF8Encoding(false));
            if(File.Exists(PrimaryPath))
            {
                if(Read(PrimaryPath)==null){File.Delete(PrimaryPath);File.Move(temp,PrimaryPath);return;}
                try { File.Replace(temp,PrimaryPath,BackupPath); }
                catch(PlatformNotSupportedException){Fallback(temp);}
                catch(IOException){Fallback(temp);}
            }
            else File.Move(temp,PrimaryPath);
        }
        void Fallback(string temp)
        {
            // Preserve a valid prior snapshot if a filesystem lacks atomic File.Replace.
            if(Read(PrimaryPath)!=null)File.Copy(PrimaryPath,BackupPath,true);
            if(File.Exists(PrimaryPath))File.Delete(PrimaryPath);
            File.Move(temp,PrimaryPath);
        }
        static Envelope Read(string path)
        {
            try
            {
                if(!File.Exists(path))return null;
                var value=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                return value!=null&&value.format==2&&value.generation>0&&!string.IsNullOrEmpty(value.payload)&&value.checksum==Hash(value.payload)&&MetroProfileV2.TryParse(value.payload,out _)?value:null;
            }
            catch(Exception error) when(error is IOException||error is ArgumentException||error is UnauthorizedAccessException){return null;}
        }
        static string Hash(string value)
        {
            using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
    }
}
