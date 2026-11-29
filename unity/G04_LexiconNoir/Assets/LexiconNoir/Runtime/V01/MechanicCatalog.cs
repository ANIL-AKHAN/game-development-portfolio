using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class MechanicCatalog
    {
        public int schemaVersion;
        public MechanicPilot[] pilots;
        public static MechanicCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("Mechanics/pilots");
            if (!asset) throw new InvalidOperationException("Mekanik pilot kataloğu bulunamadı.");
            return JsonUtility.FromJson<MechanicCatalog>(asset.text);
        }
        public MechanicPilot Find(string caseId) => pilots?.FirstOrDefault(p => p.caseId == caseId);
        public void Validate(CaseCatalog source)
        {
            Require(schemaVersion == 1 && pilots != null && pilots.Length == 8 && source?.cases != null, "şema ve sekiz pilot");
            Require(pilots.All(p => p != null) && pilots.Select(p => p.caseId).Distinct().Count() == 8 && pilots.Select(p => p.kind).OrderBy(k => k).SequenceEqual(Enumerable.Range(1, 8)), "tekil pilot ve tür");
            Require(pilots.Select(p => p.id).Distinct().Count() == 8, "pilot kimliği");
            foreach (var p in pilots)
            {
                var c = source.cases.FirstOrDefault(x => x.id == p.caseId);
                Require(c != null && c.level > 3 && Text(p.id) && Text(p.title) && Text(p.instruction) && Text(p.supplement), p.caseId + " kaynak ve başlık");
                Require(p.requiredEvidenceIds != null && p.requiredEvidenceIds.Length >= 2 && p.reasonEvidenceIds != null && p.reasonEvidenceIds.Length == 2, p.id + " delil sayısı");
                foreach (var refs in new[] { p.requiredEvidenceIds, p.reasonEvidenceIds })
                    Require(refs.All(id => c.evidence.Any(e => e.id == id)) && refs.Distinct().Count() == refs.Length, p.id + " delil referansı");
                Require(p.reasonEvidenceIds.All(p.requiredEvidenceIds.Contains), p.id + " dayanaklar");
                Require(p.items != null && p.items.Length > 0 && p.items.All(i => i != null && Text(i.id) && Text(i.label)) && p.items.Select(i => i.id).Distinct().Count() == p.items.Length, p.id + " kartlar");
                Require(p.items.All(i => !Text(i.evidenceId) || c.evidence.Any(e => e.id == i.evidenceId)), p.id + " kart kaynağı");
                Require(p.requiredNoteKeys != null && p.requiredNoteKeys.Distinct().Count() == p.requiredNoteKeys.Length && p.requiredNoteKeys.All(n => c.suspects.Any(s => n == s.id + "|time" || n == s.id + "|role" || c.evidence.Any(e => n == s.id + "|" + e.id || n == s.id + "|follow:" + e.id))), p.id + " not kaynağı");
                var ids = new HashSet<string>(p.items.Select(i => i.id).Concat(c.evidence.Select(e => e.id)).Concat(c.suspects.Select(s => s.id)));
                if (p.kind == 5) ids.Add("difference");
                Require(p.correctLinks != null && p.correctLinks.All(l => l != null && ids.Contains(l.from) && ids.Contains(l.to)) && p.correctLinks.Select(l => l.from + "|" + l.to).Distinct().Count() == p.correctLinks.Length, p.id + " bağlantılar");
                Require(!Text(p.suspectId) || c.suspects.Any(s => s.id == p.suspectId), p.id + " kişi");
                if (p.kind == 1 || p.kind == 4 || p.kind == 6) Require(p.correctLinks.Length > 0, p.id + " ilişki hedefi");
                if (p.kind == 2) Require(p.values != null && p.values.Length == 2 && p.values.All(v => v > 5 && v < 95) && Math.Abs(p.values[0] - p.values[1]) >= 10, p.id + " delik geometrisi");
                if (p.kind == 3) Require(p.routeIds != null && p.routeIds.Length == 3 && p.routeIds.Distinct().Count() == 3 && p.routeIds.All(ids.Contains) && p.correctLinks.Length == 2, p.id + " rota");
                if (p.kind == 5) Require(p.values != null && p.values.Length == 2 && p.values[0] > p.values[1] && p.values[1] >= 0 && p.correctLinks.Length == 1, p.id + " tartım");
                if (p.kind == 8)
                {
                    Require(c.suspects.Length == 6, p.id + " altı satır");
                    var canonical = c.suspects.SelectMany(s => p.reasonEvidenceIds.Where(e => c.evidence.First(x => x.id == e).matchingSuspectIds.Contains(s.id)).Select(e => s.id + "|" + e));
                    Require(new HashSet<string>(canonical).SetEquals(p.correctLinks.Select(l => l.from + "|" + l.to)), p.id + " gerçek kayıt matrisi");
                }
            }
        }
        static bool Text(string value) => !string.IsNullOrWhiteSpace(value);
        static void Require(bool value, string message) { if (!value) throw new FormatException("Mekanik kataloğu: " + message); }
    }
    [Serializable] public sealed class MechanicPilot
    {
        public string id, caseId, title, instruction, supplement, suspectId;
        public int kind;
        public string[] requiredEvidenceIds, reasonEvidenceIds, requiredNoteKeys, routeIds;
        public MechanicTile[] items;
        public MechanicLink[] correctLinks;
        public int[] values;
    }
    [Serializable] public sealed class MechanicTile { public string id, label, evidenceId, text; }
    [Serializable] public sealed class MechanicLink { public string from, to; }
}
