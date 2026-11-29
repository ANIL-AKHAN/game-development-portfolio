using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace G03.Modern
{
    public sealed class ModernStore
    {
        [Serializable] private sealed class Wrapped { public string payload, hash; }
        private readonly string path;
        public string DirectoryPath {get{return Path.GetDirectoryName(path);}}
        public string Notice = "";
        public ModernStore(string directory) { path = Path.Combine(directory,"g03-modern-career-v2.json"); }
        public ModernMatch Load()
        {
            ModernRecord r;
            if(Read(path,out r)) return ModernMatch.Restore(r);
            if(Read(path+".tmp",out r)||Read(path+".bak",out r)) { Notice="Yedek kayıt kurtarıldı.";return ModernMatch.Restore(r); }
            if(File.Exists(path)) Notice="Kayıt okunamadı. Önceki dosya korunuyor.";
            return new ModernMatch();
        }
        public bool Save(ModernMatch match)
        {
            // Practice/challenge profiles must never replace a player's career, even if a caller forgets its UI guard.
            if(match==null||match.IsFixture)return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string payload=JsonUtility.ToJson(match.Capture());
                var wrapped=new Wrapped {payload=payload,hash=Hash(payload)};
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(wrapped),Encoding.UTF8);
                ModernRecord r;
                if(Read(path,out r)) File.Copy(path,path+".bak",true);
                else if(File.Exists(path)) File.Copy(path,path+".unreadable-"+DateTime.UtcNow.Ticks,false);
                // Keep the temp candidate until the replacement has completed.
                File.Copy(path+".tmp",path,true); File.Delete(path+".tmp");
                Notice=""; return true;
            }
            catch(Exception e) { Notice="Kayıt yazılamadı. Oyun açıkken ilerlemen korunur."; Debug.LogWarning("G03 modern save: "+e.Message); return false; }
        }
        private static string Hash(string s) { using(var sha=SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s))); }
        private static bool Read(string file,out ModernRecord result)
        {
            result=null;
            try
            {
                if(!File.Exists(file)||new FileInfo(file).Length>1024*1024) return false;
                var w=JsonUtility.FromJson<Wrapped>(File.ReadAllText(file,Encoding.UTF8));
                if(w==null||String.IsNullOrEmpty(w.payload)||w.hash!=Hash(w.payload))return false;
                result=JsonUtility.FromJson<ModernRecord>(w.payload);return ModernMatch.Valid(result);
            }
            catch { return false; }
        }
    }
}
