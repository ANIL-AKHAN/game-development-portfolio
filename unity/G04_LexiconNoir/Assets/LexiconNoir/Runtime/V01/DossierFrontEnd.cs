using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public enum FrontEndView { Main, Settings, Help }

    public sealed partial class DossierShell
    {
        public RectTransform FrontEndRoot { get; private set; }
        public RectTransform FrontEndPanel { get; private set; }
        public Button FrontEndPlayButton { get; private set; }
        public Button FrontEndSettingsButton { get; private set; }
        public bool FrontEndOpen => FrontEndRoot && FrontEndRoot.gameObject.activeSelf;
        public FrontEndView FrontEndPage { get; private set; }
        public GamePreferences Preferences { get; private set; }
        public string SettingsPath { get; private set; }
        public bool HasSavedProgress { get; private set; }

        RectTransform frontSafe, frontMain, frontActions, frontLogo, frontOverlay, frontOverlayContent;
        Image frontBackground;
        Text frontStatus, frontFallbackTitle, frontPanelTitle, frontSettingsStatus;
        Button frontHelpButton, frontBackButton, frontMenuButton, frontSoundButton, frontTextButton;
        CanvasGroup dossierVisibility;
        bool frontHasEnteredGame, gestureWasEnabled;
        float nextReadabilityRefresh;
        readonly Dictionary<Text, int> readingFontSizes = new Dictionary<Text, int>();
        readonly List<Sprite> frontOwnedSprites = new List<Sprite>();

        public void InitializeFrontEnd()
        {
            if (FrontEndRoot) return;
            if (!app) app = GetComponent<RoomApplication>();
            if (!shell) return;
            HasSavedProgress = !loadBlocked && !string.IsNullOrEmpty(savePath) && File.Exists(savePath);
            SettingsPath = Path.Combine(Path.GetDirectoryName(savePath), "lexicon-settings-v01.json");
            Preferences = GamePreferences.Read(SettingsPath);
            ApplySoundPreference();
            dossierVisibility = shell.GetComponent<CanvasGroup>();
            if (!dossierVisibility) dossierVisibility = shell.gameObject.AddComponent<CanvasGroup>();
            FrontEndRoot = Rect(transform, "FrontEnd");
            Stretch(FrontEndRoot);
            var backdrop = Rect(FrontEndRoot, "MenuDesk");
            frontBackground = backdrop.gameObject.AddComponent<Image>();
            frontBackground.sprite = FrontSprite("FrontEnd/MenuDesk");
            frontBackground.color = frontBackground.sprite ? Color.white : RoomApplication.Surface;
            frontBackground.raycastTarget = true;

            frontSafe = Rect(FrontEndRoot, "SafeArea");
            Stretch(frontSafe);
            frontMain = Rect(frontSafe, "MainMenu");
            Stretch(frontMain);
            frontLogo = Rect(frontMain, "Logo");
            var logo = frontLogo.gameObject.AddComponent<Image>();
            logo.sprite = FrontSprite("FrontEnd/Logo");
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            logo.enabled = logo.sprite;
            if (!logo.sprite)
            {
                frontFallbackTitle = Text(frontLogo, "Title", "LEXICON\nNOIR", 56, RoomApplication.Ink);
                frontFallbackTitle.fontStyle = FontStyle.Bold;
            }
            frontStatus = Text(frontMain, "Progress", "", 17, RoomApplication.Ink);
            var statusShadow = frontStatus.gameObject.AddComponent<Shadow>();
            statusShadow.effectColor = new Color(0, .08f, .1f, .9f);
            statusShadow.effectDistance = new Vector2(1, -1);
            frontActions = Rect(frontMain, "Actions");
            FrontEndPlayButton = FrontButton(frontActions, "PlayOrContinue", "OYNA", PlayOrContinue, true);
            FrontEndSettingsButton = FrontButton(frontActions, "Settings", "AYARLAR", ShowSettings);
            frontHelpButton = FrontButton(frontActions, "HowToPlay", "NASIL OYNANIR", ShowHowToPlay);

            frontOverlay = Rect(frontSafe, "Overlay");
            Stretch(frontOverlay);
            var dim = frontOverlay.gameObject.AddComponent<Image>();
            dim.color = new Color(.02f, .08f, .1f, .55f);
            FrontEndPanel = Rect(frontOverlay, "Panel", 530, 450);
            Panel(FrontEndPanel, RoomApplication.Surface);
            var border = FrontEndPanel.gameObject.AddComponent<Outline>();
            border.effectColor = RoomApplication.Accent;
            border.effectDistance = new Vector2(2, -2);
            frontPanelTitle = Text(FrontEndPanel, "Heading", "", 26, RoomApplication.Accent);
            frontPanelTitle.fontStyle = FontStyle.Bold;

            var scrollRoot = Rect(FrontEndPanel, "Scroll");
            Stretch(scrollRoot);
            scrollRoot.offsetMin = new Vector2(18, 82);
            scrollRoot.offsetMax = new Vector2(-18, -76);
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect(scrollRoot, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            frontOverlayContent = Rect(viewport, "Content");
            frontOverlayContent.anchorMin = new Vector2(0, 1);
            frontOverlayContent.anchorMax = Vector2.one;
            frontOverlayContent.pivot = new Vector2(.5f, 1);
            frontOverlayContent.sizeDelta = Vector2.zero;
            Vertical(frontOverlayContent);
            scroll.viewport = viewport;
            scroll.content = frontOverlayContent;
            frontBackButton = FrontButton(FrontEndPanel, "BackToMenu", "MENÜYE DÖN", CloseFrontEndOverlay);

            frontMenuButton = FrontButton(shell, "OpenGameMenu", "MENÜ ▾", ToggleGameMenu);
            frontMenuButton.GetComponentInChildren<Text>().fontSize = 13;
            InitializeNavigation();
            PrepareMenuSound();
            ShowMainMenuCore(false);
            ApplyReadingPreferences();
        }

        Sprite FrontSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite) return sprite;
            var texture = Resources.Load<Texture2D>(path);
            if (!texture) return null;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100);
            frontOwnedSprites.Add(sprite);
            return sprite;
        }

        Button FrontButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action, bool primary = false)
        {
            var button = Button(parent, name, label, 300, 52, primary);
            button.onClick.AddListener(action);
            var outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(RoomApplication.Accent.r, RoomApplication.Accent.g, RoomApplication.Accent.b, .95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var text = button.GetComponentInChildren<Text>();
            text.fontStyle = FontStyle.Bold;
            text.fontSize = primary ? 34 : 17;
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .96f, .85f);
            colors.pressedColor = new Color(.8f, .8f, .8f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            return button;
        }

        public void ShowMainMenu() { ShowMainMenuCore(true); }
        bool ShowMainMenuCore(bool save)
        {
            if (!FrontEndRoot) return false;
            if (save)
            {
                if (frontHasEnteredGame && !loadBlocked && !Save()) { ShowNavigationSaveFailure(ShowMainMenu); return false; }
                PlayMenuSound();
            }
            CloseMechanicUI(); CloseGameMenu(); CloseModal(); CloseNotebook();
            if (caseSelectionRoot) caseSelectionRoot.gameObject.SetActive(false);
            if (!FrontEndOpen)
            {
                gestureWasEnabled = app.gesture.enabled;
            }
            else if (!frontHasEnteredGame) gestureWasEnabled = app.gesture.enabled;
            FrontEndPage = FrontEndView.Main;
            FrontEndRoot.gameObject.SetActive(true);
            FrontEndRoot.SetAsLastSibling();
            frontMain.gameObject.SetActive(true);
            frontOverlay.gameObject.SetActive(false);
            dossierVisibility.alpha = 0;
            dossierVisibility.interactable = false;
            dossierVisibility.blocksRaycasts = false;
            app.gesture.gameObject.SetActive(false);
            app.menu.SetActive(false);
            app.modal.SetActive(false);
            HasSavedProgress = !loadBlocked && !string.IsNullOrEmpty(savePath) && File.Exists(savePath);
            FrontEndPlayButton.GetComponentInChildren<Text>().text = "BAŞLAT";
            frontStatus.text = loadBlocked ? "Kayıt okunamadı; dosyan korunuyor." :
                HasSavedProgress ? "Vaka " + Case.level + " · " + Case.title : "İpuçlarını bul · İfadeleri karşılaştır";
            LayoutFrontEnd();
            return true;
        }

        public void PlayOrContinue()
        {
            if (!FrontEndOpen) return;
            ShowCaseSelection();
        }

        bool ResumeGame(bool save = true)
        {
            if (save && !loadBlocked && !Save()) { ShowNavigationSaveFailure(() => ResumeGame()); return false; }
            CloseGameMenu(); CloseModal();
            if (caseSelectionRoot) caseSelectionRoot.gameObject.SetActive(false);
            PlayMenuSound();
            frontHasEnteredGame = true;
            FrontEndRoot.gameObject.SetActive(false);
            dossierVisibility.alpha = 1;
            dossierVisibility.interactable = true;
            dossierVisibility.blocksRaycasts = true;
            app.gesture.enabled = gestureWasEnabled;
            Navigate(Page, false);
            if (!loadBlocked) HasSavedProgress = File.Exists(savePath);
            LayoutFrontEnd();
            ApplyReadingPreferences();
            return true;
        }

        public void ShowSettings()
        {
            if (!FrontEndOpen && !ShowMainMenuCore(true)) return;
            FrontEndPage = FrontEndView.Settings;
            PlayMenuSound();
            PrepareFrontOverlay("AYARLAR");
            frontSoundButton = FrontButton(frontOverlayContent, "SoundSetting", "", () => SetSoundEnabled(!Preferences.soundEnabled));
            FrontRow(frontSoundButton, 54);
            frontTextButton = FrontButton(frontOverlayContent, "ReadingSizeSetting", "", () => SetLargeReadingText(!Preferences.largeReadingText));
            FrontRow(frontTextButton, 54);
            FrontParagraph("Okuma boyutu; ipuçları, sorgu notları ve vaka dosyasındaki metinlere uygulanır.");
            frontSettingsStatus = FrontParagraph("Tercihler bu cihazda saklanır.");
            UpdateSettingsLabels();
            Canvas.ForceUpdateCanvases();
        }

        public void ShowHowToPlay()
        {
            if (!FrontEndOpen && !ShowMainMenuCore(true)) return;
            FrontEndPage = FrontEndView.Help;
            PlayMenuSound();
            PrepareFrontOverlay("NASIL OYNANIR");
            FrontParagraph("1. Olay yerini sağa sola sürükle. + / −, fare tekerleği veya iki parmakla yakınlaş.");
            FrontParagraph("2. Eşyalara dokun. Bulduğun ipucunu incele ve dosyana kaydet.");
            FrontParagraph("3. Sorguda zanlıları dinle. Delilleri, ifadeleri ve saatleri karşılaştır.");
            FrontParagraph("4. İki tahmin hakkın var. İkinci yanlışta zanlı kaçar; başka vakaya geçersin.");
            FrontParagraph("Menüye dönmek veya ayarları değiştirmek tahmin hakkı tüketmez.");
        }

        void PrepareFrontOverlay(string heading)
        {
            if (caseSelectionRoot) caseSelectionRoot.gameObject.SetActive(false);
            frontMain.gameObject.SetActive(false);
            frontOverlay.gameObject.SetActive(true);
            frontPanelTitle.text = heading;
            Clear(frontOverlayContent);
            frontSettingsStatus = null;
            frontOverlayContent.anchoredPosition = Vector2.zero;
            LayoutFrontEnd();
        }

        public void CloseFrontEndOverlay()
        {
            if (!FrontEndOpen) return;
            PlayMenuSound();
            ShowMainMenuCore(false);
        }

        void FrontRow(Button button, float height)
        {
            var element = button.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
        }

        Text FrontParagraph(string value)
        {
            var text = RoomApplication.Label(frontOverlayContent, value, Preferences.largeReadingText ? 20 : 17);
            text.color = RoomApplication.Ink;
            text.alignment = TextAnchor.UpperLeft;
            text.GetComponent<LayoutElement>().minHeight = 44;
            return text;
        }

        public void SetLargeReadingText(bool value)
        {
            Preferences.largeReadingText = value;
            SavePreferences();
            UpdateSettingsLabels();
            ApplyReadingPreferences();
            foreach (var label in frontOverlayContent.GetComponentsInChildren<Text>(true))
                if (!label.GetComponentInParent<Button>()) label.fontSize = value ? 20 : 17;
            PlayMenuSound();
        }

        void SavePreferences()
        {
            bool success = Preferences.Write(SettingsPath);
            if (frontSettingsStatus) frontSettingsStatus.text = success ? "Tercihler kaydedildi." : "Tercihler bu oturumda geçerli; diske yazılamadı.";
        }

        void UpdateSettingsLabels()
        {
            if (frontSoundButton) frontSoundButton.GetComponentInChildren<Text>().text = "Ses: " + (Preferences.soundEnabled ? "AÇIK" : "KAPALI");
            if (frontTextButton) frontTextButton.GetComponentInChildren<Text>().text = "Okuma metni: " + (Preferences.largeReadingText ? "BÜYÜK" : "NORMAL");
        }

        public bool UpdateFrontEnd()
        {
            if (!FrontEndRoot) return false;
            LayoutFrontEnd();
            if (Time.unscaledTime >= nextReadabilityRefresh)
            {
                nextReadabilityRefresh = Time.unscaledTime + .35f;
                ApplyReadingPreferences();
            }
            if (!FrontEndOpen) return false;
            if (Input.GetKeyDown(KeyCode.Escape)) HandleNavigationBack();
            return true;
        }

        public void LayoutFrontEnd()
        {
            if (!FrontEndRoot) return;
            var safe = Screen.safeArea;
            frontSafe.anchorMin = new Vector2(safe.x / Screen.width, safe.y / Screen.height);
            frontSafe.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            frontSafe.offsetMin = frontSafe.offsetMax = Vector2.zero;
            float rw = FrontEndRoot.rect.width, rh = FrontEndRoot.rect.height;
            float aspect = frontBackground.sprite ? frontBackground.sprite.rect.width / frontBackground.sprite.rect.height : 16f / 9;
            float bh = Mathf.Max(rh, rw / aspect);
            frontBackground.rectTransform.sizeDelta = new Vector2(bh * aspect, bh);
            float w = frontSafe.rect.width, h = frontSafe.rect.height;
            bool narrow = w < 540;
            float aw = Mathf.Min(470, w - 36), ah = narrow ? 188 : 144;
            Bottom(frontActions, Mathf.Max(20, h * .07f), aw, ah);
            var main = (RectTransform)FrontEndPlayButton.transform;
            Top(main, 0, aw, narrow ? 64 : 76);
            var settings = (RectTransform)FrontEndSettingsButton.transform;
            var help = (RectTransform)frontHelpButton.transform;
            if (narrow)
            {
                Top(settings, 76, aw, 50); Top(help, 138, aw, 50);
            }
            else
            {
                Top(settings, 92, (aw - 14) / 2, 52); settings.anchoredPosition += new Vector2(-(aw + 14) / 4, 0);
                Top(help, 92, (aw - 14) / 2, 52); help.anchoredPosition += new Vector2((aw + 14) / 4, 0);
            }
            float logoH = Mathf.Min(h * .48f, 340);
            Top(frontLogo, Mathf.Max(16, h * .035f), Mathf.Min(w - 32, logoH * 1.75f), logoH);
            Bottom(frontStatus.rectTransform, frontActions.anchoredPosition.y + ah + 10, Mathf.Min(w - 32, 560), 44);
            frontStatus.fontSize = narrow ? 15 : 17;
            FrontEndPanel.sizeDelta = new Vector2(Mathf.Min(540, w - 24), Mathf.Min(466, h - 24));
            Top(frontPanelTitle.rectTransform, 12, FrontEndPanel.rect.width - 32, 48);
            Bottom((RectTransform)frontBackButton.transform, 16, FrontEndPanel.rect.width - 40, 50);
            Top((RectTransform)frontMenuButton.transform, 14, 80, 48);
            var menuRect = (RectTransform)frontMenuButton.transform;
            menuRect.anchorMin = menuRect.anchorMax = new Vector2(0, 1);
            menuRect.anchoredPosition = new Vector2(52, -14);
            if (shell.rect.width < 820)
            {
                Top(header, 12, Mathf.Max(180, shell.rect.width - 116), 58);
                header.anchoredPosition = new Vector2(46, -12);
            }
            LayoutNavigation();
        }

        void ApplyReadingPreferences()
        {
            if (Preferences == null) return;
            foreach (var root in new Transform[] { modalBody, fileContent, notebookText ? notebookText.transform : null })
            {
                if (!root) continue;
                foreach (var text in root.GetComponentsInChildren<Text>(true))
                {
                    if (text.GetComponentInParent<Button>()) continue;
                    if (!readingFontSizes.TryGetValue(text, out int original)) readingFontSizes.Add(text, original = text.fontSize);
                    int wanted = Preferences.largeReadingText ? Mathf.RoundToInt(original * 1.25f) : original;
                    if (text.fontSize != wanted) text.fontSize = wanted;
                }
            }
            if (readingFontSizes.Count > 250)
            {
                var dead = new List<Text>();
                foreach (var entry in readingFontSizes) if (!entry.Key) dead.Add(entry.Key);
                foreach (var text in dead) readingFontSizes.Remove(text);
            }
        }

        public void DisposeFrontEnd()
        {
            foreach (var sprite in frontOwnedSprites) if (sprite) Destroy(sprite);
            DisposeMenuSound();
        }
    }
}

