using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool IdentificationOpen => identificationRoot && identificationRoot.gameObject.activeSelf;
        public RectTransform IdentificationRoot => identificationRoot;
        public string IdentificationVisibleText => IdentificationOpen ? VisibleReadingText(identificationRoot) : "";
        public string IdentificationObservedText => IdentificationOpen && identificationObservationText ? identificationObservationText.text : "";
        public bool IdentificationSailDetailVisible => IdentificationOpen && identificationObjectScheme && identificationObjectScheme.SailKnown;
        public bool IdentificationBaseDetailVisible => IdentificationOpen && identificationObjectScheme && identificationObjectScheme.BaseKnown;
        public int IdentificationVisibleGrooveCount => IdentificationBaseDetailVisible ? identificationObjectScheme.GrooveCount : 0;
        RectTransform identificationRoot, identificationContent, identificationSourcePanel, identificationBook, identificationObject, identificationReferenceGroup;
        UnityEngine.UI.Text identificationHeading, identificationSubtitle, identificationSourceText, identificationStatus, identificationObjectHeading, identificationSchemeLabel, identificationObservationText, identificationUnknownSail;
        UnityEngine.UI.Button identificationClose, identificationSourceReturn, identificationCommit, identificationClear;
        UnityEngine.UI.Image identificationPaper, identificationPhoto;
        IdentificationSchemeGraphic identificationObjectScheme;
        readonly List<UnityEngine.UI.Button> identificationActions = new List<UnityEngine.UI.Button>();
        readonly List<IdentificationReferenceView> identificationReferences = new List<IdentificationReferenceView>();
        bool identificationNarrow, identificationLargeText;
        int identificationUiGeneration;
        sealed class IdentificationReferenceView
        {
            public RectTransform root;
            public UnityEngine.UI.Text title, description, tag;
            public IdentificationSchemeGraphic scheme;
            public UnityEngine.UI.Button select;
        }
        void AppendIdentificationEntrance(Transform parent, string location)
        {
            if (!IdentificationAvailable) return;
            var b = ReadingAction(parent, "Nesneyi referansla karşılaştır", OpenIdentification); b.name = "M12OpenIdentification" + location; b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
        }
        void AppendIdentificationEvidenceAction(Transform parent, string sourceId)
        {
            if (IdentificationAvailable && sourceId == IdentificationDefinition.RootSourceId) AppendIdentificationEntrance(parent, "Evidence");
        }
        void InitializeIdentificationUI()
        {
            if (identificationRoot) return;
            identificationRoot = Rect(shell, "M12Identification"); Stretch(identificationRoot); identificationRoot.offsetMin = new Vector2(0, 70); identificationRoot.offsetMax = new Vector2(0, -76);
            Panel(identificationRoot, new Color32(10, 33, 43, 255));
            identificationHeading = Text(identificationRoot, "M12Heading", "Nesneyi referansla karşılaştır", 23); identificationHeading.alignment = TextAnchor.MiddleLeft; identificationHeading.fontStyle = FontStyle.Bold;
            identificationSubtitle = Text(identificationRoot, "M12Subtitle", "", 16); identificationSubtitle.alignment = TextAnchor.MiddleLeft;
            identificationClose = ReasoningButton(identificationRoot, "M12CloseIdentification", "Kapat", CloseIdentification);
            identificationStatus = Text(identificationRoot, "M12Status", "", 14); identificationStatus.alignment = TextAnchor.MiddleLeft;
            identificationCommit = ReasoningButton(identificationRoot, "M12CommitIdentification", "Türü kaydet", () => CommitIdentification(), true);
            identificationClear = ReasoningButton(identificationRoot, "M12ClearIdentification", "Seçimi temizle", () => ClearIdentification());
            identificationContent = ReadingScroll(identificationRoot, "M12BodyScroll", out var viewport);
            var body = (RectTransform)viewport.parent; body.offsetMin = new Vector2(12, 110); body.offsetMax = new Vector2(-12, -84);
            identificationSourcePanel = Rect(identificationContent, "M12SourcePanel"); Panel(identificationSourcePanel, new Color32(20, 51, 64, 255)); identificationSourcePanel.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            identificationSourceText = Text(identificationSourcePanel, "M12CanonicalObservation", "", 16); identificationSourceText.alignment = TextAnchor.UpperLeft;
            identificationSourceReturn = ReasoningButton(identificationSourcePanel, "M12SourceReturn", "Kaynağa dön", () => ReturnToIdentificationSource());
            identificationBook = Rect(identificationContent, "M12OpenBook"); identificationBook.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            identificationPaper = identificationBook.gameObject.AddComponent<UnityEngine.UI.Image>(); identificationPaper.raycastTarget = false;
            identificationObject = Rect(identificationBook, "M12ExaminedObject");
            identificationObjectHeading = Text(identificationObject, "M12ObjectHeading", "İncelenen nesne", 21, PageInk); identificationObjectHeading.alignment = TextAnchor.UpperLeft; identificationObjectHeading.fontStyle = FontStyle.Bold;
            identificationSchemeLabel = Text(identificationObject, "M12SchemeLabel", "İnceleme şeması · Mevcut fotoğraf değildir.\nİncelenmemiş ayrıntılar gösterilmez.", 14, PageMuted); identificationSchemeLabel.alignment = TextAnchor.UpperLeft;
            var photo = Rect(identificationObject, "ExistingSourcePhotograph"); identificationPhoto = photo.gameObject.AddComponent<UnityEngine.UI.Image>(); identificationPhoto.preserveAspect = true; identificationPhoto.raycastTarget = false;
            var scheme = Rect(identificationObject, "M12ObservedFeatureScheme"); identificationObjectScheme = scheme.gameObject.AddComponent<IdentificationSchemeGraphic>();
            identificationUnknownSail=Text(scheme,"M12UninspectedSail","?",26,PageMuted);SetNormalized(identificationUnknownSail.rectTransform,.31f,.44f,.46f,.59f);
            identificationObservationText = Text(identificationObject, "M12ObservedFeaturesOnly", "", 17, PageInk); identificationObservationText.alignment = TextAnchor.UpperLeft;
            identificationReferenceGroup = Rect(identificationBook, "M12GeneralReferences");
            identificationRoot.gameObject.SetActive(false);
        }
        public void OpenIdentification()
        {
            if (!IdentificationInputReady) return;
            ValidateReasoning(reasoning); InitializeIdentificationUI(); CloseModal(); CloseMechanicUI(); CloseNotebook(); CloseGameMenu();
            identificationNarrow = shell.rect.width < 700; identificationLargeText = Preferences != null && Preferences.largeReadingText;
            identificationRoot.gameObject.SetActive(true); identificationRoot.SetAsLastSibling(); RenderIdentification(); LayoutIdentificationUI(); identificationContent.anchoredPosition = Vector2.zero;
        }
        public void CloseIdentification() { identificationUiGeneration++; if (identificationRoot) identificationRoot.gameObject.SetActive(false); }
        void RefreshIdentification() { if (IdentificationOpen) { RenderIdentification(); LayoutIdentificationUI(); } }
        void RenderIdentification()
        {
            if (!identificationRoot || !IdentificationAvailable) return;
            int generation = ++identificationUiGeneration; string caseId = Case.id, objectId = IdentificationDefinition.ObjectId;
            bool Current() => generation == identificationUiGeneration && IdentificationOpen && Case.id == caseId && IdentificationDefinition.ObjectId == objectId;
            identificationSubtitle.text = IdentificationDefinition.ObjectLabel + " · Oyuncu tanı taslağı";
            TryResolveReasoningSource(caseId, new ReasoningPin { sourceId = IdentificationDefinition.RootSourceId }, out var source);
            identificationSourceText.text = source.SourceId + " · " + source.Title + "\n" + source.Observation; identificationSourceText.fontSize = ReadingSize(16); identificationPhoto.sprite = source.Art;
            foreach (var button in identificationActions) { button.gameObject.SetActive(false); Destroy(button.gameObject); } identificationActions.Clear();
            foreach (var action in IdentificationDefinition.Actions)
            {
                string id = action.Id; bool observed = reasoning.identification.observedFeatureIds.Any(feature => IdentificationDefinition.ForFeature(feature)?.ActionId == id);
                var b = ReasoningButton(identificationObject, "M12Inspect-" + id, observed ? "✓ Gözlem kaydedildi" : action.Label, () => { if (Current()) InspectIdentificationFeature(id); }, false, true);
                b.interactable = !observed; identificationActions.Add(b);
            }
            var observations = reasoning.identification.observedFeatureIds.Select(id => { TryGetObservedIdentificationFeature(id, out var observed); return observed; }).Where(o => o != null).ToArray();
            identificationObservationText.text = observations.Length == 0 ? "Henüz inceleme gözlemi kaydedilmedi." : string.Join("\n\n", observations.Select(o => (o.NewObservation ? "İnceleme gözlemi · " : "Mevcut kaynağın incelemesi · ") + o.Text));
            identificationObservationText.fontSize = ReadingSize(17);
            var sail = observations.FirstOrDefault(o => o.Axis == "sailMark"); var underside = observations.FirstOrDefault(o => o.Axis == "grooves");
            identificationObjectScheme.Configure(sail != null, sail?.Value == "present", underside != null, underside == null ? 0 : int.Parse(underside.Value, System.Globalization.CultureInfo.InvariantCulture));
            identificationUnknownSail.gameObject.SetActive(sail==null);
            Clear(identificationReferenceGroup); identificationReferences.Clear();
            foreach (var reference in IdentificationDefinition.References)
            {
                string id = reference.Id; var view = new IdentificationReferenceView(); identificationReferences.Add(view);
                view.root = Rect(identificationReferenceGroup, "M12Reference-" + id); Panel(view.root, new Color32(246, 225, 187, 230));
                view.title = Text(view.root, "ReferenceTitle", reference.Label, 16, PageInk); view.title.fontStyle = FontStyle.Bold; view.title.alignment = TextAnchor.UpperLeft;
                view.tag = Text(view.root, "ReferenceKind", "Genel katalog şeması", 14, PageMuted); view.tag.alignment = TextAnchor.UpperLeft;
                var diagram = Rect(view.root, "ReferenceDiagram"); view.scheme = diagram.gameObject.AddComponent<IdentificationSchemeGraphic>(); view.scheme.Configure(true, reference.SailMark, true, reference.GrooveCount);
                view.description = Text(view.root, "ReferenceFeatures", "Yelken işareti: " + (reference.SailMark ? "var" : "yok") + "\nKaide oluğu: " + (reference.GrooveCount == 2 ? "çift" : "tek"), 15, PageInk); view.description.alignment = TextAnchor.UpperLeft;
                bool selected = reasoning.identification.selectedReferenceId == id;
                view.select = ReasoningButton(view.root, "M12Select-" + id, selected ? "Seçili taslak" : id.Replace("ref-", "") + "'yı seç", () => { if (Current()) SelectIdentificationReference(id); }, selected, !selected);
            }
            var status = CurrentIdentificationStatus;
            identificationStatus.text = status == IdentificationStatus.Committed ? "Kaynaklı tanı kayıtlı; türetilmiş sonuçtur, yeni bağımsız delil değildir." :
                status == IdentificationStatus.ConflictingSelection ? "Seçili genel referans gözlenen özellikle uyuşmuyor. Seçimini değiştirebilirsin." :
                status == IdentificationStatus.SelectionNeeded ? "Gözlemlerinle uyumlu genel referansı seç; seçim doğrulanmış suç bilgisi değildir." :
                status == IdentificationStatus.ReadyToCommit ? "İki gözlem ve tek uyumlu referans var. Kaynaklı tanıyı kaydedebilirsin." : "Kesin tanı için gözlem yetersiz.";
            identificationCommit.interactable = CanCommitIdentification; identificationCommit.GetComponentInChildren<UnityEngine.UI.Text>().text = status == IdentificationStatus.Committed ? "Tanı kayıtlı" : "Türü kaydet";
            identificationClear.interactable = reasoning.identification.selectedReferenceId.Length > 0 || reasoning.identification.result != null;
        }
        void LayoutIdentificationUI()
        {
            if (!IdentificationOpen) return;
            bool narrow = shell.rect.width < 700, large = Preferences != null && Preferences.largeReadingText;
            if (narrow != identificationNarrow || large != identificationLargeText) { identificationNarrow = narrow; identificationLargeText = large; RenderIdentification(); }
            float width = identificationRoot.rect.width, margin = narrow ? 12 : 24;
            ReasoningPlace(identificationHeading.rectTransform, margin, 4, width - margin * 2 - 82, 42); identificationHeading.fontSize = narrow ? 18 : 23;
            ReasoningPlace(identificationSubtitle.rectTransform, margin, 46, width - margin * 2, 34);
            ReasoningPlace((RectTransform)identificationClose.transform, width - margin - 76, 6, 76, 44);
            float buttonWidth = Mathf.Min(160, (width - margin * 2 - 8) / 2);
            Bottom((RectTransform)identificationCommit.transform, 8, buttonWidth, 48); identificationCommit.GetComponent<RectTransform>().anchoredPosition += new Vector2(width / 2 - margin - buttonWidth / 2, 0);
            Bottom((RectTransform)identificationClear.transform, 8, buttonWidth, 48); identificationClear.GetComponent<RectTransform>().anchoredPosition += new Vector2(-width / 2 + margin + buttonWidth / 2, 0);
            Bottom(identificationStatus.rectTransform, 60, width - margin * 2, 46);
            float cw = ((RectTransform)identificationContent.parent).rect.width - 8; if (cw < 100) return;
            float sourceHeight = Mathf.Max(58, ReasoningTextHeight(identificationSourceText, cw - 136));
            ReasoningPlace(identificationSourceText.rectTransform, 10, 8, cw - 136, sourceHeight); ReasoningPlace((RectTransform)identificationSourceReturn.transform, cw - 116, 12, 106, 48);
            identificationSourcePanel.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = sourceHeight + 16;
            identificationPaper.sprite = narrow ? singleFileArt : openFileArt;
            float pageWidth = cw * (narrow ? .86f : .38f), paperTop = narrow ? 28 : 56;
            float objectHeight = LayoutIdentificationObject(pageWidth, narrow);
            float referencesHeight = LayoutIdentificationReferences(pageWidth, narrow);
            ReasoningPlace(identificationObject, cw * (narrow ? .07f : .075f), paperTop, pageWidth, objectHeight);
            ReasoningPlace(identificationReferenceGroup, cw * (narrow ? .07f : .545f), paperTop + (narrow ? objectHeight + 24 : 0), pageWidth, referencesHeight);
            identificationBook.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = paperTop + (narrow ? objectHeight + 24 + referencesHeight : Mathf.Max(objectHeight, referencesHeight)) + 36;
        }
        float LayoutIdentificationObject(float width, bool narrow)
        {
            ReasoningPlace(identificationObjectHeading.rectTransform, 0, 0, width, 30);
            ReasoningPlace(identificationPhoto.rectTransform, 0, 34, width * .30f, 94);
            ReasoningPlace(identificationSchemeLabel.rectTransform, width * .32f, 34, width * .68f, 94);
            ReasoningPlace(identificationObjectScheme.rectTransform, 0, 134, width, narrow ? 180 : 190);
            float y = narrow ? 322 : 332;
            for (int i = 0; i < identificationActions.Count; i++)
            {
                float bw = narrow ? width : (width - 8) / 2;
                ReasoningPlace((RectTransform)identificationActions[i].transform, narrow ? 0 : i * (bw + 8), y + (narrow ? i * 60 : 0), bw, 52);
                identificationActions[i].GetComponentInChildren<UnityEngine.UI.Text>().fontSize = 14;
            }
            y += narrow ? identificationActions.Count * 60 : 60;
            float observationsHeight = Mathf.Max(36, ReasoningTextHeight(identificationObservationText, width)); ReasoningPlace(identificationObservationText.rectTransform, 0, y, width, observationsHeight);
            return y + observationsHeight + 10;
        }
        float LayoutIdentificationReferences(float width, bool narrow)
        {
            float cardWidth = narrow ? width : (width - 16) / 3; float maxHeight = 0, y = 0;
            for (int i = 0; i < identificationReferences.Count; i++)
            {
                var view = identificationReferences[i]; float inside = cardWidth - 16;
                float titleHeight = Mathf.Max(40, ReasoningTextHeight(view.title, inside)); ReasoningPlace(view.title.rectTransform, 8, 10, inside, titleHeight);
                ReasoningPlace(view.tag.rectTransform, 8, 10 + titleHeight, inside, 40);
                ReasoningPlace(view.scheme.rectTransform, 8, 50 + titleHeight, inside, narrow ? 130 : 138);
                float textY = 50 + titleHeight + (narrow ? 130 : 138); float textHeight = Mathf.Max(48, ReasoningTextHeight(view.description, inside)); ReasoningPlace(view.description.rectTransform, 8, textY, inside, textHeight);
                ReasoningPlace((RectTransform)view.select.transform, 8, textY + textHeight + 8, inside, 48);
                float height = textY + textHeight + 66; ReasoningPlace(view.root, narrow ? 0 : i * (cardWidth + 8), narrow ? y : 0, cardWidth, height);
                maxHeight = Mathf.Max(maxHeight, height); y += height + 16;
            }
            return narrow ? y : maxHeight;
        }
    }
}
