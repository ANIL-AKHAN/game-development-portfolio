using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        RectTransform mechanicOverlay, mechanicFrame, mechanicSourceViewport, mechanicWorkViewport, mechanicSources, mechanicWork, mechanicFooter;
        UnityEngine.UI.Text mechanicHeading, mechanicStatus;
        UnityEngine.UI.Button mechanicSourceTab, mechanicWorkTab, mechanicCloseButton, mechanicCheckButton, mechanicResetButton;
        readonly Dictionary<string, UnityEngine.UI.Button> mechanicButtons = new Dictionary<string, UnityEngine.UI.Button>();
        bool mechanicNarrow, mechanicShowSources, mechanicLarge;
        string mechanicExpandedEvidence;
        public bool MechanicOpen => mechanicOverlay && mechanicOverlay.gameObject.activeSelf;
        public IReadOnlyDictionary<string, UnityEngine.UI.Button> MechanicButtons => mechanicButtons;
        public UnityEngine.UI.Button GetMechanicButton(string command) => command != null && mechanicButtons.TryGetValue(command, out var result) ? result : null;
        public RectTransform MechanicFrame => mechanicFrame;
        public string MechanicVisibleText => MechanicOpen ? VisibleReadingText(mechanicSources, mechanicWork) : "";
        public void OpenMechanic()
        {
            if (!MechanicInputReady) return;
            if (ActiveMechanic.kind == 6)
            {
                int person = Array.FindIndex(Case.suspects, p => p.id == ActiveMechanic.suspectId);
                if (person >= 0 && Selected != person) SelectSuspect(person);
                Navigate(DossierPage.Interrogation, false);
            }
            CloseNotebook(); CloseModal(); CloseGameMenu();
            if (!mechanicOverlay) BuildMechanicUI();
            mechanicShowSources = false; mechanicOverlay.gameObject.SetActive(true); mechanicOverlay.SetAsLastSibling();
            RenderMechanic(); LayoutMechanicsUI();
        }
        public void CloseMechanicUI() { if (mechanicOverlay) mechanicOverlay.gameObject.SetActive(false); }
        void BuildMechanicUI()
        {
            mechanicOverlay = Rect(shell, "MechanicOverlay"); Stretch(mechanicOverlay); mechanicOverlay.offsetMin = new Vector2(0, 66); mechanicOverlay.offsetMax = new Vector2(0, -76); Panel(mechanicOverlay, new Color32(4, 17, 26, 236));
            mechanicFrame = Rect(mechanicOverlay, "MechanicFileFrame");
            var paper = mechanicFrame.gameObject.AddComponent<UnityEngine.UI.Image>(); paper.sprite = openFileArt; paper.color = Color.white; paper.raycastTarget = false;
            mechanicHeading = Text(mechanicOverlay, "MechanicTitle", "", 22, Paper); mechanicHeading.alignment = TextAnchor.MiddleLeft;
            mechanicCloseButton = Button(mechanicOverlay, "Mechanic_close", "Kapat", 88, 46); mechanicCloseButton.onClick.AddListener(CloseMechanicUI);
            mechanicSources = ReadingScroll(mechanicFrame, "MechanicSources", out var sourceView); mechanicSourceViewport = (RectTransform)sourceView.parent;
            mechanicWork = ReadingScroll(mechanicFrame, "MechanicWork", out var workView); mechanicWorkViewport = (RectTransform)workView.parent;
            mechanicSourceTab = Button(mechanicOverlay, "Mechanic_sources", "Kaynaklar", 130, 44); mechanicSourceTab.onClick.AddListener(() => { mechanicShowSources = true; LayoutMechanicsUI(); });
            mechanicWorkTab = Button(mechanicOverlay, "Mechanic_work", "Çalışma", 130, 44); mechanicWorkTab.onClick.AddListener(() => { mechanicShowSources = false; LayoutMechanicsUI(); });
            mechanicFooter = Rect(mechanicOverlay, "MechanicFooter"); Panel(mechanicFooter, new Color32(10, 37, 48, 250), false);
            mechanicStatus = Text(mechanicFooter, "MechanicFeedback", "", 14, Paper); mechanicStatus.alignment = TextAnchor.UpperLeft; mechanicStatus.verticalOverflow = VerticalWrapMode.Overflow;
            mechanicResetButton = Button(mechanicFooter, "Mechanic_reset", "Sıfırla", 112, 48); mechanicResetButton.onClick.AddListener(ResetMechanicAnswers);
            mechanicCheckButton = Button(mechanicFooter, "Mechanic_check", "Kaynakla kontrol et", 220, 48, true); mechanicCheckButton.onClick.AddListener(() => EvaluateMechanic());
            mechanicOverlay.gameObject.SetActive(false);
        }
        public void LayoutMechanicsUI()
        {
            if (!MechanicOpen) return;
            float w = mechanicOverlay.rect.width, h = mechanicOverlay.rect.height; bool narrow = w < 700;
            bool large = Preferences != null && Preferences.largeReadingText;
            bool changed = mechanicNarrow != narrow || mechanicLarge != large;
            mechanicNarrow = narrow; mechanicLarge = large;
            float footerHeight = narrow ? (large ? 182 : 156) : (large ? 146 : 122);
            Top(mechanicHeading.rectTransform, 14, w - 132, 58); mechanicHeading.rectTransform.anchoredPosition += new Vector2(-46, 0); mechanicHeading.fontSize = ReadingSize(narrow ? 17 : 22);
            Top((RectTransform)mechanicCloseButton.transform, 18, 88, 46); mechanicCloseButton.GetComponent<RectTransform>().anchoredPosition += new Vector2(w * .5f - 56, 0);
            bool interview = ActiveMechanic.kind == 6;
            mechanicOverlay.GetComponent<UnityEngine.UI.Image>().color = interview ? new Color(0, .02f, .03f, .07f) : new Color32(4, 17, 26, 236);
            Stretch(mechanicFrame); mechanicFrame.offsetMin = new Vector2(narrow ? 6 : 12, footerHeight + 4); mechanicFrame.offsetMax = new Vector2(narrow ? -6 : -12, interview ? -Mathf.Max(narrow ? 210 : 170, h * .40f) : narrow ? -112 : -78);
            mechanicFrame.GetComponent<UnityEngine.UI.Image>().sprite = narrow ? singleFileArt : openFileArt;
            Bottom(mechanicFooter, 0, w, footerHeight);
            Top(mechanicStatus.rectTransform, 10, w - 32, footerHeight - 72); mechanicStatus.fontSize = ReadingSize(14);
            Bottom((RectTransform)mechanicResetButton.transform, 10, narrow ? 98 : 136, 48); mechanicResetButton.GetComponent<RectTransform>().anchoredPosition += new Vector2(-Mathf.Min(w * .28f, 200), 0);
            Bottom((RectTransform)mechanicCheckButton.transform, 10, Mathf.Min(narrow ? w - 140 : 300, 300), 48); mechanicCheckButton.GetComponent<RectTransform>().anchoredPosition += new Vector2(narrow ? 50 : 100, 0);
            mechanicSourceTab.gameObject.SetActive(narrow); mechanicWorkTab.gameObject.SetActive(narrow);
            Top((RectTransform)mechanicSourceTab.transform, 72, (w - 36) * .5f, 40); mechanicSourceTab.GetComponent<RectTransform>().anchoredPosition += new Vector2(-(w - 24) * .25f, 0);
            Top((RectTransform)mechanicWorkTab.transform, 72, (w - 36) * .5f, 40); mechanicWorkTab.GetComponent<RectTransform>().anchoredPosition += new Vector2((w - 24) * .25f, 0);
            Tint(mechanicSourceTab, mechanicShowSources); Tint(mechanicWorkTab, !mechanicShowSources);
            if (narrow)
            {
                SetNormalized(mechanicSourceViewport, .065f, .06f, .935f, .94f); SetNormalized(mechanicWorkViewport, .065f, .06f, .935f, .94f);
                mechanicSourceViewport.gameObject.SetActive(mechanicShowSources); mechanicWorkViewport.gameObject.SetActive(!mechanicShowSources);
            }
            else
            {
                SetNormalized(mechanicSourceViewport, .065f, .10f, .455f, .90f); SetNormalized(mechanicWorkViewport, .545f, .10f, .935f, .90f);
                mechanicSourceViewport.gameObject.SetActive(true); mechanicWorkViewport.gameObject.SetActive(true);
            }
            if (changed) RenderMechanic();
        }
        UnityEngine.UI.Button MechanicAction(Transform parent, string command, string label, Action action, bool selected = false, bool available = true)
        {
            var button = ReadingAction(parent, label, () => action()); button.name = "Mechanic_" + command;
            button.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = ReadingSize(48); button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize = ReadingSize(15);
            button.interactable = available && (!MechanicCompleted || command.StartsWith("read:", StringComparison.Ordinal) || command == "record-interview"); Tint(button, selected); mechanicButtons[command] = button; return button;
        }
        string MechanicLabel(string id) => ActiveMechanic.items.FirstOrDefault(i => i.id == id)?.label ?? Case.evidence.FirstOrDefault(e => e.id == id)?.title ?? id;
        void RenderMechanic()
        {
            if (!MechanicOpen || !MechanicEnabled) return;
            var workPosition = mechanicWork.anchoredPosition; var sourcePosition = mechanicSources.anchoredPosition;
            Clear(mechanicSources); Clear(mechanicWork); mechanicButtons.Clear();
            mechanicButtons["close"] = mechanicCloseButton; mechanicButtons["check"] = mechanicCheckButton; mechanicButtons["reset"] = mechanicResetButton;
            mechanicButtons["sources"] = mechanicSourceTab; mechanicButtons["work"] = mechanicWorkTab;
            mechanicHeading.text = ActiveMechanic.title;
            mechanicStatus.text = !string.IsNullOrEmpty(MechanicFeedback) ? MechanicFeedback : MechanicCompleted ? "✓ " + MechanicConclusion : "Çalışma notları kaydedilir. Deneme ve geri alma tahmin hakkı tüketmez.";
            ReadingText(mechanicSources, "Kaynak dosyası", true);
            foreach (string id in ActiveMechanic.requiredEvidenceIds)
            {
                var evidence = Case.evidence.First(e => e.id == id); bool available = found.Contains(id);
                MechanicAction(mechanicSources, "read:" + id, (available ? "✓ " : "○ ") + evidence.title, () => { mechanicExpandedEvidence = mechanicExpandedEvidence == id ? null : id; RenderMechanic(); }, mechanicExpandedEvidence == id, available);
                if (!available) { ReadingText(mechanicSources, "Olay yerinde henüz kaydedilmedi.", false, PageMuted); continue; }
                if (mechanicExpandedEvidence == id)
                {
                    var photo = Rect(mechanicSources, "SourcePhoto_" + id); photo.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 126;
                    var image = photo.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = GetEvidenceArt(Array.FindIndex(Case.evidence, e => e.id == id)); image.preserveAspect = true; image.raycastTarget = false;
                    ReadingText(mechanicSources, evidence.observation);
                    var readout = Narrative.evidenceReadouts?.FirstOrDefault(r => r.evidenceId == id);
                    if (readout != null && HasAll(readout.requiredEvidenceIds)) ReadingText(mechanicSources, readout.recordText);
                }
            }
            foreach (string key in ActiveMechanic.requiredNoteKeys)
            {
                string personId = key.Split('|')[0]; var person = Case.suspects.First(p => p.id == personId); bool available = notes.Contains(key);
                ReadingText(mechanicSources, (available ? "✓ " : "○ ") + person.name + " · olay saati ifadesi");
                if (!available) MechanicAction(mechanicSources, "interview:" + personId, "Bu kişiyi sorgula", () => { CloseMechanicUI(); SelectSuspect(Array.FindIndex(Case.suspects, s => s.id == personId)); Navigate(DossierPage.Interrogation); });
            }
            if (MechanicSourcesReady) { ReadingText(mechanicSources, "Ayrıntı dökümü", true); ReadingText(mechanicSources, ActiveMechanic.supplement); }
            else ReadingText(mechanicSources, "Ayrıntı dökümü bütün kaynaklar ve gerekli ifade kaydı tamamlandığında açılır. İnceleme masası kaynaklar tamamlanınca kullanılabilir.", false, PageMuted);
            ReadingText(mechanicWork, ActiveMechanic.instruction, true);
            if (!MechanicSourcesReady) ReadingText(mechanicWork, "Kaynaklar: " + ActiveMechanic.requiredEvidenceIds.Count(found.Contains) + "/" + ActiveMechanic.requiredEvidenceIds.Length + (ActiveMechanic.requiredNoteKeys.Length > 0 ? " · İfade: " + ActiveMechanic.requiredNoteKeys.Count(notes.Contains) + "/" + ActiveMechanic.requiredNoteKeys.Length : ""), false, PageMuted);
            if (!MechanicSourcesReady)
            {
                ReadingText(mechanicWork, "Önce kaynağı tamamla", true);
                ReadingText(mechanicWork, "Kaynaklar sekmesinden bulunan delilleri okuyabilir, olay yerinden kalan delilleri kaydedebilir ve gerekli sorgu ifadesini alabilirsin.");
                MechanicAction(mechanicWork, "scene", "Olay yerine dön", () => { CloseMechanicUI(); Navigate(DossierPage.CrimeScene); });
            }
            else switch (ActiveMechanic.kind)
            {
                case 1: RenderMechanicRelations(); break;
                case 2: RenderMechanicAlignment(); break;
                case 3: RenderMechanicRoute(); break;
                case 4: RenderMechanicDocuments(); break;
                case 5: RenderMechanicWeights(); break;
                case 6: RenderMechanicStatement(); break;
                case 7: RenderMechanicModel(); break;
                case 8: RenderMechanicMatrix(); break;
            }
            if (MechanicCompleted)
            {
                ReadingText(mechanicWork, "✓ İnceleme sonucu", true); ReadingText(mechanicWork, MechanicConclusion);
                ReadingText(mechanicWork, "Doğrulanmış çalışma dosyada korunur.", false, PageMuted);
                if (ActiveMechanic.kind == 6)
                {
                    var question = DepthDefinition?.contradictions?.FirstOrDefault(q => q.suspectId == ActiveMechanic.suspectId);
                    if (question != null) { string id = question.id; MechanicAction(mechanicWork, "record-interview", "İfadeyi deftere kaydet", () => { CloseMechanicUI(); AskDepthContradiction(id); }); }
                }
            }
            mechanicResetButton.interactable = MechanicSourcesReady && !MechanicCompleted;
            mechanicCheckButton.GetComponentInChildren<UnityEngine.UI.Text>().text = MechanicCompleted ? "✓ Kaydedildi" : "Kaynakla kontrol et";
            mechanicWork.anchoredPosition = workPosition; mechanicSources.anchoredPosition = sourcePosition;
        }
        void RenderMechanicRelations()
        {
            AddMechanicDiagram(mechanicWork, 1, 150);
            foreach (var link in mechanicProgress.links) { var parts = link.Split('|'); ReadingText(mechanicWork, MechanicLabel(parts[0]) + " → " + MechanicLabel(parts[1])); }
            ReadingText(mechanicWork, "1 · Önce kartını seç", true);
            foreach (var item in ActiveMechanic.items)
            {
                string id = item.id;
                MechanicAction(mechanicWork, "source:" + id, item.label, () => SelectMechanicSource(id), mechanicProgress.selectedSource == id, MechanicItemAvailable(id));
            }
            if (string.IsNullOrEmpty(mechanicProgress.selectedSource)) return;
            ReadingText(mechanicWork, "2 · Sonra kartına bağla", true);
            foreach (var item in ActiveMechanic.items.Where(i => i.id != mechanicProgress.selectedSource))
            {
                string id = item.id; string from = mechanicProgress.selectedSource;
                MechanicAction(mechanicWork, "link:" + id, "→ " + item.label, () => SetMechanicLink(from, id), mechanicProgress.links.Contains(from + "|" + id), MechanicItemAvailable(id));
            }
        }
        void RenderMechanicAlignment()
        {
            AddMechanicDiagram(mechanicWork, 2, 210);
            ReadingText(mechanicWork, "Konum " + mechanicProgress.offset + " · Dönüş " + mechanicProgress.quarterTurns * 90 + "°", true);
            var s = mechanicProgress;
            MechanicRow(mechanicWork, new[] { "align:left", "align:right", "rotate:left", "rotate:right" }, new[] { "← 5", "5 →", "↶ 90°", "90° ↷" }, new Action[] { () => SetMechanicAlignment(Math.Max(-50, s.offset - 5), s.quarterTurns), () => SetMechanicAlignment(Math.Min(50, s.offset + 5), s.quarterTurns), () => SetMechanicAlignment(s.offset, (s.quarterTurns + 3) % 4), () => SetMechanicAlignment(s.offset, (s.quarterTurns + 1) % 4) });
            ReadingText(mechanicWork, "Delik işareti", true);
            MechanicRow(mechanicWork, new[] { "hole:0", "hole:1" }, new[] { "İlk merkez", "Ayrı merkez" }, new Action[] { () => MarkMechanicHole(0), () => MarkMechanicHole(1) });
            ReadingText(mechanicWork, "Fark hangi kayda ait?", true);
            foreach (var evidence in Case.evidence) { string id = evidence.id; MechanicAction(mechanicWork, "reason:" + id, evidence.title, () => ToggleMechanicReason(id), s.reasons.Contains(id), found.Contains(id)); }
        }
        void RenderMechanicRoute()
        {
            AddMechanicDiagram(mechanicWork, 3, 180);
            ReadingText(mechanicWork, mechanicProgress.route.Length == 0 ? "Rota boş · başlangıç düğümünü seç" : string.Join(" → ", mechanicProgress.route.Select(MechanicLabel)), true);
            foreach (var item in ActiveMechanic.items)
            {
                string id = item.id; int index = Array.IndexOf(mechanicProgress.route, id);
                MechanicAction(mechanicWork, "route:" + id, (index < 0 ? "○ " : (index + 1) + " · ") + item.label + " · " + item.evidenceId.Split('-').Last(), () => AppendMechanicRoute(id), index >= 0, MechanicItemAvailable(id) && index < 0 && mechanicProgress.route.Length < 3);
            }
            MechanicAction(mechanicWork, "undo", "Son düğümü geri al", () => UndoMechanicRoute(), false, mechanicProgress.route.Length > 0);
        }
        void RenderMechanicDocuments()
        {
            AddMechanicDiagram(mechanicWork, 4, 150);
            foreach (var item in ActiveMechanic.items.Where(i => i.id.StartsWith("project-", StringComparison.Ordinal)))
            {
                string id = item.id; MechanicAction(mechanicWork, "document:" + id, item.label + "\n" + item.text, () => SelectMechanicDocument(id), mechanicProgress.documentId == id, MechanicItemAvailable(id));
            }
            ReadingText(mechanicWork, "Seçilen alanın bağlamı", true);
            foreach (var item in ActiveMechanic.items.Where(i => !i.id.StartsWith("project-", StringComparison.Ordinal)))
            {
                string id = item.id; MechanicAction(mechanicWork, "context:" + id, item.label, () => SelectMechanicContext(id), mechanicProgress.contextId == id, MechanicItemAvailable(id));
            }
        }
        void RenderMechanicWeights()
        {
            AddMechanicDiagram(mechanicWork, 5, 120);
            ReadingText(mechanicWork, ActiveMechanic.values[0] + " − " + ActiveMechanic.values[1] + " = " + mechanicProgress.numeric + " kg", true);
            MechanicRow(mechanicWork, new[] { "numeric:minus", "numeric:plus" }, new[] { "− 1 kg", "+ 1 kg" }, new Action[] { () => SetMechanicNumeric(Math.Max(-99, mechanicProgress.numeric - 1)), () => SetMechanicNumeric(Math.Min(99, mechanicProgress.numeric + 1)) });
            ReadingText(mechanicWork, "Sayı fişini kayıtla ilişkilendir", true);
            foreach (var item in ActiveMechanic.items.Where(i => i.id != "difference"))
            {
                string id = item.id; MechanicAction(mechanicWork, "link:" + id, item.label, () => SetMechanicLink("difference", id), mechanicProgress.links.Contains("difference|" + id), MechanicItemAvailable(id));
            }
        }
        void RenderMechanicStatement()
        {
            var person = Case.suspects.First(p => p.id == ActiveMechanic.suspectId);
            ReadingText(mechanicWork, person.name + " · İfade", true);
            foreach (var item in ActiveMechanic.items.Where(i => i.id.StartsWith("claim-", StringComparison.Ordinal)))
            {
                string id = item.id; MechanicAction(mechanicWork, "sentence:" + id, item.label, () => SelectMechanicSentence(id), mechanicProgress.sentenceId == id, MechanicItemAvailable(id));
            }
            ReadingText(mechanicWork, "Cümleyi sınayan iki kayıt", true);
            foreach (var evidence in Case.evidence) { string id = evidence.id; MechanicAction(mechanicWork, "reason:" + id, evidence.title, () => ToggleMechanicReason(id), mechanicProgress.reasons.Contains(id), found.Contains(id)); }
        }
        void RenderMechanicModel()
        {
            AddMechanicDiagram(mechanicWork, 7, 160);
            ReadingText(mechanicWork, "Bulunan kayıt: Şebeke VAR · Motor DURMUŞ", true);
            MechanicAction(mechanicWork, "strip:0", "Şeridi serbest bırak", () => SetMechanicStrip(0), mechanicProgress.strip == 0, found.Contains(ActiveMechanic.reasonEvidenceIds[0]));
            MechanicAction(mechanicWork, "strip:1", "Şeridi kontağa yerleştir", () => SetMechanicStrip(1), mechanicProgress.strip == 1, found.Contains(ActiveMechanic.reasonEvidenceIds[0]));
            MechanicAction(mechanicWork, "experiment", "Modeli çalıştır", () => RunMechanicExperiment(), false, mechanicProgress.strip >= 0 && MechanicSourcesReady);
            if ((mechanicProgress.experiments & 1) != 0) ReadingText(mechanicWork, "Serbest deney: " + MechanicRules.ModelResult(0));
            if ((mechanicProgress.experiments & 2) != 0) ReadingText(mechanicWork, "Kontak deneyi: " + MechanicRules.ModelResult(1));
            ReadingText(mechanicWork, "İki deneyi üret; gerçek kayda uyan konumu seçip kontrol et. Bu bir kâğıt modelidir.", false, PageMuted);
        }
        void RenderMechanicMatrix()
        {
            foreach (string evidenceId in ActiveMechanic.reasonEvidenceIds)
            {
                var evidence = Case.evidence.First(e => e.id == evidenceId);
                if (found.Contains(evidenceId)) ReadingText(mechanicSources, evidence.title + " · kaynak kapsamındaki kişiler\n" + string.Join(", ", Case.suspects.Where(p => evidence.matchingSuspectIds.Contains(p.id)).Select(p => p.name)), true);
            }
            ReadingText(mechanicWork, "? İncelenmedi · ✓ Eşleşir · × Eşleşmez\nHer hücreye dokunarak durumu değiştir.", false, PageMuted);
            foreach (var person in Case.suspects)
            {
                ReadingText(mechanicWork, person.name, true);
                string personId = person.id;
                var ids = ActiveMechanic.reasonEvidenceIds;
                var commands = ids.Select(id => "cell:" + personId + ":" + id).ToArray();
                var values = ids.Select(id => mechanicProgress.matrix.FirstOrDefault(c => c.personId == personId && c.evidenceId == id)?.value ?? 0).ToArray();
                var labels = ids.Select((id, i) => id.Split('-').Last() + " · " + (values[i] == 0 ? "?" : values[i] > 0 ? "✓" : "×")).ToArray();
                var actions = ids.Select((id, i) => (Action)(() => SetMechanicMatrix(personId, id, values[i] == 0 ? 1 : values[i] == 1 ? -1 : 0))).ToArray();
                MechanicRow(mechanicWork, commands, labels, actions, ids.All(found.Contains));
            }
        }
        void MechanicRow(Transform parent, string[] commands, string[] labels, Action[] actions, bool available = true)
        {
            var row = Rect(parent, "MechanicControlRow"); row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = ReadingSize(48);
            var layout = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); layout.spacing = 6; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true;
            for (int i = 0; i < commands.Length; i++) { var b = MechanicAction(row, commands[i], labels[i], actions[i], false, available); b.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1; b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize = ReadingSize(commands.Length > 2 ? 13 : 15); }
        }
        void AddMechanicDiagram(Transform parent, int kind, float height)
        {
            var root = Rect(parent, "MechanicVectorDiagram_" + kind); root.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            root.gameObject.AddComponent<CanvasRenderer>();
            var graphic = root.gameObject.AddComponent<MechanicDiagramGraphic>(); graphic.kind = kind; graphic.offset = mechanicProgress.offset; graphic.turns = mechanicProgress.quarterTurns; graphic.markedHole = mechanicProgress.markedHole; graphic.strip = mechanicProgress.strip; graphic.route = mechanicProgress.route;
            graphic.values = ActiveMechanic.values; graphic.raycastTarget = false; graphic.SetVerticesDirty();
        }
    }
}
