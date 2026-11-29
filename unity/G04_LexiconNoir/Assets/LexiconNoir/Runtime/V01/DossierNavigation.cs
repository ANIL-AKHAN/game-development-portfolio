using System;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool GameMenuOpen => gameMenuRoot && gameMenuRoot.gameObject.activeSelf;
        public bool CaseSelectionOpen => caseSelectionRoot && caseSelectionRoot.gameObject.activeSelf && FrontEndOpen;
        public bool DemoAllCasesOpen { get; private set; }
        public UnityEngine.UI.Button GameMenuButton => frontMenuButton;
        public UnityEngine.UI.Button GameMenuHomeButton { get; private set; }
        public UnityEngine.UI.Button GameMenuRestartButton { get; private set; }
        public UnityEngine.UI.Button GameMenuChaptersButton { get; private set; }
        public UnityEngine.UI.Button HomeButton => GameMenuHomeButton;
        public UnityEngine.UI.Button RestartButton => GameMenuRestartButton;
        public UnityEngine.UI.Button ChaptersButton => GameMenuChaptersButton;
        public UnityEngine.UI.Button CaseSelectionBackButton { get; private set; }
        public UnityEngine.UI.Button CaseSelectionStartButton { get; private set; }
        public int SelectedCaseLevel { get; private set; } = 1;

        RectTransform gameMenuRoot, gameMenuPanel, caseSelectionRoot, caseGroups, caseViewport, caseContent, caseFooter;
        UnityEngine.UI.ScrollRect caseScroll;
        UnityEngine.UI.Text caseHeading, caseAccessLabel, caseSummary, caseDetails, caseScrollHint;
        CaseMapGraphic casePath;
        readonly UnityEngine.UI.Button[] caseButtons = new UnityEngine.UI.Button[CampaignRules.LevelCount];
        readonly UnityEngine.UI.Button[] caseGroupButtons = new UnityEngine.UI.Button[5];
        readonly CaseMapGraphic[] caseNodeGraphics = new CaseMapGraphic[CampaignRules.LevelCount];
        readonly UnityEngine.UI.Text[] caseNodeTitles = new UnityEngine.UI.Text[CampaignRules.LevelCount];
        readonly UnityEngine.UI.Text[] caseNodeStates = new UnityEngine.UI.Text[CampaignRules.LevelCount];
        Vector2 caseLayoutSize;
        int caseMapColumns;
        bool caseFocusPending, caseSelectionFromGame, navigationCommitBusy;
        const float CaseRowHeight = 154;

        public UnityEngine.UI.Button GetCaseButton(int level) => level >= 1 && level <= caseButtons.Length ? caseButtons[level - 1] : null;
        public UnityEngine.UI.Button GetCaseGroupButton(int firstLevel) => firstLevel >= 1 && firstLevel <= 41 && (firstLevel - 1) % 10 == 0 ? caseGroupButtons[(firstLevel - 1) / 10] : null;

        void InitializeNavigation()
        {
            if (caseSelectionRoot) return;
            DemoCaseAccess.Reload();
            DemoAllCasesOpen = DemoCaseAccess.AllLevelsOpen;
            SelectedCaseLevel = Case.level;
            gameMenuRoot = Rect(shell, "GameMenuOverlay");
            Stretch(gameMenuRoot);
            var outside = gameMenuRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            outside.color = new Color(0, .035f, .055f, .48f);
            var dismiss = gameMenuRoot.gameObject.AddComponent<UnityEngine.UI.Button>();
            dismiss.targetGraphic = outside; dismiss.transition = UnityEngine.UI.Selectable.Transition.None;
            dismiss.onClick.AddListener(CloseGameMenu);
            gameMenuPanel = Rect(gameMenuRoot, "GameMenuPanel", 242, 186);
            Panel(gameMenuPanel, RoomApplication.Surface);
            GameMenuHomeButton = FrontButton(gameMenuPanel, "HomeButton", "Ana menü", ShowMainMenu);
            GameMenuRestartButton = FrontButton(gameMenuPanel, "RestartButton", "Tekrar başlat", RequestRestartCase);
            GameMenuChaptersButton = FrontButton(gameMenuPanel, "ChaptersButton", "Bölümler", ShowCaseSelection);
            var menuButtons = new[] { GameMenuHomeButton, GameMenuRestartButton, GameMenuChaptersButton };
            for (int i = 0; i < menuButtons.Length; i++) Top((RectTransform)menuButtons[i].transform, 8 + i * 56, 226, 54);
            gameMenuRoot.gameObject.SetActive(false);

            caseSelectionRoot = Rect(frontSafe, "CaseSelection"); Stretch(caseSelectionRoot);
            var tint = caseSelectionRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            tint.color = new Color(.035f, .12f, .15f, .88f);
            CaseSelectionBackButton = FrontButton(caseSelectionRoot, "CaseSelectionBack", "‹ Ana menü", CloseCaseSelection);
            caseHeading = Text(caseSelectionRoot, "CaseMapHeading", "Bölümler", 30, RoomApplication.Ink);
            caseHeading.fontStyle = FontStyle.Bold; caseHeading.alignment = TextAnchor.MiddleLeft;
            caseAccessLabel = Text(caseSelectionRoot, "CaseAccess", "", 14, new Color32(195, 215, 219, 255));
            caseGroups = Rect(caseSelectionRoot, "CaseGroups");
            for (int i = 0; i < 5; i++)
            {
                int start = i * 10 + 1;
                caseGroupButtons[i] = FrontButton(caseGroups, "Cases" + start + "To" + (start + 9), start + "–" + (start + 9), () => PreviewCase(start, true));
                var groupLabel = caseGroupButtons[i].GetComponentInChildren<UnityEngine.UI.Text>();
                groupLabel.fontSize = 14; groupLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                groupLabel.rectTransform.offsetMin = new Vector2(3, 4); groupLabel.rectTransform.offsetMax = new Vector2(-3, -4);
            }

            var scrollRoot = Rect(caseSelectionRoot, "CaseMapScroll");
            caseScroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            caseScroll.horizontal = false; caseScroll.vertical = true;
            caseScroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            caseScroll.scrollSensitivity = 40; caseScroll.decelerationRate = .08f;
            caseViewport = Rect(scrollRoot, "Viewport"); Stretch(caseViewport);
            var viewportImage = caseViewport.gameObject.AddComponent<UnityEngine.UI.Image>(); viewportImage.color = Color.clear;
            caseViewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            caseContent = Rect(caseViewport, "Content");
            caseContent.anchorMin = new Vector2(0, 1); caseContent.anchorMax = Vector2.one;
            caseContent.pivot = new Vector2(.5f, 1); caseContent.anchoredPosition = Vector2.zero;
            // The serpentine grid owns its exact content height; no competing layout fitter.
            caseScroll.viewport = caseViewport; caseScroll.content = caseContent;
            var connectors = Rect(caseContent, "CaseConnections"); Stretch(connectors); connectors.pivot = new Vector2(.5f, 1);
            casePath = connectors.gameObject.AddComponent<CaseMapGraphic>(); casePath.raycastTarget = false;
            for (int i = 0; i < caseButtons.Length; i++)
            {
                int level = i + 1;
                var cell = Rect(caseContent, "Vaka" + level);
                var hit = cell.gameObject.AddComponent<UnityEngine.UI.Image>(); hit.color = Color.clear;
                var button = cell.gameObject.AddComponent<UnityEngine.UI.Button>(); caseButtons[i] = button;
                var circle = Rect(cell, "Node", 78, 78);
                var graphic = circle.gameObject.AddComponent<CaseMapGraphic>(); graphic.node = true; graphic.raycastTarget = false;
                caseNodeGraphics[i] = graphic; button.targetGraphic = graphic;
                var colors = button.colors; colors.highlightedColor = new Color(1, .96f, .86f); colors.pressedColor = new Color(.82f, .82f, .82f); colors.disabledColor = new Color(.62f, .62f, .62f); colors.fadeDuration = .08f; button.colors = colors;
                var number = Text(circle, "Number", level.ToString(), 24); number.fontStyle = FontStyle.Bold;
                var label = Text(cell, "CaseLabel", "Vaka " + level, 17); label.fontStyle = FontStyle.Bold;
                caseNodeTitles[i] = Text(cell, "CaseTitle", "", 14, new Color32(195, 215, 219, 255));
                caseNodeTitles[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                caseNodeStates[i] = Text(cell, "CaseState", "", 14);
                caseNodeStates[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                button.onClick.AddListener(() => PreviewCase(level, false));
            }
            caseScrollHint = Text(caseSelectionRoot, "ScrollHint", "Aşağı kaydır · 50 vaka", 13, new Color32(195, 215, 219, 255));
            caseScrollHint.alignment = TextAnchor.MiddleRight;
            caseFooter = Rect(caseSelectionRoot, "CaseSelectionFooter"); Panel(caseFooter, RoomApplication.Surface);
            caseSummary = Text(caseFooter, "SelectedCase", "", 22); caseSummary.fontStyle = FontStyle.Bold; caseSummary.alignment = TextAnchor.MiddleLeft;
            caseDetails = Text(caseFooter, "SelectedCaseDetails", "", 14); caseDetails.alignment = TextAnchor.MiddleLeft;
            CaseSelectionStartButton = FrontButton(caseFooter, "CaseSelectionStart", "Vakayı başlat", () => RequestCaseSelection(SelectedCaseLevel), true);
            CaseSelectionStartButton.GetComponentInChildren<UnityEngine.UI.Text>().fontSize = 19;
            caseSelectionRoot.gameObject.SetActive(false);
        }

        CaseDefinition PreviewDefinition(int level) => level == Case.level ? Case : catalog.cases.FirstOrDefault(c => c.level == level && c.id.EndsWith("-A", StringComparison.Ordinal)) ?? catalog.cases.First(c => c.level == level);
        bool IsCaseAvailable(int level) => Campaign != null && Campaign.CanSelectLevel(level, DemoAllCasesOpen);

        void FitCaseNodeTitle(int index)
        {
            var label = caseNodeTitles[index]; string fullTitle = PreviewDefinition(index + 1).title;
            float width = label.rectTransform.rect.width - 4;
            if (width <= 0) { label.text = fullTitle; return; }
            var settings = label.GetGenerationSettings(Vector2.zero);
            settings.horizontalOverflow = HorizontalWrapMode.Overflow; settings.verticalOverflow = VerticalWrapMode.Overflow;
            float Measure(string value) => label.cachedTextGeneratorForLayout.GetPreferredWidth(value, settings) / label.pixelsPerUnit;
            if (Measure(fullTitle) <= width) { label.text = fullTitle; return; }
            int length = fullTitle.Length;
            while (length > 1 && Measure(fullTitle.Substring(0, length).TrimEnd() + "…") > width) length--;
            label.text = fullTitle.Substring(0, length).TrimEnd() + "…";
        }

        public void RefreshCaseSelection()
        {
            if (!caseSelectionRoot || Campaign == null) return;
            SelectedCaseLevel = Mathf.Clamp(SelectedCaseLevel, 1, CampaignRules.LevelCount);
            for (int i = 0; i < caseButtons.Length; i++)
            {
                int level = i + 1; bool available = IsCaseAvailable(level), selected = level == SelectedCaseLevel;
                bool active = level == Case.level && Session.Outcome == CaseOutcome.Active;
                bool solved = Campaign.HasSolvedLevel(level);
                caseButtons[i].interactable = available;
                FitCaseNodeTitle(i);
                caseNodeStates[i].text = !available ? "Kilitli" : active && (frontHasEnteredGame || HasSavedProgress) ? "Aktif vaka" : solved ? "✓ Çözüldü" : "Açık";
                caseNodeStates[i].color = selected ? RoomApplication.Accent : RoomApplication.Ink;
                caseNodeGraphics[i].SetNode(selected, active && (frontHasEnteredGame || HasSavedProgress), solved, !available);
            }
            for (int i = 0; i < caseGroupButtons.Length; i++) Tint(caseGroupButtons[i], (SelectedCaseLevel - 1) / 10 == i);
            var selectedCase = PreviewDefinition(SelectedCaseLevel);
            bool canStart = IsCaseAvailable(SelectedCaseLevel);
            caseSummary.text = "Vaka " + SelectedCaseLevel + " · " + selectedCase.title;
            bool resume = SelectedCaseLevel == Case.level && Session.Outcome == CaseOutcome.Active;
            caseDetails.text = selectedCase.suspects.Length + " zanlı · " + (resume ? Session.AttemptsLeft : CampaignRules.InitialAttempts) + " tahmin hakkı";
            if (!canStart) caseDetails.text = "Önce önceki vakaları tamamla.";
            if (loadBlocked) caseDetails.text = "Önceki kayıt korunuyor; yeni vaka kaydedilemez.";
            CaseSelectionStartButton.interactable = canStart && (!loadBlocked || resume);
            CaseSelectionStartButton.GetComponentInChildren<UnityEngine.UI.Text>().text = !canStart ? "Kilitli" : loadBlocked ? "Odayı incele" : resume && (frontHasEnteredGame || HasSavedProgress) ? "Devam et" : "Vakayı başlat";
            caseAccessLabel.text = DemoAllCasesOpen ? "DEMO · 50 vakanın tamamı açık" : "İlerleme · Vaka " + Campaign.HighestUnlockedLevel + "'e kadar açık";
        }

        void PreviewCase(int level, bool focus)
        {
            if (!CaseSelectionOpen || ModalOpen || level < 1 || level > CampaignRules.LevelCount || !IsCaseAvailable(level)) return;
            SelectedCaseLevel = level; caseFocusPending |= focus;
            PlayMenuSound(); RefreshCaseSelection(); LayoutNavigation();
        }

        public void ShowCaseSelection()
        {
            if (!caseSelectionRoot || CaseSelectionOpen) return;
            if (!FrontEndOpen && !loadBlocked && !Save()) { ShowNavigationSaveFailure(ShowCaseSelection); return; }
            caseSelectionFromGame = !FrontEndOpen;
            CloseGameMenu(); CloseModal(); CloseNotebook();
            if (!FrontEndOpen) gestureWasEnabled = app.gesture.enabled;
            FrontEndRoot.gameObject.SetActive(true); FrontEndRoot.SetAsLastSibling();
            frontMain.gameObject.SetActive(false); frontOverlay.gameObject.SetActive(false);
            FrontEndPage = FrontEndView.Main;
            caseSelectionRoot.gameObject.SetActive(true); caseSelectionRoot.SetAsLastSibling();
            dossierVisibility.alpha = 0; dossierVisibility.interactable = false; dossierVisibility.blocksRaycasts = false;
            app.gesture.gameObject.SetActive(false); app.menu.SetActive(false); app.modal.SetActive(false);
            SelectedCaseLevel = Case.level; caseFocusPending = true;
            CaseSelectionBackButton.GetComponentInChildren<UnityEngine.UI.Text>().text = caseSelectionFromGame ? "‹ Oyuna dön" : "‹ Ana menü";
            RefreshCaseSelection(); LayoutFrontEnd(); PlayMenuSound();
        }

        void CloseCaseSelection()
        {
            if (!CaseSelectionOpen) return;
            if (caseSelectionFromGame) ResumeGame(); else ShowMainMenuCore(false);
        }

        public void ToggleGameMenu()
        {
            if (FrontEndOpen) return;
            if (GameMenuOpen) { CloseGameMenu(); return; }
            CloseReasoningOverlays();
            if (MechanicOpen) CloseMechanicUI();
            if (ModalOpen) return;
            gameMenuRoot.gameObject.SetActive(true); gameMenuRoot.SetAsLastSibling();
            frontMenuButton.transform.SetAsLastSibling();
            LayoutNavigation(); PlayMenuSound();
        }

        public void CloseGameMenu() { if (gameMenuRoot) gameMenuRoot.gameObject.SetActive(false); }

        bool HasInvestigationToReset() => Session.Outcome != CaseOutcome.Active || Session.AttemptsLeft != CampaignRules.InitialAttempts ||
            found.Count > 0 || notes.Count > 0 || links.Count > 0 || FoundForensicIds.Count > 0 || HintsUsed > 0 || BookOpen || ForensicMode || Page != DossierPage.CrimeScene;

        public void RequestCaseSelection(int level)
        {
            if (navigationCommitBusy || !IsCaseAvailable(level)) return;
            if (level == Case.level && Session.Outcome == CaseOutcome.Active) { ResumeGame(); return; }
            if (loadBlocked) { ShowProtectedNavigation(); return; }
            var sourceSession = Session;
            UnityEngine.Events.UnityAction proceed = () =>
            {
                if (!ReferenceEquals(sourceSession, Session)) return;
                CommitCaseSelection(level);
            };
            if (!HasInvestigationToReset()) { proceed(); return; }
            NavigationDialog("Vaka " + level + "'i başlat");
            Paragraph(modalBody, level == Case.level && Session.Outcome == CaseOutcome.Lost ?
                "Aynı bölümde farklı olay ve zanlıyla yeniden başlarsın. Deliller ve sorgu notları temizlenir, iki tahmin hakkın yenilenir. Çözülmüş vaka geçmişin korunur." :
                "Mevcut incelemenin delilleri, sorgu notları ve tahmin hakları sıfırlanır. Çözülmüş vaka geçmişin korunur.");
            Action("Vazgeç", CloseModal); Action("Vakayı başlat", proceed, true);
        }

        public void RequestRestartCase()
        {
            if (navigationCommitBusy) return;
            CloseGameMenu();
            if (loadBlocked) { ShowProtectedNavigation(); return; }
            var sourceSession = Session;
            NavigationDialog("Vaka " + Case.level + " · Tekrar başlat");
            Paragraph(modalBody, Session.Outcome == CaseOutcome.Lost ? "Aynı bölümde farklı olay ve zanlıyla yeniden başlarsın. İki tahmin hakkın olur; çözülmüş vaka geçmişin korunur." : "Bu vakanın delilleri ve sorgu notları temizlenir, iki tahmin hakkın yenilenir. Çözülmüş vaka geçmişin korunur.");
            Action("Vazgeç", CloseModal);
            Action("Tekrar başlat", () => { if (ReferenceEquals(sourceSession, Session)) CommitRestart(); }, true);
        }

        void NavigationDialog(string caption)
        {
            CloseGameMenu();
            if (FrontEndOpen) { modal.SetParent(frontSafe, false); Stretch(modal); }
            Dialog(caption); LayoutNow();
        }

        void ShowProtectedNavigation()
        {
            LastSaveSucceeded = false; NavigationDialog("Kayıt korunuyor");
            Paragraph(modalBody, "Önceki kayıt okunamadığı için üzerine yeni vaka yazılmadı. Mevcut dosyan korunuyor.");
            Action("Vazgeç", CloseModal);
        }

        void ShowNavigationSaveFailure(UnityEngine.Events.UnityAction retry)
        {
            NavigationDialog("Kayıt yazılamadı");
            Paragraph(modalBody, "Vaka değiştirilmedi. Mevcut incelemen ve önceki kayıt dosyan korunuyor.");
            Action("Vazgeç", CloseModal); Action("Tekrar dene", retry, true);
        }

        void CommitCaseSelection(int level)
        {
            if (loadBlocked || navigationCommitBusy || !IsCaseAvailable(level)) return;
            var candidate = CampaignProgress.Restore(catalog.cases, Campaign.Serialize());
            candidate.RecordOutcome(Session);
            var result = candidate.SelectLevel(level, DemoAllCasesOpen);
            if (result == CampaignSelectionResult.Resumed) { ResumeGame(); return; }
            if (result == CampaignSelectionResult.Started) CommitNewCase(candidate, () => CommitCaseSelection(level));
        }

        void CommitRestart()
        {
            if (loadBlocked || navigationCommitBusy) return;
            var candidate = CampaignProgress.Restore(catalog.cases, Campaign.Serialize());
            candidate.RecordOutcome(Session);
            if (candidate.RestartCurrentCase(true) == CampaignAdvanceResult.Advanced) CommitNewCase(candidate, CommitRestart);
        }

        bool CommitNewCase(CampaignProgress candidate, UnityEngine.Events.UnityAction retry)
        {
            if (loadBlocked || navigationCommitBusy) return false;
            navigationCommitBusy = true;
            try
            {
                var session = new CaseSession(candidate.Current);
                var data = new DossierSave
                {
                    version = 3, caseId = candidate.CurrentCaseId, mechanics = JsonUtility.ToJson(new MechanicProgress { caseId = candidate.CurrentCaseId }), reasoning = EmptyReasoningJson(candidate.Current), campaign = candidate.Serialize(), session = session.Serialize(),
                    evidence = Array.Empty<string>(), notes = Array.Empty<string>(), links = Array.Empty<string>(), forensicObservations = Array.Empty<string>(),
                    hintsUsed = 0, selected = 0, page = (int)DossierPage.CrimeScene, bookOpen = false, bookSection = 0, bookPageIndex = 0
                };
                // Persist the entire next state before altering the live investigation.
                AtomicGameFile.Write(savePath, JsonUtility.ToJson(data, true));
                LastSaveSucceeded = true; HasSavedProgress = true;
            }
            catch (Exception e)
            {
                LastSaveSucceeded = false; Debug.LogWarning("Vaka geçişi kaydedilemedi: " + e.Message);
                navigationCommitBusy = false; ShowNavigationSaveFailure(retry); return false;
            }
            navigationCommitBusy = false;
            Campaign = candidate; CloseGameMenu(); CloseModal();
            EnterCurrentCase(false); ResumeGame(false); SelectedCaseLevel = Case.level;
            return true;
        }

        public bool HandleNavigationBack()
        {
            if (HandleReasoningOverlayBack()) return true;
            if (modal && modal.gameObject.activeSelf) { CloseModal(); return true; }
            if (MechanicOpen) { CloseMechanicUI(); return true; }
            if (GameMenuOpen) { CloseGameMenu(); return true; }
            if (CaseSelectionOpen) { CloseCaseSelection(); return true; }
            if (FrontEndOpen)
            {
                if (FrontEndPage != FrontEndView.Main) CloseFrontEndOverlay();
                else if (frontHasEnteredGame) ResumeGame();
                return true;
            }
            if (NotebookOpen) { CloseNotebook(); return true; }
            if (Page != DossierPage.CrimeScene) { Navigate(DossierPage.CrimeScene); return true; }
            ToggleGameMenu(); return true;
        }

        void LayoutNavigation()
        {
            if (!caseSelectionRoot) return;
            gameMenuPanel.anchorMin = gameMenuPanel.anchorMax = new Vector2(0, 1);
            gameMenuPanel.pivot = new Vector2(0, 1); gameMenuPanel.anchoredPosition = new Vector2(12, -68);
            float w = frontSafe.rect.width, h = frontSafe.rect.height;
            if (w < 1 || h < 1) return;
            bool narrow = w < 540;
            float margin = narrow ? 12 : 24, footerHeight = narrow ? 164 : 100;
            Top((RectTransform)CaseSelectionBackButton.transform, 18, narrow ? 112 : 126, 48);
            var back = (RectTransform)CaseSelectionBackButton.transform;
            back.anchorMin = back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, 1); back.anchoredPosition = new Vector2(margin, -18);
            Top(caseHeading.rectTransform, 17, narrow ? w - 152 : 280, 50);
            caseHeading.rectTransform.anchorMin = caseHeading.rectTransform.anchorMax = new Vector2(0, 1);
            caseHeading.rectTransform.pivot = new Vector2(0, 1); caseHeading.rectTransform.anchoredPosition = new Vector2(narrow ? 140 : 172, -17);
            caseHeading.fontSize = narrow ? 25 : 30;
            Top(caseAccessLabel.rectTransform, narrow ? 73 : 22, narrow ? w - 24 : Mathf.Min(350, w - 470), 36);
            if (!narrow) caseAccessLabel.rectTransform.anchoredPosition = new Vector2(w / 2 - caseAccessLabel.rectTransform.sizeDelta.x / 2 - margin, -22);
            Top(caseGroups, narrow ? 116 : 88, Mathf.Min(w - margin * 2, 630), 48);
            float groupWidth = (caseGroups.rect.width - 32) / 5;
            for (int i = 0; i < 5; i++)
            {
                var r = (RectTransform)caseGroupButtons[i].transform; Top(r, 0, groupWidth, 48);
                r.anchoredPosition = new Vector2((i - 2) * (groupWidth + 8), 0);
            }
            var scroll = (RectTransform)caseScroll.transform;
            scroll.anchorMin = Vector2.zero; scroll.anchorMax = Vector2.one;
            float contentWidth = Mathf.Min(w - margin * 2, 1280);
            float side = (w - contentWidth) / 2;
            scroll.offsetMin = new Vector2(side, footerHeight + 24); scroll.offsetMax = new Vector2(-side, -(narrow ? 180 : 150));
            Bottom(caseScrollHint.rectTransform, footerHeight + 2, w - margin * 2, 22);
            Bottom(caseFooter, 0, w, footerHeight);
            float summaryWidth = narrow ? w - 28 : w - Mathf.Min(260, w * .31f) - 56;
            Top(caseSummary.rectTransform, narrow ? 7 : 12, summaryWidth, narrow ? 50 : 40);
            caseSummary.rectTransform.anchoredPosition += new Vector2(narrow ? 0 : -(w - summaryWidth) / 2 + margin, 0);
            caseSummary.fontSize = narrow ? 19 : 22;
            Top(caseDetails.rectTransform, narrow ? 57 : 54, summaryWidth, 28);
            caseDetails.rectTransform.anchoredPosition = new Vector2(caseSummary.rectTransform.anchoredPosition.x, narrow ? -57 : -54);
            var start = (RectTransform)CaseSelectionStartButton.transform;
            Bottom(start, narrow ? 14 : 22, narrow ? w - 28 : Mathf.Min(260, w * .31f), 56);
            if (!narrow) start.anchoredPosition = new Vector2(w / 2 - start.rect.width / 2 - margin, 22);

            int columns = narrow ? 3 : 5;
            var size = new Vector2(w, h);
            if (size != caseLayoutSize || columns != caseMapColumns)
            {
                caseLayoutSize = size; caseMapColumns = columns;
                int rows = Mathf.CeilToInt(caseButtons.Length / (float)columns);
                caseContent.sizeDelta = new Vector2(0, rows * CaseRowHeight + 16);
                float cellWidth = contentWidth / columns;
                var points = new Vector2[caseButtons.Length];
                for (int i = 0; i < caseButtons.Length; i++)
                {
                    int row = i / columns, column = i % columns; if (row % 2 == 1) column = columns - 1 - column;
                    var cell = (RectTransform)caseButtons[i].transform;
                    cell.anchorMin = cell.anchorMax = new Vector2(0, 1); cell.pivot = new Vector2(.5f, 1);
                    cell.sizeDelta = new Vector2(cellWidth - 8, CaseRowHeight - 8);
                    cell.anchoredPosition = new Vector2((column + .5f) * cellWidth, -row * CaseRowHeight - 6);
                    Top((RectTransform)cell.Find("Node"), 0, 78, 78);
                    Top((RectTransform)cell.Find("CaseLabel"), 80, cellWidth - 8, 24);
                    Top(caseNodeTitles[i].rectTransform, 104, cellWidth - 24, 20);
                    Top(caseNodeStates[i].rectTransform, 126, cellWidth - 24, 20);
                    FitCaseNodeTitle(i);
                    points[i] = new Vector2((column + .5f) * cellWidth - contentWidth / 2, -row * CaseRowHeight - 45);
                }
                casePath.SetPath(points); caseFocusPending = true;
            }
            if (CaseSelectionOpen && caseFocusPending)
            {
                caseFocusPending = false;
                float rowTop = ((SelectedCaseLevel - 1) / columns) * CaseRowHeight;
                float max = Mathf.Max(0, caseContent.rect.height - caseViewport.rect.height);
                caseScroll.StopMovement();
                caseContent.anchoredPosition = new Vector2(0, Mathf.Clamp(rowTop - (caseViewport.rect.height - CaseRowHeight) / 2, 0, max));
            }
        }
    }
}
