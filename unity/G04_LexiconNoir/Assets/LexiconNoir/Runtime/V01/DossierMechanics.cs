using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        MechanicCatalog mechanicCatalog;
        MechanicProgress mechanicProgress;
        public MechanicPilot ActiveMechanic => Case == null ? null : mechanicCatalog?.Find(Case.id);
        public MechanicProgress ActiveMechanicState => mechanicProgress == null ? null : JsonUtility.FromJson<MechanicProgress>(JsonUtility.ToJson(mechanicProgress));
        public bool MechanicEnabled => ActiveMechanic != null && mechanicProgress != null && !mechanicProgress.legacy && mechanicProgress.caseId == Case.id;
        public bool MechanicCompleted => MechanicEnabled && mechanicProgress.completed && MechanicRules.SourcesReady(ActiveMechanic, found, notes) && MechanicRules.Solved(ActiveMechanic, mechanicProgress, Case);
        public bool MechanicSourcesReady => MechanicEnabled && MechanicRules.SourcesReady(ActiveMechanic, found, notes);
        public bool LastMechanicRestoreSucceeded { get; private set; } = true;
        public string MechanicFeedback { get; private set; } = "";
        bool MechanicInputReady => MechanicEnabled && DepthInputReady;
        bool MechanicCanEdit => MechanicInputReady && MechanicSourcesReady && !MechanicCompleted;
        public void InitializeMechanics() { mechanicCatalog = MechanicCatalog.Load(); ResetMechanicsForCase(); }
        public void ResetMechanicsForCase()
        {
            CloseMechanicUI(); mechanicProgress = new MechanicProgress { caseId = Case?.id };
            LastMechanicRestoreSucceeded = true; MechanicFeedback = "";
        }
        public void RestoreMechanics(string json)
        {
            LastMechanicRestoreSucceeded = true;
            if (string.IsNullOrWhiteSpace(json))
            {
                mechanicProgress = new MechanicProgress { caseId = Case?.id, legacy = true }; CloseMechanicUI(); return;
            }
            try
            {
                var candidate = JsonUtility.FromJson<MechanicProgress>(json);
                if (!MechanicRules.Valid(ActiveMechanic, candidate, Case, found, notes)) throw new FormatException("Mekanik kaydı ve kaynakları uyuşmuyor.");
                mechanicProgress = candidate; CloseMechanicUI();
            }
            catch (Exception) { LastMechanicRestoreSucceeded = false; }
        }
        public string SerializeMechanics() => mechanicProgress == null ? null : JsonUtility.ToJson(mechanicProgress);
        public bool MechanicAccusationPairReady(IEnumerable<string> evidenceIds) => MechanicCompleted && evidenceIds != null && new HashSet<string>(evidenceIds).SetEquals(ActiveMechanic.reasonEvidenceIds);
        public bool MechanicSupportsComparison(string comparisonId)
        {
            if (!MechanicCompleted) return false;
            var comparison = DepthDefinition?.comparisons?.FirstOrDefault(c => c.id == comparisonId);
            return comparison != null && new[] { comparison.leftEvidenceId, comparison.rightEvidenceId }.All(id => ActiveMechanic.requiredEvidenceIds.Contains(id) && found.Contains(id));
        }
        bool MechanicItemAvailable(string id)
        {
            var item = ActiveMechanic?.items?.FirstOrDefault(i => i.id == id);
            return item != null && (string.IsNullOrEmpty(item.evidenceId) || found.Contains(item.evidenceId));
        }
        bool MechanicKnown(string id) => !string.IsNullOrEmpty(id) && ((ActiveMechanic.kind == 5 && id == "difference") || ActiveMechanic.items.Any(i => i.id == id) || Case.evidence.Any(e => e.id == id) || Case.suspects.Any(p => p.id == id));
        bool MechanicEndpointAvailable(string id) => MechanicKnown(id) && (!Case.evidence.Any(e => e.id == id) || found.Contains(id)) && (!ActiveMechanic.items.Any(i => i.id == id) || MechanicItemAvailable(id));
        void MechanicChanged()
        {
            mechanicProgress.completed = false; MechanicFeedback = ""; Save(); if (MechanicOpen) RenderMechanic();
        }
        public bool SelectMechanicSource(string itemId)
        {
            if (!MechanicCanEdit || !MechanicItemAvailable(itemId)) return false;
            mechanicProgress.selectedSource = itemId; MechanicChanged(); return true;
        }
        public bool SetMechanicLink(string from, string to)
        {
            if (!MechanicCanEdit || !(ActiveMechanic.kind == 1 || ActiveMechanic.kind == 5) || from == to || !MechanicEndpointAvailable(from) || !MechanicEndpointAvailable(to)) return false;
            string key = from + "|" + to; var links = mechanicProgress.links.ToList();
            if (!links.Remove(key)) { links.RemoveAll(l => l.StartsWith(from + "|", StringComparison.Ordinal)); links.Add(key); }
            mechanicProgress.links = links.ToArray(); MechanicChanged(); return true;
        }
        public bool SetMechanicAlignment(int offset, int quarterTurns)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 2 || offset < -50 || offset > 50 || offset % 5 != 0 || quarterTurns < 0 || quarterTurns > 3) return false;
            mechanicProgress.offset = offset; mechanicProgress.quarterTurns = quarterTurns; mechanicProgress.markedHole = -1; MechanicChanged(); return true;
        }
        public bool MarkMechanicHole(int holeIndex = 1)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 2 || holeIndex < 0 || holeIndex > 1) return false;
            mechanicProgress.markedHole = holeIndex; MechanicChanged(); return true;
        }
        public bool AppendMechanicRoute(string nodeId)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 3 || !MechanicItemAvailable(nodeId) || mechanicProgress.route.Length >= 3 || mechanicProgress.route.Contains(nodeId)) return false;
            mechanicProgress.route = mechanicProgress.route.Concat(new[] { nodeId }).ToArray();
            mechanicProgress.links = mechanicProgress.route.Skip(1).Select((id, i) => mechanicProgress.route[i] + "|" + id).ToArray(); MechanicChanged(); return true;
        }
        public bool UndoMechanicRoute()
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 3 || mechanicProgress.route.Length == 0) return false;
            mechanicProgress.route = mechanicProgress.route.Take(mechanicProgress.route.Length - 1).ToArray();
            mechanicProgress.links = mechanicProgress.route.Skip(1).Select((id, i) => mechanicProgress.route[i] + "|" + id).ToArray(); MechanicChanged(); return true;
        }
        public bool SelectMechanicDocument(string id)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 4 || !MechanicItemAvailable(id)) return false;
            mechanicProgress.documentId = id; MechanicChanged(); return true;
        }
        public bool SelectMechanicContext(string id)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 4 || !MechanicItemAvailable(id)) return false;
            mechanicProgress.contextId = id; MechanicChanged(); return true;
        }
        public bool SetMechanicNumeric(int value)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 5 || value < -99 || value > 99) return false;
            mechanicProgress.numeric = value; MechanicChanged(); return true;
        }
        public bool SelectMechanicSentence(string id)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 6 || !MechanicItemAvailable(id)) return false;
            mechanicProgress.sentenceId = mechanicProgress.sentenceId == id ? null : id; MechanicChanged(); return true;
        }
        public bool ToggleMechanicReason(string evidenceId)
        {
            if (!MechanicCanEdit || !(ActiveMechanic.kind == 2 || ActiveMechanic.kind == 6) || !Case.evidence.Any(e => e.id == evidenceId) || !found.Contains(evidenceId)) return false;
            var chosen = mechanicProgress.reasons.ToList();
            if (!chosen.Remove(evidenceId)) { if (ActiveMechanic.kind == 2) chosen.Clear(); chosen.Add(evidenceId); }
            mechanicProgress.reasons = chosen.ToArray(); MechanicChanged(); return true;
        }
        public bool SetMechanicStrip(int position)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 7 || position < 0 || position > 1) return false;
            mechanicProgress.strip = position; MechanicChanged(); return true;
        }
        public bool RunMechanicExperiment()
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 7 || mechanicProgress.strip < 0 || !MechanicSourcesReady) return false;
            mechanicProgress.experiments |= 1 << mechanicProgress.strip; MechanicChanged(); return true;
        }
        public bool SetMechanicMatrix(string personId, string evidenceId, int value)
        {
            if (!MechanicCanEdit || ActiveMechanic.kind != 8 || !Case.suspects.Any(p => p.id == personId) || !ActiveMechanic.reasonEvidenceIds.Contains(evidenceId) || !found.Contains(evidenceId) || value < -1 || value > 1) return false;
            var cells = mechanicProgress.matrix.Where(c => c.personId != personId || c.evidenceId != evidenceId).ToList();
            cells.Add(new MechanicCell { personId = personId, evidenceId = evidenceId, value = value }); mechanicProgress.matrix = cells.ToArray(); MechanicChanged(); return true;
        }
        public void ResetMechanicAnswers()
        {
            if (!MechanicCanEdit) return;
            mechanicProgress = new MechanicProgress { caseId = Case.id }; MechanicChanged();
        }
        public bool EvaluateMechanic()
        {
            if (!MechanicInputReady) return false;
            if (MechanicCompleted) return true;
            bool result = MechanicSourcesReady && MechanicRules.Solved(ActiveMechanic, mechanicProgress, Case);
            mechanicProgress.completed = result;
            MechanicFeedback = result ? MechanicConclusion : !MechanicSourcesReady ? "Önce kaynak delilleri ve gerekli ifade kaydını tamamla. Çalışma notların korunuyor." : "Bu yerleştirme kaynakların tümünü karşılamıyor. Kaynağı tekrar incele, geri al ve yeniden dene; tahmin hakkın değişmedi.";
            Save(); if (MechanicOpen) RenderMechanic(); if (Page == DossierPage.File) RenderBook(); return result;
        }
        string MechanicConclusion
        {
            get
            {
                switch (ActiveMechanic?.kind)
                {
                    case 1: return "İki bağımsız önce/sonra ilişkisi kaynaklarıyla kaydedildi. Kesin ölüm dakikası çıkarılmaz.";
                    case 2: return "Dış kenarlar aynı referansa geldiğinde delik merkezleri örtüşmüyor. Fark E2 kaynağına bağlandı.";
                    case 3: return "Servis katı → iç koridor → servis dolabı rotası ve her düğümün kayıt dayanağı birlikte kuruldu.";
                    case 4: return "Belgedeki proje alanı, bütçe kararından önceki eğitim bağlamıyla eşleştirildi.";
                    case 5: return "25 − 23 = 2 kg farkı servis duruşu kaydıyla birlikte işlendi. Bu fark çalınan parçaların ağırlığı sayılmaz.";
                    case 6: return "Canlı tartışma iddiası bu kayıtlarla doğrulanmıyor. Bu bir itiraf veya suçlu kararı değildir.";
                    case 7: return "İki model denendi. Şerit kontakta iken şebeke sürer ve motor durur; gerçek gözlem bu modelle örtüşür.";
                    case 8: return "Altı kişinin iki kayıttaki ilişkileri tek tek karşılaştırıldı. Rol adı tek başına erişim yetkisi değildir.";
                    default: return "Çalışma kaydedildi.";
                }
            }
        }
        public void AppendMechanicsBook(Transform parent)
        {
            if (!MechanicEnabled) return;
            ReadingText(parent, ActiveMechanic.title, true);
            ReadingText(parent, MechanicCompleted ? "✓ " + MechanicConclusion : ActiveMechanic.instruction);
            if (MechanicCompleted) ReadingText(parent, "Kaynaklar: " + string.Join(" · ", ActiveMechanic.requiredEvidenceIds.Select(id => Case.evidence.First(e => e.id == id).title)) + (ActiveMechanic.requiredNoteKeys.Length == 0 ? "" : " · İfade kaydı: " + string.Join(", ", ActiveMechanic.requiredNoteKeys.Select(key => Case.suspects.First(p => p.id == key.Split('|')[0]).name + " · olay zamanı ifadesi"))));
            ReadingAction(parent, MechanicCompleted ? "Çalışmayı yeniden aç" : "İnceleme masasına geç", OpenMechanic);
        }
    }
}
