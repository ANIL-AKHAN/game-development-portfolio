using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable]
    public sealed class DepthProgress
    {
        public int version = 1;
        public string caseId, selectedAccusedId, zoneId;
        public string[] completedInteractions = Array.Empty<string>();
        public string[] solvedComparisons = Array.Empty<string>();
        public string[] recordedContradictions = Array.Empty<string>();
        public string[] visitedRoutes = Array.Empty<string>();
        public string[] selectedReasons = Array.Empty<string>();
    }

    // Case state is independent of props, their motion and the existing save owner.
    public sealed partial class DossierShell
    {
        CaseDepthCatalog depthCatalog;
        DepthProgress depthProgress;
        public DepthCase DepthDefinition => Case == null ? null : depthCatalog?.Find(Case.id);
        public IReadOnlyCollection<string> DepthCompletedInteractions => (depthProgress?.completedInteractions ?? Array.Empty<string>()).ToArray();
        public IReadOnlyCollection<string> DepthSolvedComparisons => (depthProgress?.solvedComparisons ?? Array.Empty<string>()).ToArray();
        public IReadOnlyCollection<string> DepthRecordedContradictions => (depthProgress?.recordedContradictions ?? Array.Empty<string>()).ToArray();
        public IReadOnlyCollection<string> DepthVisitedRoutes => (depthProgress?.visitedRoutes ?? Array.Empty<string>()).ToArray();
        public string DepthZoneId => depthProgress?.zoneId ?? "";
        public bool LastDepthRestoreSucceeded { get; private set; } = true;
        public UnityEngine.UI.Button DepthInteractionButton { get; private set; }
        public void InitializeDepth() { depthCatalog = CaseDepthCatalog.Load(); ResetDepthForCase(); }
        public void ResetDepthForCase() { depthProgress = new DepthProgress { caseId = Case?.id }; LastDepthRestoreSucceeded = true; }
        static bool ValidDepthIds(string[] values, IEnumerable<string> allowed)
        {
            if (values == null) return true;
            var set = new HashSet<string>(allowed ?? Array.Empty<string>(), StringComparer.Ordinal);
            return values.Length == values.Distinct(StringComparer.Ordinal).Count() && values.All(v => v != null && set.Contains(v));
        }
        public void RestoreDepth(string json)
        {
            ResetDepthForCase();
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                var state = JsonUtility.FromJson<DepthProgress>(json);
                var d = DepthDefinition;
                if (state == null || state.version != 1 || state.caseId != Case.id ||
                    !ValidDepthIds(state.completedInteractions, d?.interactions?.Select(x => x.id)) ||
                    !ValidDepthIds(state.solvedComparisons, d?.comparisons?.Select(x => x.id)) ||
                    !ValidDepthIds(state.recordedContradictions, d?.contradictions?.Select(x => x.id)) ||
                    !ValidDepthIds(state.visitedRoutes, d?.routes?.Select(x => x.id)) ||
                    !ValidDepthIds(state.selectedReasons, Case.evidence.Select(x => x.id)) ||
                    (!string.IsNullOrEmpty(state.selectedAccusedId) && !Case.suspects.Any(x => x.id == state.selectedAccusedId)) ||
                    (!string.IsNullOrEmpty(state.zoneId) && state.zoneId != "primary" && !((d?.routes ?? Array.Empty<DepthRoute>()).Any(x => x.id == state.zoneId))))
                    throw new ArgumentException("Depth state does not belong to this case.");
                state.completedInteractions = state.completedInteractions ?? Array.Empty<string>();
                state.solvedComparisons = state.solvedComparisons ?? Array.Empty<string>();
                state.recordedContradictions = state.recordedContradictions ?? Array.Empty<string>();
                state.visitedRoutes = state.visitedRoutes ?? Array.Empty<string>();
                state.selectedReasons = state.selectedReasons ?? Array.Empty<string>();
                if (MechanicEnabled && state.solvedComparisons.Length != 0)
                    throw new ArgumentException("New mechanics do not accept legacy comparison results.");
                if (state.solvedComparisons.Any(id => !d.comparisons.Any(c => c.id == id && found.Contains(c.leftEvidenceId) && found.Contains(c.rightEvidenceId))))
                    throw new ArgumentException("Comparison sources are missing.");
                if (state.recordedContradictions.Any(id => !d.contradictions.Any(q => q.id == id && notes.Contains(q.suspectId + "|time") &&
                    q.sourceEvidenceIds.All(found.Contains) && (string.IsNullOrEmpty(q.requiredComparisonId) || state.solvedComparisons.Contains(q.requiredComparisonId) || MechanicSupportsComparison(q.requiredComparisonId)))))
                    throw new ArgumentException("Interview sources are missing.");
                if (state.selectedReasons.Length > 2 || state.selectedReasons.Any(id => !found.Contains(id)) ||
                    (state.selectedReasons.Length > 0 && string.IsNullOrEmpty(state.selectedAccusedId)))
                    throw new ArgumentException("Accusation draft sources are invalid.");
                if (state.visitedRoutes.Any(id => !(d?.routes ?? Array.Empty<DepthRoute>()).Any(r => r.id == id &&
                    r.sourceEvidenceIds.All(found.Contains) && r.interactionIds.All(state.completedInteractions.Contains))) ||
                    (!string.IsNullOrEmpty(state.zoneId) && state.zoneId != "primary" && !state.visitedRoutes.Contains(state.zoneId)))
                    throw new ArgumentException("Route sources or saved zone are invalid.");
                depthProgress = state;
            }
            catch (Exception) { LastDepthRestoreSucceeded = false; }
        }
        public string SerializeDepth() => depthProgress == null ? null : JsonUtility.ToJson(depthProgress);
        static string[] DepthAdd(string[] ids, string id) => (ids ?? Array.Empty<string>()).Concat(new[] { id }).Distinct(StringComparer.Ordinal).ToArray();
        bool DepthInputReady => Case != null && Session != null && !FrontEndOpen && !loadBlocked;
        public bool CanCollectDepthEvidence(int index)
        {
            if(!LinkedPrimaryAreaActive)return false;
            if (Case == null || index < 0 || index >= Case.evidence.Length) return false;
            string id = Case.evidence[index].id;
            if (found.Contains(id)) return true;
            return !(DepthDefinition?.interactions ?? Array.Empty<DepthInteraction>()).Any(x => !x.optional && x.evidenceId == id && !DepthCompletedInteractions.Contains(x.id));
        }
        public bool TryInspectDepthEvidence(int index)
        {
            if(!LinkedPrimaryAreaActive)return false;
            if (!DepthInputReady || index < 0 || index >= Case.evidence.Length) return false;
            var evidence = Case.evidence[index];
            if (found.Contains(evidence.id) || CanCollectDepthEvidence(index)) return false;
            var interaction = DepthDefinition.interactions.First(x => !x.optional && x.evidenceId == evidence.id && !DepthCompletedInteractions.Contains(x.id));
            ShowDepthInteraction(interaction);
            return true;
        }
        public void OnDepthPropActivated(string propId)
        {
            if(!LinkedPrimaryAreaActive)return;
            if (!DepthInputReady || Page != DossierPage.CrimeScene || ModalOpen || app.DialogOpen || app.gesture.IsDragging || Time.unscaledTime < app.gesture.BlockClickUntil) return;
            var interaction = DepthDefinition?.interactions?.FirstOrDefault(x => x.propId == propId && !DepthCompletedInteractions.Contains(x.id));
            if (interaction != null) ShowDepthInteraction(interaction);
        }
        void DepthPhoto(int index)
        {
            if (index < 0) return;
            var root = Rect(modalBody, "Evidence preview");
            root.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 142;
            var image = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = GetEvidenceArt(index); image.preserveAspect = true; image.raycastTarget = false;
        }
        void ShowDepthInteraction(DepthInteraction interaction)
        {
            Dialog(interaction.label);
            DepthPhoto(Array.FindIndex(Case.evidence, e => e.id == interaction.evidenceId));
            Paragraph(modalBody, interaction.prompt);
            if (interaction.optional) Paragraph(modalBody, "Yan gözlem · ana delil sayısına eklenmez.");
            DepthInteractionButton = Action(interaction.action, () => CompleteDepthInteraction(interaction.id), true);
            Action("Odaya dön", CloseModal);
        }
        public bool CompleteDepthInteraction(string id)
        {
            if(!LinkedPrimaryAreaActive)return false;
            if (!DepthInputReady || depthProgress == null) return false;
            var interaction = DepthDefinition?.interactions?.FirstOrDefault(x => x.id == id);
            if (interaction == null || DepthCompletedInteractions.Contains(id)) return false;
            depthProgress.completedInteractions = DepthAdd(depthProgress.completedInteractions, id);
            Save();
            Dialog(interaction.label); DepthPhoto(Array.FindIndex(Case.evidence, e => e.id == interaction.evidenceId));
            Paragraph(modalBody, interaction.observation);
            int index = Array.FindIndex(Case.evidence, e => e.id == interaction.evidenceId);
            if (!interaction.optional && index >= 0) Action("Delil kaydını incele", () => InspectEvidence(index), true);
            Action("Odaya dön", CloseModal);
            return true;
        }
        public void AppendDepthEvidenceDetails(Transform parent, Evidence evidence)
        {
            foreach (var item in DepthDefinition?.interactions ?? Array.Empty<DepthInteraction>())
                if (item.evidenceId == evidence.id && DepthCompletedInteractions.Contains(item.id) &&
                    !parent.GetComponentsInChildren<UnityEngine.UI.Text>(false).Any(text => string.Equals(text.text, item.observation, StringComparison.Ordinal)))
                    Paragraph(parent, item.observation);
        }
        public void AppendDepthBook(Transform parent)
        {
            foreach (var item in DepthDefinition?.interactions ?? Array.Empty<DepthInteraction>())
                if (DepthCompletedInteractions.Contains(item.id)) ReadingText(parent, item.label + "\n" + item.observation);
            AppendMechanicsBook(parent);
            if (!MechanicEnabled) AppendDepthComparisons(parent);
            AppendDepthRoutes(parent);
        }
    }
}
