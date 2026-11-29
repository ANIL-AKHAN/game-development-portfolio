using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        readonly List<UnityEngine.UI.Button> depthComparisonOptionButtons = new List<UnityEngine.UI.Button>();
        public IReadOnlyList<UnityEngine.UI.Button> DepthComparisonOptionButtons => depthComparisonOptionButtons;
        public bool DepthComparisonAvailable(string id)
        {
            if (MechanicEnabled) return false;
            if (MechanicEnabled) return false;
            var item = DepthDefinition?.comparisons?.FirstOrDefault(x => x.id == id);
            return item != null && found.Contains(item.leftEvidenceId) && found.Contains(item.rightEvidenceId);
        }
        void AppendDepthComparisons(Transform parent)
        {
            foreach (var item in DepthDefinition?.comparisons ?? Array.Empty<DepthComparison>())
            {
                if (!DepthComparisonAvailable(item.id)) continue;
                string id = item.id;
                ReadingAction(parent, (DepthSolvedComparisons.Contains(id) ? "✓ " : "") + item.title, () => OpenDepthComparison(id));
            }
        }
        public void OpenDepthComparison(string id)
        {
            if (!DepthInputReady || !DepthComparisonAvailable(id)) return;
            var item = DepthDefinition.comparisons.First(x => x.id == id);
            Dialog(item.title); dialogHeight = 620;
            depthComparisonOptionButtons.Clear();
            foreach (string source in new[] { item.leftEvidenceId, item.rightEvidenceId })
            {
                int index = Array.FindIndex(Case.evidence, e => e.id == source);
                Paragraph(modalBody, Case.evidence[index].title, true);
                DepthPhoto(index);
                Paragraph(modalBody, Case.evidence[index].observation);
                AppendReadout(modalBody, Case.evidence[index]);
            }
            Paragraph(modalBody, item.question, true);
            if (DepthSolvedComparisons.Contains(id)) Paragraph(modalBody, "✓ Karşılaştırma kaydedildi\n" + item.conclusion);
            else foreach (var option in item.options)
            {
                string optionId = option.id;
                var button = RoomApplication.Action(modalBody, option.text, () => AnswerDepthComparison(id, optionId));
                depthComparisonOptionButtons.Add(button);
            }
            Action("Dosyaya dön", () => { CloseModal(); if (Page == DossierPage.File) RenderBook(); });
        }
        public bool AnswerDepthComparison(string comparisonId, string optionId)
        {
            if (!DepthInputReady || !DepthComparisonAvailable(comparisonId)) return false;
            var item = DepthDefinition.comparisons.First(x => x.id == comparisonId);
            if (DepthSolvedComparisons.Contains(comparisonId) || !item.options.Any(x => x.id == optionId)) return false;
            if (optionId != item.correctOptionId)
            {
                OpenDepthComparison(comparisonId);
                Paragraph(modalBody, "Bu açıklama iki kaynağı birlikte karşılamıyor. Kaynakları yeniden okuyup tekrar deneyebilirsin; tahmin hakkın değişmedi.");
                return false;
            }
            depthProgress.solvedComparisons = DepthAdd(depthProgress.solvedComparisons, comparisonId);
            Save(); OpenDepthComparison(comparisonId);
            return true;
        }
    }
}
