using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        readonly List<UnityEngine.UI.Button> depthReasonButtons = new List<UnityEngine.UI.Button>();
        readonly Dictionary<string, UnityEngine.UI.Button> depthReasonById = new Dictionary<string, UnityEngine.UI.Button>();
        public IReadOnlyList<UnityEngine.UI.Button> DepthReasonButtons => depthReasonButtons;
        public IReadOnlyCollection<string> DepthSelectedReasons => (depthProgress?.selectedReasons ?? Array.Empty<string>()).ToArray();
        public string DepthSelectedAccusedId => depthProgress?.selectedAccusedId ?? "";
        public UnityEngine.UI.Button DepthDraftContinueButton { get; private set; }
        public UnityEngine.UI.Button DepthConfirmButton { get; private set; }
        public UnityEngine.UI.Button GetDepthReasonButton(string evidenceId) => evidenceId != null && depthReasonById.TryGetValue(evidenceId, out var button) ? button : null;
        public bool DepthAccusationReady => depthProgress != null && Case != null &&
            Case.suspects.Any(s => s.id == depthProgress.selectedAccusedId) && DepthSelectedReasons.Count == 2 &&
            DepthSelectedReasons.All(found.Contains) && (MechanicEnabled ? MechanicAccusationPairReady(DepthSelectedReasons) :
                (DepthDefinition?.comparisons ?? Array.Empty<DepthComparison>()).Any(c =>
                DepthSolvedComparisons.Contains(c.id) && DepthSelectedReasons.Contains(c.leftEvidenceId) && DepthSelectedReasons.Contains(c.rightEvidenceId)));
        public bool TryRequestDepthAccusation()
        {
            if (DepthDefinition == null) return false;
            if (!DepthInputReady || Session.Outcome != CaseOutcome.Active) return true;
            string suspectId = Case.suspects[Selected].id;
            if (depthProgress.selectedAccusedId != suspectId)
            {
                depthProgress.selectedAccusedId = suspectId;
                depthProgress.selectedReasons = Array.Empty<string>();
            }
            pendingSuspect = Selected;
            pendingCommand = Guid.NewGuid().ToString("N");
            Save(); ShowDepthAccusationDraft();
            return true;
        }
        void ShowDepthAccusationDraft()
        {
            Dialog("Suçlama gerekçesi"); dialogHeight = 620;
            depthReasonButtons.Clear(); depthReasonById.Clear();
            var suspect = Case.suspects.First(s => s.id == depthProgress.selectedAccusedId);
            Paragraph(modalBody, suspect.name + (MechanicEnabled ? " için dosyadan iki ayrı dayanak seç. Dayanaklar tamamladığın incelemenin iki kaynak kaydı olmalı." : " için dosyadan iki ayrı dayanak seç. Dayanaklar tamamladığın bir karşılaştırmanın iki kaynağı olmalı."));
            foreach (var evidence in Case.evidence.Where(e => found.Contains(e.id)))
            {
                string id = evidence.id;
                var button = RoomApplication.Action(modalBody, (DepthSelectedReasons.Contains(id) ? "✓ " : "") + evidence.title,
                    () => ToggleDepthReason(id));
                depthReasonButtons.Add(button); depthReasonById[id] = button;
            }
            Paragraph(modalBody, "Seçilen dayanak: " + DepthSelectedReasons.Count + "/2");
            DepthDraftContinueButton = Action("Suçlamaya devam et", ContinueDepthAccusation, true);
            Action("Vazgeç", CloseModal);
        }
        public bool ToggleDepthReason(string evidenceId)
        {
            if (!DepthInputReady || depthProgress == null || string.IsNullOrEmpty(depthProgress.selectedAccusedId) || !found.Contains(evidenceId)) return false;
            var chosen = DepthSelectedReasons.ToList();
            if (!chosen.Remove(evidenceId))
            {
                if (chosen.Count >= 2) { Notify("Önce seçili dayanaklardan birini kaldır."); return false; }
                chosen.Add(evidenceId);
            }
            depthProgress.selectedReasons = chosen.ToArray();
            Save(); ShowDepthAccusationDraft(); return true;
        }
        public void ContinueDepthAccusation()
        {
            if (!DepthInputReady || !DepthAccusationReady)
            {
                Notify("Gerekçe eksik: tamamlanan bir karşılaştırmanın iki ayrı kaynağını seç.");
                return;
            }
            // Final confirmation uses the original pending suspect and command snapshot.
            if (string.IsNullOrEmpty(pendingCommand) || pendingSuspect < 0 || pendingSuspect >= Case.suspects.Length ||
                Case.suspects[pendingSuspect].id != depthProgress.selectedAccusedId) return;
            Dialog("Zanlıyı suçla");
            Paragraph(modalBody, Case.suspects[pendingSuspect].name + " için suçlama yapacaksın. Bu seçim 1 tahmin hakkı kullanır.");
            foreach (string id in DepthSelectedReasons) Paragraph(modalBody, "• " + Case.evidence.First(e => e.id == id).title);
            DepthConfirmButton = Action("Suçlamayı onayla", ConfirmAccusation, true);
            Action("Vazgeç", CloseModal);
        }
        public bool CanConfirmDepthAccusation()
        {
            if (DepthDefinition == null) return true;
            bool ready = DepthInputReady && DepthAccusationReady && pendingSuspect >= 0 && pendingSuspect < Case.suspects.Length &&
                Case.suspects[pendingSuspect].id == depthProgress.selectedAccusedId;
            if (!ready) Notify("Gerekçe eksik: tamamlanan bir karşılaştırmanın iki ayrı kaynağını seç.");
            return ready;
        }
    }
}
