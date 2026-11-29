using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool HypothesesOpen => hypothesesRoot && hypothesesRoot.gameObject.activeSelf;
        public bool HypothesisSourcePickerOpen => hypothesisPickerRoot && hypothesisPickerRoot.gameObject.activeSelf;
        public RectTransform HypothesesRoot => hypothesesRoot;
        public string HypothesesVisibleText => HypothesesOpen ? VisibleReadingText(hypothesesRoot) : "";
        RectTransform hypothesesRoot, hypothesesContent, hypothesesTray, hypothesesBook, hypothesisPinnedRows;
        RectTransform hypothesisPickerRoot, hypothesisPickerPanel, hypothesisPickerContent;
        UnityEngine.UI.Text hypothesesHeading, hypothesesSubtitle, hypothesesFootnote, hypothesisTrayHeading, hypothesisSourceLabel, hypothesisObservation;
        UnityEngine.UI.Image hypothesesBookPaper;
        UnityEngine.UI.Button hypothesesClose, hypothesisPickerButton, hypothesisSelectedReturn, hypothesisPickerCancel;
        readonly List<HypothesisPageView> hypothesisPages = new List<HypothesisPageView>();
        readonly List<HypothesisPinnedView> hypothesisPinnedViews = new List<HypothesisPinnedView>();
        bool hypothesesNarrow, hypothesesLargeText;
        int hypothesisUiGeneration;
        sealed class HypothesisPageView
        {
            public RectTransform root;
            public UnityEngine.UI.Text tag, claim, source, annotation, status, missing;
            public UnityEngine.UI.Button[] ratings;
            public UnityEngine.UI.Button clear;
        }
        sealed class HypothesisPinnedView
        {
            public RectTransform root, photo;
            public UnityEngine.UI.Button select, source;
        }
        void InitializeHypothesesUI()
        {
            if (hypothesesRoot) return;
            hypothesesRoot = Rect(shell, "M11Hypotheses"); Stretch(hypothesesRoot);
            hypothesesRoot.offsetMin = new Vector2(0, 70); hypothesesRoot.offsetMax = new Vector2(0, -76);
            Panel(hypothesesRoot, new Color32(10, 33, 43, 255));
            hypothesesHeading = Text(hypothesesRoot, "M11Heading", "Hipotez defteri", 23); hypothesesHeading.alignment = TextAnchor.MiddleLeft; hypothesesHeading.fontStyle = FontStyle.Bold;
            hypothesesSubtitle = Text(hypothesesRoot, "M11Subtitle", "Kaynağı tart · Yorumunu değiştir", 15); hypothesesSubtitle.alignment = TextAnchor.MiddleLeft;
            hypothesesClose = ReasoningButton(hypothesesRoot, "M11CloseHypotheses", "Kapat", CloseHypotheses);
            hypothesisPickerButton = ReasoningButton(hypothesesRoot, "M11OpenSourcePicker", "Kaynak seç", OpenHypothesisSourcePicker, true);
            hypothesesFootnote = Text(hypothesesRoot, "M11Footnote", "Taslak iddialar ve ilişkiler senin yorumun; hak tüketmez, doğruluk puanı vermez.", 14); hypothesesFootnote.alignment = TextAnchor.MiddleLeft;
            hypothesesContent = ReadingScroll(hypothesesRoot, "M11BodyScroll", out var viewport);
            var body = (RectTransform)viewport.parent; body.offsetMin = new Vector2(12, 42); body.offsetMax = new Vector2(-12, -94);
            hypothesesTray = Rect(hypothesesContent, "M11SourceTray"); Panel(hypothesesTray, new Color32(20, 51, 64, 255)); hypothesesTray.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            hypothesisTrayHeading = Text(hypothesesTray, "M11TrayHeading", "", 14, RoomApplication.Accent); hypothesisTrayHeading.alignment = TextAnchor.UpperLeft;
            hypothesisPinnedRows = Rect(hypothesesTray, "M11PinnedSources");
            hypothesisSourceLabel = Text(hypothesesTray, "M11SelectedSourceIdentity", "", 14); hypothesisSourceLabel.alignment = TextAnchor.UpperLeft; hypothesisSourceLabel.fontStyle = FontStyle.Bold;
            hypothesisObservation = Text(hypothesesTray, "M11FullObservation", "", 17); hypothesisObservation.alignment = TextAnchor.UpperLeft;
            hypothesisSelectedReturn = ReasoningButton(hypothesesTray, "M11SelectedSourceReturn", "Kaynağa dön", () => {
                string id = SelectedHypothesisSourceId; if (!string.IsNullOrEmpty(id)) ReturnToReasoningSource(Case.id, id);
            });
            hypothesesBook = Rect(hypothesesContent, "M11EqualPages"); hypothesesBook.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            hypothesesBookPaper = hypothesesBook.gameObject.AddComponent<UnityEngine.UI.Image>(); hypothesesBookPaper.raycastTarget = false;
            hypothesisPickerRoot = Rect(shell, "M11SourcePicker"); Stretch(hypothesisPickerRoot);
            var dim = hypothesisPickerRoot.gameObject.AddComponent<UnityEngine.UI.Image>(); dim.color = new Color(0, .025f, .04f, .84f);
            hypothesisPickerPanel = Rect(hypothesisPickerRoot, "M11SourcePickerPanel"); Panel(hypothesisPickerPanel, Paper);
            var heading = Text(hypothesisPickerPanel, "Heading", "Bulunmuş kaynağı seç", 22, PageInk); heading.alignment = TextAnchor.MiddleLeft; heading.fontStyle = FontStyle.Bold;
            hypothesisPickerContent = ReadingScroll(hypothesisPickerPanel, "M11SourcePickerScroll", out var pickerViewport);
            var pickerScroll = (RectTransform)pickerViewport.parent; pickerScroll.offsetMin = new Vector2(16, 78); pickerScroll.offsetMax = new Vector2(-16, -76);
            hypothesisPickerCancel = ReasoningButton(hypothesisPickerPanel, "M11CancelSourcePicker", "İptal", CloseHypothesisSourcePicker);
            hypothesesRoot.gameObject.SetActive(false); hypothesisPickerRoot.gameObject.SetActive(false);
        }
        void AppendHypothesesEntrance(Transform parent, string location)
        {
            if (!HypothesesAvailable || loadBlocked) return;
            var b = ReadingAction(parent, "Hipotez defteri · Taslak iddialar", OpenHypotheses); b.name = "M11OpenHypotheses" + location;
            b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
        }
        public void OpenHypotheses()
        {
            if (FrontEndOpen || loadBlocked || !HypothesesAvailable) return;
            ValidateReasoning(reasoning); InitializeHypothesesUI(); CloseModal(); CloseMechanicUI(); CloseNotebook(); CloseGameMenu();
            if (!TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = SelectedHypothesisSourceId }, out _))
                SelectedHypothesisSourceId = reasoning.pins.Select(p => p.sourceId).Concat(Case.evidence.Where(e => found.Contains(e.id)).Select(e => e.id)).FirstOrDefault();
            hypothesesRoot.gameObject.SetActive(true); hypothesesRoot.SetAsLastSibling();
            hypothesesNarrow = shell.rect.width < 700; hypothesesLargeText = Preferences != null && Preferences.largeReadingText;
            RenderHypotheses(); LayoutHypothesesUI(); hypothesesContent.anchoredPosition = Vector2.zero;
        }
        public void CloseHypotheses()
        {
            hypothesisUiGeneration++; CloseHypothesisSourcePicker();
            if (hypothesesRoot) hypothesesRoot.gameObject.SetActive(false);
        }
        void RefreshHypotheses() { if (HypothesesOpen) { RenderHypotheses(); LayoutHypothesesUI(); } }
        void RenderHypotheses()
        {
            if (!hypothesesRoot || !HypothesesAvailable) return;
            int generation = ++hypothesisUiGeneration;
            Clear(hypothesisPinnedRows); Clear(hypothesesBook); hypothesisPinnedViews.Clear(); hypothesisPages.Clear();
            hypothesisTrayHeading.text = "SABİTLEDİĞİN KAYNAKLAR · " + ReasoningPinCount + "/2";
            for (int slot = 0; slot < ReasoningPinCount; slot++)
            {
                if (!TryGetReasoningSource(slot, out var pinned)) continue;
                string id = pinned.SourceId, caseId = pinned.CaseId;
                var view = new HypothesisPinnedView(); hypothesisPinnedViews.Add(view);
                view.root = Rect(hypothesisPinnedRows, "M11Pinned-" + id);
                view.photo = Rect(view.root, "ExistingSourceArt"); var image = view.photo.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = pinned.Art; image.preserveAspect = true; image.raycastTarget = false;
                view.select = ReasoningButton(view.root, "M11PinnedSource-" + id, pinned.Title + "\n" + id, () => {
                    if (generation == hypothesisUiGeneration && Case.id == caseId) SelectHypothesisSource(id);
                }, SelectedHypothesisSourceId == id);
                var label = view.select.GetComponentInChildren<UnityEngine.UI.Text>(); label.fontSize = 14; label.alignment = TextAnchor.MiddleLeft;
                view.source = ReasoningButton(view.root, "M11SourceReturn-" + id, "Kaynağa dön", () => {
                    if (generation == hypothesisUiGeneration) ReturnToReasoningSource(caseId, id);
                });
            }
            bool selected = TryResolveReasoningSource(Case.id, new ReasoningPin { sourceId = SelectedHypothesisSourceId }, out var source);
            hypothesisSourceLabel.text = selected ? source.Title + " · " + source.SourceId + " · Gözlem" : "Önce bulunmuş bir kaynak seç.";
            hypothesisObservation.text = selected ? source.Observation : "Delili bulduğunda gözlemini burada okuyup iddialarla ilişkilendirebilirsin. Sabitlemek zorunlu değildir.";
            hypothesisObservation.fontSize = ReadingSize(17); hypothesisSelectedReturn.gameObject.SetActive(selected);
            foreach (var hypothesis in hypothesisCatalog.Find(Case.id)) AddHypothesisPage(hypothesis, selected ? source : null, generation);
        }
        void AddHypothesisPage(HypothesisDefinition definition, ReasoningSource selected, int generation)
        {
            string id = definition.Id, sourceId = selected?.SourceId, caseId = Case.id;
            bool Current() => generation == hypothesisUiGeneration && HypothesesOpen && Case.id == caseId && SelectedHypothesisSourceId == sourceId;
            var view = new HypothesisPageView(); hypothesisPages.Add(view);
            view.root = Rect(hypothesesBook, "M11Page-" + id);
            view.tag = Text(view.root, "DraftClaimLabel", "Taslak iddia · " + id, 14, PageMuted); view.tag.alignment = TextAnchor.UpperLeft;
            view.claim = Text(view.root, "DraftClaimText", definition.Text, ReadingSize(21), PageInk); view.claim.alignment = TextAnchor.UpperLeft; view.claim.fontStyle = FontStyle.Bold;
            view.source = Text(view.root, "SourceIdentity", selected == null ? "Bulunmuş delil seç." : selected.SourceId + " · " + selected.Title, 14, PageInk); view.source.alignment = TextAnchor.UpperLeft;
            view.annotation = Text(view.root, "PlayerAnnotation", "Senin yorumun · değiştirilebilir", 14, PageMuted); view.annotation.alignment = TextAnchor.UpperLeft;
            HypothesisRelation? value = selected == null ? null : GetHypothesisRating(id, sourceId);
            string[] names = { "+ Destekler", "− Çürütür", "? Yetersiz" };
            view.ratings = new UnityEngine.UI.Button[3];
            for (int i = 0; i < 3; i++)
            {
                var relation = (HypothesisRelation)i;
                var b = ReasoningButton(view.root, "M11Rate-" + id + "-" + relation, names[i], () => {
                    if (Current()) SetHypothesisRating(id, sourceId, relation);
                }, value == relation, value != relation);
                b.interactable = selected != null; view.ratings[i] = b;
            }
            view.status = Text(view.root, "M11RatingStatus", value == null ? "Eksik değerlendirme\nBu kaynak için ilişki seçilmedi." : "Seçimin: " + names[(int)value.Value] + "\nOyuncu yorumu", 14, PageInk); view.status.alignment = TextAnchor.UpperLeft;
            view.clear = ReasoningButton(view.root, "M11ClearRating-" + id, "Yorumu kaldır", () => { if (Current()) RemoveHypothesisRating(id, sourceId); }, false, true); view.clear.interactable = value != null;
            var missing = Case.evidence.Where(e => found.Contains(e.id) && reasoning.ratings.All(r => r.hypothesisId != id || r.sourceId != e.id)).Select(e => e.id).ToArray();
            view.missing = Text(view.root, "M11MissingSources", missing.Length == 0 ? "Yorumların doğruluk onayı değildir." : "Eksik değerlendirme: " + string.Join(", ", missing) + ".\nBu durum iddiayı otomatik çürütmez.", 14, PageMuted); view.missing.alignment = TextAnchor.UpperLeft;
        }
        public void OpenHypothesisSourcePicker()
        {
            if (!HypothesesOpen || !HypothesesAvailable || loadBlocked) return;
            RenderHypothesisSourcePicker();
            hypothesisPickerRoot.gameObject.SetActive(true); hypothesisPickerRoot.SetAsLastSibling(); LayoutHypothesesUI();
        }
        void RenderHypothesisSourcePicker()
        {
            Clear(hypothesisPickerContent);
            int generation = hypothesisUiGeneration; string caseId = Case.id;
            var ids = reasoning.pins.Select(p => p.sourceId).Concat(Case.evidence.Where(e => found.Contains(e.id)).Select(e => e.id)).Distinct(StringComparer.Ordinal);
            bool any = false;
            foreach (var id in ids)
            {
                if (!TryResolveReasoningSource(caseId, new ReasoningPin { sourceId = id }, out var source)) continue;
                any = true; string captured = id;
                var b = ReadingAction(hypothesisPickerContent, source.Title + " · " + id + (reasoning.pins.Any(p => p.sourceId == id) ? " · Sabit kaynak" : " · Bulunmuş delil"), () => {
                    if (generation == hypothesisUiGeneration && Case.id == caseId) SelectHypothesisSource(captured);
                }); b.name = "M11SelectSource-" + id;
                b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 48;
            }
            if (!any) ReadingText(hypothesisPickerContent, "Önce olay yerinde bir delil bul. Bulunmamış deliller burada gösterilmez.");
            hypothesisPickerContent.anchoredPosition = Vector2.zero;
        }
        public void CloseHypothesisSourcePicker() { if (hypothesisPickerRoot) hypothesisPickerRoot.gameObject.SetActive(false); }
        void LayoutHypothesesUI()
        {
            if (!hypothesesRoot || !HypothesesOpen && !HypothesisSourcePickerOpen) return;
            bool narrow = shell.rect.width < 700, large = Preferences != null && Preferences.largeReadingText;
            if (narrow != hypothesesNarrow || large != hypothesesLargeText)
            {
                hypothesesNarrow = narrow; hypothesesLargeText = large; RenderHypotheses();
                if (HypothesisSourcePickerOpen) RenderHypothesisSourcePicker();
            }
            float width = hypothesesRoot.rect.width, margin = narrow ? 12 : 24;
            ReasoningPlace(hypothesesHeading.rectTransform, margin, 4, width - margin * 2 - 82, 42);
            ReasoningPlace((RectTransform)hypothesesClose.transform, width - margin - 76, 6, 76, 44);
            ReasoningPlace(hypothesesSubtitle.rectTransform, margin, 46, width - margin * 2 - 130, 40);
            ReasoningPlace((RectTransform)hypothesisPickerButton.transform, width - margin - 122, 46, 122, 44);
            Bottom(hypothesesFootnote.rectTransform, 0, width - margin * 2, 40);
            float contentWidth = ((RectTransform)hypothesesContent.parent).rect.width - 8;
            if (contentWidth < 80) return;
            float inset = narrow ? 12 : 20, innerWidth = contentWidth - inset * 2;
            ReasoningPlace(hypothesisTrayHeading.rectTransform, inset, 8, innerWidth, 24);
            float rowHeight = hypothesisPinnedViews.Count == 0 ? 0 : narrow ? hypothesisPinnedViews.Count * 60 : 60;
            ReasoningPlace(hypothesisPinnedRows, inset, 34, innerWidth, rowHeight);
            for (int i = 0; i < hypothesisPinnedViews.Count; i++)
            {
                var pin = hypothesisPinnedViews[i]; float cw = narrow ? innerWidth : (innerWidth - 12) / 2;
                ReasoningPlace(pin.root, narrow ? 0 : i * (cw + 12), narrow ? i * 60 : 0, cw, 54);
                ReasoningPlace(pin.photo, 0, 4, 44, 44);
                ReasoningPlace((RectTransform)pin.select.transform, 50, 0, Mathf.Max(90, cw - 158), 52);
                ReasoningPlace((RectTransform)pin.source.transform, cw - 100, 2, 100, 48);
            }
            float sourceY = 34 + rowHeight;
            float sourceHeight = Mathf.Max(30, ReasoningTextHeight(hypothesisSourceLabel, innerWidth));
            ReasoningPlace(hypothesisSourceLabel.rectTransform, inset, sourceY, innerWidth, sourceHeight);
            float observationHeight = Mathf.Max(36, ReasoningTextHeight(hypothesisObservation, innerWidth - 128));
            ReasoningPlace(hypothesisObservation.rectTransform, inset, sourceY + sourceHeight, innerWidth - 128, observationHeight);
            ReasoningPlace((RectTransform)hypothesisSelectedReturn.transform, contentWidth - inset - 120, sourceY + sourceHeight, 120, 48);
            hypothesesTray.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = sourceY + sourceHeight + Mathf.Max(48, observationHeight) + 16;
            hypothesesBookPaper.sprite = narrow ? singleFileArt : openFileArt;
            float pageWidth = narrow ? contentWidth * .86f : contentWidth * .38f;
            var heights = hypothesisPages.Select(p => LayoutHypothesisPage(p, pageWidth)).ToArray();
            float pageTop = narrow ? 24 : 56;
            float bookHeight = heights.Length == 0 ? 100 : (narrow ? heights.Sum() + 20 * (heights.Length - 1) : heights.Max()) + pageTop + 24;
            hypothesesBook.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = bookHeight;
            for (int i = 0; i < hypothesisPages.Count; i++)
            {
                ReasoningPlace(hypothesisPages[i].root, narrow ? contentWidth * .07f : contentWidth * (i == 0 ? .075f : .545f), pageTop, pageWidth, heights[i]);
                if (narrow) pageTop += heights[i] + 20;
            }
            hypothesisPickerPanel.sizeDelta = new Vector2(Mathf.Min(620, shell.rect.width - 24), Mathf.Min(560, shell.rect.height - 24));
            Top(hypothesisPickerPanel.Find("Heading").GetComponent<UnityEngine.UI.Text>().rectTransform, 10, hypothesisPickerPanel.sizeDelta.x - 32, 60);
            Bottom((RectTransform)hypothesisPickerCancel.transform, 16, hypothesisPickerPanel.sizeDelta.x - 32, 48);
        }
        float LayoutHypothesisPage(HypothesisPageView view, float width)
        {
            float y = 0; ReasoningPlace(view.tag.rectTransform, 0, y, width, 26); y += 28;
            float claimHeight = Mathf.Max(54, ReasoningTextHeight(view.claim, width)); ReasoningPlace(view.claim.rectTransform, 0, y, width, claimHeight); y += claimHeight + 10;
            float sourceHeight = Mathf.Max(28, ReasoningTextHeight(view.source, width)); ReasoningPlace(view.source.rectTransform, 0, y, width, sourceHeight); y += sourceHeight + 4;
            ReasoningPlace(view.annotation.rectTransform, 0, y, width, 26); y += 30;
            float buttonWidth = (width - 16) / 3;
            for (int i = 0; i < 3; i++) ReasoningPlace((RectTransform)view.ratings[i].transform, i * (buttonWidth + 8), y, buttonWidth, 48);
            y += 58;
            float statusWidth = Mathf.Max(90, width - 126), statusHeight = Mathf.Max(48, ReasoningTextHeight(view.status, statusWidth));
            ReasoningPlace(view.status.rectTransform, 0, y, statusWidth, statusHeight);
            ReasoningPlace((RectTransform)view.clear.transform, width - 118, y, 118, 48); y += statusHeight + 10;
            float missingHeight = Mathf.Max(36, ReasoningTextHeight(view.missing, width)); ReasoningPlace(view.missing.rectTransform, 0, y, width, missingHeight);
            return y + missingHeight + 8;
        }
    }
}
