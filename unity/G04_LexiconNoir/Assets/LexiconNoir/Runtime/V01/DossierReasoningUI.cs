using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool ReasoningOpen => reasoningRoot && reasoningRoot.gameObject.activeSelf;
        public bool ReasoningDetailOpen => reasoningDetailRoot && reasoningDetailRoot.gameObject.activeSelf;
        public bool ReasoningLoadBlocked => loadBlocked;
        public RectTransform ReasoningRoot => reasoningRoot;
        public string ReasoningVisibleText => ReasoningOpen ? VisibleReadingText(reasoningRoot) : "";
        RectTransform reasoningRoot, reasoningBook, reasoningLeftScroll, reasoningRightScroll, reasoningLeftContent, reasoningRightContent;
        RectTransform reasoningChoiceRoot, reasoningChoicePanel, reasoningChoiceContent;
        RectTransform reasoningDetailRoot, reasoningDetailPanel, reasoningDetailContent;
        UnityEngine.UI.Text reasoningHeading, reasoningSubtitle, reasoningFootnote, reasoningChoiceHeading, reasoningDetailHeading;
        UnityEngine.UI.Button reasoningClose, reasoningChoiceClose, reasoningDetailClose;
        UnityEngine.UI.Image reasoningPaper;
        bool reasoningNarrow, reasoningLargeText;
        readonly List<ReasoningCardView> reasoningCards = new List<ReasoningCardView>();
        sealed class ReasoningCardView
        {
            public RectTransform root, photo;
            public UnityEngine.UI.Text number, title, identity, observation, caption;
            public UnityEngine.UI.Button grow, source, replace, remove;
        }

        void InitializeReasoningUI()
        {
            if (reasoningRoot) return;
            reasoningRoot = Rect(shell, "M09Reasoning"); Stretch(reasoningRoot);
            reasoningRoot.offsetMin = new Vector2(0, 70); reasoningRoot.offsetMax = new Vector2(0, -76);
            Panel(reasoningRoot, new Color32(10, 33, 43, 255));
            reasoningHeading = Text(reasoningRoot, "M09Heading", "İki kaynağı karşılaştır", 23); reasoningHeading.alignment = TextAnchor.MiddleLeft; reasoningHeading.fontStyle = FontStyle.Bold;
            reasoningSubtitle = Text(reasoningRoot, "M09Subtitle", "", 15); reasoningSubtitle.alignment = TextAnchor.MiddleLeft;
            reasoningClose = ReasoningButton(reasoningRoot, "M09CloseComparison", "Kapat", CloseReasoning);
            reasoningFootnote = Text(reasoningRoot, "M09Footnote", "Sabitlemek tahmin hakkını azaltmaz.", 14); reasoningFootnote.alignment = TextAnchor.MiddleLeft;
            reasoningBook = Rect(reasoningRoot, "M09Book"); reasoningPaper = reasoningBook.gameObject.AddComponent<UnityEngine.UI.Image>(); reasoningPaper.raycastTarget = false;
            reasoningLeftContent = ReadingScroll(reasoningBook, "M09LeftPage", out var leftViewport); reasoningLeftScroll = (RectTransform)leftViewport.parent;
            reasoningRightContent = ReadingScroll(reasoningBook, "M09RightPage", out var rightViewport); reasoningRightScroll = (RectTransform)rightViewport.parent;
            reasoningLeftContent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.top = 14;
            reasoningRightContent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().padding.top = 14;
            InitializeReasoningOverlay(false); InitializeReasoningOverlay(true);
            reasoningRoot.gameObject.SetActive(false);
        }
        void InitializeReasoningOverlay(bool detail)
        {
            var root = Rect(shell, detail ? "M09Detail" : "M09Choice"); Stretch(root);
            var dim = root.gameObject.AddComponent<UnityEngine.UI.Image>(); dim.color = new Color(0, .025f, .04f, .84f);
            var panel = Rect(root, detail ? "M09DetailPanel" : "M09ChoicePanel"); Panel(panel, Paper);
            var titleText = Text(panel, "Heading", "", 22, PageInk); titleText.alignment = TextAnchor.MiddleLeft; titleText.fontStyle = FontStyle.Bold;
            var content = ReadingScroll(panel, "M09OverlayScroll", out var viewport);
            var scrollRoot = (RectTransform)viewport.parent; scrollRoot.offsetMin = new Vector2(16, 78); scrollRoot.offsetMax = new Vector2(-16, -76);
            var close = ReasoningButton(panel, detail ? "M09CloseDetail" : "M09CancelChoice", detail ? "Karşılaştırmaya dön" : "İptal", () => { if (detail) CloseReasoningDetail(); else CancelReasoningChoice(); });
            if (detail) { reasoningDetailRoot = root; reasoningDetailPanel = panel; reasoningDetailHeading = titleText; reasoningDetailContent = content; reasoningDetailClose = close; }
            else { reasoningChoiceRoot = root; reasoningChoicePanel = panel; reasoningChoiceHeading = titleText; reasoningChoiceContent = content; reasoningChoiceClose = close; }
            root.gameObject.SetActive(false);
        }
        UnityEngine.UI.Button ReasoningButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action, bool gold = false, bool light = false)
        {
            var b = Button(parent, name, label, 100, 48, gold);
            b.image.color = gold ? RoomApplication.Accent : light ? new Color32(244, 222, 182, 255) : new Color32(18, 47, 61, 255);
            b.GetComponentInChildren<UnityEngine.UI.Text>().color = gold || light ? PageInk : new Color32(255, 238, 209, 255);
            b.onClick.AddListener(action); return b;
        }
        void AppendReasoningPinAction(Transform parent, string sourceId, bool book)
        {
            if (!TryResolveReasoningEvidence(sourceId, out _)) return;
            bool pinned = reasoning.pins.Any(p => p.sourceId == sourceId);
            var b = book ? ReadingAction(parent, pinned ? "Sabit kaynağı göster" : "Kaynağı sabitle", () => RequestReasoningPin(sourceId)) :
                RoomApplication.Action(parent, pinned ? "Sabit kaynağı göster" : "Kaynağı sabitle", () => RequestReasoningPin(sourceId));
            b.name = "M09PinEvidence-" + sourceId;
        }
        void AppendReasoningEntrance(Transform parent, bool book)
        {
            if (loadBlocked) return;
            var label = "Sabit kaynaklar (" + ReasoningPinCount + "/2)";
            var b = book ? ReadingAction(parent, label, OpenReasoning) : RoomApplication.Action(parent, label, OpenReasoning);
            b.name = book ? "M09OpenReasoningBook" : "M09OpenReasoningDrawer";
            AppendHypothesesEntrance(parent, book ? "Book" : "Drawer");
            AppendReconstructionEntrance(parent, book ? "Book" : "Drawer");
            AppendIdentificationEntrance(parent, book ? "Book" : "Drawer");
            AppendLinkedRoomRecords(parent,book?"Book":"Drawer");
        }
        void RefreshReasoningEntrances()
        {
            if (drawerContent) RenderDrawer();
            if (Page == DossierPage.File) RenderBook();
        }
        public void OpenReasoning()
        {
            if (FrontEndOpen || loadBlocked || reasoning == null) return;
            ValidateReasoning(reasoning);
            InitializeReasoningUI(); CloseModal(); CloseMechanicUI(); CloseNotebook(); CloseGameMenu(); CancelReasoningChoice(); CloseReasoningDetail();
            reasoningRoot.gameObject.SetActive(true); reasoningRoot.SetAsLastSibling();
            RenderReasoning(); LayoutReasoningUI();
        }
        public void CloseReasoning()
        {
            CancelReasoningChoice(); CloseReasoningDetail();
            if (reasoningRoot) reasoningRoot.gameObject.SetActive(false);
        }
        void CloseReasoningDetail() { if (reasoningDetailRoot) reasoningDetailRoot.gameObject.SetActive(false); }
        bool HandleReasoningBack()
        {
            if (ReasoningReplacementPending) { CancelReasoningChoice(); return true; }
            if (ReasoningDetailOpen) { CloseReasoningDetail(); return true; }
            if (ReasoningOpen) { CloseReasoning(); return true; }
            return false;
        }
        void RenderReasoning()
        {
            if (!reasoningRoot) return;
            reasoningSubtitle.text = "Bulunmuş deliller · Sabit kartlar " + ReasoningPinCount + "/2";
            Clear(reasoningLeftContent); Clear(reasoningRightContent); reasoningCards.Clear();
            reasoningLeftContent.anchoredPosition = reasoningRightContent.anchoredPosition = Vector2.zero;
            for (int slot = 0; slot < ReasoningRules.MaxPins; slot++)
            {
                var parent = reasoningNarrow || slot == 0 ? reasoningLeftContent : reasoningRightContent;
                if (!TryGetReasoningSource(slot, out var source))
                {
                    ReadingText(parent, "SABİT KAYNAK " + (slot + 1), true);
                    ReadingText(parent, "Bulduğun bir delilin gözlemini buraya sabitle. İki farklı kaynağı yan yana karşılaştırabilirsin.");
                    var b = ReadingAction(parent, "Bulunmuş delillere dön", () => { CloseReasoning(); SelectBookSection(DossierBookSection.Evidence); Navigate(DossierPage.File); });
                    b.name = "M09ChooseEmptySlot" + slot; continue;
                }
                AddReasoningCard(parent, slot, source);
            }
            AppendHypothesesEntrance(reasoningLeftContent, "Compare");
            AppendReconstructionEntrance(reasoningLeftContent, "Compare");
            AppendIdentificationEntrance(reasoningLeftContent, "Compare");
        }
        void AddReasoningCard(Transform parent, int slot, ReasoningSource resolved)
        {
            int capturedSlot = slot; string sourceId = resolved.SourceId;
            bool StillCurrent() => TryGetReasoningSource(capturedSlot, out var current) && current.SourceId == sourceId;
            var card = new ReasoningCardView(); reasoningCards.Add(card);
            card.root = Rect(parent, "M09Card" + slot); card.root.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            card.number = Text(card.root, "SourceNumber", "SABİT KAYNAK " + (slot + 1), 14, PageMuted); card.number.alignment = TextAnchor.UpperLeft;
            card.title = Text(card.root, "SourceTitle", resolved.Title, 22, PageInk); card.title.fontStyle = FontStyle.Bold; card.title.alignment = TextAnchor.UpperLeft;
            card.identity = Text(card.root, "SourceIdentity", resolved.SourceId + " · Gözlem", 14, PageInk); card.identity.alignment = TextAnchor.UpperLeft;
            card.photo = Rect(card.root, "ExistingEvidenceArt"); Panel(card.photo, new Color32(246, 229, 192, 255), false);
            var photo = Rect(card.photo, "Photo"); Stretch(photo); photo.offsetMin = new Vector2(6, 6); photo.offsetMax = new Vector2(-6, -6);
            var image = photo.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = resolved.Art; image.preserveAspect = true; image.raycastTarget = false;
            card.observation = Text(card.root, "FullObservation", resolved.Observation, ReadingSize(18), PageInk); card.observation.alignment = TextAnchor.MiddleLeft;
            card.caption = Text(card.root, "ExcerptCaption", "Kaynağın gözlem alanı · tam metin", 14, PageMuted); card.caption.alignment = TextAnchor.UpperLeft;
            card.grow = ReasoningButton(card.root, "M09Card" + slot + "Grow", "Büyüt", () => { if (StillCurrent()) ShowReasoningDetail(capturedSlot); }, true);
            card.source = ReasoningButton(card.root, "M09Card" + slot + "Source", "Kaynağa dön", () => { if (StillCurrent()) ReturnToReasoningSource(capturedSlot); });
            card.replace = ReasoningButton(card.root, "M09Card" + slot + "Replace", "Değiştir", () => { if (StillCurrent()) ShowReasoningSourceChoice(capturedSlot); }, false, true);
            card.remove = ReasoningButton(card.root, "M09Card" + slot + "Remove", "Kaldır", () => { if (StillCurrent()) RemoveReasoningPin(capturedSlot); }, false, true);
        }
        public bool ShowReasoningDetail(int slot)
        {
            if (!ReasoningOpen || !TryGetReasoningSource(slot, out var source)) return false;
            CancelReasoningChoice(); Clear(reasoningDetailContent); reasoningDetailHeading.text = source.Title;
            ReadingText(reasoningDetailContent, source.SourceId + " · Gözlem", false, PageMuted);
            var photo = Rect(reasoningDetailContent, "ExistingEvidenceArt"); photo.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 180;
            var image = photo.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = source.Art; image.preserveAspect = true; image.raycastTarget = false;
            ReadingText(reasoningDetailContent, source.Observation);
            ReadingText(reasoningDetailContent, "Kaynağın gözlem alanı · tam metin", false, PageMuted);
            reasoningDetailRoot.gameObject.SetActive(true); reasoningDetailRoot.SetAsLastSibling(); reasoningDetailContent.anchoredPosition = Vector2.zero; LayoutReasoningUI(); return true;
        }
        void ShowReasoningSourceChoice(int slot)
        {
            if (!TryGetReasoningSource(slot, out _)) return;
            CancelReasoningChoice(); CloseReasoningDetail(); pendingReasoningSlot = slot; RenderReasoningChoice();
        }
        void RenderReasoningChoice()
        {
            if (!ReasoningReplacementPending || !ReasoningOpen) return;
            Clear(reasoningChoiceContent); reasoningChoiceContent.anchoredPosition = Vector2.zero;
            if (!string.IsNullOrEmpty(pendingReasoningSource))
            {
                if (!TryResolveReasoningEvidence(pendingReasoningSource, out var pending)) { CancelReasoningChoice(); return; }
                reasoningChoiceHeading.text = "Hangi kaynak değişsin?";
                ReadingText(reasoningChoiceContent, pending.Title + " · " + pending.SourceId, true);
                ReadingText(reasoningChoiceContent, "İki kaynak sabit. Yeni kaynak için değişecek kartı seç.");
                for (int index = 0; index < ReasoningPinCount; index++)
                {
                    int slot = index; if (!TryGetReasoningSource(slot, out var source)) continue;
                    var b = ReadingAction(reasoningChoiceContent, (slot + 1) + " · " + source.Title, () => {
                        string id = pendingReasoningSource; if (string.IsNullOrEmpty(id)) return;
                        ReplaceReasoningPin(slot, id);
                    }); b.name = "M09ReplacementSlot" + slot;
                }
            }
            else
            {
                reasoningChoiceHeading.text = "Yeni kaynağı seç";
                bool any = false;
                foreach (var evidence in Case.evidence.Where(e => found.Contains(e.id) && !reasoning.pins.Any(p => p.sourceId == e.id)))
                {
                    if (!TryResolveReasoningEvidence(evidence.id, out _)) continue;
                    any = true; string id = evidence.id;
                    var b = ReadingAction(reasoningChoiceContent, evidence.title + " · " + id, () => {
                        int slot = pendingReasoningSlot; if (slot < 0) return; ReplaceReasoningPin(slot, id);
                    }); b.name = "M09ChooseEvidence-" + id;
                }
                if (!any) ReadingText(reasoningChoiceContent, "Sabitlenmemiş başka bir delil bulduğunda burada seçebilirsin.");
            }
            reasoningChoiceRoot.gameObject.SetActive(true); reasoningChoiceRoot.SetAsLastSibling(); LayoutReasoningUI();
        }
        static void ReasoningPlace(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
        static float ReasoningTextHeight(UnityEngine.UI.Text text, float width)
        {
            var settings = text.GetGenerationSettings(new Vector2(Mathf.Max(1, width - 20), 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            return Mathf.Ceil(text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit) + 12;
        }
        void LayoutReasoningUI()
        {
            if (!reasoningRoot) return;
            bool narrow = shell.rect.width < 700, large = Preferences != null && Preferences.largeReadingText;
            if (reasoningNarrow != narrow || reasoningLargeText != large)
            { reasoningNarrow = narrow; reasoningLargeText = large; RenderReasoning(); }
            float width = reasoningRoot.rect.width, height = reasoningRoot.rect.height;
            float margin = narrow ? 12 : 24, bw = Mathf.Min(1160, width - margin * 2), bh = Mathf.Max(100, height - 100);
            ReasoningPlace(reasoningHeading.rectTransform, margin, 4, width - margin * 2 - 82, 42);
            reasoningHeading.fontSize = narrow ? 19 : 23;
            ReasoningPlace(reasoningSubtitle.rectTransform, margin, 46, width - margin * 2, 30);
            ReasoningPlace((RectTransform)reasoningClose.transform, width - margin - 76, 6, 76, 44);
            Top(reasoningBook, 78, bw, bh); reasoningPaper.sprite = narrow ? singleFileArt : openFileArt;
            if (narrow) { SetNormalized(reasoningLeftScroll, .045f, .03f, .955f, .965f); reasoningRightScroll.gameObject.SetActive(false); }
            else { SetNormalized(reasoningLeftScroll, .065f, .065f, .47f, .935f); SetNormalized(reasoningRightScroll, .535f, .065f, .94f, .935f); reasoningRightScroll.gameObject.SetActive(true); }
            Bottom(reasoningFootnote.rectTransform, 0, width - margin * 2, 26);
            foreach (var card in reasoningCards)
            {
                float cw = ((RectTransform)card.root.parent.parent).rect.width - 8;
                if (cw < 20) continue;
                float headingHeight = Mathf.Max(36, ReasoningTextHeight(card.title, cw));
                ReasoningPlace(card.number.rectTransform, 0, 4, cw, 26);
                ReasoningPlace(card.title.rectTransform, 0, 30, cw, headingHeight);
                float bodyY = 30 + headingHeight + 30;
                ReasoningPlace(card.identity.rectTransform, 0, 30 + headingHeight, cw, 28);
                float photoWidth = Mathf.Min(narrow ? 78 : 106, cw * .26f), bodyWidth = cw - photoWidth - 12;
                float bodyHeight = Mathf.Max(photoWidth + 8, ReasoningTextHeight(card.observation, bodyWidth));
                ReasoningPlace(card.photo, 8, bodyY + 6, photoWidth, photoWidth);
                ReasoningPlace(card.observation.rectTransform, photoWidth + 12, bodyY, bodyWidth, bodyHeight);
                float actionsY = bodyY + bodyHeight + 10;
                ReasoningPlace(card.caption.rectTransform, 0, actionsY, cw, 30); actionsY += 30;
                float buttonWidth = (cw - 8) / 2;
                ReasoningPlace((RectTransform)card.grow.transform, 0, actionsY, buttonWidth, 48);
                ReasoningPlace((RectTransform)card.source.transform, buttonWidth + 8, actionsY, buttonWidth, 48);
                ReasoningPlace((RectTransform)card.replace.transform, 0, actionsY + 56, buttonWidth, 48);
                ReasoningPlace((RectTransform)card.remove.transform, buttonWidth + 8, actionsY + 56, buttonWidth, 48);
                card.root.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = actionsY + 116;
            }
            foreach (bool detail in new[] { false, true })
            {
                var panel = detail ? reasoningDetailPanel : reasoningChoicePanel;
                panel.sizeDelta = new Vector2(Mathf.Min(620, shell.rect.width - 24), Mathf.Min(detail ? 660 : 480, shell.rect.height - 24));
                var heading = detail ? reasoningDetailHeading : reasoningChoiceHeading;
                Top(heading.rectTransform, 10, panel.sizeDelta.x - 32, 60);
                Bottom((RectTransform)(detail ? reasoningDetailClose : reasoningChoiceClose).transform, 16, panel.sizeDelta.x - 32, 48);
            }
        }
    }
}
