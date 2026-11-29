using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed class LinkedAreaDefinition
    {
        public string Id { get; internal set; }
        public string Label { get; internal set; }
        public string World { get; internal set; }
        internal string UnlockObservation;
    }
    public sealed class LinkedPropDefinition
    {
        public string AreaId { get; internal set; }
        public string Id { get; internal set; }
        public string Motor { get; internal set; }
        public bool DefaultEnabled { get; internal set; }
        public string Key => AreaId + "|" + Id;
    }
    internal sealed class LinkedObservationDefinition
    {
        internal string Id, AreaId, Text, RelatedSourceId;
        internal string[] RequiredTargets, RequiredObservations;
    }
    internal sealed class LinkedMarkDefinition
    {
        internal string Id, AreaId, ObservationId, ParentPropId, PrintedText;
        internal float X, Y, Width, Height, Angle;
        internal string[] RequiredTargets, RequiredObservations;
    }
    public sealed class LinkedRoomDefinition
    {
        public string CaseId { get; internal set; }
        public string Revision { get; internal set; }
        public bool Available => Areas.Count > 0;
        public IReadOnlyList<LinkedAreaDefinition> Areas { get; internal set; }
        public IReadOnlyList<LinkedPropDefinition> Props { get; internal set; }
        internal LinkedObservationDefinition[] Observations;
        internal LinkedMarkDefinition[] Marks;
        public LinkedAreaDefinition Area(string id) => Areas.FirstOrDefault(a => a.Id == id);
        public LinkedPropDefinition Prop(string area, string id) => Props.FirstOrDefault(p => p.AreaId == area && p.Id == id);
        internal LinkedObservationDefinition Observation(string id) => Observations.FirstOrDefault(o => o.Id == id);
    }
    public sealed class LinkedRoomCatalog
    {
        [Serializable] sealed class Document { public int version; public CaseEntry[] cases; }
        [Serializable] sealed class CaseEntry { public string caseId; public Area[] areas; public Prop[] props; public Observation[] observations; public Mark[] marks; }
        [Serializable] sealed class Area { public string id,label,world,unlockObservation; }
        [Serializable] sealed class Prop { public string areaId,id,motor; public bool defaultEnabled; }
        [Serializable] sealed class Observation { public string id,areaId,text,relatedSourceId; public string[] requiredTargets,requiredObservations; }
        [Serializable] sealed class Mark { public string id,areaId,observationId,parentPropId,printedText; public float x,y,width,height,angle; public string[] requiredTargets,requiredObservations; }
        CaseEntry[] entries;
        readonly Dictionary<string, LinkedRoomDefinition> definitions = new Dictionary<string, LinkedRoomDefinition>(StringComparer.Ordinal);
        public static LinkedRoomCatalog Load() { var text=Resources.Load<TextAsset>("LinkedRooms/catalog-v01");if(!text)throw new InvalidOperationException("Bağlı oda pilot kataloğu eksik.");return Parse(text.text); }
        public static LinkedRoomCatalog Parse(string json)
        {
            var data=JsonUtility.FromJson<Document>(json);
            if(data==null||data.version!=1||data.cases==null||data.cases.Length!=2||!data.cases.Select(c=>c?.caseId).OrderBy(s=>s,StringComparer.Ordinal).SequenceEqual(new[]{"LN-05-A","LN-06-A"}))throw new FormatException("İki onaylı bağlı oda pilotu gerekli.");
            var catalog=new LinkedRoomCatalog{entries=data.cases};
            foreach(var entry in data.cases)
            {
                if(entry.areas==null||entry.props==null||entry.observations==null||entry.marks==null||entry.areas.Length<1||entry.areas.Length>2||entry.props.Length>4||entry.observations.Length!=2||entry.marks.Length>4)throw new FormatException("Bağlı oda içerik alanları geçersiz.");
                if(entry.areas.Any(a=>a==null||string.IsNullOrWhiteSpace(a.id)||string.IsNullOrWhiteSpace(a.label)||(a.world!="primary"&&a.world!="Study"))||entry.areas.Select(a=>a.id).Distinct().Count()!=entry.areas.Length||!entry.areas.Any(a=>a.id=="primary"&&a.world=="primary"&&string.IsNullOrEmpty(a.unlockObservation)))throw new FormatException("Birincil oda bağlamı gerekli.");
                if(entry.props.Any(p=>p==null||!entry.areas.Any(a=>a.id==p.areaId)||string.IsNullOrWhiteSpace(p.id)||(p.motor!="RoomLamp"&&p.motor!="RoomDrawer"&&p.motor!="ExpandedLight"))||entry.props.Select(p=>p.areaId+"|"+p.id).Distinct().Count()!=entry.props.Length)throw new FormatException("Bağlı gerçek eşya kimlikleri geçersiz.");
                var propKeys=entry.props.Select(p=>p.areaId+"|"+p.id).ToArray();var observationIds=entry.observations.Select(o=>o?.id).ToArray();
                if(entry.observations.Any(o=>o==null||string.IsNullOrWhiteSpace(o.id)||!entry.areas.Any(a=>a.id==o.areaId)||string.IsNullOrWhiteSpace(o.text)||o.requiredTargets==null||o.requiredObservations==null||o.requiredTargets.Any(t=>!propKeys.Contains(t))||o.requiredObservations.Any(id=>id==o.id||!observationIds.Contains(id)))||observationIds.Distinct().Count()!=observationIds.Length)throw new FormatException("Oda gözlemi bağlantısı geçersiz.");
                if(entry.areas.Any(a=>!string.IsNullOrEmpty(a.unlockObservation)&&!observationIds.Contains(a.unlockObservation)))throw new FormatException("Alan giriş bağı geçersiz.");
                if(entry.marks.Any(m=>m==null||string.IsNullOrWhiteSpace(m.id)||!entry.areas.Any(a=>a.id==m.areaId)||!observationIds.Contains(m.observationId)||(!string.IsNullOrEmpty(m.parentPropId)&&!entry.props.Any(p=>p.areaId==m.areaId&&p.id==m.parentPropId))||string.IsNullOrWhiteSpace(m.printedText)||m.requiredTargets==null||m.requiredObservations==null||m.requiredTargets.Any(t=>!propKeys.Contains(t))||m.requiredObservations.Any(id=>!observationIds.Contains(id))||!float.IsFinite(m.x)||!float.IsFinite(m.y)||!float.IsFinite(m.width)||!float.IsFinite(m.height)||!float.IsFinite(m.angle)||m.width<=0||m.height<=0)||entry.marks.Select(m=>m.id).Distinct().Count()!=entry.marks.Length)throw new FormatException("Doğal işaret yerleşimi geçersiz.");
            }
            return catalog;
        }
        public LinkedRoomDefinition Find(string caseId)
        {
            if(string.IsNullOrEmpty(caseId))return null;if(definitions.TryGetValue(caseId,out var cached))return cached;
            var entry=entries.FirstOrDefault(c=>c.caseId==caseId);
            var result=new LinkedRoomDefinition{CaseId=caseId,Revision=ComputeRevision(caseId),
                Areas=Array.AsReadOnly(entry==null?Array.Empty<LinkedAreaDefinition>():entry.areas.Select(a=>new LinkedAreaDefinition{Id=a.id,Label=a.label,World=a.world,UnlockObservation=a.unlockObservation}).ToArray()),
                Props=Array.AsReadOnly(entry==null?Array.Empty<LinkedPropDefinition>():entry.props.Select(p=>new LinkedPropDefinition{AreaId=p.areaId,Id=p.id,Motor=p.motor,DefaultEnabled=p.defaultEnabled}).ToArray()),
                Observations=entry==null?Array.Empty<LinkedObservationDefinition>():entry.observations.Select(o=>new LinkedObservationDefinition{Id=o.id,AreaId=o.areaId,Text=o.text,RelatedSourceId=o.relatedSourceId,RequiredTargets=(string[])o.requiredTargets.Clone(),RequiredObservations=(string[])o.requiredObservations.Clone()}).ToArray(),
                Marks=entry==null?Array.Empty<LinkedMarkDefinition>():entry.marks.Select(m=>new LinkedMarkDefinition{Id=m.id,AreaId=m.areaId,ObservationId=m.observationId,ParentPropId=m.parentPropId,PrintedText=m.printedText,X=m.x,Y=m.y,Width=m.width,Height=m.height,Angle=m.angle,RequiredTargets=(string[])m.requiredTargets.Clone(),RequiredObservations=(string[])m.requiredObservations.Clone()}).ToArray()};
            definitions.Add(caseId,result);return result;
        }
        public string Revision(string caseId)=>Find(caseId).Revision;
        public string ComputeRevision(string caseId)
        {
            if(string.IsNullOrEmpty(caseId))throw new ArgumentException("Bağlı oda vaka kimliği gerekli.");
            using(var stream=new MemoryStream())
            {
                void Field(string value){var bytes=Encoding.UTF8.GetBytes(value??"");var n=Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture)+":");stream.Write(n,0,n.Length);stream.Write(bytes,0,bytes.Length);}
                void List(string[] values){Field(values.Length.ToString(CultureInfo.InvariantCulture));foreach(var value in values.OrderBy(s=>s,StringComparer.Ordinal))Field(value);}
                Field("M13-catalog-v1");Field(caseId);var entry=entries.FirstOrDefault(e=>e.caseId==caseId);
                if(entry!=null)
                {
                    foreach(var a in entry.areas.OrderBy(a=>a.id,StringComparer.Ordinal)){Field("area");Field(a.id);Field(a.label);Field(a.world);Field(a.unlockObservation);}
                    foreach(var p in entry.props.OrderBy(p=>p.areaId+"|"+p.id,StringComparer.Ordinal)){Field("prop");Field(p.areaId);Field(p.id);Field(p.motor);Field(p.defaultEnabled?"1":"0");}
                    foreach(var o in entry.observations.OrderBy(o=>o.id,StringComparer.Ordinal)){Field("observation");Field(o.id);Field(o.areaId);Field(o.text);Field(o.relatedSourceId);List(o.requiredTargets);List(o.requiredObservations);}
                    foreach(var m in entry.marks.OrderBy(m=>m.id,StringComparer.Ordinal)){Field("mark");Field(m.id);Field(m.areaId);Field(m.observationId);Field(m.parentPropId);Field(m.printedText);foreach(float v in new[]{m.x,m.y,m.width,m.height,m.angle})Field(v.ToString("R",CultureInfo.InvariantCulture));List(m.requiredTargets);List(m.requiredObservations);}
                }
                using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-","");
            }
        }
    }
}
