using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed class ReconstructionChoice
    {
        public string Id { get; }
        public string Label { get; }
        public bool Insufficient { get; }
        internal ReconstructionChoice(string id, string label, bool insufficient) { Id = id; Label = label; Insufficient = insufficient; }
    }
    public sealed class ReconstructionFieldDefinition
    {
        public string Id { get; }
        public string Label { get; }
        public IReadOnlyList<ReconstructionChoice> Choices { get; }
        internal ReconstructionFieldDefinition(string id, string label, ReconstructionChoice[] choices) { Id = id; Label = label; Choices = Array.AsReadOnly(choices); }
    }
    public sealed class ReconstructionDefinition
    {
        public string CaseId { get; }
        public string Revision { get; }
        public bool Available => Fields.Count == 4;
        public IReadOnlyList<ReconstructionFieldDefinition> Fields { get; }
        public IReadOnlyList<string> AllowedSourceIds { get; }
        internal ReconstructionDefinition(string caseId, string revision, ReconstructionFieldDefinition[] fields, string[] sources)
        { CaseId = caseId; Revision = revision; Fields = Array.AsReadOnly(fields); AllowedSourceIds = Array.AsReadOnly(sources); }
        public ReconstructionChoice Choice(string fieldId, string choiceId) => Fields.FirstOrDefault(f => f.Id == fieldId)?.Choices.FirstOrDefault(c => c.Id == choiceId);
    }
    public sealed class ReconstructionCatalog
    {
        [Serializable] sealed class Document { public int version; public Pilot[] cases; }
        [Serializable] sealed class Pilot { public string caseId, closedExplanation; public string[] allowedSourceIds, acceptedActionChoiceIds; public Field[] fields; }
        [Serializable] sealed class Field { public string id, label, choicesFrom; public Choice[] choices; }
        [Serializable] sealed class Choice { public string id, label; public bool insufficient; }
        Pilot pilot;
        readonly Dictionary<string, ReconstructionDefinition> definitions = new Dictionary<string, ReconstructionDefinition>(StringComparer.Ordinal);
        public static ReconstructionCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("Reconstruction/catalog-v01"); if (!asset) throw new InvalidOperationException("Olay taslağı pilot kataloğu eksik."); return Parse(asset.text);
        }
        public static ReconstructionCatalog Parse(string json)
        {
            var document = JsonUtility.FromJson<Document>(json);
            if (document == null || document.version != 1 || document.cases == null || document.cases.Length != 1) throw new FormatException("Olay taslağı yalnız onaylı pilotu içermeli.");
            var pilot = document.cases[0];
            if (pilot == null || pilot.caseId != "LN-04-A" || pilot.fields == null || pilot.fields.Length != 4 ||
                !pilot.fields.Select(f => f?.id).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(new[] { "action", "motive", "person", "tool" }) ||
                pilot.allowedSourceIds == null || !pilot.allowedSourceIds.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(new[] { "LN-04-A-E2", "LN-04-A-E3" }) ||
                string.IsNullOrWhiteSpace(pilot.closedExplanation) || pilot.acceptedActionChoiceIds == null || pilot.acceptedActionChoiceIds.Length == 0)
                throw new FormatException("Olay taslağı pilot içeriği geçersiz.");
            foreach (var field in pilot.fields)
            {
                if (string.IsNullOrWhiteSpace(field.label) || field.choices == null || field.choices.Any(c => c == null || string.IsNullOrWhiteSpace(c.id) || c.id.Length > 96 || string.IsNullOrWhiteSpace(c.label)) ||
                    field.choices.Select(c => c.id).Distinct(StringComparer.Ordinal).Count() != field.choices.Length ||
                    (field.id == "person" ? field.choicesFrom != "suspects" : !string.IsNullOrEmpty(field.choicesFrom))) throw new FormatException("Olay taslağı seçenekleri geçersiz.");
            }
            if (pilot.acceptedActionChoiceIds.Any(id => !pilot.fields.Single(f => f.id == "action").choices.Any(c => c.id == id))) throw new FormatException("Kapalı vaka açıklaması geçersiz.");
            return new ReconstructionCatalog { pilot = pilot };
        }
        public ReconstructionDefinition Find(CaseDefinition definition)
        {
            if (definition == null) return null;
            if (definitions.TryGetValue(definition.id, out var cached)) return cached;
            bool available = definition.id == pilot.caseId;
            var fields = available ? ReconstructionRules.FieldIds.Select(id => {
                var field = pilot.fields.Single(f => f.id == id);
                var choices = field.choices.Select(c => new ReconstructionChoice(c.id, c.label, c.insufficient));
                if (field.choicesFrom == "suspects") choices = definition.suspects.Select(s => new ReconstructionChoice(s.id, s.name, false)).Concat(choices);
                return new ReconstructionFieldDefinition(id, field.label, choices.ToArray());
            }).ToArray() : Array.Empty<ReconstructionFieldDefinition>();
            var sources = available ? (string[])pilot.allowedSourceIds.Clone() : Array.Empty<string>();
            var revision = ComputeRevision(definition.id, fields, sources, available ? pilot.closedExplanation : "", available ? pilot.acceptedActionChoiceIds : Array.Empty<string>());
            var result = new ReconstructionDefinition(definition.id, revision, fields, sources); definitions.Add(definition.id, result); return result;
        }
        public string Revision(CaseDefinition definition) => Find(definition).Revision;
        internal string ClosedExplanation(string caseId) => caseId == pilot.caseId ? pilot.closedExplanation : null;
        internal bool AcceptedClosedAction(string caseId, string choiceId) => caseId == pilot.caseId && pilot.acceptedActionChoiceIds.Contains(choiceId, StringComparer.Ordinal);
        public static string ComputeRevision(string caseId, IEnumerable<ReconstructionFieldDefinition> fields, IEnumerable<string> sourceIds, string closedExplanation, IEnumerable<string> acceptedActionChoiceIds)
        {
            using (var stream = new MemoryStream())
            {
                void Field(string value) { var bytes = Encoding.UTF8.GetBytes(value ?? ""); var length = Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture) + ":"); stream.Write(length, 0, length.Length); stream.Write(bytes, 0, bytes.Length); }
                Field("M10-catalog-v1"); Field(caseId);
                foreach (var field in fields.OrderBy(f => f.Id, StringComparer.Ordinal))
                {
                    Field(field.Id); Field(field.Label);
                    foreach (var choice in field.Choices.OrderBy(c => c.Id, StringComparer.Ordinal)) { Field(choice.Id); Field(choice.Label); Field(choice.Insufficient ? "1" : "0"); }
                }
                foreach (var source in sourceIds.OrderBy(s => s, StringComparer.Ordinal)) Field(source);
                Field(closedExplanation);
                foreach (var choice in acceptedActionChoiceIds.OrderBy(s => s, StringComparer.Ordinal)) Field(choice);
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
            }
        }
    }
}
