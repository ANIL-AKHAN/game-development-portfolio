using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir
{
    [Serializable] public sealed class EvidenceSave { public int version=1; public List<string> collected=new List<string>(); }
    public sealed class EvidenceState
    {
        public static readonly string[] Valid={"clueNote","clueCloth","clueFootprint"};
        readonly List<string> found=new List<string>();
        public IReadOnlyList<string> Found=>found;
        public bool Has(string id)=>found.Contains(id);
        public bool Collect(string id){if(Array.IndexOf(Valid,id)<0||Has(id))return false;found.Add(id);return true;}
        public void Reset()=>found.Clear();
        public string Serialize()=>JsonUtility.ToJson(new EvidenceSave{collected=new List<string>(found)});
        public static EvidenceState Restore(string json){var state=new EvidenceState();try{var save=JsonUtility.FromJson<EvidenceSave>(json);if(save!=null&&save.version==1&&save.collected!=null)foreach(var id in save.collected)state.Collect(id);}catch(ArgumentException){}return state;}
    }
}
