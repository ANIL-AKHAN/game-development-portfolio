using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class CaseDepthCatalog
    {
        public int schemaVersion;
        public DepthCase[] cases;
        public static CaseDepthCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("CaseDepth/cases");
            if (!asset) throw new InvalidOperationException("Kanıt zinciri kataloğu bulunamadı.");
            return JsonUtility.FromJson<CaseDepthCatalog>(asset.text);
        }
        public DepthCase Find(string caseId) { return cases == null ? null : Array.Find(cases, c => c != null && c.caseId == caseId); }
        // Structural/reference validation only; editorial truth requires a separate human review.
        public void Validate(CaseCatalog source, CaseNarrativeCatalog narratives)
        {
            Require(schemaVersion == 1 && cases != null && cases.Length > 0, "Şema veya vaka listesi");
            Require(source != null && source.cases != null && narratives != null && narratives.cases != null, "Kaynak kataloglar");
            Unique(cases.Select(c => c == null ? null : c.caseId), "vaka");
            foreach (var d in cases)
            {
                var c = Array.Find(source.cases, x => x.id == d.caseId);
                var n = Array.Find(narratives.cases, x => x.caseId == d.caseId);
                Require(c != null && n != null, d.caseId + " kaynak");
                Require(n.resolution != null && n.resolution.culpritId == c.culpritId, d.caseId + " suçlu tutarlılığı");
                Require(new[]{d.genre,d.reasoning,d.distinctQuestion,d.method,d.motive,d.roomNote}.All(Text), d.caseId + " yazar kartı");
                Require(d.method == n.method && d.motive == n.motive, d.caseId + " yöntem/amaç kaynağı");
                Require(d.claims != null && d.claims.Length > 0 && d.interactions != null && d.interactions.Length >= 2 && d.comparisons != null && d.comparisons.Length > 0 && d.contradictions != null && d.contradictions.Length > 0 && d.routes != null, d.caseId + " modüller");
                var ids = new List<string>();
                ids.AddRange(d.claims.Select(x => x.id)); ids.AddRange(d.interactions.Select(x => x.id)); ids.AddRange(d.comparisons.Select(x => x.id)); ids.AddRange(d.contradictions.Select(x => x.id)); ids.AddRange(d.routes.Select(x => x.id));
                Unique(ids, d.caseId + " kimlik");
                Require(d.interactions.Any(x => !x.optional) && d.interactions.Any(x => x.optional), d.caseId + " ana/yan etkileşim");
                foreach (var claim in d.claims)
                {
                    EvidenceRefs(c, claim.evidenceIds, 1);
                    Require(Text(claim.statement) && Text(claim.alternativeExplanation) && Text(claim.refutation), claim.id + " açıklama");
                    var expected = CampaignRules.ConsistentSuspects(c, claim.evidenceIds);
                    Require(claim.compatibleSuspectIds != null && claim.compatibleSuspectIds.Length == claim.compatibleSuspectIds.Distinct().Count() && new HashSet<string>(expected).SetEquals(claim.compatibleSuspectIds), claim.id + " aday kesişimi");
                }
                var required = CampaignRules.ConsistentSuspects(c, c.requiredEvidenceIds);
                var all = CampaignRules.ConsistentSuspects(c, c.evidence.Select(x => x.id));
                Require(required.Length == 1 && required[0] == c.culpritId && all.Length == 1 && all[0] == c.culpritId, d.caseId + " tek çözüm");
                foreach (var i in d.interactions)
                {
                    EvidenceRefs(c, new[]{i.evidenceId}, 1);
                    var readout = Array.Find(n.evidenceReadouts, x => x.evidenceId == i.evidenceId);
                    Require(new[]{i.propId,i.label,i.prompt,i.action,i.observation}.All(Text) && readout != null && i.observation == readout.observation, i.id + " gözlem kaynağı");
                }
                foreach (var p in d.comparisons)
                {
                    EvidenceRefs(c, new[]{p.leftEvidenceId,p.rightEvidenceId}, 2);
                    Require(new[]{p.title,p.question,p.conclusion}.All(Text) && p.options != null && p.options.Length == 3, p.id + " karşılaştırma");
                    Unique(p.options.Select(x => x.id), p.id + " seçenek");
                    Require(p.options.All(x => Text(x.text)) && p.options.Count(x => x.id == p.correctOptionId) == 1, p.id + " tek doğru");
                }
                foreach (var q in d.contradictions)
                {
                    EvidenceRefs(c, q.sourceEvidenceIds, 2);
                    Require(c.suspects.Any(x => x.id == q.suspectId) && d.claims.Any(x => x.id == q.claimId) && new[]{q.question,q.opening,q.revisedAnswer,q.interpretation}.All(Text), q.id + " kişi/iddia");
                    Require(!Text(q.requiredComparisonId) || d.comparisons.Any(x => x.id == q.requiredComparisonId), q.id + " karşılaştırma bağı");
                    var interview = Array.Find(n.interviews, x => x.suspectId == q.suspectId);
                    Require(interview != null && q.opening == interview.timeAnswer, q.id + " ilk ifade kaynağı");
                    var replies = interview.evidenceAnswers.Where(x => Text(x.followUpAnswer)).Select(x => x.followUpAnswer).ToArray();
                    // Existing answer is a fallback only when no follow-up testimony exists.
                    if (replies.Length == 0) replies = interview.evidenceAnswers.Where(x => Text(x.answer)).Select(x => x.answer).ToArray();
                    Require(replies.Contains(q.revisedAnswer), q.id + " yanıt kaynağı");
                }
                foreach (var r in d.routes)
                {
                    EvidenceRefs(c, r.sourceEvidenceIds, 1); EvidenceRefs(c, new[]{r.focusEvidenceId}, 1);
                    Require(Text(r.title) && Text(r.description) && r.optional && r.interactionIds != null && r.interactionIds.All(id => d.interactions.Any(x => x.id == id)), r.id + " rota");
                }
            }
        }
        static bool Text(string s) { return !string.IsNullOrWhiteSpace(s); }
        static void Require(bool ok, string message) { if (!ok) throw new FormatException("Kanıt zinciri: " + message); }
        static void Unique(IEnumerable<string> values, string label) { var a = values.ToArray(); Require(a.All(Text) && a.Distinct(StringComparer.Ordinal).Count() == a.Length, label + " tekil/boş kimlik"); }
        static void EvidenceRefs(CaseDefinition c, string[] refs, int minimum) { Require(refs != null && refs.Length >= minimum, c.id + " kaynak sayısı"); Unique(refs, c.id + " delil"); Require(refs.All(id => c.evidence.Any(e => e.id == id)), c.id + " delil referansı"); }
    }
    [Serializable] public sealed class DepthCase { public string caseId,genre,reasoning,distinctQuestion,method,motive,roomNote; public DepthClaim[] claims; public DepthInteraction[] interactions; public DepthComparison[] comparisons; public DepthContradiction[] contradictions; public DepthRoute[] routes; }
    [Serializable] public sealed class DepthClaim { public string id,statement,alternativeExplanation,refutation; public string[] evidenceIds,compatibleSuspectIds; }
    [Serializable] public sealed class DepthInteraction { public string id,propId,evidenceId,label,prompt,action,observation; public bool optional; }
    [Serializable] public sealed class DepthComparison { public string id,title,leftEvidenceId,rightEvidenceId,question,correctOptionId,conclusion; public DepthOption[] options; }
    [Serializable] public sealed class DepthOption { public string id,text; }
    [Serializable] public sealed class DepthContradiction { public string id,suspectId,claimId,question,opening,revisedAnswer,interpretation,requiredComparisonId; public string[] sourceEvidenceIds; public bool optional; }
    [Serializable] public sealed class DepthRoute { public string id,title,description,focusEvidenceId; public string[] sourceEvidenceIds,interactionIds; public bool optional; }
}
