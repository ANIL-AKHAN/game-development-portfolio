using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public enum IdentificationCommandResult { Rejected, Unchanged, Observed, Selected, Committed, Cleared, SaveFailed }
    public enum IdentificationStatus { Unavailable, InsufficientObservation, SelectionNeeded, ConflictingSelection, ReadyToCommit, Committed }
    [Serializable] public sealed class IdentificationResult
    {
        public string referenceId, rootSourceId;
        public string[] featureIds = Array.Empty<string>();
    }
    [Serializable] public sealed class IdentificationProgress
    {
        public int version = 1;
        public string caseId, objectId, catalogRevision;
        public string[] observedFeatureIds = Array.Empty<string>();
        public string selectedReferenceId = "";
        public IdentificationResult result;
    }
    public static class IdentificationRules
    {
        public const int MaxFeatures = 8;
        public static IdentificationResult Clone(IdentificationResult result) => result == null ? null : new IdentificationResult {
            referenceId = result.referenceId, rootSourceId = result.rootSourceId, featureIds = result.featureIds == null ? null : (string[])result.featureIds.Clone()
        };
        public static IdentificationProgress Clone(IdentificationProgress progress) => progress == null ? null : new IdentificationProgress {
            version = progress.version, caseId = progress.caseId, objectId = progress.objectId, catalogRevision = progress.catalogRevision,
            observedFeatureIds = progress.observedFeatureIds == null ? null : (string[])progress.observedFeatureIds.Clone(), selectedReferenceId = progress.selectedReferenceId, result = Clone(progress.result)
        };
        internal static void ValidateShape(IdentificationProgress state, string caseId)
        {
            if (state == null || state.version != 1 || state.caseId != caseId || state.objectId == null || state.objectId.Length > 96 || !HypothesisRules.RevisionValid(state.catalogRevision) ||
                state.observedFeatureIds == null || state.observedFeatureIds.Length > MaxFeatures || state.observedFeatureIds.Any(id => string.IsNullOrEmpty(id) || id.Length > 96) ||
                state.observedFeatureIds.Distinct(StringComparer.Ordinal).Count() != state.observedFeatureIds.Length || state.selectedReferenceId == null || state.selectedReferenceId.Length > 96)
                throw new FormatException("Tanılama kaydının vaka, nesne veya gözlem alanı geçersiz.");
            if (state.result != null && (string.IsNullOrEmpty(state.result.referenceId) || state.result.referenceId.Length > 96 || string.IsNullOrEmpty(state.result.rootSourceId) || state.result.rootSourceId.Length > 96 ||
                state.result.featureIds == null || state.result.featureIds.Length < 2 || state.result.featureIds.Length > MaxFeatures || state.result.featureIds.Any(id => string.IsNullOrEmpty(id) || id.Length > 96) ||
                state.result.featureIds.Distinct(StringComparer.Ordinal).Count() != state.result.featureIds.Length)) throw new FormatException("Kaynaklı tanı sonucu geçersiz.");
        }
        public static void Validate(ReasoningSave state, string caseId, string sourceRevision, string hypothesisRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds, ReconstructionDefinition reconstruction, IdentificationDefinition definition)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray();
            ReconstructionRules.Validate(state, caseId, sourceRevision, hypothesisRevision, found, hypothesisIds, reconstruction);
            if ((state.version != 4 && state.version != 5) || definition == null || definition.CaseId != caseId || state.identification.objectId != definition.ObjectId || state.identification.catalogRevision != definition.Revision)
                throw new FormatException("Tanılama kataloğu bu kayıtla uyuşmuyor.");
            var progress = state.identification;
            if (progress.observedFeatureIds.Any(id => definition.ForFeature(id) == null) || progress.selectedReferenceId.Length > 0 && !definition.References.Any(r => r.Id == progress.selectedReferenceId))
                throw new FormatException("Tanılama özelliği veya referans kimliği bilinmiyor.");
            bool hasInvestigation = progress.observedFeatureIds.Length > 0 || progress.selectedReferenceId.Length > 0 || progress.result != null;
            if (hasInvestigation && (!definition.Available || !found.Contains(definition.RootSourceId, StringComparer.Ordinal))) throw new FormatException("Tanılama nesnesi bulunmamış.");
            if (progress.result != null && (!CanCommit(progress, definition) || progress.result.referenceId != progress.selectedReferenceId || progress.result.rootSourceId != definition.RootSourceId ||
                !progress.result.featureIds.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(progress.observedFeatureIds.OrderBy(id => id, StringComparer.Ordinal))))
                throw new FormatException("Tanı sonucu iki gözlenmiş özellik ve tek uyumlu referansa dayanmıyor.");
        }
        public static ReasoningSave MigrateV3(ReasoningSave validatedV3, IdentificationDefinition definition)
        {
            if (validatedV3 == null || validatedV3.version != 3 || definition == null || definition.CaseId != validatedV3.caseId) throw new FormatException("Tanılama kaydı göçü geçersiz.");
            ReasoningRules.Validate(validatedV3, validatedV3.caseId, validatedV3.contentRevision, validatedV3.pins.Select(p => p.sourceId).Concat(validatedV3.ratings.Select(r => r.sourceId)).Concat(ReconstructionRules.ReferencedSources(validatedV3.reconstruction)));
            var candidate = ReasoningRules.Clone(validatedV3); candidate.version = 4;
            candidate.identification = new IdentificationProgress { caseId = candidate.caseId, objectId = definition.ObjectId, catalogRevision = definition.Revision }; return candidate;
        }
        public static ReasoningSave Empty(string caseId, string sourceRevision, string hypothesisRevision, string reconstructionRevision, IdentificationDefinition definition) =>
            MigrateV3(ReconstructionRules.Empty(caseId, sourceRevision, hypothesisRevision, reconstructionRevision), definition);
        public static ReasoningSave Restore(string json, string caseId, string sourceRevision, string hypothesisRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds, ReconstructionDefinition reconstruction, IdentificationDefinition definition)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray(); var hypotheses = (hypothesisIds ?? Array.Empty<string>()).ToArray();
            var candidate = ReconstructionRules.Restore(json, caseId, sourceRevision, hypothesisRevision, found, hypotheses, reconstruction);
            if (candidate.version == 3) candidate = MigrateV3(candidate, definition);
            Validate(candidate, caseId, sourceRevision, hypothesisRevision, found, hypotheses, reconstruction, definition); return candidate;
        }
        public static string[] CompatibleReferences(IdentificationProgress state, IdentificationDefinition definition)
        {
            if (state?.observedFeatureIds == null || definition == null || state.observedFeatureIds.Any(id => definition.ForFeature(id) == null)) return Array.Empty<string>();
            return definition.References.Where(r => state.observedFeatureIds.All(id => definition.Matches(r, definition.ForFeature(id)))).Select(r => r.Id).ToArray();
        }
        public static bool CanCommit(IdentificationProgress state, IdentificationDefinition definition)
        {
            if (state?.observedFeatureIds == null || state.observedFeatureIds.Length < 2 || definition == null || state.observedFeatureIds.Any(id => definition.ForFeature(id) == null) ||
                state.observedFeatureIds.Select(id => definition.ForFeature(id).Axis).Distinct(StringComparer.Ordinal).Count() < 2) return false;
            var matches = CompatibleReferences(state, definition); return matches.Length == 1 && matches[0] == state.selectedReferenceId;
        }
        public static IdentificationStatus Status(IdentificationProgress state, IdentificationDefinition definition)
        {
            if (state == null || definition?.Available != true) return IdentificationStatus.Unavailable;
            var matches = CompatibleReferences(state, definition);
            if (!string.IsNullOrEmpty(state.selectedReferenceId) && !matches.Contains(state.selectedReferenceId, StringComparer.Ordinal)) return IdentificationStatus.ConflictingSelection;
            if (state.observedFeatureIds.Length < 2 || matches.Length != 1) return IdentificationStatus.InsufficientObservation;
            if (string.IsNullOrEmpty(state.selectedReferenceId)) return IdentificationStatus.SelectionNeeded;
            return state.result == null ? IdentificationStatus.ReadyToCommit : IdentificationStatus.Committed;
        }
        public static ReasoningSave Inspect(ReasoningSave state, string actionId, IdentificationDefinition definition)
        {
            var feature = definition?.ForAction(actionId);
            if ((state == null || state.version != 4 && state.version != 5) || state.identification == null || feature == null) throw new ArgumentException("İnceleme eylemi geçersiz.");
            var candidate = ReasoningRules.Clone(state);
            if (candidate.identification.observedFeatureIds.Contains(feature.Id, StringComparer.Ordinal)) return candidate;
            candidate.identification.observedFeatureIds = candidate.identification.observedFeatureIds.Concat(new[] { feature.Id }).ToArray();
            candidate.identification.result = null; return candidate;
        }
        public static ReasoningSave Select(ReasoningSave state, string referenceId, IdentificationDefinition definition)
        {
            if ((state == null || state.version != 4 && state.version != 5) || state.identification == null || definition == null || !definition.References.Any(r => r.Id == referenceId)) throw new ArgumentException("Referans kimliği geçersiz.");
            var candidate = ReasoningRules.Clone(state); if (candidate.identification.selectedReferenceId == referenceId) return candidate;
            candidate.identification.selectedReferenceId = referenceId; candidate.identification.result = null; return candidate;
        }
        public static ReasoningSave Commit(ReasoningSave state, IdentificationDefinition definition)
        {
            if ((state == null || state.version != 4 && state.version != 5) || !CanCommit(state.identification, definition)) throw new ArgumentException("Kesin tanı için gözlem yetersiz veya seçim çelişkili.");
            var candidate = ReasoningRules.Clone(state);
            candidate.identification.result = new IdentificationResult { referenceId = candidate.identification.selectedReferenceId, rootSourceId = definition.RootSourceId, featureIds = (string[])candidate.identification.observedFeatureIds.Clone() }; return candidate;
        }
        public static ReasoningSave Clear(ReasoningSave state)
        {
            if ((state == null || state.version != 4 && state.version != 5) || state.identification == null) throw new ArgumentException("Tanılama kaydı geçersiz.");
            var candidate = ReasoningRules.Clone(state); candidate.identification.selectedReferenceId = ""; candidate.identification.result = null; return candidate;
        }
    }
}
