using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LexiconNoir.V01
{
    [Serializable]
    public sealed class ReasoningPin
    {
        public string kind = "evidence", sourceId, excerptId = "observation";
    }

    [Serializable]
    public sealed class ReasoningSave
    {
        public int version = 1;
        public string caseId, contentRevision, catalogRevision;
        public ReasoningPin[] pins = Array.Empty<ReasoningPin>();
        public HypothesisRating[] ratings = Array.Empty<HypothesisRating>();
        public ReconstructionProgress reconstruction;
        public IdentificationProgress identification;
        public LinkedRoomProgress linkedRooms;
    }

    public enum ReasoningCommandResult { Rejected, Added, AlreadyPinned, ChooseSlot, Replaced, Removed, SaveFailed }

    // Only source references cross this boundary. Text, art and inference are never saved.
    // Every transition returns a detached candidate; persistence owns the commit.
    public static class ReasoningRules
    {
        public const int MaxPins = 2;
        public const int CurrentVersion = 5;
        public const int MaxJsonBytes = 8192;
        public static ReasoningSave Empty(string caseId, string revision) => new ReasoningSave { caseId = caseId, contentRevision = revision };
        public static ReasoningPin Clone(ReasoningPin pin) => pin == null ? null : new ReasoningPin { kind = pin.kind, sourceId = pin.sourceId, excerptId = pin.excerptId };
        public static ReasoningSave Clone(ReasoningSave state) => state == null ? null : new ReasoningSave {
            version = state.version, caseId = state.caseId, contentRevision = state.contentRevision, catalogRevision = state.catalogRevision,
            pins = state.pins == null ? null : state.pins.Select(Clone).ToArray(),
            ratings = state.ratings == null ? null : state.ratings.Select(HypothesisRules.Clone).ToArray(), reconstruction = ReconstructionRules.Clone(state.reconstruction), identification = IdentificationRules.Clone(state.identification),linkedRooms=LinkedRoomRules.Clone(state.linkedRooms)
        };

        public static void Validate(ReasoningSave state, string caseId, string revision, IEnumerable<string> foundIds)
        {
            if (state == null || (state.version != 1 && state.version != 2 && state.version != 3 && state.version != 4 && state.version != 5) || string.IsNullOrEmpty(caseId) || caseId.Length > 96 ||
                state.caseId != caseId || state.contentRevision != revision || revision == null || revision.Length != 64 ||
                revision.Any(c => !(c >= '0' && c <= '9' || c >= 'A' && c <= 'F')) || state.pins == null || state.pins.Length > MaxPins)
                throw new FormatException("Sabit kaynakların vaka, sürüm veya içerik kaydı geçersiz.");
            var visible = new HashSet<string>(foundIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            var roots = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pin in state.pins)
                if (pin == null || pin.kind != "evidence" || pin.excerptId != "observation" || string.IsNullOrEmpty(pin.sourceId) ||
                    pin.sourceId.Length > 96 || !visible.Contains(pin.sourceId) || !roots.Add(pin.sourceId))
                    throw new FormatException("Sabit kaynak bulunmamış, yinelenmiş veya geçersiz.");
            if (state.version == 1)
            {
                if (!string.IsNullOrEmpty(state.catalogRevision) || state.ratings == null || state.ratings.Length != 0)
                    throw new FormatException("Eski sabit kaynak kaydında yeni alanlar olamaz.");
            }
            else HypothesisRules.ValidateShape(state, caseId, visible);
            if (state.version < 3) { if (state.reconstruction != null) throw new FormatException("Eski kaynak kaydında olay taslağı olamaz."); }
            else ReconstructionRules.ValidateShape(state.reconstruction, caseId, visible);
            if (state.version < 4) { if (state.identification != null) throw new FormatException("Eski kaynak kaydında tanılama olamaz."); }
            else IdentificationRules.ValidateShape(state.identification, caseId);
            if(state.version<5){if(state.linkedRooms!=null)throw new FormatException("Eski kaynak kaydında bağlı oda olamaz.");}else LinkedRoomRules.ValidateShape(state.linkedRooms,caseId);
        }

        public static ReasoningSave Add(ReasoningSave state, string sourceId)
        {
            if (state?.pins == null || string.IsNullOrEmpty(sourceId) || sourceId.Length > 96 || state.pins.Length >= MaxPins || state.pins.Any(p => p == null || p.sourceId == sourceId))
                throw new ArgumentException("Bu kaynak eklenemez.");
            var candidate = Clone(state);
            candidate.pins = candidate.pins.Concat(new[] { new ReasoningPin { sourceId = sourceId } }).ToArray();
            return candidate;
        }
        public static ReasoningSave Replace(ReasoningSave state, int slot, string sourceId)
        {
            if (state?.pins == null || string.IsNullOrEmpty(sourceId) || sourceId.Length > 96 || slot < 0 || slot >= state.pins.Length || state.pins.Any(p => p == null || p.sourceId == sourceId))
                throw new ArgumentException("Bu kaynak değiştirilemez.");
            var candidate = Clone(state); candidate.pins[slot] = new ReasoningPin { sourceId = sourceId }; return candidate;
        }
        public static ReasoningSave Remove(ReasoningSave state, int slot)
        {
            if (state?.pins == null || slot < 0 || slot >= state.pins.Length) throw new ArgumentException("Sabit kaynak yuvası geçersiz.");
            var candidate = Clone(state); candidate.pins = candidate.pins.Where((p, index) => index != slot).ToArray(); return candidate;
        }

        public static string Serialize(ReasoningSave state)
        {
            if (state?.pins == null || state.pins.Length > MaxPins || state.pins.Any(p => p == null)) throw new FormatException("Sabit kaynak kaydı geçersiz.");
            Validate(state, state.caseId, state.contentRevision, state.pins.Select(p => p.sourceId).Concat((state.ratings ?? Array.Empty<HypothesisRating>()).Select(r => r?.sourceId)).Concat(ReconstructionRules.ReferencedSources(state.reconstruction)));
            string json = "{\"version\":" + state.version.ToString(CultureInfo.InvariantCulture) + ",\"caseId\":" + Quote(state.caseId) +
                ",\"contentRevision\":" + Quote(state.contentRevision) + ",\"pins\":[" + string.Join(",", state.pins.Select(p =>
                    "{\"kind\":" + Quote(p.kind) + ",\"sourceId\":" + Quote(p.sourceId) + ",\"excerptId\":" + Quote(p.excerptId) + "}")) + "]";
            if (state.version >= 2) json += ",\"catalogRevision\":" + Quote(state.catalogRevision) + ",\"ratings\":[" +
                string.Join(",", state.ratings.Select(r => "{\"caseId\":" + Quote(r.caseId) + ",\"hypothesisId\":" + Quote(r.hypothesisId) +
                    ",\"sourceId\":" + Quote(r.sourceId) + ",\"relation\":" + Quote(r.relation.ToString()) + "}")) + "]";
            if (state.version >= 3) json += ",\"reconstruction\":" + SerializeReconstruction(state.reconstruction);
            if (state.version >= 4) json += ",\"identification\":" + SerializeIdentification(state.identification);
            if(state.version==5)json+=",\"linkedRooms\":"+SerializeLinkedRooms(state.linkedRooms);
            json += "}";
            if (Encoding.UTF8.GetByteCount(json) > MaxJsonBytes) throw new FormatException("Kaynak yorumları kaydı çok büyük.");
            return json;
        }
        static string SourcesJson(string[] ids) => "[" + string.Join(",", ids.Select(Quote)) + "]";
        static string SerializeLinkedRooms(LinkedRoomProgress progress)=>"{\"version\":1,\"caseId\":"+Quote(progress.caseId)+",\"catalogRevision\":"+Quote(progress.catalogRevision)+",\"activeAreaId\":"+Quote(progress.activeAreaId)+",\"visitedAreaIds\":"+SourcesJson(progress.visitedAreaIds)+",\"everEnabledTargetIds\":"+SourcesJson(progress.everEnabledTargetIds)+",\"observedIds\":"+SourcesJson(progress.observedIds)+",\"targets\":["+string.Join(",",progress.targets.Select(t=>"{\"areaId\":"+Quote(t.areaId)+",\"propId\":"+Quote(t.propId)+",\"enabled\":"+(t.enabled?"true":"false")+"}"))+"]}";
        static string SerializeIdentification(IdentificationProgress progress) => "{\"version\":1,\"caseId\":" + Quote(progress.caseId) + ",\"objectId\":" + Quote(progress.objectId) +
            ",\"catalogRevision\":" + Quote(progress.catalogRevision) + ",\"observedFeatureIds\":" + SourcesJson(progress.observedFeatureIds) + ",\"selectedReferenceId\":" + Quote(progress.selectedReferenceId) +
            ",\"result\":" + (progress.result == null ? "null" : "{\"referenceId\":" + Quote(progress.result.referenceId) + ",\"rootSourceId\":" + Quote(progress.result.rootSourceId) + ",\"featureIds\":" + SourcesJson(progress.result.featureIds) + "}") + "}";
        static string SerializeReconstruction(ReconstructionProgress progress) => "{\"version\":1,\"caseId\":" + Quote(progress.caseId) +
            ",\"catalogRevision\":" + Quote(progress.catalogRevision) + ",\"fields\":[" + string.Join(",", progress.fields.Select(f =>
                "{\"fieldId\":" + Quote(f.fieldId) + ",\"choiceId\":" + Quote(f.choiceId) + ",\"sourceIds\":" + SourcesJson(f.sourceIds) + "}")) +
            "],\"transfer\":" + (progress.transfer == null ? "null" : "{\"hypothesisId\":" + Quote(progress.transfer.hypothesisId) + ",\"sourceIds\":" + SourcesJson(progress.transfer.sourceIds) + "}") + "}";
        static string Quote(string value)
        {
            if (value == null) return "null";
            var result = new StringBuilder("\"");
            foreach (char c in value)
            {
                if (c == '"' || c == '\\') result.Append('\\').Append(c);
                else if (c < 32) result.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                else result.Append(c);
            }
            return result.Append('"').ToString();
        }
        public static ReasoningSave Parse(string json, string caseId, string revision, IEnumerable<string> foundIds)
        {
            if (json == null || json.Length == 0) return Empty(caseId, revision);
            if (json.Length > MaxJsonBytes || Encoding.UTF8.GetByteCount(json) > MaxJsonBytes) throw new FormatException("Sabit kaynak kaydı çok büyük.");
            var parsed = new Reader(json).Read(); Validate(parsed, caseId, revision, foundIds); return parsed;
        }

        // Strict, bounded grammar prevents JsonUtility's missing/default-field acceptance.
        // Unknown or duplicate fields are rejected, including player-supplied source text.
        sealed class Reader
        {
            readonly string text; int position;
            public Reader(string text) { this.text = text; }
            FormatException Error() => new FormatException("Sabit kaynak JSON şeması geçersiz.");
            void White() { while (position < text.Length && (text[position] == ' ' || text[position] == '\r' || text[position] == '\n' || text[position] == '\t')) position++; }
            bool Take(char c) { White(); if (position >= text.Length || text[position] != c) return false; position++; return true; }
            void Need(char c) { if (!Take(c)) throw Error(); }
            string String()
            {
                Need('"'); var result = new StringBuilder(); bool ended = false;
                while (position < text.Length)
                {
                    char c = text[position++];
                    if (c == '"') { ended = true; break; }
                    if (c < 32) throw Error();
                    if (c == '\\')
                    {
                        if (position >= text.Length) throw Error(); c = text[position++];
                        switch (c)
                        {
                            case '"': case '\\': case '/': break;
                            case 'b': c = '\b'; break; case 'f': c = '\f'; break;
                            case 'n': c = '\n'; break; case 'r': c = '\r'; break; case 't': c = '\t'; break;
                            case 'u':
                                if (position + 4 > text.Length || !ushort.TryParse(text.Substring(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code)) throw Error();
                                position += 4; c = (char)code; break;
                            default: throw Error();
                        }
                    }
                    result.Append(c); if (result.Length > 96) throw Error();
                }
                if (!ended) throw Error(); return result.ToString();
            }
            public ReasoningSave Read()
            {
                Need('{'); var result = new ReasoningSave(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key)
                    {
                        case "version":
                            if (Take('1')) result.version = 1; else if (Take('2')) result.version = 2; else if (Take('3')) result.version = 3; else if (Take('4')) result.version = 4; else if(Take('5'))result.version=5;else throw Error(); break;
                        case "caseId": result.caseId = String(); break;
                        case "contentRevision": result.contentRevision = String(); break;
                        case "catalogRevision": result.catalogRevision = String(); break;
                        case "reconstruction": result.reconstruction = Reconstruction(); break;
                        case "identification": result.identification = Identification(); break;
                        case "linkedRooms":result.linkedRooms=LinkedRooms();break;
                        case "ratings":
                            Need('['); var ratings = new List<HypothesisRating>();
                            if (!Take(']'))
                            {
                                do { if (ratings.Count >= HypothesisRules.MaxRatings) throw Error(); ratings.Add(Rating()); } while (Take(','));
                                Need(']');
                            }
                            result.ratings = ratings.ToArray(); break;
                        case "pins":
                            Need('['); var pins = new List<ReasoningPin>();
                            if (!Take(']'))
                            {
                                do { if (pins.Count >= MaxPins) throw Error(); pins.Add(Pin()); } while (Take(','));
                                Need(']');
                            }
                            result.pins = pins.ToArray(); break;
                        default: throw Error();
                    }
                } while (Take(','));
                Need('}'); White();
                if (position != text.Length || !keys.Contains("version") || !keys.Contains("caseId") || !keys.Contains("contentRevision") || !keys.Contains("pins") ||
                    (result.version == 1 ? keys.Count != 4 : keys.Count != (result.version == 2 ? 6 : result.version == 3 ? 7 : result.version==4?8:9) || !keys.Contains("ratings") || !keys.Contains("catalogRevision")) ||
                    result.version >= 3 && !keys.Contains("reconstruction") || result.version >=4 && !keys.Contains("identification")||result.version==5&&!keys.Contains("linkedRooms")) throw Error();
                return result;
            }
            LinkedRoomProgress LinkedRooms()
            {
                Need('{');var result=new LinkedRoomProgress();var keys=new HashSet<string>(StringComparer.Ordinal);if(Take('}'))throw Error();
                do{string key=String();if(!keys.Add(key))throw Error();Need(':');switch(key){case "version":Need('1');break;case "caseId":result.caseId=String();break;case "catalogRevision":result.catalogRevision=String();break;case "activeAreaId":result.activeAreaId=String();break;case "visitedAreaIds":result.visitedAreaIds=Sources();break;case "everEnabledTargetIds":result.everEnabledTargetIds=Sources();break;case "observedIds":result.observedIds=Sources();break;case "targets":Need('[');var targets=new List<LinkedPropTarget>();if(!Take(']')){do{if(targets.Count>=LinkedRoomRules.MaxProps)throw Error();targets.Add(LinkedTarget());}while(Take(','));Need(']');}result.targets=targets.ToArray();break;default:throw Error();}}while(Take(','));
                Need('}');if(keys.Count!=8)throw Error();return result;
            }
            LinkedPropTarget LinkedTarget()
            {
                Need('{');var result=new LinkedPropTarget();var keys=new HashSet<string>(StringComparer.Ordinal);if(Take('}'))throw Error();
                do{string key=String();if(!keys.Add(key))throw Error();Need(':');switch(key){case "areaId":result.areaId=String();break;case "propId":result.propId=String();break;case "enabled":White();if(position+4<=text.Length&&text.Substring(position,4)=="true"){position+=4;result.enabled=true;}else if(position+5<=text.Length&&text.Substring(position,5)=="false"){position+=5;result.enabled=false;}else throw Error();break;default:throw Error();}}while(Take(','));Need('}');if(keys.Count!=3)throw Error();return result;
            }
            IdentificationProgress Identification()
            {
                Need('{'); var result = new IdentificationProgress(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key)
                    {
                        case "version": Need('1'); break;
                        case "caseId": result.caseId = String(); break;
                        case "objectId": result.objectId = String(); break;
                        case "catalogRevision": result.catalogRevision = String(); break;
                        case "observedFeatureIds": result.observedFeatureIds = Sources(); break;
                        case "selectedReferenceId": result.selectedReferenceId = String(); break;
                        case "result":
                            White(); if (position + 4 <= text.Length && text.Substring(position, 4) == "null") { position += 4; result.result = null; } else result.result = IdentificationResult(); break;
                        default: throw Error();
                    }
                } while (Take(','));
                Need('}'); if (keys.Count != 7) throw Error(); return result;
            }
            IdentificationResult IdentificationResult()
            {
                Need('{'); var result = new IdentificationResult(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key) { case "referenceId": result.referenceId = String(); break; case "rootSourceId": result.rootSourceId = String(); break; case "featureIds": result.featureIds = Sources(); break; default: throw Error(); }
                } while (Take(','));
                Need('}'); if (keys.Count != 3) throw Error(); return result;
            }
            string[] Sources()
            {
                Need('['); var ids = new List<string>();
                if (!Take(']')) { do { if (ids.Count >= ReconstructionRules.MaxSourceIds) throw Error(); ids.Add(String()); } while (Take(',')); Need(']'); }
                return ids.ToArray();
            }
            ReconstructionProgress Reconstruction()
            {
                Need('{'); var result = new ReconstructionProgress(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key)
                    {
                        case "version": Need('1'); break;
                        case "caseId": result.caseId = String(); break;
                        case "catalogRevision": result.catalogRevision = String(); break;
                        case "fields":
                            Need('['); var fields = new List<ReconstructionField>();
                            if (!Take(']')) { do { if (fields.Count >= ReconstructionRules.MaxFields) throw Error(); fields.Add(ReconstructionField()); } while (Take(',')); Need(']'); }
                            result.fields = fields.ToArray(); break;
                        case "transfer":
                            White();
                            if (position + 4 <= text.Length && text.Substring(position, 4) == "null") { position += 4; result.transfer = null; }
                            else result.transfer = Transfer();
                            break;
                        default: throw Error();
                    }
                } while (Take(','));
                Need('}'); if (keys.Count != 5) throw Error(); return result;
            }
            ReconstructionField ReconstructionField()
            {
                Need('{'); var result = new ReconstructionField(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key) { case "fieldId": result.fieldId = String(); break; case "choiceId": result.choiceId = String(); break; case "sourceIds": result.sourceIds = Sources(); break; default: throw Error(); }
                } while (Take(','));
                Need('}'); if (keys.Count != 3) throw Error(); return result;
            }
            HypothesisDraftReference Transfer()
            {
                Need('{'); var result = new HypothesisDraftReference(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':');
                    switch (key) { case "hypothesisId": result.hypothesisId = String(); break; case "sourceIds": result.sourceIds = Sources(); break; default: throw Error(); }
                } while (Take(','));
                Need('}'); if (keys.Count != 2) throw Error(); return result;
            }
            HypothesisRating Rating()
            {
                Need('{'); var result = new HypothesisRating(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':'); string value = String();
                    switch (key)
                    {
                        case "caseId": result.caseId = value; break;
                        case "hypothesisId": result.hypothesisId = value; break;
                        case "sourceId": result.sourceId = value; break;
                        case "relation":
                            switch (value) { case "Support": result.relation = HypothesisRelation.Support; break; case "Refute": result.relation = HypothesisRelation.Refute; break; case "Insufficient": result.relation = HypothesisRelation.Insufficient; break; default: throw Error(); }
                            break;
                        default: throw Error();
                    }
                } while (Take(','));
                Need('}'); if (keys.Count != 4) throw Error(); return result;
            }
            ReasoningPin Pin()
            {
                Need('{'); var result = new ReasoningPin(); var keys = new HashSet<string>(StringComparer.Ordinal);
                if (Take('}')) throw Error();
                do
                {
                    string key = String(); if (!keys.Add(key)) throw Error(); Need(':'); string value = String();
                    switch (key) { case "kind": result.kind = value; break; case "sourceId": result.sourceId = value; break; case "excerptId": result.excerptId = value; break; default: throw Error(); }
                } while (Take(','));
                Need('}'); if (keys.Count != 3) throw Error(); return result;
            }
        }
    }
}
