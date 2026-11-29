using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool ReconstructionOpen => reconstructionRoot && reconstructionRoot.gameObject.activeSelf;
        public bool ReconstructionEditorOpen => reconstructionEditorRoot && reconstructionEditorRoot.gameObject.activeSelf;
        public RectTransform ReconstructionRoot => reconstructionRoot;
        public string ReconstructionVisibleText => ReconstructionOpen ? VisibleReadingText(reconstructionRoot) : "";
        RectTransform reconstructionRoot, reconstructionContent, reconstructionTray, reconstructionBook, reconstructionEditorRoot, reconstructionEditorPanel, reconstructionEditorContent;
        UnityEngine.UI.Text reconstructionHeading, reconstructionSubtitle, reconstructionLock, reconstructionTransferLabel, reconstructionObservation, reconstructionEditorHeading;
        UnityEngine.UI.Button reconstructionClose, reconstructionSave, reconstructionClosed, reconstructionTransferButton, reconstructionEditorConfirm, reconstructionEditorCancel;
        UnityEngine.UI.Image reconstructionPaper;
        readonly List<ReconstructionCardView> reconstructionCards = new List<ReconstructionCardView>();
        readonly List<UnityEngine.UI.Button> reconstructionSources = new List<UnityEngine.UI.Button>();
        readonly HashSet<string> pendingReconstructionSources = new HashSet<string>(StringComparer.Ordinal);
        string pendingReconstructionField, pendingReconstructionChoice, pendingReconstructionHypothesis;
        bool reconstructionNarrow, reconstructionLargeText, reconstructionTransferMode;
        int reconstructionUiGeneration, reconstructionEditGeneration;
        sealed class ReconstructionCardView
        {
            public RectTransform root;
            public UnityEngine.UI.Text label, value, summary;
            public UnityEngine.UI.Button edit, clear;
            public List<UnityEngine.UI.Button> sources = new List<UnityEngine.UI.Button>();
        }
        void AppendReconstructionEntrance(Transform parent, string location)
        {
            if (!ReconstructionAvailable || loadBlocked) return;
            var b = ReadingAction(parent, "Olayı kaynaklarla kur · Oyuncu taslağı", OpenReconstruction);
            b.name = "M10OpenReconstruction" + location; b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
        }
        void InitializeReconstructionUI()
        {
            if (reconstructionRoot) return;
            reconstructionRoot = Rect(shell, "M10Reconstruction"); Stretch(reconstructionRoot); reconstructionRoot.offsetMin = new Vector2(0, 70); reconstructionRoot.offsetMax = new Vector2(0, -76);
            Panel(reconstructionRoot, new Color32(10, 33, 43, 255));
            reconstructionHeading = Text(reconstructionRoot, "M10Heading", "Olayı kaynaklarla kur", 23); reconstructionHeading.alignment = TextAnchor.MiddleLeft; reconstructionHeading.fontStyle = FontStyle.Bold;
            reconstructionSubtitle = Text(reconstructionRoot, "M10Subtitle", "Oyuncu taslağı · Eksikleri gözden geçir", 15); reconstructionSubtitle.alignment = TextAnchor.MiddleLeft;
            reconstructionClose = ReasoningButton(reconstructionRoot, "M10CloseReconstruction", "Kapat", CloseReconstruction);
            reconstructionTransferButton = ReasoningButton(reconstructionRoot, "M10OpenHypothesisTransfer", "Hipotezden taslak al", OpenReconstructionTransfer, false, false);
            reconstructionSave = ReasoningButton(reconstructionRoot, "M10SaveDraft", "Taslağı kaydet", () => SaveReconstructionDraft(), true);
            reconstructionClosed = ReasoningButton(reconstructionRoot, "M10ClosedComparison", "Vaka açıklaması", ShowClosedReconstruction);
            reconstructionLock = Text(reconstructionRoot, "M10ExplanationGate", "", 14); reconstructionLock.alignment = TextAnchor.MiddleLeft;
            reconstructionContent = ReadingScroll(reconstructionRoot, "M10BodyScroll", out var viewport);
            var body = (RectTransform)viewport.parent; body.offsetMin = new Vector2(12, 106); body.offsetMax = new Vector2(-12, -136);
            reconstructionTray = Rect(reconstructionContent, "M10SourceTray"); Panel(reconstructionTray, new Color32(20, 51, 64, 255)); reconstructionTray.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            reconstructionTransferLabel = Text(reconstructionTray, "M10PlayerTransfer", "", 14, RoomApplication.Accent); reconstructionTransferLabel.alignment = TextAnchor.UpperLeft;
            reconstructionObservation = Text(reconstructionTray, "M10FullObservation", "", 17); reconstructionObservation.alignment = TextAnchor.UpperLeft;
            reconstructionBook = Rect(reconstructionContent, "M10FourFields"); reconstructionBook.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            reconstructionPaper = reconstructionBook.gameObject.AddComponent<UnityEngine.UI.Image>(); reconstructionPaper.raycastTarget = false;
            reconstructionEditorRoot = Rect(shell, "M10Editor"); Stretch(reconstructionEditorRoot); var dim = reconstructionEditorRoot.gameObject.AddComponent<UnityEngine.UI.Image>(); dim.color = new Color(0, .025f, .04f, .84f);
            reconstructionEditorPanel = Rect(reconstructionEditorRoot, "M10EditorPanel"); Panel(reconstructionEditorPanel, Paper);
            reconstructionEditorHeading = Text(reconstructionEditorPanel, "Heading", "", 22, PageInk); reconstructionEditorHeading.alignment = TextAnchor.MiddleLeft; reconstructionEditorHeading.fontStyle = FontStyle.Bold;
            reconstructionEditorContent = ReadingScroll(reconstructionEditorPanel, "M10EditorScroll", out var editorViewport);
            var editorBody = (RectTransform)editorViewport.parent; editorBody.offsetMin = new Vector2(16, 132); editorBody.offsetMax = new Vector2(-16, -76);
            reconstructionEditorConfirm = ReasoningButton(reconstructionEditorPanel, "M10ConfirmEdit", "Alanı kaydet", ConfirmReconstructionEdit, true);
            reconstructionEditorCancel = ReasoningButton(reconstructionEditorPanel, "M10CancelEdit", "İptal", CloseReconstructionEditor);
            reconstructionRoot.gameObject.SetActive(false); reconstructionEditorRoot.gameObject.SetActive(false);
        }
        public void OpenReconstruction()
        {
            if (!ReconstructionReady) return;
            ValidateReasoning(reasoning); InitializeReconstructionUI(); CloseModal(); CloseMechanicUI(); CloseNotebook(); CloseGameMenu();
            if (!TryResolveReconstructionSource(SelectedReconstructionSourceId, out _))
                SelectedReconstructionSourceId = reasoning.pins.Select(p => p.sourceId).Concat(ReconstructionDefinition.AllowedSourceIds).FirstOrDefault(id => TryResolveReconstructionSource(id, out _));
            reconstructionNarrow = shell.rect.width < 700; reconstructionLargeText = Preferences != null && Preferences.largeReadingText;
            reconstructionRoot.gameObject.SetActive(true); reconstructionRoot.SetAsLastSibling(); RenderReconstruction(); LayoutReconstructionUI(); reconstructionContent.anchoredPosition = Vector2.zero;
        }
        public void CloseReconstruction()
        {
            reconstructionUiGeneration++; CloseReconstructionEditor(); if (reconstructionRoot) reconstructionRoot.gameObject.SetActive(false);
        }
        public void CloseReconstructionEditor()
        {
            reconstructionEditGeneration++; pendingReconstructionSources.Clear(); pendingReconstructionField = pendingReconstructionChoice = pendingReconstructionHypothesis = null;
            reconstructionTransferMode = false; if (reconstructionEditorRoot) reconstructionEditorRoot.gameObject.SetActive(false);
        }
        void RefreshReconstruction() { if (ReconstructionOpen) { RenderReconstruction(); LayoutReconstructionUI(); } }
        void RenderReconstruction()
        {
            if (!reconstructionRoot || !ReconstructionAvailable) return;
            int generation = ++reconstructionUiGeneration; string caseId = Case.id;
            Clear(reconstructionBook); reconstructionCards.Clear();
            foreach (var button in reconstructionSources) { button.gameObject.SetActive(false); Destroy(button.gameObject); } reconstructionSources.Clear();
            var transfer = reasoning.reconstruction.transfer;
            reconstructionTransferLabel.text = transfer == null ? "BULUNMUŞ KAYNAKLAR · Oyuncu taslağı" : "HİPOTEZDEN OYUNCU TASLAĞI · " + transfer.hypothesisId + " · " + string.Join(", ", transfer.sourceIds);
            foreach (var sourceId in ReconstructionDefinition.AllowedSourceIds)
            {
                if (!TryResolveReconstructionSource(sourceId, out var source)) continue;
                string captured = sourceId;
                var b = ReasoningButton(reconstructionTray, "M10SelectSource-" + sourceId, source.Title + "\n" + sourceId, () => {
                    if (generation == reconstructionUiGeneration && Case.id == caseId) SelectReconstructionSource(captured);
                }, SelectedReconstructionSourceId == sourceId);
                var label = b.GetComponentInChildren<UnityEngine.UI.Text>(); label.fontSize = 14; label.alignment=TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin=new Vector2(56,4);label.rectTransform.offsetMax=new Vector2(-8,-4);
                var photo=Rect(b.transform,"ExistingSourceArt");ReasoningPlace(photo,6,4,44,44);var image=photo.gameObject.AddComponent<UnityEngine.UI.Image>();image.sprite=source.Art;image.preserveAspect=true;image.raycastTarget=false;
                reconstructionSources.Add(b);
            }
            reconstructionObservation.fontSize = ReadingSize(17);
            reconstructionObservation.text = TryResolveReconstructionSource(SelectedReconstructionSourceId, out var selected) ? selected.Observation : "İlgili bir kaynak bulunduğunda tam gözlemini burada okuyabilirsin.";
            foreach (var definition in ReconstructionDefinition.Fields)
            {
                string fieldId = definition.Id;
                bool Current() => generation == reconstructionUiGeneration && Case.id == caseId && ReconstructionOpen;
                var field = GetReconstructionField(fieldId); var choice = field == null ? null : ReconstructionDefinition.Choice(fieldId, field.choiceId);
                var view = new ReconstructionCardView(); reconstructionCards.Add(view); view.root = Rect(reconstructionBook, "M10Field-" + fieldId);
                view.label = Text(view.root, "FieldLabel", definition.Label + " · " + (choice == null ? "Seçilmedi" : choice.Insufficient ? "Yetersiz kaynak" : "Oyuncu taslağı"), 15, PageMuted); view.label.alignment = TextAnchor.UpperLeft;
                view.value = Text(view.root, "PlayerChoice", choice?.Label ?? definition.Label + " seçilmedi", ReadingSize(19), PageInk); view.value.alignment = TextAnchor.UpperLeft; view.value.fontStyle = FontStyle.Bold;
                view.summary = Text(view.root, "SourceSummary", field == null || field.sourceIds.Length == 0 ? "Kaynak bağlı değil." : "Bağlı kaynaklar · Kaynağa dön", 14, PageMuted); view.summary.alignment = TextAnchor.UpperLeft;
                view.edit = ReasoningButton(view.root, "M10Edit-" + fieldId, "Düzenle", () => { if (Current()) OpenReconstructionFieldEditor(fieldId); }, false, true);
                view.clear = ReasoningButton(view.root, "M10Clear-" + fieldId, "Temizle", () => { if (Current()) ClearReconstructionField(fieldId); }, false, true); view.clear.interactable = field != null;
                foreach (var sourceId in field?.sourceIds ?? Array.Empty<string>())
                {
                    if (!TryResolveReconstructionSource(sourceId, out var source)) continue;
                    string captured = sourceId;
                    var b = ReasoningButton(view.root, "M10FieldSourceReturn-" + fieldId + "-" + sourceId, source.Title + " · " + sourceId, () => { if (Current()) ReturnToReasoningSource(caseId, captured); }, false, true);
                    b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize = 14; view.sources.Add(b);
                }
            }
            bool closed = TryGetClosedReconstruction(Case.id, out _); reconstructionClosed.interactable = closed;
            reconstructionLock.text = closed ? "Bu vaka kapandı; açıklamasını karşılaştırabilirsin." : "Doğru açıklama vaka kapanınca açılır.\nİlk yanlışta ikinci hakkın sürerken gizli kalır.";
        }
        public void OpenReconstructionFieldEditor(string fieldId)
        {
            if (!ReconstructionOpen || !ReconstructionReady || ReconstructionDefinition.Fields.All(f => f.Id != fieldId)) return;
            CloseReconstructionEditor(); pendingReconstructionField = fieldId;
            var field = GetReconstructionField(fieldId); pendingReconstructionChoice = field?.choiceId;
            foreach (var source in field?.sourceIds ?? Array.Empty<string>()) pendingReconstructionSources.Add(source);
            reconstructionEditorRoot.gameObject.SetActive(true); reconstructionEditorRoot.SetAsLastSibling(); RenderReconstructionEditor(); LayoutReconstructionUI();
        }
        public void OpenReconstructionTransfer()
        {
            if (!ReconstructionOpen || !ReconstructionReady) return;
            CloseReconstructionEditor(); reconstructionTransferMode = true;
            reconstructionEditorRoot.gameObject.SetActive(true); reconstructionEditorRoot.SetAsLastSibling(); RenderReconstructionEditor(); LayoutReconstructionUI();
        }
        void RenderReconstructionEditor()
        {
            if (!ReconstructionEditorOpen) return;
            int generation = ++reconstructionEditGeneration; string caseId = Case.id;
            bool Current() => generation == reconstructionEditGeneration && ReconstructionEditorOpen && Case.id == caseId;
            Clear(reconstructionEditorContent);
            reconstructionEditorHeading.text = reconstructionTransferMode ? "Hipotezden oyuncu taslağı" : ReconstructionDefinition.Fields.Single(f => f.Id == pendingReconstructionField).Label + " · Düzenle";
            ReadingText(reconstructionEditorContent, "Seçimler ve dayanaklar oyuncu taslağıdır; doğruluk onayı veya yeni delil oluşturmaz.");
            if (reconstructionTransferMode)
            {
                foreach (var hypothesis in HypothesisDefinitions)
                {
                    string id = hypothesis.Id;
                    var b = ReadingAction(reconstructionEditorContent, (pendingReconstructionHypothesis == id ? "✓ " : "○ ") + id + " · " + hypothesis.Text, () => {
                        if (!Current()) return; pendingReconstructionHypothesis = id; pendingReconstructionSources.Clear(); RenderReconstructionEditor();
                    }); b.name = "M10TransferHypothesis-" + id; b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 52;
                }
                ReadingText(reconstructionEditorContent, "Aktarım alanları otomatik doldurmaz. İddia ve kaynaklar nötr taslak referanslarıdır; destek kanıtı olarak yorumlanmaz.");
            }
            else
            {
                foreach (var choice in ReconstructionDefinition.Fields.Single(f => f.Id == pendingReconstructionField).Choices)
                {
                    string id = choice.Id;
                    var b = ReadingAction(reconstructionEditorContent, (pendingReconstructionChoice == id ? "✓ " : "○ ") + choice.Label, () => {
                        if (!Current()) return; pendingReconstructionChoice = id; RenderReconstructionEditor();
                    }); b.name = "M10Choice-" + pendingReconstructionField + "-" + id; b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 52;
                }
            }
            ReadingText(reconstructionEditorContent, "Bulunmuş kaynaklar", true); bool any = false;
            foreach (var sourceId in ReconstructionDefinition.AllowedSourceIds)
            {
                if (!TryResolveReconstructionSource(sourceId, out var source) || reconstructionTransferMode && (string.IsNullOrEmpty(pendingReconstructionHypothesis) || !reasoning.ratings.Any(r => r.hypothesisId == pendingReconstructionHypothesis && r.sourceId == sourceId))) continue;
                any = true; string captured = sourceId;
                ReadingText(reconstructionEditorContent, source.Title + " · " + sourceId, true); ReadingText(reconstructionEditorContent, source.Observation);
                if(reconstructionTransferMode){var relation=reasoning.ratings.Single(r=>r.hypothesisId==pendingReconstructionHypothesis&&r.sourceId==sourceId).relation;ReadingText(reconstructionEditorContent,"Hipotezdeki yorumun: "+(relation==HypothesisRelation.Support?"Destekler":relation==HypothesisRelation.Refute?"Çürütür":"Yetersiz"));}
                var toggle = ReadingAction(reconstructionEditorContent, pendingReconstructionSources.Contains(sourceId) ? "✓ Kaynak referansı seçildi" : "+ Kaynak referansı seç", () => {
                    if (!Current()) return; if (!pendingReconstructionSources.Add(captured)) pendingReconstructionSources.Remove(captured); RenderReconstructionEditor();
                }); toggle.name = "M10ToggleSource-" + sourceId; toggle.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
                var back = ReadingAction(reconstructionEditorContent, "Kaynağa dön", () => { if (Current()) ReturnToReasoningSource(caseId, captured); }); back.name = "M10EditorSourceReturn-" + sourceId; back.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
            }
            if (!any) ReadingText(reconstructionEditorContent, reconstructionTransferMode ? "Seçili iddia için aktarılabilir bir kaynak yorumu yok. Hipotez defterindeki yorumlarını gözden geçirebilirsin." : "İlgili kaynaklar henüz bulunmadı. Seçimi kaynak bağlamadan taslak olarak bırakabilirsin.");
            reconstructionEditorConfirm.interactable = reconstructionTransferMode ? !string.IsNullOrEmpty(pendingReconstructionHypothesis) && pendingReconstructionSources.Count > 0 : !string.IsNullOrEmpty(pendingReconstructionChoice);
            reconstructionEditorConfirm.GetComponentInChildren<UnityEngine.UI.Text>().text = reconstructionTransferMode ? "Taslağı aktar" : "Alanı kaydet";
        }
        void ConfirmReconstructionEdit()
        {
            if (!ReconstructionEditorOpen) return;
            var result = reconstructionTransferMode ? TransferHypothesisToReconstruction(pendingReconstructionHypothesis, pendingReconstructionSources.OrderBy(s => s, StringComparer.Ordinal).ToArray()) :
                SetReconstructionField(pendingReconstructionField, pendingReconstructionChoice, pendingReconstructionSources.OrderBy(s => s, StringComparer.Ordinal).ToArray());
            if (result == ReconstructionCommandResult.Unchanged) CloseReconstructionEditor();
        }
        public void ShowClosedReconstruction()
        {
            if (!TryGetClosedReconstruction(Case.id, out var comparison)) return;
            Dialog("Kapalı vaka · Taslak karşılaştırması"); dialogHeight = 680;
            Paragraph(modalBody, comparison.Explanation); Paragraph(modalBody, "Vaka sonucundaki kişi: " + comparison.CorrectPersonLabel, true);
            Paragraph(modalBody,"Kaynak bağları oyuncu seçimin; bu karşılaştırma kaynakların yeterliliğini doğrulamaz.");
            foreach (var field in comparison.Fields)
            {
                string label = ReconstructionDefinition.Fields.Single(f => f.Id == field.FieldId).Label;
                Paragraph(modalBody, label + " · Oyuncu taslağı", true); Paragraph(modalBody, field.PlayerLabel);
                string status = field.Status == ReconstructionComparisonStatus.NotAssessed ? "Bu kaynaklarla değerlendirilmiyor." : field.Status == ReconstructionComparisonStatus.Missing ? "Seçilmemiş alan." :
                    field.Status == ReconstructionComparisonStatus.SourceMissing ? "Gerekli kaynak bağı eksik." : field.Status == ReconstructionComparisonStatus.Insufficient ? "Yetersiz kaynak olarak bırakıldı." :
                    field.Status == ReconstructionComparisonStatus.Aligned ? "Kapalı vaka açıklamasıyla uyumlu anlatım." : "Kapalı vaka açıklamasından farklı anlatım.";
                Paragraph(modalBody, status + "\n" + field.ReferenceLabel);
            }
            Action("Taslağa dön", OpenReconstruction); Action("Kapat", CloseModal);
        }
        void LayoutReconstructionUI()
        {
            if (!reconstructionRoot || !ReconstructionOpen && !ReconstructionEditorOpen) return;
            bool narrow = shell.rect.width < 700, large = Preferences != null && Preferences.largeReadingText;
            if (narrow != reconstructionNarrow || large != reconstructionLargeText)
            {
                reconstructionNarrow = narrow; reconstructionLargeText = large; RenderReconstruction();
                if (ReconstructionEditorOpen) RenderReconstructionEditor();
            }
            float width = reconstructionRoot.rect.width, margin = narrow ? 12 : 24;
            ReasoningPlace(reconstructionHeading.rectTransform, margin, 4, width - margin * 2 - 82, 42); reconstructionHeading.fontSize = narrow ? 19 : 23;
            ReasoningPlace(reconstructionSubtitle.rectTransform, margin, 46, width - margin * 2, 32);
            ReasoningPlace((RectTransform)reconstructionClose.transform, width - margin - 76, 6, 76, 44);
            ReasoningPlace((RectTransform)reconstructionTransferButton.transform, margin, 82, Mathf.Min(240, width - margin * 2), 48);
            float footerButtonWidth=Mathf.Min(160,(width-margin*2-8)/2);
            Bottom((RectTransform)reconstructionSave.transform, 8, footerButtonWidth, 48); reconstructionSave.GetComponent<RectTransform>().anchoredPosition += new Vector2(width / 2 - margin - footerButtonWidth/2, 0);
            Bottom((RectTransform)reconstructionClosed.transform, 8, footerButtonWidth, 48); reconstructionClosed.GetComponent<RectTransform>().anchoredPosition += new Vector2(-width / 2 + margin + footerButtonWidth/2, 0);
            Bottom(reconstructionLock.rectTransform, 60, width - margin * 2, 42);
            float cw = ((RectTransform)reconstructionContent.parent).rect.width - 8; if (cw < 100) return;
            float inset = narrow ? 12 : 20, inner = cw - inset * 2;
            float transferHeight = Mathf.Max(26, ReasoningTextHeight(reconstructionTransferLabel, inner)); ReasoningPlace(reconstructionTransferLabel.rectTransform, inset, 8, inner, transferHeight);
            float sourceY = transferHeight + 12;
            for (int i = 0; i < reconstructionSources.Count; i++) ReasoningPlace((RectTransform)reconstructionSources[i].transform, inset + (narrow ? 0 : i * (inner + 8) / 2), sourceY + (narrow ? i * 60 : 0), narrow ? inner : (inner - 8) / 2, 52);
            float observationY = sourceY + (reconstructionSources.Count == 0 ? 0 : narrow ? reconstructionSources.Count * 60 : 60);
            float observationHeight = Mathf.Max(34, ReasoningTextHeight(reconstructionObservation, inner)); ReasoningPlace(reconstructionObservation.rectTransform, inset, observationY, inner, observationHeight);
            reconstructionTray.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = observationY + observationHeight + 12;
            reconstructionPaper.sprite = narrow ? singleFileArt : openFileArt;
            float pageWidth = cw * (narrow ? .86f : .38f), pageTop = narrow ? 28 : 56;
            var heights = reconstructionCards.Select(c => LayoutReconstructionCard(c, pageWidth)).ToArray();
            float left = 0, right = 0;
            for (int i = 0; i < reconstructionCards.Count; i++)
            {
                bool rightPage = !narrow && i >= 2; float y = narrow ? left : rightPage ? right : left;
                ReasoningPlace(reconstructionCards[i].root, narrow ? cw * .07f : cw * (rightPage ? .545f : .075f), pageTop + y, pageWidth, heights[i]);
                if (rightPage) right += heights[i] + 20; else left += heights[i] + 20;
            }
            reconstructionBook.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = Mathf.Max(left, right) + pageTop + 36;
            reconstructionEditorPanel.sizeDelta = new Vector2(Mathf.Min(660, shell.rect.width - 24), Mathf.Min(700, shell.rect.height - 24));
            Top(reconstructionEditorHeading.rectTransform, 10, reconstructionEditorPanel.sizeDelta.x - 32, 60);
            Bottom((RectTransform)reconstructionEditorConfirm.transform, 74, reconstructionEditorPanel.sizeDelta.x - 32, 48);
            Bottom((RectTransform)reconstructionEditorCancel.transform, 16, reconstructionEditorPanel.sizeDelta.x - 32, 48);
        }
        float LayoutReconstructionCard(ReconstructionCardView view, float width)
        {
            float textWidth = width - 128;
            float labelHeight = Mathf.Max(28, ReasoningTextHeight(view.label, textWidth)); ReasoningPlace(view.label.rectTransform, 0, 0, textWidth, labelHeight);
            float choiceHeight = Mathf.Max(44, ReasoningTextHeight(view.value, textWidth)); ReasoningPlace(view.value.rectTransform, 0, labelHeight, textWidth, choiceHeight);
            ReasoningPlace((RectTransform)view.edit.transform, width - 118, 4, 118, 48); ReasoningPlace((RectTransform)view.clear.transform, width - 118, 60, 118, 48);
            float y = labelHeight + choiceHeight + 6; ReasoningPlace(view.summary.rectTransform, 0, y, textWidth, 30); y += 34;
            foreach (var source in view.sources) { ReasoningPlace((RectTransform)source.transform, 0, y, width, 48); y += 56; }
            return Mathf.Max(116, y) + 8;
        }
    }
}
