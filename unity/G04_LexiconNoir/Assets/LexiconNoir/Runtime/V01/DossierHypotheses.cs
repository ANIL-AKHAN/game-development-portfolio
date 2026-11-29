using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        HypothesisCatalog hypothesisCatalog;
        public bool HypothesesAvailable => Case != null && hypothesisCatalog != null && hypothesisCatalog.Find(Case.id).Count > 0;
        public string HypothesisCatalogRevision => Case == null || hypothesisCatalog == null ? null : hypothesisCatalog.Revision(Case.id);
        public IReadOnlyList<HypothesisDefinition> HypothesisDefinitions => hypothesisCatalog?.Find(Case?.id) ?? Array.Empty<HypothesisDefinition>();
        public HypothesisRating[] HypothesisRatings => (reasoning?.ratings ?? Array.Empty<HypothesisRating>()).Select(HypothesisRules.Clone).ToArray();
        public string SelectedHypothesisSourceId { get; private set; }
        void InitializeHypotheses() { hypothesisCatalog = HypothesisCatalog.Load(); }
        void ResetHypothesesView() { CloseHypotheses(); SelectedHypothesisSourceId = null; }
        bool HypothesisReady(string hypothesisId, string sourceId) => !FrontEndOpen && HypothesesAvailable &&
            hypothesisCatalog.Find(Case.id).Any(h => h.Id == hypothesisId) &&
            TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = sourceId }, out _);
        public bool SelectHypothesisSource(string sourceId)
        {
            if (FrontEndOpen || !HypothesesAvailable || !TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = sourceId }, out _)) return false;
            SelectedHypothesisSourceId = sourceId; CloseHypothesisSourcePicker(); RenderHypotheses(); LayoutHypothesesUI(); return true;
        }
        public HypothesisRelation? GetHypothesisRating(string hypothesisId, string sourceId)
        {
            if (!HypothesisReady(hypothesisId, sourceId)) return null;
            return reasoning.ratings.FirstOrDefault(r => r.hypothesisId == hypothesisId && r.sourceId == sourceId)?.relation;
        }
        public HypothesisCommandResult SetHypothesisRating(string hypothesisId, string sourceId, HypothesisRelation relation)
        {
            if (reasoningCommitBusy || !HypothesisReady(hypothesisId, sourceId) || !Enum.IsDefined(typeof(HypothesisRelation), relation)) return HypothesisCommandResult.Rejected;
            if (GetHypothesisRating(hypothesisId, sourceId) == relation) return HypothesisCommandResult.Unchanged;
            return CommitHypothesis(HypothesisRules.Set(reasoning, hypothesisId, sourceId, relation), HypothesisCommandResult.Updated);
        }
        public HypothesisCommandResult RemoveHypothesisRating(string hypothesisId, string sourceId)
        {
            if (reasoningCommitBusy || !HypothesisReady(hypothesisId, sourceId)) return HypothesisCommandResult.Rejected;
            if (GetHypothesisRating(hypothesisId, sourceId) == null) return HypothesisCommandResult.Unchanged;
            return CommitHypothesis(HypothesisRules.Remove(reasoning, hypothesisId, sourceId), HypothesisCommandResult.Removed);
        }
        HypothesisCommandResult CommitHypothesis(ReasoningSave candidate, HypothesisCommandResult success)
        {
            ValidateReasoning(candidate); reasoningCommitBusy = true;
            try
            {
                if (!SaveWithReasoning(candidate)) { if (toast) toast.transform.SetAsLastSibling(); return HypothesisCommandResult.SaveFailed; }
                reasoning = ReasoningRules.Clone(candidate); RefreshHypotheses(); RefreshReasoningEntrances();
                Notify(success == HypothesisCommandResult.Removed ? "Değerlendirme kaldırıldı." : "Yorumun kaydedildi.");
                if (toast) toast.transform.SetAsLastSibling(); return success;
            }
            finally { reasoningCommitBusy = false; }
        }
        public void CloseReasoningOverlays() { CloseReasoning(); CloseHypotheses(); CloseReconstruction(); CloseIdentification(); CloseLinkedRoomCard(); }
        bool HandleReasoningOverlayBack()
        {
            if(LinkedRoomCardOpen){CloseLinkedRoomCard();return true;}
            if (IdentificationOpen) { CloseIdentification(); return true; }
            if (ReconstructionEditorOpen) { CloseReconstructionEditor(); return true; }
            if (ReconstructionOpen) { CloseReconstruction(); return true; }
            if (HypothesisSourcePickerOpen) { CloseHypothesisSourcePicker(); return true; }
            if (HypothesesOpen) { CloseHypotheses(); return true; }
            return HandleReasoningBack();
        }
    }
}
