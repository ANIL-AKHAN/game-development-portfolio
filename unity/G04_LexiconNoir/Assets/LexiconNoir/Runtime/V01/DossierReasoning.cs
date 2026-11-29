using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LexiconNoir.V01
{
    // Resolved values are read-only and always come from the current collected source.
    public sealed class ReasoningSource
    {
        public string CaseId { get; }
        public string SourceId { get; }
        public string Title { get; }
        public string Observation { get; }
        public Sprite Art { get; }
        internal ReasoningSource(string caseId, Evidence evidence, Sprite art)
        { CaseId = caseId; SourceId = evidence.id; Title = evidence.title; Observation = evidence.observation; Art = art; }
    }

    public sealed partial class DossierShell
    {
        ReasoningSave reasoning;
        bool reasoningCommitBusy;
        string pendingReasoningSource;
        int pendingReasoningSlot = -1;
        public ReasoningSave ReasoningState => ReasoningRules.Clone(reasoning);
        public int ReasoningPinCount => reasoning?.pins?.Length ?? 0;
        public string ReasoningContentRevision => Case == null ? null : ComputeReasoningRevision(Case);
        public bool ReasoningReplacementPending => !string.IsNullOrEmpty(pendingReasoningSource) || pendingReasoningSlot >= 0;

        void InitializeReasoning() { InitializeHypotheses(); InitializeReconstruction(); InitializeIdentification(); InitializeLinkedRooms(); reasoning = EmptyReasoning(Case); }
        ReasoningSave EmptyReasoning(CaseDefinition definition) => LinkedRoomRules.Empty(definition.id, ComputeReasoningRevision(definition), hypothesisCatalog.Revision(definition.id), reconstructionCatalog.Revision(definition), identificationCatalog.Find(definition.id),linkedRoomCatalog.Find(definition.id));
        string EmptyReasoningJson(CaseDefinition definition) => ReasoningRules.Serialize(EmptyReasoning(definition));
        void ResetReasoningForCase() { CloseReasoningOverlays(); ResetHypothesesView(); ResetReconstructionView(); ResetIdentificationView(); reasoning = EmptyReasoning(Case); }
        string SerializeReasoning()
        {
            ValidateReasoning(reasoning);
            return ReasoningRules.Serialize(reasoning);
        }
        ReasoningSave ReadReasoning(string json, CaseDefinition definition, string[] collected) =>
            LinkedRoomRules.Restore(json, definition.id, ComputeReasoningRevision(definition), hypothesisCatalog.Revision(definition.id),
                VisibleReasoningIds(definition, collected), hypothesisCatalog.Find(definition.id).Select(h => h.Id), reconstructionCatalog.Find(definition), identificationCatalog.Find(definition.id),linkedRoomCatalog.Find(definition.id));
        void ValidateReasoning(ReasoningSave candidate) => LinkedRoomRules.Validate(candidate, Case.id, ReasoningContentRevision,
            hypothesisCatalog.Revision(Case.id), VisibleReasoningIds(Case, found), hypothesisCatalog.Find(Case.id).Select(h => h.Id), ReconstructionDefinition, IdentificationDefinition,LinkedRoomDefinition);
        static string[] VisibleReasoningIds(CaseDefinition definition, System.Collections.Generic.IEnumerable<string> collected) =>
            definition.evidence.Where(e => collected.Contains(e.id, StringComparer.Ordinal)).Select(e => e.id).ToArray();

        string ComputeReasoningRevision(CaseDefinition definition)
        {
            if (!evidenceArtByCase.TryGetValue(definition.id, out var items)) throw new InvalidOperationException("Sabit kaynak görsel bağlamı yok.");
            using (var stream = new MemoryStream())
            {
                void Field(string value)
                {
                    var bytes = Encoding.UTF8.GetBytes(value ?? "");
                    var length = Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture) + ":");
                    stream.Write(length, 0, length.Length); stream.Write(bytes, 0, bytes.Length);
                }
                Field("M09-source-v1"); Field(definition.id);
                foreach (var evidence in definition.evidence.OrderBy(e => e.id, StringComparer.Ordinal))
                {
                    var art = items.Single(i => i.id == evidence.id);
                    Field(evidence.id); Field(evidence.title); Field(evidence.observation);
                    foreach (int value in new[] { art.page, art.x, art.y, art.w, art.h }) Field(value.ToString(CultureInfo.InvariantCulture));
                }
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
            }
        }
        public bool TryResolveReasoningSource(string caseId, ReasoningPin pin, out ReasoningSource source)
        {
            source = null;
            if (loadBlocked || Case == null || caseId != Case.id || reasoning == null || reasoning.version != ReasoningRules.CurrentVersion || reasoning.caseId != Case.id ||
                reasoning.contentRevision != ReasoningContentRevision || hypothesisCatalog == null || reasoning.catalogRevision != hypothesisCatalog.Revision(Case.id) ||
                reasoning.reconstruction == null || reconstructionCatalog == null || reasoning.reconstruction.catalogRevision != reconstructionCatalog.Revision(Case) ||
                reasoning.identification == null || identificationCatalog == null || reasoning.identification.caseId != Case.id || reasoning.identification.catalogRevision != identificationCatalog.Revision(Case.id) ||
                reasoning.identification.objectId != identificationCatalog.Find(Case.id).ObjectId ||
                reasoning.linkedRooms==null||linkedRoomCatalog==null||reasoning.linkedRooms.caseId!=Case.id||reasoning.linkedRooms.catalogRevision!=linkedRoomCatalog.Revision(Case.id)||
                pin == null || pin.kind != "evidence" || pin.excerptId != "observation" || !found.Contains(pin.sourceId)) return false;
            int index = Array.FindIndex(Case.evidence, e => string.Equals(e.id, pin.sourceId, StringComparison.Ordinal));
            if (index < 0) return false;
            source = new ReasoningSource(Case.id, Case.evidence[index], GetEvidenceArt(index)); return true;
        }
        public bool TryGetReasoningSource(int slot, out ReasoningSource source)
        {
            source = null;
            return slot >= 0 && slot < ReasoningPinCount && TryResolveReasoningSource(Case?.id, reasoning.pins[slot], out source);
        }
        bool TryResolveReasoningEvidence(string id, out ReasoningSource source) =>
            TryResolveReasoningSource(Case?.id, new ReasoningPin { sourceId = id }, out source);

        public ReasoningCommandResult RequestReasoningPin(string sourceId)
        {
            if (reasoningCommitBusy || FrontEndOpen || !TryResolveReasoningEvidence(sourceId, out _)) return ReasoningCommandResult.Rejected;
            int existing = Array.FindIndex(reasoning.pins, p => p.sourceId == sourceId);
            if (existing >= 0) { OpenReasoning(); ShowReasoningDetail(existing); return ReasoningCommandResult.AlreadyPinned; }
            if (ReasoningPinCount == ReasoningRules.MaxPins)
            {
                OpenReasoning(); pendingReasoningSource = sourceId; pendingReasoningSlot = -1; RenderReasoningChoice(); return ReasoningCommandResult.ChooseSlot;
            }
            var result = CommitReasoning(ReasoningRules.Add(reasoning, sourceId), ReasoningCommandResult.Added);
            if (result == ReasoningCommandResult.Added) OpenReasoning();
            return result;
        }
        public ReasoningCommandResult ReplaceReasoningPin(int slot, string sourceId)
        {
            if (reasoningCommitBusy || FrontEndOpen || slot < 0 || slot >= ReasoningPinCount || !TryResolveReasoningEvidence(sourceId, out _) ||
                reasoning.pins.Any(p => p.sourceId == sourceId)) return ReasoningCommandResult.Rejected;
            return CommitReasoning(ReasoningRules.Replace(reasoning, slot, sourceId), ReasoningCommandResult.Replaced);
        }
        public ReasoningCommandResult RemoveReasoningPin(int slot)
        {
            if (reasoningCommitBusy || FrontEndOpen || !TryGetReasoningSource(slot, out _)) return ReasoningCommandResult.Rejected;
            return CommitReasoning(ReasoningRules.Remove(reasoning, slot), ReasoningCommandResult.Removed);
        }
        ReasoningCommandResult CommitReasoning(ReasoningSave candidate, ReasoningCommandResult success)
        {
            if (loadBlocked || reasoningCommitBusy) return ReasoningCommandResult.Rejected;
            ValidateReasoning(candidate);
            reasoningCommitBusy = true;
            try
            {
                // Save writes a candidate without ever exposing it as the live state.
                if (!SaveWithReasoning(candidate)) { if (toast) toast.transform.SetAsLastSibling(); return ReasoningCommandResult.SaveFailed; }
                reasoning = ReasoningRules.Clone(candidate); CancelReasoningChoice(); CloseReasoningDetail(); RenderReasoning(); RefreshReasoningEntrances(); RefreshHypotheses(); RefreshReconstruction();
                Notify(success == ReasoningCommandResult.Removed ? "Sabit kaynak kaldırıldı." : "Kaynak sabitlendi.");
                if (toast) toast.transform.SetAsLastSibling(); return success;
            }
            finally { reasoningCommitBusy = false; }
        }
        public bool ReturnToReasoningSource(int slot)
        {
            if (!TryGetReasoningSource(slot, out var source) || FrontEndOpen) return false;
            return ReturnToReasoningSource(source.CaseId, source.SourceId);
        }
        public bool ReturnToReasoningSource(string caseId, string sourceId)
        {
            if (FrontEndOpen || !TryResolveReasoningSource(caseId, new ReasoningPin { sourceId = sourceId }, out var source)) return false;
            var current = Case.evidence.Where(e => found.Contains(e.id)).ToArray();
            int page = Array.FindIndex(current, e => e.id == source.SourceId); if (page < 0) return false;
            CloseReasoningOverlays(); CloseModal(); BookOpen = true; BookSection = DossierBookSection.Evidence; BookPageIndex = page;
            Navigate(DossierPage.File); return true;
        }
        public void CancelReasoningChoice()
        {
            pendingReasoningSource = null; pendingReasoningSlot = -1;
            if (reasoningChoiceRoot) reasoningChoiceRoot.gameObject.SetActive(false);
        }
        void OnApplicationPause(bool paused) { if (paused) CloseReasoningOverlays(); }
        void OnApplicationFocus(bool focused) { if (!focused) CloseReasoningOverlays(); }
        void OnDisable() { CloseReasoningOverlays(); }
    }
}
