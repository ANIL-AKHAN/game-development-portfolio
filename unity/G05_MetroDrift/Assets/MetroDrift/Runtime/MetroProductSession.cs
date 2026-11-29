using System;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using Button = UnityEngine.UI.Button;
using Text = UnityEngine.UI.Text;
using Image = UnityEngine.UI.Image;
using Slider = UnityEngine.UI.Slider;

namespace MetroDrift
{
    // Product navigation and profile transaction boundary. Run rules never read UI or files.
    public partial class MetroProductSession : MonoBehaviour
    {
        public GameObject ProductRoot, HomeScreen, CareerScreen, ResultScreen, SettingsScreen;
        public Button HomeCareerButton, HomeEndlessButton, HomeSettingsButton, CareerBackButton;
        public Button RetryButton, NextButton, ResultHomeButton, SettingsBackButton, PauseHomeButton;
        public Button[] CareerButtons = Array.Empty<Button>();
        public Text WalletLabel, CareerStatus, ResultTitle, ResultDetails, ResultReward, StatusLabel;
        public Text MusicValue, SfxValue;
        public Slider MusicSlider, SfxSlider;
        public RectTransform CareerContent;
        public MetroProfileV2 Profile { get; private set; }
        public MetroSettlement LastSettlement { get; private set; }
        public MetroRunSummary LastSummary { get; private set; }
        public bool UsesTestStore { get; private set; }
        public bool SaveConfirmed { get; private set; }
        public string CurrentPage => page.ToString();
        enum ProductPage { Home, Career, Result, Settings, Hidden, Missions, Garage, Ghost, Map, Story, Wardrobe, Daily, Replay, Training, TrainingResult, CityMastery, MoveStyle, Photo, PhotoAlbum }
        ProductPage page = ProductPage.Home, settingsReturn = ProductPage.Home;
        MetroGame game;
        MetroProfileStore store;
        long ticket;
        bool legacy, dirty=true;
        string status="", memorySettledRun="";
        MetroSettlement displaySettlement;
        MetroRunDefinition[] displayedDefinitions = new MetroRunDefinition[MetroProductCatalog.CareerCount];
        Font font;
        Sprite panelSprite;

