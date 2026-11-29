using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace G03.Modern
{
    // Scores are separate from career saves. No career profile is read or rewarded here.
    public sealed class ChallengeStore
    {
        [Serializable]private sealed class Entry{public string id;public int best,attempts;public bool completed;public string[] runs=new string[0];}
        [Serializable]private sealed class Data{public int version=1;public Entry[] entries=new Entry[0];}
        [Serializable]private sealed class Envelope{public string payload,hash;}
        private readonly string path;
        private Data data;
        public string Notice="";
        public ChallengeStore(string directory)
        {
            path=Path.Combine(directory,"g03-offline-challenges-v1.json");
            data=Read(path)??Read(path+".bak")??new Data();
        }
        public int Best(string id){var entry=Find(id);return entry==null?0:entry.best;}
        public int Attempts(string id){var entry=Find(id);return entry==null?0:entry.attempts;}
        public bool IsCompleted(string id){var entry=Find(id);return entry!=null&&entry.completed;}
        public bool Record(ModernChallenge definition,ModernMatch match)
        {
            if(definition==null||match==null||match.Phase!=ModernPhase.Summary||!match.IsFixture||string.IsNullOrEmpty(match.MatchId)||match.ActiveFixture==null||match.ActiveFixture.Id!=definition.ScenarioId||match.ActiveFixture.Seed!=definition.Seed||match.Weather!=definition.Weather)return false;
            var entry=Find(definition.Id);
            if(entry!=null&&Array.IndexOf(entry.runs,match.MatchId)>=0)return false;
            if(entry==null){entry=new Entry{id=definition.Id};var list=new List<Entry>(data.entries);if(list.Count>=128){int old=list.FindIndex(e=>e.id.StartsWith("weekly-"));if(old<0)return false;list.RemoveAt(old);}list.Add(entry);data.entries=list.ToArray();}
            entry.best=Math.Max(entry.best,ModernChallenges.Score(definition,match));entry.attempts=Math.Min(1000000,entry.attempts+1);entry.completed|=ModernChallenges.Completed(definition,match);
            var runs=new List<string>(entry.runs);runs.Add(match.MatchId);if(runs.Count>128)runs.RemoveAt(0);entry.runs=runs.ToArray();
            return Save();
        }
        private Entry Find(string id){foreach(var entry in data.entries)if(entry.id==id)return entry;return null;}
        private bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));string payload=JsonUtility.ToJson(data);
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(new Envelope{payload=payload,hash=Hash(payload)}),Encoding.UTF8);
                if(Read(path)!=null)File.Copy(path,path+".bak",true);
                File.Copy(path+".tmp",path,true);File.Delete(path+".tmp");Notice="";return true;
            }
            catch(Exception e){Notice="Skor diske yazılamadı; bu oturumda korunuyor.";Debug.LogWarning("G03 challenge save: "+e.Message);return false;}
        }
        private static Data Read(string filename)
        {
            try
            {
                if(!File.Exists(filename)||new FileInfo(filename).Length>1024*1024)return null;
                var envelope=JsonUtility.FromJson<Envelope>(File.ReadAllText(filename,Encoding.UTF8));
                if(envelope==null||string.IsNullOrEmpty(envelope.payload)||Hash(envelope.payload)!=envelope.hash)return null;
                var value=JsonUtility.FromJson<Data>(envelope.payload);if(value==null||value.version!=1||value.entries==null||value.entries.Length>128)return null;
                var ids=new HashSet<string>();
                foreach(var entry in value.entries)
                    if(entry==null||string.IsNullOrEmpty(entry.id)||!ids.Add(entry.id)||entry.best<0||entry.best>10000||entry.attempts<0||entry.attempts>1000000||entry.runs==null||entry.runs.Length>128)return null;
                return value;
            }
            catch{return null;}
        }
        private static string Hash(string payload){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));}
    }
}
