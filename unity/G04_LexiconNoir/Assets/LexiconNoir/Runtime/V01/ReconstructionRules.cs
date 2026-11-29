using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public enum ReconstructionCommandResult { Rejected, Unchanged, Updated, Cleared, SaveFailed }
    public enum ReconstructionComparisonStatus { Missing, SourceMissing, Insufficient, Aligned, Different, NotAssessed }
    [Serializable] public sealed class ReconstructionField
    {
        public string fieldId, choiceId;
        public string[] sourceIds = Array.Empty<string>();
    }
    [Serializable] public sealed class HypothesisDraftReference
    {
        public string hypothesisId;
        public string[] sourceIds = Array.Empty<string>();
    }
    [Serializable] public sealed class ReconstructionProgress
    {
        public int version = 1;
        public string caseId, catalogRevision;
        public ReconstructionField[] fields = Array.Empty<ReconstructionField>();
        public HypothesisDraftReference transfer;
    }

    // A missing field has no entry; an explicit insufficient choice is a separate player decision.
    public static class ReconstructionRules
    {
        public const int MaxFields = 4, MaxSourceIds = 8;
        public static readonly IReadOnlyList<string> FieldIds = Array.AsReadOnly(new[] { "person", "action", "tool", "motive" });
        public static ReconstructionField Clone(ReconstructionField field) => field == null ? null : new ReconstructionField {
            fieldId = field.fieldId, choiceId = field.choiceId, sourceIds = field.sourceIds == null ? null : (string[])field.sourceIds.Clone()
        };
        public static HypothesisDraftReference Clone(HypothesisDraftReference transfer) => transfer == null ? null : new HypothesisDraftReference {
            hypothesisId = transfer.hypothesisId, sourceIds = transfer.sourceIds == null ? null : (string[])transfer.sourceIds.Clone()
        };
        public static ReconstructionProgress Clone(ReconstructionProgress progress) => progress == null ? null : new ReconstructionProgress {
            version = progress.version, caseId = progress.caseId, catalogRevision = progress.catalogRevision,
            fields = progress.fields == null ? null : progress.fields.Select(Clone).ToArray(), transfer = Clone(progress.transfer)
        };
        public static IEnumerable<string> ReferencedSources(ReconstructionProgress progress) =>
            (progress?.fields ?? Array.Empty<ReconstructionField>()).Where(f => f?.sourceIds != null).SelectMany(f => f.sourceIds)
                .Concat(progress?.transfer?.sourceIds ?? Array.Empty<string>());
        static void ValidateSources(string[] ids, HashSet<string> found)
        {
            if (ids == null || ids.Length > MaxSourceIds || ids.Any(id => string.IsNullOrEmpty(id) || id.Length > 96 || !found.Contains(id)) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
                throw new FormatException("Olay taslağı kaynakları bulunmamış, yinelenmiş veya geçersiz.");
        }
        internal static void ValidateShape(ReconstructionProgress progress, string caseId, IEnumerable<string> foundIds)
        {
            if (progress == null || progress.version != 1 || progress.caseId != caseId || !HypothesisRules.RevisionValid(progress.catalogRevision) || progress.fields == null || progress.fields.Length > MaxFields)
                throw new FormatException("Olay taslağı sürümü veya vaka bağlamı geçersiz.");
            var found = new HashSet<string>(foundIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            var fields = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in progress.fields)
            {
                if (field == null || !FieldIds.Contains(field.fieldId) || !fields.Add(field.fieldId) || string.IsNullOrEmpty(field.choiceId) || field.choiceId.Length > 96)
                    throw new FormatException("Olay taslağında bilinmeyen veya yinelenen alan var.");
                ValidateSources(field.sourceIds, found);
            }
            if (progress.transfer != null)
            {
                if (string.IsNullOrEmpty(progress.transfer.hypothesisId) || progress.transfer.hypothesisId.Length > 96 || progress.transfer.sourceIds == null || progress.transfer.sourceIds.Length == 0)
                    throw new FormatException("Hipotezden aktarılan taslak geçersiz.");
                ValidateSources(progress.transfer.sourceIds, found);
            }
        }
        public static void Validate(ReasoningSave state, string caseId, string sourceRevision, string hypothesisRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds, ReconstructionDefinition definition)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray(); var hypotheses = (hypothesisIds ?? Array.Empty<string>()).ToArray();
            HypothesisRules.Validate(state, caseId, sourceRevision, hypothesisRevision, found, hypotheses);
            if ((state.version != 3 && state.version != 4 && state.version != 5) || definition == null || definition.CaseId != caseId || state.reconstruction.catalogRevision != definition.Revision)
                throw new FormatException("Olay taslağı kataloğu bu kayıtla uyuşmuyor.");
            foreach (var field in state.reconstruction.fields)
                if (definition.Choice(field.fieldId, field.choiceId) == null || field.sourceIds.Any(id => !definition.AllowedSourceIds.Contains(id)))
                    throw new FormatException("Olay taslağında bilinmeyen seçenek veya izin verilmeyen kaynak var.");
            var transfer = state.reconstruction.transfer;
            if (transfer != null && (!hypotheses.Contains(transfer.hypothesisId, StringComparer.Ordinal) || transfer.sourceIds.Any(id => !definition.AllowedSourceIds.Contains(id)) || !definition.Available))
                throw new FormatException("Hipotez taslağı bu vaka için geçerli değil.");
        }
        public static ReasoningSave MigrateV2(ReasoningSave validatedV2, string reconstructionRevision)
        {
            if (validatedV2 == null || validatedV2.version != 2 || !HypothesisRules.RevisionValid(reconstructionRevision)) throw new FormatException("Olay taslağı göçü geçersiz.");
            var sources = validatedV2.pins?.Select(p => p?.sourceId).Concat((validatedV2.ratings ?? Array.Empty<HypothesisRating>()).Select(r => r?.sourceId));
            ReasoningRules.Validate(validatedV2, validatedV2.caseId, validatedV2.contentRevision, sources);
            var candidate = ReasoningRules.Clone(validatedV2); candidate.version = 3;
            candidate.reconstruction = new ReconstructionProgress { caseId = candidate.caseId, catalogRevision = reconstructionRevision }; return candidate;
        }
        public static ReasoningSave Empty(string caseId, string sourceRevision, string hypothesisRevision, string reconstructionRevision) =>
            MigrateV2(HypothesisRules.Empty(caseId, sourceRevision, hypothesisRevision), reconstructionRevision);
        public static ReasoningSave Restore(string json, string caseId, string sourceRevision, string hypothesisRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds, ReconstructionDefinition definition)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray(); var hypotheses = (hypothesisIds ?? Array.Empty<string>()).ToArray();
            var candidate = HypothesisRules.Restore(json, caseId, sourceRevision, hypothesisRevision, found, hypotheses);
            if (candidate.version == 2) candidate = MigrateV2(candidate, definition.Revision);
            Validate(candidate, caseId, sourceRevision, hypothesisRevision, found, hypotheses, definition); return candidate;
        }
        public static ReasoningSave Set(ReasoningSave state, string fieldId, string choiceId, string[] sourceIds)
        {
            if ((state == null || state.version != 3 && state.version != 4 && state.version != 5) || state.reconstruction?.fields == null || !FieldIds.Contains(fieldId) || string.IsNullOrEmpty(choiceId) || choiceId.Length > 96 || sourceIds == null)
                throw new ArgumentException("Olay taslağı alanı geçersiz.");
            var candidate = ReasoningRules.Clone(state);
            var field = new ReconstructionField { fieldId = fieldId, choiceId = choiceId, sourceIds = (string[])sourceIds.Clone() };
            int index = Array.FindIndex(candidate.reconstruction.fields, f => f.fieldId == fieldId);
            if (index < 0) candidate.reconstruction.fields = candidate.reconstruction.fields.Concat(new[] { field }).ToArray(); else candidate.reconstruction.fields[index] = field;
            return candidate;
        }
        public static ReasoningSave Clear(ReasoningSave state, string fieldId)
        {
            if ((state == null || state.version != 3 && state.version != 4 && state.version != 5) || state.reconstruction?.fields == null || !FieldIds.Contains(fieldId)) throw new ArgumentException("Olay taslağı alanı geçersiz.");
            var candidate = ReasoningRules.Clone(state); candidate.reconstruction.fields = candidate.reconstruction.fields.Where(f => f.fieldId != fieldId).ToArray(); return candidate;
        }
        public static ReasoningSave Transfer(ReasoningSave state, string hypothesisId, string[] sourceIds)
        {
            if ((state == null || state.version != 3 && state.version != 4 && state.version != 5) || state.reconstruction == null || string.IsNullOrEmpty(hypothesisId) || sourceIds == null || sourceIds.Length == 0) throw new ArgumentException("Hipotez taslağı geçersiz.");
            var candidate = ReasoningRules.Clone(state); candidate.reconstruction.transfer = new HypothesisDraftReference { hypothesisId = hypothesisId, sourceIds = (string[])sourceIds.Clone() }; return candidate;
        }
        public static ReasoningSave ClearTransfer(ReasoningSave state)
        {
            if ((state == null || state.version != 3 && state.version != 4 && state.version != 5) || state.reconstruction == null) throw new ArgumentException("Olay taslağı geçersiz.");
            var candidate = ReasoningRules.Clone(state); candidate.reconstruction.transfer = null; return candidate;
        }
    }
}
