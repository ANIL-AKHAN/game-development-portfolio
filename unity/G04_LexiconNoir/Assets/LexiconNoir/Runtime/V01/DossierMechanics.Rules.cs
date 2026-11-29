using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class MechanicProgress
    {
        public int version = 1;
        public string caseId;
        public bool legacy, completed;
        public string selectedSource, documentId, contextId, sentenceId;
        public string[] links = Array.Empty<string>(), route = Array.Empty<string>(), reasons = Array.Empty<string>();
        public int offset = 20, quarterTurns = 1, markedHole = -1, numeric, strip = -1, experiments;
        public MechanicCell[] matrix = Array.Empty<MechanicCell>();
    }
    [Serializable] public sealed class MechanicCell { public string personId, evidenceId; public int value; }

    // Deterministic, presentation-free rules. Completing a worksheet never submits an accusation.
    public static class MechanicRules
    {
        public static bool SourcesReady(MechanicPilot p, IEnumerable<string> evidence, IEnumerable<string> notes)
        {
            var e = new HashSet<string>(evidence ?? Array.Empty<string>());
            var n = new HashSet<string>(notes ?? Array.Empty<string>());
            return p != null && p.requiredEvidenceIds.All(e.Contains) && p.requiredNoteKeys.All(n.Contains);
        }
        public static bool Solved(MechanicPilot p, MechanicProgress s, CaseDefinition c)
        {
            if (p == null || s == null || s.legacy || s.caseId != p.caseId) return false;
            bool links = new HashSet<string>(s.links).SetEquals(p.correctLinks.Select(l => l.from + "|" + l.to));
            switch (p.kind)
            {
                case 1: return links;
                case 2: return s.offset == 0 && s.quarterTurns == 0 && s.markedHole == 1 && s.reasons.Length == 1 && s.reasons[0] == p.requiredEvidenceIds.First(id => id.EndsWith("E2", StringComparison.Ordinal));
                case 3: return links && s.route.SequenceEqual(p.routeIds);
                case 4: return p.correctLinks.Any(l => l.from == s.documentId && l.to == s.contextId);
                case 5: return s.numeric == p.values[0] - p.values[1] && links;
                case 6: return p.correctLinks.All(l => l.from == s.sentenceId) && new HashSet<string>(s.reasons).SetEquals(p.reasonEvidenceIds);
                case 7: return s.strip == 1 && s.experiments == 3;
                case 8:
                    return c.suspects.All(person => p.reasonEvidenceIds.All(id =>
                    {
                        var cell = s.matrix.FirstOrDefault(x => x.personId == person.id && x.evidenceId == id);
                        return cell != null && cell.value == (c.evidence.First(e => e.id == id).matchingSuspectIds.Contains(person.id) ? 1 : -1);
                    }));
                default: return false;
            }
        }
        public static bool Valid(MechanicPilot p, MechanicProgress s, CaseDefinition c, IEnumerable<string> evidence, IEnumerable<string> notes)
        {
            if (s == null || c == null || s.version != 1 || s.caseId != c.id || s.links == null || s.route == null || s.reasons == null || s.matrix == null) return false;
            bool empty = !s.completed && s.links.Length == 0 && s.route.Length == 0 && s.reasons.Length == 0 && s.matrix.Length == 0 && string.IsNullOrEmpty(s.selectedSource) && string.IsNullOrEmpty(s.documentId) && string.IsNullOrEmpty(s.contextId) && string.IsNullOrEmpty(s.sentenceId) && s.offset == 20 && s.quarterTurns == 1 && s.markedHole == -1 && s.numeric == 0 && s.strip == -1 && s.experiments == 0;
            if (s.legacy || p == null) return empty;
            if (!empty && !SourcesReady(p, evidence, notes)) return false;
            var ids = new HashSet<string>(p.items.Select(i => i.id).Concat(c.evidence.Select(e => e.id)).Concat(c.suspects.Select(x => x.id)));
            if (p.kind == 5) ids.Add("difference");
            var found = new HashSet<string>(evidence ?? Array.Empty<string>());
            bool OptionalId(string id) => string.IsNullOrEmpty(id) || ids.Contains(id);
            if (!OptionalId(s.selectedSource) || !OptionalId(s.documentId) || !OptionalId(s.contextId) || !OptionalId(s.sentenceId) ||
                s.links.Distinct().Count() != s.links.Length || s.links.Any(l => l == null || l.Split('|').Length != 2 || l.Split('|').Any(x => !ids.Contains(x))) ||
                s.route.Length > 3 || s.route.Distinct().Count() != s.route.Length || s.route.Any(id => !p.items.Any(i => i.id == id)) ||
                s.reasons.Distinct().Count() != s.reasons.Length || s.reasons.Any(id => !c.evidence.Any(e => e.id == id) || !found.Contains(id)) ||
                s.offset < -50 || s.offset > 50 || s.offset % 5 != 0 || s.quarterTurns < 0 || s.quarterTurns > 3 || s.markedHole < -1 || s.markedHole > 1 || s.numeric < -99 || s.numeric > 99 || s.strip < -1 || s.strip > 1 || s.experiments < 0 || s.experiments > 3 ||
                s.matrix.Any(x => x == null || !c.suspects.Any(person => person.id == x.personId) || !p.reasonEvidenceIds.Contains(x.evidenceId) || !found.Contains(x.evidenceId) || x.value < -1 || x.value > 1) || s.matrix.Select(x => x.personId + "|" + x.evidenceId).Distinct().Count() != s.matrix.Length) return false;
            var referenced = s.links.SelectMany(l => l.Split('|')).Concat(s.route).Concat(new[] { s.selectedSource, s.documentId, s.contextId, s.sentenceId }).Where(id => !string.IsNullOrEmpty(id));
            if (referenced.Any(id => p.items.Any(i => i.id == id && !string.IsNullOrEmpty(i.evidenceId) && !found.Contains(i.evidenceId)) || c.evidence.Any(e => e.id == id && !found.Contains(id)))) return false;
            if (p.kind == 3 && !new HashSet<string>(s.links).SetEquals(s.route.Skip(1).Select((id, i) => s.route[i] + "|" + id))) return false;
            // Reject state smuggled through an unrelated pilot's answer fields.
            if ((p.kind != 1 && p.kind != 3 && p.kind != 5 && s.links.Length != 0) || (p.kind != 3 && s.route.Length != 0) ||
                (p.kind != 2 && p.kind != 6 && s.reasons.Length != 0) || (p.kind != 4 && (!string.IsNullOrEmpty(s.documentId) || !string.IsNullOrEmpty(s.contextId))) ||
                (p.kind != 6 && !string.IsNullOrEmpty(s.sentenceId)) || (p.kind != 8 && s.matrix.Length != 0) ||
                (p.kind != 2 && (s.offset != 20 || s.quarterTurns != 1 || s.markedHole != -1)) ||
                (p.kind != 5 && s.numeric != 0) || (p.kind != 7 && (s.strip != -1 || s.experiments != 0))) return false;
            return !s.completed || (SourcesReady(p, evidence, notes) && Solved(p, s, c));
        }
        public static string ModelResult(int strip) => strip == 1 ? "Şebeke VAR · Motor DURMUŞ" : "Şebeke VAR · Motor ÇALIŞIYOR";
    }
}
