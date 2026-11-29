using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed class HypothesisDefinition
    {
        public string Id { get; }
        public string Text { get; }
        public HypothesisDefinition(string id, string text) { Id = id; Text = text; }
    }
    // A separate authored pilot; the canonical 100 cases and their solutions are untouched.
    public sealed class HypothesisCatalog
    {
        [Serializable] sealed class Document { public int version; public CaseEntry[] cases; }
        [Serializable] sealed class CaseEntry { public string caseId; public Entry[] hypotheses; }
        [Serializable] sealed class Entry { public string id, text; }
        readonly Dictionary<string, ReadOnlyCollection<HypothesisDefinition>> entries = new Dictionary<string, ReadOnlyCollection<HypothesisDefinition>>(StringComparer.Ordinal);
        static readonly ReadOnlyCollection<HypothesisDefinition> NoHypotheses = Array.AsReadOnly(Array.Empty<HypothesisDefinition>());
        public IReadOnlyList<HypothesisDefinition> Find(string caseId) => caseId != null && entries.TryGetValue(caseId, out var list) ? list : NoHypotheses;
        public string Revision(string caseId) => ComputeRevision(caseId, Find(caseId));
        public static HypothesisCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("Hypotheses/catalog-v01");
            if (!asset) throw new InvalidOperationException("Hipotez pilot kataloğu bulunamadı.");
            return Parse(asset.text);
        }
        public static HypothesisCatalog Parse(string json)
        {
            var document = JsonUtility.FromJson<Document>(json);
            if (document == null || document.version != 1 || document.cases == null || document.cases.Length != 1)
                throw new FormatException("Hipotez kataloğu yalnız onaylı pilotu içermeli.");
            var pilot = document.cases[0];
            if (pilot == null || pilot.caseId != "LN-04-A" || pilot.hypotheses == null || pilot.hypotheses.Length != 2 ||
                pilot.hypotheses.Any(h => h == null || string.IsNullOrWhiteSpace(h.text) || h.text.Length > 512) ||
                !pilot.hypotheses.Select(h => h.id).OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(new[] { "H1", "H2" }))
                throw new FormatException("İki onaylı pilot iddiası gerekli.");
            var catalog = new HypothesisCatalog();
            catalog.entries.Add(pilot.caseId, Array.AsReadOnly(pilot.hypotheses.OrderBy(h => h.id, StringComparer.Ordinal).Select(h => new HypothesisDefinition(h.id, h.text)).ToArray()));
            return catalog;
        }
        // The empty case catalog has its own deterministic revision too.
        public static string ComputeRevision(string caseId, IEnumerable<HypothesisDefinition> hypotheses)
        {
            if (string.IsNullOrEmpty(caseId)) throw new ArgumentException("Hipotez vaka kimliği gerekli.");
            using (var stream = new MemoryStream())
            {
                void Field(string value)
                {
                    var bytes = Encoding.UTF8.GetBytes(value ?? "");
                    var length = Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture) + ":");
                    stream.Write(length, 0, length.Length); stream.Write(bytes, 0, bytes.Length);
                }
                Field("M11-catalog-v1"); Field(caseId);
                foreach (var hypothesis in (hypotheses ?? Array.Empty<HypothesisDefinition>()).OrderBy(h => h.Id, StringComparer.Ordinal))
                { Field(hypothesis.Id); Field(hypothesis.Text); }
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
            }
        }
    }
}
