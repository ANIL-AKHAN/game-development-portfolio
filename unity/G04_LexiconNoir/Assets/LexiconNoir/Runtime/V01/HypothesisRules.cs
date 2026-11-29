using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public enum HypothesisRelation { Support, Refute, Insufficient }
    public enum HypothesisCommandResult { Rejected, Unchanged, Updated, Removed, SaveFailed }
    [Serializable]
    public sealed class HypothesisRating
    {
        public string caseId, hypothesisId, sourceId;
        public HypothesisRelation relation;
    }

    // Ratings are player annotations. No correctness, case outcome or mechanic progress is derived here.
    public static class HypothesisRules
    {
        public const int MaxRatings = 32;
        public static HypothesisRating Clone(HypothesisRating rating) => rating == null ? null : new HypothesisRating {
            caseId = rating.caseId, hypothesisId = rating.hypothesisId, sourceId = rating.sourceId, relation = rating.relation
        };
        internal static bool RevisionValid(string value) => value != null && value.Length == 64 && value.All(c => c >= '0' && c <= '9' || c >= 'A' && c <= 'F');
        internal static void ValidateShape(ReasoningSave state, string caseId, IEnumerable<string> foundIds)
        {
            if (state == null || (state.version != 2 && state.version != 3 && state.version != 4 && state.version != 5) || !RevisionValid(state.catalogRevision) || state.ratings == null || state.ratings.Length > MaxRatings)
                throw new FormatException("Hipotez yorumlarının sürümü veya katalog kaydı geçersiz.");
            var found = new HashSet<string>(foundIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rating in state.ratings)
                if (rating == null || rating.caseId != caseId || string.IsNullOrEmpty(rating.hypothesisId) || rating.hypothesisId.Length > 96 ||
                    string.IsNullOrEmpty(rating.sourceId) || rating.sourceId.Length > 96 || !found.Contains(rating.sourceId) ||
                    !Enum.IsDefined(typeof(HypothesisRelation), rating.relation) || !keys.Add(rating.hypothesisId + "\0" + rating.sourceId))
                    throw new FormatException("Hipotez yorumunda bilinmeyen, bulunmamış veya tekrarlanan kaynak var.");
        }
        public static void Validate(ReasoningSave state, string caseId, string sourceRevision, string catalogRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray();
            ReasoningRules.Validate(state, caseId, sourceRevision, found);
            if ((state.version != 2 && state.version != 3 && state.version != 4 && state.version != 5) || state.catalogRevision != catalogRevision) throw new FormatException("Hipotez kataloğu bu kayıtla uyuşmuyor.");
            var ids = new HashSet<string>(hypothesisIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            if (state.ratings.Length > ids.Count * found.Distinct(StringComparer.Ordinal).Count() || state.ratings.Any(r => !ids.Contains(r.hypothesisId)))
                throw new FormatException("Hipotez kimliği veya ilişki sayısı geçersiz.");
        }
        public static ReasoningSave MigrateV1(ReasoningSave validatedV1, string catalogRevision)
        {
            if (validatedV1 == null || validatedV1.version != 1 || !RevisionValid(catalogRevision)) throw new FormatException("Eski kaynak kaydı göç edilemedi.");
            // Called only after the original strict v1 source gate has accepted this state.
            ReasoningRules.Validate(validatedV1, validatedV1.caseId, validatedV1.contentRevision, validatedV1.pins?.Select(p => p?.sourceId));
            var migrated = ReasoningRules.Clone(validatedV1); migrated.version = 2; migrated.catalogRevision = catalogRevision;
            migrated.ratings = Array.Empty<HypothesisRating>(); return migrated;
        }
        public static ReasoningSave Empty(string caseId, string sourceRevision, string catalogRevision) =>
            MigrateV1(ReasoningRules.Empty(caseId, sourceRevision), catalogRevision);
        public static ReasoningSave Restore(string json, string caseId, string sourceRevision, string catalogRevision,
            IEnumerable<string> foundIds, IEnumerable<string> hypothesisIds)
        {
            var found = (foundIds ?? Array.Empty<string>()).ToArray();
            var parsed = ReasoningRules.Parse(json, caseId, sourceRevision, found);
            if (parsed.version == 1) parsed = MigrateV1(parsed, catalogRevision);
            Validate(parsed, caseId, sourceRevision, catalogRevision, found, hypothesisIds); return parsed;
        }
        public static ReasoningSave Set(ReasoningSave state, string hypothesisId, string sourceId, HypothesisRelation relation)
        {
            if (state == null || (state.version != 2 && state.version != 3 && state.version != 4 && state.version != 5) || state.ratings == null || string.IsNullOrEmpty(hypothesisId) || string.IsNullOrEmpty(sourceId) ||
                hypothesisId.Length > 96 || sourceId.Length > 96 || !Enum.IsDefined(typeof(HypothesisRelation), relation)) throw new ArgumentException("Hipotez yorumu geçersiz.");
            var candidate = ReasoningRules.Clone(state);
            int index = Array.FindIndex(candidate.ratings, r => r.hypothesisId == hypothesisId && r.sourceId == sourceId);
            if (index >= 0) candidate.ratings[index].relation = relation;
            else
            {
                if (candidate.ratings.Length >= MaxRatings) throw new ArgumentException("Hipotez yorum sınırı aşıldı.");
                candidate.ratings = candidate.ratings.Concat(new[] { new HypothesisRating { caseId = state.caseId, hypothesisId = hypothesisId, sourceId = sourceId, relation = relation } }).ToArray();
            }
            return candidate;
        }
        public static ReasoningSave Remove(ReasoningSave state, string hypothesisId, string sourceId)
        {
            if (state == null || (state.version != 2 && state.version != 3 && state.version != 4 && state.version != 5) || state.ratings == null) throw new ArgumentException("Hipotez yorum kaydı geçersiz.");
            var candidate = ReasoningRules.Clone(state);
            candidate.ratings = candidate.ratings.Where(r => r.hypothesisId != hypothesisId || r.sourceId != sourceId).ToArray(); return candidate;
        }
    }
}
