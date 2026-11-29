using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public sealed class ReconstructionClosedField
    {
        public string FieldId { get; }
        public string PlayerLabel { get; }
        public string ReferenceLabel { get; }
        public ReconstructionComparisonStatus Status { get; }
        internal ReconstructionClosedField(string fieldId, string player, string reference, ReconstructionComparisonStatus status)
        { FieldId = fieldId; PlayerLabel = player; ReferenceLabel = reference; Status = status; }
    }
    public sealed class ReconstructionClosedComparison
    {
        public string CaseId { get; }
        public string Explanation { get; }
        public string CorrectPersonLabel { get; }
        public IReadOnlyList<ReconstructionClosedField> Fields { get; }
        internal ReconstructionClosedComparison(string caseId, string explanation, string person, ReconstructionClosedField[] fields)
        { CaseId = caseId; Explanation = explanation; CorrectPersonLabel = person; Fields = Array.AsReadOnly(fields); }
    }
    public sealed partial class DossierShell
    {
        ReconstructionCatalog reconstructionCatalog;
        public ReconstructionDefinition ReconstructionDefinition => Case == null || reconstructionCatalog == null ? null : reconstructionCatalog.Find(Case);
        public bool ReconstructionAvailable => ReconstructionDefinition?.Available == true;
        public ReconstructionProgress ReconstructionState => ReconstructionRules.Clone(reasoning?.reconstruction);
        public string ReconstructionCatalogRevision => ReconstructionDefinition?.Revision;
        public string SelectedReconstructionSourceId { get; private set; }
        void InitializeReconstruction() { reconstructionCatalog = ReconstructionCatalog.Load(); }
        void ResetReconstructionView() { CloseReconstruction(); SelectedReconstructionSourceId = null; }
        bool ReconstructionReady => !FrontEndOpen && !loadBlocked && !reasoningCommitBusy && ReconstructionAvailable && reasoning?.version == ReasoningRules.CurrentVersion &&
            reasoning.reconstruction?.caseId == Case.id && reasoning.reconstruction.catalogRevision == ReconstructionCatalogRevision;
        bool TryResolveReconstructionSource(string sourceId, out ReasoningSource source)
        {
            source = null;
            return ReconstructionAvailable && ReconstructionDefinition.AllowedSourceIds.Contains(sourceId) &&
                TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = sourceId }, out source);
        }
        bool ReconstructionSourcesValid(string[] sourceIds) => sourceIds != null && sourceIds.Length <= ReconstructionRules.MaxSourceIds &&
            sourceIds.Distinct(StringComparer.Ordinal).Count() == sourceIds.Length && sourceIds.All(id => TryResolveReconstructionSource(id, out _));
        public ReconstructionField GetReconstructionField(string fieldId) =>
            ReconstructionRules.Clone(reasoning?.reconstruction?.fields?.FirstOrDefault(f => f.fieldId == fieldId));
        public bool SelectReconstructionSource(string sourceId)
        {
            if (!ReconstructionReady || !TryResolveReconstructionSource(sourceId, out _)) return false;
            SelectedReconstructionSourceId = sourceId; RenderReconstruction(); LayoutReconstructionUI(); return true;
        }
        public ReconstructionCommandResult SetReconstructionField(string fieldId, string choiceId, string[] sourceIds)
        {
            if (!ReconstructionReady || ReconstructionDefinition.Choice(fieldId, choiceId) == null || !ReconstructionSourcesValid(sourceIds)) return ReconstructionCommandResult.Rejected;
            var old = GetReconstructionField(fieldId);
            if (old != null && old.choiceId == choiceId && old.sourceIds.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(sourceIds.OrderBy(x => x, StringComparer.Ordinal))) return ReconstructionCommandResult.Unchanged;
            return CommitReconstruction(ReconstructionRules.Set(reasoning, fieldId, choiceId, sourceIds.OrderBy(x => x, StringComparer.Ordinal).ToArray()), ReconstructionCommandResult.Updated);
        }
        public ReconstructionCommandResult ClearReconstructionField(string fieldId)
        {
            if (!ReconstructionReady || ReconstructionDefinition.Fields.All(f => f.Id != fieldId)) return ReconstructionCommandResult.Rejected;
            if (GetReconstructionField(fieldId) == null) return ReconstructionCommandResult.Unchanged;
            return CommitReconstruction(ReconstructionRules.Clear(reasoning, fieldId), ReconstructionCommandResult.Cleared);
        }
        public ReconstructionCommandResult TransferHypothesisToReconstruction(string hypothesisId, string[] sourceIds)
        {
            if (!ReconstructionReady || !ReconstructionSourcesValid(sourceIds) || sourceIds.Length == 0 ||
                !HypothesisDefinitions.Any(h => h.Id == hypothesisId) || sourceIds.Any(id => !reasoning.ratings.Any(r => r.hypothesisId == hypothesisId && r.sourceId == id))) return ReconstructionCommandResult.Rejected;
            var old = reasoning.reconstruction.transfer;
            if (old != null && old.hypothesisId == hypothesisId && old.sourceIds.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(sourceIds.OrderBy(x => x, StringComparer.Ordinal))) return ReconstructionCommandResult.Unchanged;
            return CommitReconstruction(ReconstructionRules.Transfer(reasoning, hypothesisId, sourceIds.OrderBy(x => x, StringComparer.Ordinal).ToArray()), ReconstructionCommandResult.Updated);
        }
        public ReconstructionCommandResult ClearReconstructionTransfer()
        {
            if (!ReconstructionReady) return ReconstructionCommandResult.Rejected;
            if (reasoning.reconstruction.transfer == null) return ReconstructionCommandResult.Unchanged;
            return CommitReconstruction(ReconstructionRules.ClearTransfer(reasoning), ReconstructionCommandResult.Cleared);
        }
        public ReconstructionCommandResult SaveReconstructionDraft() => ReconstructionReady ? CommitReconstruction(ReasoningRules.Clone(reasoning), ReconstructionCommandResult.Updated) : ReconstructionCommandResult.Rejected;
        ReconstructionCommandResult CommitReconstruction(ReasoningSave candidate, ReconstructionCommandResult success)
        {
            ValidateReasoning(candidate); reasoningCommitBusy = true;
            try
            {
                if (!SaveWithReasoning(candidate)) { if (toast) toast.transform.SetAsLastSibling(); return ReconstructionCommandResult.SaveFailed; }
                reasoning = ReasoningRules.Clone(candidate); CloseReconstructionEditor(); RefreshReconstruction(); RefreshReasoningEntrances(); RefreshHypotheses();
                Notify(success == ReconstructionCommandResult.Cleared ? "Taslak alanı temizlendi." : "Oyuncu taslağı kaydedildi; doğruluk onayı değildir.");
                if (toast) toast.transform.SetAsLastSibling(); return success;
            }
            finally { reasoningCommitBusy = false; }
        }
        public bool TryGetClosedReconstruction(string caseId, out ReconstructionClosedComparison comparison)
        {
            comparison = null;
            if (loadBlocked || !ReconstructionAvailable || Case == null || Case.id != caseId || Session == null || Session.CaseId != caseId ||
                (Session.Outcome != CaseOutcome.Won && Session.Outcome != CaseOutcome.Lost)) return false;
            ValidateReasoning(reasoning);
            string person = Case.suspects.Single(s => s.id == Case.culpritId).name;
            var fields = new List<ReconstructionClosedField>();
            foreach (var definition in ReconstructionDefinition.Fields)
            {
                var field = GetReconstructionField(definition.Id); var choice = field == null ? null : ReconstructionDefinition.Choice(definition.Id, field.choiceId);
                var status = ReconstructionComparisonStatus.Missing; string reference = "";
                if (definition.Id == "tool" || definition.Id == "motive") { status = ReconstructionComparisonStatus.NotAssessed; reference = "Bu kaynaklar bu alanı kanıtlamaz."; }
                else
                {
                    reference = definition.Id == "person" ? person : "Saat olaydan sonra açılmıştır.";
                    if (choice != null)
                    {
                        if (choice.Insufficient) status = ReconstructionComparisonStatus.Insufficient;
                        else if (field.sourceIds.Length == 0 || definition.Id == "action" && !field.sourceIds.Contains("LN-04-A-E2")) status = ReconstructionComparisonStatus.SourceMissing;
                        else status = (definition.Id == "person" ? field.choiceId == Case.culpritId : reconstructionCatalog.AcceptedClosedAction(caseId, field.choiceId)) ? ReconstructionComparisonStatus.Aligned : ReconstructionComparisonStatus.Different;
                    }
                }
                fields.Add(new ReconstructionClosedField(definition.Id, choice?.Label ?? "Seçilmedi", reference, status));
            }
            comparison = new ReconstructionClosedComparison(caseId, reconstructionCatalog.ClosedExplanation(caseId), person, fields.ToArray()); return true;
        }
    }
}