        public void Initialize(MetroGame target)
        {
            game=target;
            if(Profile==null)RestoreDefaultStore();
            if(!ProductRoot)BuildUI(target);
            BuildProgressionUI(target);
            BuildSettingsUI(target);
            BuildExpansionUI(target);
            BuildGhostUI(target);
            Bind();BuildMapUI(target);BuildWardrobeUI(target);BuildDailyUI(target);BuildHighlightUI(target);ApplyStreetLayout();BuildTrainingUI(target);
            BuildCityMasteryUI(target);BuildCityWardrobePagingUI();BuildContextHudUI(target);BuildMoveStyleUI(target);BuildPhotoUI(target);dirty=true;Render();
        }
        public void RestoreDefaultStore()
        {
            UsesTestStore=false;
            string directory=Path.Combine(Application.persistentDataPath,"MetroDriftProfile");
            ConfigureGhostStore(directory,false);
            // Loading a fresh profile must not create a directory or save during Awake/QA.
            store=Directory.Exists(directory)?new MetroProfileStore(directory):null;
            string old=PlayerPrefs.GetString("MetroDrift.Unity.v1",null);
            Profile=store!=null?store.Load(old):MetroProfileV2.FromJson(null,old);
            ticket=0;LastSummary=null;LastSettlement=null;memorySettledRun="";dirty=true;
        }
        public void UseTestStore(string directory,string legacyJson=null)
        {
            ConfigureGhostStore(directory,true);store=new MetroProfileStore(directory);UsesTestStore=true;Profile=store.Load(legacyJson);
            ticket=0;LastSummary=null;LastSettlement=null;memorySettledRun="";SaveConfirmed=false;dirty=true;
        }
        void SaveProfile()
        {
            if(game && game.QaMode && !UsesTestStore)return;
            if(store==null)store=new MetroProfileStore(Path.Combine(Application.persistentDataPath,"MetroDriftProfile"));
            store.Save(Profile);
        }
        public long IssueTicket(string runId)
        {
            string snapshot=Profile.ToJson();long previousTicket=ticket;
            try{
                long issued=Profile.BeginRun(runId);SaveProfile();
                ticket=issued;SaveConfirmed=false;LastSummary=null;LastSettlement=null;
                displaySettlement=null;memorySettledRun="";status="";return issued;
            }
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException)
            {Profile=MetroProfileV2.FromJson(snapshot,null);ticket=previousTicket;status="Kayıt açılamadı. Boş alanı kontrol edip tekrar dene.";dirty=true;throw;}
        }
        public void Complete(MetroRunSummary summary)
        {
            if(summary==null)throw new ArgumentNullException(nameof(summary));
            if(summary.Mode!=MetroMode.Legacy&&summary.Mode!=MetroMode.Career&&summary.Mode!=MetroMode.Endless&&summary.Mode!=MetroMode.Daily)
                throw new InvalidOperationException("Training and unknown modes cannot use financial settlement");
            LastSummary=summary;
            if(memorySettledRun!=summary.RunId)
            {
                LastSettlement=Profile.Settle(summary,ticket);
                if(LastSettlement.Applied){memorySettledRun=summary.RunId;displaySettlement=LastSettlement;}
            }
            else LastSettlement=new MetroSettlement();
            SaveConfirmed=false;dirty=true;page=ProductPage.Result;
            try{SaveProfile();SaveConfirmed=true;status="";ticket=0;}
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException)
            {status="KAYIT TAMAMLANMADI · Tekrar denenecek";Render();throw;}
        }
        public void LegacyStarted(){legacy=true;page=ProductPage.Hidden;dirty=true;if(ProductRoot)ProductRoot.SetActive(false);if(PauseHomeButton)PauseHomeButton.gameObject.SetActive(false);}
        public void RunStarted(){legacy=false;page=ProductPage.Hidden;dirty=true;}
        public void OpenHome()=>PublicOpenHome();
        public void PublicOpenHome()
        {
            if(game && game.Run!=null && game.Run.Mode!=MetroMode.Legacy && game.Run.Phase!=RunPhase.Ready && game.Run.Phase!=RunPhase.Result)
                game.EndProductRun();
            legacy=false;page=ProductPage.Home;dirty=true;MenuSound();Render();
        }
        public void OpenCareer(){legacy=false;page=ProductPage.Career;dirty=true;MenuSound();Render();}
        public void OpenSettings(){settingsReturn=page;page=ProductPage.Settings;dirty=true;MenuSound();Render();}
        public void StartCareer(int index)
        {
            if(index<0||index>=MetroProductCatalog.CareerCount||!Profile.IsUnlocked(index))return;
            try{game.StartProductRun(MetroProductCatalog.Career(game.route,index));}
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException)
            {page=ProductPage.Career;dirty=true;Render();}
        }
        public void StartEndless()=>StartEndless(Environment.TickCount & int.MaxValue);
        public void StartEndless(int seed)
        {
            try{game.StartProductRun(MetroProductCatalog.Endless(game.route,seed));}
            catch(Exception error) when(error is IOException || error is UnauthorizedAccessException)
            {page=ProductPage.Home;dirty=true;Render();}
        }
        void Retry()
        {
            if(LastSummary==null)return;
            if(LastSummary.Mode==MetroMode.Career)StartCareer(LastSummary.CareerIndex);
            else if(LastSummary.Mode==MetroMode.Endless)StartEndless(LastSummary.Seed);
            else if(LastSummary.Mode==MetroMode.Daily)StartDaily();
        }
        void Next()
        {
            if(LastSummary!=null && LastSummary.Won && LastSummary.CareerIndex+1<MetroProductCatalog.CareerCount)
                StartCareer(LastSummary.CareerIndex+1);
        }
        MetroAudioFeedback Audio()
        {
            var audio=game.GetComponent<MetroAudioFeedback>();
            if(!audio && Application.isPlaying)audio=game.gameObject.AddComponent<MetroAudioFeedback>();
            return audio;
        }
        void MenuSound(){if(Application.isPlaying && game){var audio=Audio();if(audio)audio.PlayMenu();}}
        void Bind()
        {
            Wire(HomeCareerButton,OpenCareer);Wire(HomeSettingsButton,OpenSettings);
            Wire(CareerBackButton,PublicOpenHome);Wire(ResultHomeButton,PublicOpenHome);
            Wire(RetryButton,Retry);Wire(NextButton,Next);Wire(PauseHomeButton,PublicOpenHome);
            Wire(SettingsBackButton,()=>{page=settingsReturn;dirty=true;MenuSound();Render();});
            Wire(HomeEndlessButton,()=>StartEndless());if(HomeEndlessButton)HomeEndlessButton.interactable=true;
            for(int i=0;i<CareerButtons.Length;i++){int index=i;Wire(CareerButtons[i],()=>StartCareer(index));}
            if(MusicSlider){MusicSlider.onValueChanged.RemoveAllListeners();MusicSlider.onValueChanged.AddListener(value=>{var audio=Audio();if(audio)audio.SetMusicVolume(value,!game.QaMode);if(MusicValue)MusicValue.text=Mathf.RoundToInt(value*100)+"%";});}
            if(SfxSlider){SfxSlider.onValueChanged.RemoveAllListeners();SfxSlider.onValueChanged.AddListener(value=>{var audio=Audio();if(audio)audio.SetSfxVolume(value,!game.QaMode);if(SfxValue)SfxValue.text=Mathf.RoundToInt(value*100)+"%";});}
            BindExtraUI();
            BindSettingsUI();
        }
        static void Wire(Button button,UnityAction callback){if(!button)return;button.onClick.RemoveAllListeners();button.onClick.AddListener(callback);}

        public void Render()
        {
            if(!game||!ProductRoot||Profile==null)return;
            var run=game.Run;
            RenderMapUI();
            RenderWardrobeUI();
            RenderMoveStyleUI();
            RenderHighlightUI();
            if(DailyScreen&&legacy)DailyScreen.SetActive(false);
            if(legacy){SetGameplayHud(true);ProductRoot.SetActive(false);if(PauseHomeButton)PauseHomeButton.gameObject.SetActive(false);RenderExtraUI();RenderSettingsUI();RenderExpansionUI();RenderGhostUI();RenderTrainingUI();RenderCityMasteryUI();RenderContextHud();RenderPhotoUI();return;}
            bool modern=run!=null&&run.Mode!=MetroMode.Legacy;
            if(modern && run.Phase==RunPhase.Result && page==ProductPage.Hidden){page=run.Mode==MetroMode.Training?ProductPage.TrainingResult:ProductPage.Result;dirty=true;}
            bool visible=page!=ProductPage.Hidden;
            SetGameplayHud(!visible);
            ProductRoot.SetActive(visible);
            HomeScreen.SetActive(page==ProductPage.Home);CareerScreen.SetActive(page==ProductPage.Career);
            ResultScreen.SetActive(page==ProductPage.Result);SettingsScreen.SetActive(page==ProductPage.Settings);
            if(visible)game.menu.SetActive(false);
            else if(modern&&run.Phase==RunPhase.Result)game.menu.SetActive(false);
            if(PauseHomeButton)PauseHomeButton.gameObject.SetActive(modern&&!visible&&(run.Phase==RunPhase.Paused||run.Phase==RunPhase.PowerChoice));
            if(modern)
            {
                bool next=run.HasNextPowerChoice;float distance=next?run.NextPowerDistance:run.FinishDistance;
                game.journeyText.text=(next?"GÜÇ SEÇİMİNE":"VARIŞA")+"\n"+Mathf.CeilToInt(Mathf.Max(0,distance-run.Distance))+" m";
                game.progress.value=run.Mode==MetroMode.Endless?Mathf.Clamp01(1-(run.NextPowerDistance-run.Distance)/(run.Distance<105?105:240)):Mathf.Clamp01(run.Distance/run.FinishDistance);
                if(game.stationText)game.stationText.text=run.Mode==MetroMode.Endless?"SONSUZ AKIŞ / "+Mathf.FloorToInt(run.Distance)+" m · REKOR "+Mathf.FloorToInt(Profile.EndlessDistance)+" m":run.Definition.Title.ToUpperInvariant();
            }
            if(dirty)
            {
                WalletLabel.text="ÇİP CÜZDANI  "+Profile.Wallet;
                CareerStatus.text="İSTANBUL / 3 HAT · "+MetroProductCatalog.CareerCount+" BÖLÜM";
                if(CareerContent)CareerContent.sizeDelta=new Vector2(0,MetroProductCatalog.CareerCount*120+4);
                for(int i=0;i<CareerButtons.Length;i++)
                {
                    var button=CareerButtons[i];bool exists=i<MetroProductCatalog.CareerCount;button.gameObject.SetActive(exists);if(!exists)continue;
                    var row=(RectTransform)button.transform;row.offsetMin=new Vector2(2,-i*120-112);row.offsetMax=new Vector2(-2,-i*120-4);
                    if(displayedDefinitions[i]==null)displayedDefinitions[i]=MetroProductCatalog.Career(game.route,i);
                    var level=Profile.Level(i);button.interactable=level.Unlocked;
                    string state=level.Completed?new string('★',level.Stars)+" · Rekor "+level.BestScore:level.Unlocked?Mathf.RoundToInt(displayedDefinitions[i].Length)+" METRE · BAŞLA →":"KİLİTLİ · Önceki bölümü tamamla";
                    button.GetComponentInChildren<Text>(true).text=(i+1).ToString("00")+" / "+displayedDefinitions[i].Title.ToUpperInvariant()+"\n"+state+"\n"+displayedDefinitions[i].ObjectiveLabel+"\n"+displayedDefinitions[i].StarHint;
                }
                if(LastSummary!=null)
                {
                    ResultTitle.text=LastSummary.Won?"HAT\nTAMAMLANDI.":LastSummary.EndReason==MetroEndReason.ObjectiveFailed?"HEDEF\nTAMAMLANMADI.":LastSummary.EndReason==MetroEndReason.Abandoned?"KOŞU\nSONLANDI.":"BİR KOŞU\nDAHA?";
                    ResultDetails.text=Mathf.FloorToInt(LastSummary.Distance)+" METRE  /  "+LastSummary.Score+" SKOR\n"+LastSummary.Chips+" çip  ·  "+LastSummary.Tricks+" takla inişi";
                    if(LastSummary.Mode==MetroMode.Career)ResultDetails.text+="\n"+(LastSummary.Won?new string('★',LastSummary.Stars):"HEDEF: "+Mathf.FloorToInt(LastSummary.GoalProgress)+" / "+Mathf.CeilToInt(LastSummary.GoalTarget));
                    if(LastSummary.PulseBest>0)ResultDetails.text+="\nPULSE "+LastSummary.PulseBest;
                    if(LastSummary.CleanGrindLandings>0)ResultDetails.text+=" · GRIND "+LastSummary.CleanGrindLandings;
                    if(LastSummary.WallRideDistance>0||LastSummary.CleanManuals>0)ResultDetails.text+="\nDUVAR "+Mathf.FloorToInt(LastSummary.WallRideDistance)+" m / "+LastSummary.CleanWallRideLandings+" iniş · MANUAL "+LastSummary.CleanManuals;
                    if(LastSummary.CleanCity180s>0||LastSummary.CleanBoardslides>0)
                        ResultDetails.text+="\n180° "+LastSummary.CleanCity180s+" · BOARDSLIDE "+LastSummary.CleanBoardslides;
                    ResultReward.text=SaveConfirmed&&displaySettlement!=null?"+"+displaySettlement.TotalReward+" ÇİP"+(displaySettlement.FirstClearReward>0?"\nİlk tamamlama bonusu +"+displaySettlement.FirstClearReward:""):"Sonucun kaydediliyor…";
                    NextButton.gameObject.SetActive(SaveConfirmed&&LastSummary.Won&&LastSummary.Mode==MetroMode.Career&&Profile.IsUnlocked(LastSummary.CareerIndex+1));
                    RetryButton.interactable=SaveConfirmed;ResultHomeButton.interactable=SaveConfirmed;
                }
                else {ResultTitle.text="KOŞU SONUCU";ResultDetails.text="";ResultReward.text="";NextButton.gameObject.SetActive(false);}
                StatusLabel.text=status;StatusLabel.gameObject.SetActive(!string.IsNullOrEmpty(status));
                if(page==ProductPage.Settings)
                {
                    var audio=Audio();if(audio){MusicSlider.SetValueWithoutNotify(audio.MusicVolume);SfxSlider.SetValueWithoutNotify(audio.SfxVolume);
                    MusicValue.text=Mathf.RoundToInt(audio.MusicVolume*100)+"%";SfxValue.text=Mathf.RoundToInt(audio.SfxVolume*100)+"%";}
                }
                dirty=false;
            }
            RenderExtraUI();
            RenderSettingsUI();
            RenderExpansionUI();
            RenderGhostUI();
            RenderDailyUI();
            RenderTrainingUI();
            RenderCityMasteryUI();
            RenderContextHud();
            RenderPhotoUI();
        }

        void SetGameplayHud(bool visible)
        {
            if(game.scoreText)game.scoreText.transform.parent.gameObject.SetActive(visible);
            if(game.chipsText)game.chipsText.transform.parent.gameObject.SetActive(visible);
            if(game.journeyText)game.journeyText.transform.parent.gameObject.SetActive(visible);
            if(game.powerText)game.powerText.transform.parent.gameObject.SetActive(visible&&!string.IsNullOrEmpty(game.powerText.text));
            if(game.pauseButton)game.pauseButton.gameObject.SetActive(visible&&game.Run!=null&&game.Run.Phase==RunPhase.Running);
            if(game.stationText)game.stationText.gameObject.SetActive(visible);
            if(game.pickupText)game.pickupText.gameObject.SetActive(visible);
        }

        public void BuildUI(MetroGame target)
        {
            game=target;
            if(ProductRoot)return;
            font=target.titleText.font;
            var score=target.safeArea.Find("Score");if(score){var image=score.GetComponent<Image>();if(image)panelSprite=image.sprite;}
            ProductRoot=Panel("Product screens",target.safeArea,0,0,1,1,Hex("100b20",.96f)).gameObject;
            HomeScreen=Screen("Home");CareerScreen=Screen("Career");ResultScreen=Screen("Results");SettingsScreen=Screen("Audio settings");
            Label(HomeScreen.transform,"Overline","İSTANBUL / PULSE RUNNER",12,.08f,.87f,.92f,.92f,Hex("66dfef"));
            Label(HomeScreen.transform,"Brand","METRO\nDRIFT.",48,.08f,.57f,.92f,.85f,Color.white,true,TextAnchor.MiddleLeft);
            Label(HomeScreen.transform,"Home subtitle","GELECEĞİN AKIŞINI YAKALA",13,.08f,.48f,.92f,.55f,Hex("bab3d2"),false,TextAnchor.MiddleLeft);
            WalletLabel=Label(HomeScreen.transform,"Wallet","ÇİP CÜZDANI  0",15,.08f,.39f,.92f,.45f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
            HomeCareerButton=Action(HomeScreen.transform,"Career button","KARİYER  →",.08f,.265f,.92f,.35f,true);
            HomeEndlessButton=Action(HomeScreen.transform,"Endless button","SONSUZ KOŞU",.08f,.165f,.92f,.245f,false);
            HomeSettingsButton=Action(HomeScreen.transform,"Audio settings button","SES AYARLARI",.08f,.065f,.92f,.135f,false);

            Label(CareerScreen.transform,"Career title","DURAĞINI\nSEÇ.",36,.08f,.79f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
            CareerStatus=Label(CareerScreen.transform,"Career status","KADIKÖY / KARİYER",12,.08f,.73f,.92f,.79f,Hex("66dfef"),false,TextAnchor.MiddleLeft);
            var viewport=Rect("Career viewport",CareerScreen.transform,.08f,.21f,.92f,.72f);viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.scrollSensitivity=30;
            CareerContent=Rect("Career content",viewport,0,1,1,1);CareerContent.pivot=new Vector2(.5f,1);CareerContent.sizeDelta=new Vector2(0,184);
            scroll.viewport=viewport;scroll.content=CareerContent;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
            CareerButtons=new Button[9];
            for(int i=0;i<CareerButtons.Length;i++)
            {
                var button=Action(CareerContent,"Career level "+(i+1),(i+1).ToString("00"),0,1,1,1,false);
                var rect=(RectTransform)button.transform;rect.offsetMin=new Vector2(2,-i*90-82);rect.offsetMax=new Vector2(-2,-i*90-4);
                button.GetComponentInChildren<Text>().fontSize=14;CareerButtons[i]=button;button.gameObject.SetActive(i<MetroProductCatalog.CareerCount);
            }
            CareerBackButton=Action(CareerScreen.transform,"Career home","← ANA MENÜ",.08f,.065f,.92f,.145f,false);

            ResultTitle=Label(ResultScreen.transform,"Result title","HAT\nTAMAMLANDI.",39,.08f,.69f,.92f,.91f,Color.white,true,TextAnchor.MiddleLeft);
            ResultDetails=Label(ResultScreen.transform,"Result details","",17,.08f,.51f,.92f,.68f,Hex("d3cce4"),false,TextAnchor.MiddleLeft);
            ResultReward=Label(ResultScreen.transform,"Result reward","",23,.08f,.37f,.92f,.51f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
            NextButton=Action(ResultScreen.transform,"Next level","SONRAKİ BÖLÜM →",.08f,.27f,.92f,.35f,true);
            RetryButton=Action(ResultScreen.transform,"Retry","YENİDEN DENE",.08f,.17f,.92f,.25f,false);
            ResultHomeButton=Action(ResultScreen.transform,"Result home","ANA MENÜ",.08f,.065f,.92f,.145f,false);

            Label(SettingsScreen.transform,"Settings title","SES\nAYARLARI",38,.08f,.73f,.92f,.92f,Color.white,true,TextAnchor.MiddleLeft);
            Label(SettingsScreen.transform,"Music title","MÜZİK / AMBİYANS",14,.08f,.64f,.77f,.70f,Hex("d3cce4"),true,TextAnchor.MiddleLeft);
            MusicValue=Label(SettingsScreen.transform,"Music value","40%",14,.77f,.64f,.92f,.70f,Hex("66dfef"));
            MusicSlider=VolumeSlider(SettingsScreen.transform,"Music slider",.08f,.55f,.92f,.63f);
            Label(SettingsScreen.transform,"SFX title","EFEKTLER",14,.08f,.42f,.77f,.48f,Hex("d3cce4"),true,TextAnchor.MiddleLeft);
            SfxValue=Label(SettingsScreen.transform,"SFX value","80%",14,.77f,.42f,.92f,.48f,Hex("66dfef"));
            SfxSlider=VolumeSlider(SettingsScreen.transform,"SFX slider",.08f,.33f,.92f,.41f);
            SettingsBackButton=Action(SettingsScreen.transform,"Settings back","← GERİ",.08f,.065f,.92f,.145f,false);
            StatusLabel=Label(ProductRoot.transform,"Profile status","",12,.08f,.94f,.92f,.99f,Hex("ffd28b"));StatusLabel.gameObject.SetActive(false);
            PauseHomeButton=Action(target.safeArea,"End run home","KOŞUYU SONLANDIR · ANA MENÜ",.08f,.055f,.92f,.115f,false);PauseHomeButton.gameObject.SetActive(false);
            CareerScreen.SetActive(false);ResultScreen.SetActive(false);SettingsScreen.SetActive(false);NextButton.gameObject.SetActive(false);
            OnProductUIBuilt(target);
        }
        GameObject Screen(string name)=>Rect(name,ProductRoot.transform,0,0,1,1).gameObject;
        static RectTransform Rect(string name,Transform parent,float x,float y,float x2,float y2)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(x,y);rect.anchorMax=new Vector2(x2,y2);rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
        }
        Image Panel(string name,Transform parent,float x,float y,float x2,float y2,Color color)
        {var rect=Rect(name,parent,x,y,x2,y2);var image=rect.gameObject.AddComponent<Image>();image.color=color;return image;}
        Text Label(Transform parent,string name,string value,int size,float x,float y,float x2,float y2,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var rect=Rect(name,parent,x,y,x2,y2);var text=rect.gameObject.AddComponent<Text>();text.font=font;text.fontSize=size;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;text.text=value;text.color=color;text.alignment=align;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        Button Action(Transform parent,string name,string title,float x,float y,float x2,float y2,bool primary)
        {
            var image=Panel(name,parent,x,y,x2,y2,primary?Hex("145765"):Hex("30243f"));
            if(panelSprite){image.sprite=panelSprite;image.type=Image.Type.Sliced;}
            var outline=image.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=primary?Hex("3ce0f1",.8f):Hex("9e54b8",.65f);outline.effectDistance=new Vector2(1,-1);
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=Hex("c2f4ff");colors.pressedColor=Hex("76cad5");colors.disabledColor=new Color(.48f,.45f,.54f,.85f);button.colors=colors;
            var label=Label(image.transform,"Label",title,17,.045f,.04f,.955f,.96f,Color.white,true);
            return button;
        }
        Slider VolumeSlider(Transform parent,string name,float x,float y,float x2,float y2)
        {
            var image=Panel(name,parent,x,y,x2,y2,new Color(1,1,1,.015f));var slider=image.gameObject.AddComponent<Slider>();
            slider.minValue=0;slider.maxValue=1;slider.wholeNumbers=false;
            var track=Panel("Track",image.transform,.04f,.44f,.96f,.56f,Hex("564565"));track.raycastTarget=false;
            var fill=Panel("Fill",track.transform,0,0,1,1,Hex("39dce9"));fill.raycastTarget=false;slider.fillRect=fill.rectTransform;
            var area=Rect("Handle area",image.transform,.04f,.18f,.96f,.82f);
            var handle=Panel("Handle",area,0,0,0,1,Hex("f0eaff"));handle.rectTransform.sizeDelta=new Vector2(24,0);handle.raycastTarget=true;
            slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;return slider;
        }
        static Color Hex(string value,float alpha=1){ColorUtility.TryParseHtmlString("#"+value,out var color);color.a=alpha;return color;}
        partial void OnProductUIBuilt(MetroGame target);
        partial void BindExtraUI();
        partial void RenderExtraUI();
    }
}
