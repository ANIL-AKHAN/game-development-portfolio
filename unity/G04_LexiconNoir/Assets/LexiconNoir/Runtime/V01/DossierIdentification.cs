using System;
using System.Linq;

namespace LexiconNoir.V01
{
    public sealed class IdentificationObservation
    {
        public string CaseId { get; }
        public string ObjectId { get; }
        public string ActionId { get; }
        public string FeatureId { get; }
        public string Axis { get; }
        public string Value { get; }
        public string Text { get; }
        public bool NewObservation { get; }
        internal IdentificationObservation(string caseId, string objectId, IdentificationFeature feature)
        { CaseId = caseId; ObjectId = objectId; ActionId = feature.ActionId; FeatureId = feature.Id; Axis = feature.Axis; Value = feature.Value; Text = feature.Text; NewObservation = feature.NewObservation; }
    }
    public sealed partial class DossierShell
    {
        IdentificationCatalog identificationCatalog;
        public IdentificationDefinition IdentificationDefinition => Case == null || identificationCatalog == null ? null : identificationCatalog.Find(Case.id);
        public IdentificationProgress IdentificationState => IdentificationRules.Clone(reasoning?.identification);
        public string IdentificationCatalogRevision => IdentificationDefinition?.Revision;
        public bool IdentificationAvailable => IdentificationDefinition?.Available == true && !loadBlocked &&
            TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = IdentificationDefinition.RootSourceId }, out _);
        public IdentificationStatus CurrentIdentificationStatus => IdentificationAvailable ? IdentificationRules.Status(reasoning.identification, IdentificationDefinition) : IdentificationStatus.Unavailable;
        public bool CanCommitIdentification => !FrontEndOpen && IdentificationAvailable && reasoning.identification.result == null && IdentificationRules.CanCommit(reasoning.identification, IdentificationDefinition);
        bool IdentificationInputReady => !FrontEndOpen && !reasoningCommitBusy && IdentificationAvailable;
        void InitializeIdentification() { identificationCatalog = IdentificationCatalog.Load(); }
        void ResetIdentificationView() { CloseIdentification(); }
        public bool TryGetObservedIdentificationFeature(string featureId, out IdentificationObservation observation)
        {
            observation = null;
            if (!IdentificationAvailable || !reasoning.identification.observedFeatureIds.Contains(featureId, StringComparer.Ordinal)) return false;
            var feature = IdentificationDefinition.ForFeature(featureId); if (feature == null) return false;
            observation = new IdentificationObservation(Case.id, IdentificationDefinition.ObjectId, feature); return true;
        }
        public IdentificationCommandResult InspectIdentificationFeature(string actionId)
        {
            if (!IdentificationInputReady) return IdentificationCommandResult.Rejected;
            var feature = IdentificationDefinition.ForAction(actionId); if (feature == null) return IdentificationCommandResult.Rejected;
            if (reasoning.identification.observedFeatureIds.Contains(feature.Id, StringComparer.Ordinal)) return IdentificationCommandResult.Unchanged;
            return CommitIdentificationCandidate(IdentificationRules.Inspect(reasoning, actionId, IdentificationDefinition), IdentificationCommandResult.Observed);
        }
        public IdentificationCommandResult SelectIdentificationReference(string referenceId)
        {
            if (!IdentificationInputReady || !IdentificationDefinition.References.Any(r => r.Id == referenceId)) return IdentificationCommandResult.Rejected;
            if (reasoning.identification.selectedReferenceId == referenceId) return IdentificationCommandResult.Unchanged;
            return CommitIdentificationCandidate(IdentificationRules.Select(reasoning, referenceId, IdentificationDefinition), IdentificationCommandResult.Selected);
        }
        public IdentificationCommandResult CommitIdentification()
        {
            if (!IdentificationInputReady) return IdentificationCommandResult.Rejected;
            if (reasoning.identification.result != null) return IdentificationCommandResult.Unchanged;
            if (!CanCommitIdentification) return IdentificationCommandResult.Rejected;
            return CommitIdentificationCandidate(IdentificationRules.Commit(reasoning, IdentificationDefinition), IdentificationCommandResult.Committed);
        }
        public IdentificationCommandResult ClearIdentification()
        {
            if (!IdentificationInputReady) return IdentificationCommandResult.Rejected;
            if (reasoning.identification.selectedReferenceId.Length == 0 && reasoning.identification.result == null) return IdentificationCommandResult.Unchanged;
            return CommitIdentificationCandidate(IdentificationRules.Clear(reasoning), IdentificationCommandResult.Cleared);
        }
        IdentificationCommandResult CommitIdentificationCandidate(ReasoningSave candidate, IdentificationCommandResult success)
        {
            ValidateReasoning(candidate); reasoningCommitBusy = true;
            try
            {
                if (!SaveWithReasoning(candidate)) { if (toast) toast.transform.SetAsLastSibling(); return IdentificationCommandResult.SaveFailed; }
                reasoning = ReasoningRules.Clone(candidate); RefreshIdentification(); RefreshReasoningEntrances();
                Notify(success == IdentificationCommandResult.Observed ? "Gözlem kaydedildi." : success == IdentificationCommandResult.Committed ? "Kaynaklı tanı kaydedildi." : "Oyuncu seçimi kaydedildi.");
                if (toast) toast.transform.SetAsLastSibling(); return success;
            }
            finally { reasoningCommitBusy = false; }
        }
        public bool ReturnToIdentificationSource() => IdentificationAvailable && ReturnToReasoningSource(Case.id, IdentificationDefinition.RootSourceId);
    }
}
