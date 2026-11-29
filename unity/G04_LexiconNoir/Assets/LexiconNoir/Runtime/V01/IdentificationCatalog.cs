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
    public sealed class IdentificationReference
    {
        public string Id { get; }
        public string Label { get; }
        public bool SailMark { get; }
        public int GrooveCount { get; }
        internal IdentificationReference(string id, string label, bool mark, int grooves) { Id = id; Label = label; SailMark = mark; GrooveCount = grooves; }
    }
    public sealed class IdentificationAction
    {
        public string Id { get; }
        public string Label { get; }
        internal IdentificationAction(string id, string label) { Id = id; Label = label; }
    }
    internal sealed class IdentificationFeature
    {
        internal string Id, ActionId, Axis, Value, Text;
        internal bool NewObservation;
    }
    public sealed class IdentificationDefinition
    {
        public string CaseId { get; }
        public string ObjectId { get; }
        public string RootSourceId { get; }
        public string ObjectLabel { get; }
        public string Revision { get; }
        public bool Available => References.Count == 3 && Actions.Count == 2;
        public IReadOnlyList<IdentificationReference> References { get; }
        public IReadOnlyList<IdentificationAction> Actions { get; }
        readonly IdentificationFeature[] features;
        internal IdentificationDefinition(string caseId, string objectId, string label, string revision, IdentificationReference[] references, IdentificationAction[] actions, IdentificationFeature[] features)
        { CaseId = caseId; ObjectId = objectId; RootSourceId = objectId; ObjectLabel = label; Revision = revision; References = Array.AsReadOnly(references); Actions = Array.AsReadOnly(actions); this.features = features; }
        internal IdentificationFeature ForAction(string id) => features.FirstOrDefault(f => f.ActionId == id);
        internal IdentificationFeature ForFeature(string id) => features.FirstOrDefault(f => f.Id == id);
        internal bool Matches(IdentificationReference reference, IdentificationFeature feature) =>
            feature.Axis == "sailMark" ? reference.SailMark == (feature.Value == "present") : feature.Axis == "grooves" && reference.GrooveCount.ToString(CultureInfo.InvariantCulture) == feature.Value;
    }
    public sealed class IdentificationCatalog
    {
        [Serializable] sealed class Document { public int version; public Pilot[] cases; }
        [Serializable] sealed class Pilot { public string caseId, objectId, objectLabel; public Feature[] features; public Reference[] references; }
        [Serializable] sealed class Feature { public string id, actionId, actionLabel, axis, value, text; public bool newObservation; }
        [Serializable] sealed class Reference { public string id, label; public bool sailMark; public int grooves; }
        Pilot pilot;
        readonly Dictionary<string, IdentificationDefinition> definitions = new Dictionary<string, IdentificationDefinition>(StringComparer.Ordinal);
        public static IdentificationCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("Identification/catalog-v01"); if (!asset) throw new InvalidOperationException("Nesne tanılama pilot kataloğu eksik."); return Parse(asset.text);
        }
        public static IdentificationCatalog Parse(string json)
        {
            var document = JsonUtility.FromJson<Document>(json);
            if (document == null || document.version != 1 || document.cases == null || document.cases.Length != 1) throw new FormatException("Nesne tanılama yalnız onaylı pilotu içermeli.");
            var pilot = document.cases[0];
            if (pilot == null || pilot.caseId != "LN-05-A" || pilot.objectId != "LN-05-A-E2" || string.IsNullOrWhiteSpace(pilot.objectLabel) || pilot.features == null || pilot.features.Length != 2 ||
                pilot.references == null || pilot.references.Length != 3 || pilot.features.Any(f => f == null || string.IsNullOrWhiteSpace(f.id) || string.IsNullOrWhiteSpace(f.actionId) || string.IsNullOrWhiteSpace(f.actionLabel) || string.IsNullOrWhiteSpace(f.text)) ||
                pilot.features.Select(f => f.id).Distinct(StringComparer.Ordinal).Count() != 2 || pilot.features.Select(f => f.actionId).Distinct(StringComparer.Ordinal).Count() != 2 ||
                !pilot.features.Select(f => f.axis).OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(new[] { "grooves", "sailMark" }) ||
                !pilot.references.Select(r => r?.id).OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(new[] { "ref-A", "ref-B", "ref-C" })) throw new FormatException("Nesne tanılama pilotu geçersiz.");
            if (pilot.features.Any(f => f.axis == "sailMark" ? f.value != "absent" || f.id != "sail-no-mark" || f.actionId != "inspect-sail" || f.newObservation :
                f.value != "2" || f.id != "base-two-grooves" || f.actionId != "inspect-base" || !f.newObservation)) throw new FormatException("İki açık inceleme eylemi gerekli.");
            foreach (var reference in pilot.references)
                if (string.IsNullOrWhiteSpace(reference.label) || (reference.id == "ref-A" ? !reference.sailMark || reference.grooves != 1 : reference.sailMark || reference.grooves != (reference.id == "ref-B" ? 2 : 1)))
                    throw new FormatException("Üç ayrı genel referans gerekli.");
            return new IdentificationCatalog { pilot = pilot };
        }
        public IdentificationDefinition Find(string caseId)
        {
            if (string.IsNullOrEmpty(caseId)) return null;
            if (definitions.TryGetValue(caseId, out var cached)) return cached;
            bool available = caseId == pilot.caseId;
            var features = available ? pilot.features.Select(f => new IdentificationFeature { Id = f.id, ActionId = f.actionId, Axis = f.axis, Value = f.value, Text = f.text, NewObservation = f.newObservation }).ToArray() : Array.Empty<IdentificationFeature>();
            var references = available ? pilot.references.OrderBy(r => r.id, StringComparer.Ordinal).Select(r => new IdentificationReference(r.id, r.label, r.sailMark, r.grooves)).ToArray() : Array.Empty<IdentificationReference>();
            var actions = available ? pilot.features.Select(f => new IdentificationAction(f.actionId, f.actionLabel)).ToArray() : Array.Empty<IdentificationAction>();
            var result = new IdentificationDefinition(caseId, available ? pilot.objectId : "", available ? pilot.objectLabel : "", ComputeRevision(caseId), references, actions, features);
            definitions.Add(caseId, result); return result;
        }
        public string Revision(string caseId) => Find(caseId).Revision;
        public string ComputeRevision(string caseId)
        {
            if(string.IsNullOrEmpty(caseId))throw new ArgumentException("Tanılama vaka kimliği gerekli.");
            using (var stream = new MemoryStream())
            {
                void Field(string value) { var bytes = Encoding.UTF8.GetBytes(value ?? ""); var length = Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture) + ":"); stream.Write(length, 0, length.Length); stream.Write(bytes, 0, bytes.Length); }
                Field("M12-catalog-v1"); Field(caseId);
                if (caseId == pilot.caseId)
                {
                    Field(pilot.objectId); Field(pilot.objectLabel);
                    foreach (var feature in pilot.features.OrderBy(f => f.id, StringComparer.Ordinal))
                    { Field(feature.id); Field(feature.actionId); Field(feature.actionLabel); Field(feature.axis); Field(feature.value); Field(feature.text); Field(feature.newObservation ? "1" : "0"); }
                    foreach (var reference in pilot.references.OrderBy(r => r.id, StringComparer.Ordinal))
                    { Field(reference.id); Field(reference.label); Field(reference.sailMark ? "1" : "0"); Field(reference.grooves.ToString(CultureInfo.InvariantCulture)); }
                }
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
            }
        }
    }
}
