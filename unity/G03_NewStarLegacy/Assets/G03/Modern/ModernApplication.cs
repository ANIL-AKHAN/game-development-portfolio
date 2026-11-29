using System;
using System.IO;
using G03.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace G03.Modern
{
    public sealed partial class ModernApplication : MonoBehaviour
    {
        public ModernMatch Match { get; private set; }
        public ModernStore Store { get; private set; }
        public ModernPitch Pitch { get; private set; }
        public string Tab { get; private set; }
        private RectTransform safe, page, modal, fieldControls;
        private Text status, timer, powerLabel, fieldScore, fieldEvent;
        private Image powerBar;
        private UnityEngine.UI.Button fieldPass, fieldShot,fieldReady;
        private bool dribbleChoosing;
        private Rect previousSafe;
        private int previousWidth, previousHeight;
        private bool motion=true;
        // Modern Pro semantic roles: deep forest surfaces, editorial white and lime action fill.
        public static readonly Color Bg=RetroUI.Hex(0x061410), Surface=RetroUI.Hex(0x0C211A), Raised=RetroUI.Hex(0x152E24), Border=RetroUI.Hex(0x3A5147), Ink=RetroUI.Hex(0xF1F5F3), Muted=RetroUI.Hex(0xADC0B5), Gold=RetroUI.Hex(0xBCF542);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if(SceneManager.GetActiveScene().name!="G03ModernDemo" || FindAnyObjectByType<ModernApplication>())return;
            new GameObject("G03 Modern Application").AddComponent<ModernApplication>();
        }
        private void Awake()
        {
            bool qa=Array.IndexOf(Environment.GetCommandLineArgs(),"-g03-qa")>=0;
            string savePath=qa?Path.Combine(Application.temporaryCachePath,"g03-modern-qa"):Application.persistentDataPath;
            Store=new ModernStore(savePath);Match=Store.Load();Tab="Kariyer";
            Application.targetFrameRate=60;
            if(!FindAnyObjectByType<Camera>())
            {
                var c=new GameObject("Modern Camera").AddComponent<Camera>();c.tag="MainCamera";c.gameObject.AddComponent<AudioListener>();c.transform.SetParent(transform);c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Bg;c.cullingMask=0;c.orthographic=true;
            }
            var co=new GameObject("Modern Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));co.transform.SetParent(transform,false);
            var canvas=co.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=co.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(430,860);scaler.matchWidthOrHeight=.5f;
            Panel(co.transform,"Background",0,0,1,1,Bg);
            safe=Rect("Safe area",co.transform,0,0,1,1);
            if(!FindAnyObjectByType<EventSystem>())
            {
                var e=new GameObject("Modern Events",typeof(EventSystem));e.transform.SetParent(transform,false);
#if ENABLE_INPUT_SYSTEM
                e.AddComponent<InputSystemUIInputModule>();
#else
                e.AddComponent<StandaloneInputModule>();
#endif
            }
            InitializeAudio();
            ApplySafe();Render();
            Debug.Log("G03 modern ready: "+Match.Phase+" / "+SystemInfo.graphicsDeviceType);
        }
        private void ApplySafe()
        {
            previousSafe=Screen.safeArea;previousWidth=Screen.width;previousHeight=Screen.height;
            if(previousWidth<=0||previousHeight<=0)return;
            safe.anchorMin=new Vector2(previousSafe.xMin/previousWidth,previousSafe.yMin/previousHeight);
            safe.anchorMax=new Vector2(previousSafe.xMax/previousWidth,previousSafe.yMax/previousHeight);safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        private void Update()
        {
            if(Match==null)return;
            if(previousSafe!=Screen.safeArea||previousWidth!=Screen.width||previousHeight!=Screen.height)ApplySafe();
            if(transitionActive){AdvanceMatchPresentation(Time.unscaledDeltaTime);return;}
            if(resultCommitPending)return;
            if(TickGoalReplay(Time.unscaledDeltaTime)){UpdateAmbience();return;}
            if(Tab=="Telefon"&&PhoneApp=="Game"&&modal==null&&Match.Phase==ModernPhase.Home)TickPhoneGame(Time.unscaledDeltaTime);
            if(previousSafe!=Screen.safeArea||previousWidth!=Screen.width||previousHeight!=Screen.height)ApplySafe();
            var before=Match.Phase;
            bool wasDribbling=Match.Dribbling;
            Match.Advance(Time.unscaledDeltaTime);
            if(before!=Match.Phase)
            {
                if(Match.Phase==ModernPhase.Flight)Play(kickSound);
                if(Match.Phase==ModernPhase.Result&&Match.Result.StartsWith("GOOOL"))Play(goalSound);
                if(Match.Phase==ModernPhase.Result&&Pitch){Pitch.Prepare3D();SaveGoalReplay();}
                Save();Render();
            }
            else if(wasDribbling!=Match.Dribbling)Render();
            RefreshLabels();
            if(Match.Phase==ModernPhase.Result)SaveGoalReplay();
            UpdateAmbience();
            if(Pitch) {Pitch.ReducedMotion=!motion;Pitch.FullPreview=fullPreview;}
        }
        private void RefreshLabels()
        {
            if(status)status.text=Instruction();
            if(timer)timer.text=Match.Phase==ModernPhase.Aim?Math.Max(0,15-(int)Match.Time)+" sn":Match.Phase==ModernPhase.Contact?"TEMAS":Match.Phase==ModernPhase.Receive?(Match.IsStationarySetPiece?"HAZIRLIK":"KONTROL"):Match.Phase==ModernPhase.Defend?"3 sn":Match.Phase==ModernPhase.Rebound?"DEVAM":Match.Phase==ModernPhase.Kick?"VURUŞ":Match.Phase==ModernPhase.ReturnPass?"DUVAR":Match.Phase==ModernPhase.Flight?"OYUNDA":"SONUÇ";
            if(fieldScore)fieldScore.text=Match.TeamHomeScore+" : "+Match.OpponentGoals;
            if(fieldEvent)fieldEvent.text=Match.ScenarioMinute+"′ / "+Match.ScenarioName+(Match.IsExpansion&&Match.ChainStage>0?" · ZİNCİR "+(Match.ChainStage+1):"");
            if(fieldPass)fieldPass.interactable=Match.CanPass;
            if(fieldShot)fieldShot.interactable=Match.Phase==ModernPhase.Aim&&!Match.Controlling;
            if(fieldReady)fieldReady.interactable=Match.Phase==ModernPhase.Receive&&Match.Time>=1.2&&!Match.Paused;
            float power=Pitch&&Pitch.Dragging?Pitch.PullPower:(float)Match.Power;
            if(powerLabel)powerLabel.text="GÜÇ  "+Mathf.RoundToInt(power*100)+"%";
            if(powerBar)powerBar.rectTransform.anchorMax=new Vector2(power,1);
        }
        private string Instruction()
        {
            if(ReplayActive)return "GOL TEKRARI · %"+Mathf.RoundToInt(ActiveReplayStadium.ReplayProgress*100);
            if(Match.IsExpansion&&Match.Dribbling)return "ÇALIM · Topa dokun, rakibin yanından çık";
            if(Match.IsExpansion&&Match.Phase==ModernPhase.Result)return Match.LastAttempt==null||Match.Result.StartsWith("TOP KAYBI",StringComparison.Ordinal)||Match.Result.StartsWith("Süre doldu",StringComparison.Ordinal)?Match.Result:Match.CoachFeedback;
            if(Match.IsStationarySetPiece&&Match.Phase==ModernPhase.Receive)return "DURAN TOP · Kaleciyi izle, hazırlığını tamamla";
            if(Match.Phase==ModernPhase.Receive&&(Match.CanSelectFinish(FootballFinish.Volley)||Match.CanSelectFinish(FootballFinish.Header)))
                return Match.SelectedFinish==FootballFinish.Ground?"Kontrol için boşluğa kaydır":Match.FirstTimeAvailable?"ŞİMDİ · Topu geriye çek, yön ver ve bırak":Match.Time>1.95?"Pencere geçti · KONTROL ile topu al":"Gelişine vuruş · Topun yaklaşmasını bekle";
            if(Match.Phase==ModernPhase.Receive)return "Top yaklaşınca boş tarafa kaydır";
            if(Match.Phase==ModernPhase.Rebound)return "Seken top canlı · Koşup kontrol ediyorsun";
            if(Match.Phase==ModernPhase.Aim)return Match.Result;
            if(Match.Phase==ModernPhase.Contact)return "Basılı tut, gezdir · Bırakınca vur";
            if(Match.Phase==ModernPhase.ReturnPass)return "Efe duvar oluyor · Dönüş pasına hazırlan";
            if(Match.Phase==ModernPhase.Kick)return "Nefesini tut…";
            if(Match.Phase==ModernPhase.Flight)return "Top oyunda";
            if(Match.Phase==ModernPhase.Defend)return "Ok yönüne kaydır · Halkalar buluşunca bırak";
            return Match.Result;
        }
        public void Render()
        {
            if(resultCommitPending){RenderResultSaveError();return;}
            // Keep actors, pointer capture and the stadium clock alive across gameplay phases.
            if(Match.OnPitch && Pitch && !Pitch.Preview && ReferenceEquals(Pitch.Match,Match))
            {
                FieldControls();RefreshLabels();
                if(modal)modal.SetAsLastSibling();
                return;
            }
            if(page){page.gameObject.SetActive(false);Destroy(page.gameObject);}
            page=Rect("Modern page",safe,0,0,1,1);Pitch=null;status=timer=powerLabel=fieldScore=fieldEvent=null;powerBar=null;fieldControls=null;
            if(Match.Phase==ModernPhase.Home)
            { if(Tab=="Telefon") Phone(); else if(Tab=="Stil") Style(); else if(Tab=="Sosyal") Social(); else if(Tab=="Merkez") ClubHub(); else if(Tab=="Antrenman") TrainingMenu(); else if(Tab=="Görevler") ChallengeMenu(); else Home(); if(Tab!="Telefon")Nav(); }
            else if(Match.Phase==ModernPhase.Summary) {if(standalone)StandaloneSummary();else Summary();}
            else Field();
            if(modal)modal.SetAsLastSibling();
            if(Pitch){Pitch.ReducedMotion=!motion;Pitch.FullPreview=fullPreview;}
            RefreshLabels();
        }
        private void Header(string label,string title,ClubIcon kind=ClubIcon.Football,int? wallet=null)
        {
            Panel(page,"Broadcast masthead",0,0,1,.102f,Bg).raycastTarget=false;
            Icon(page,kind,.045f,.026f,.054f,.042f,Ink);
            Label(page,title,.125f,.019f,.56f,.048f,23,Ink,TextAnchor.MiddleLeft);
            Label(page,label,.125f,.070f,.57f,.021f,10,Muted,TextAnchor.MiddleLeft);
            Panel(page,"Masthead rule",.04f,.100f,.92f,.001f,Border).raycastTarget=false;
            Panel(page,"Club accent",.04f,.098f,.13f,.003f,Gold).raycastTarget=false;
            Label(page,Compact(wallet??Match.Profile.coins),.69f,.021f,.14f,.046f,21,Gold,TextAnchor.MiddleRight);
            var settings=Button(page,"",.845f,.010f,.14f,.082f,Settings,false,20);
            settings.name="Ayarlar";settings.GetComponent<UnityEngine.UI.Image>().color=Bg;
            Icon(settings.transform,ClubIcon.Settings,.32f,.32f,.36f,.36f,Muted);
        }
        private void Home()
        {
            Header("BİREYSEL KARİYER  /  SEZON "+ModernCareer.SeasonNumber(Match.Profile),"KARİYER",ClubIcon.Football);
            Artwork(page,"Career tunnel environment",0,.102f,1,.503f,"tunnel");
            Shade(page,0,.102f,1,.503f,.14f,.65f);
            Avatar(page,.04f,.104f,.64f,.501f,Match.Profile.outfit,true,true);
            // Only the lower title area receives a foreground fade; the canonical face stays lit.
            Shade(page,0,.385f,1,.220f,0,1);
            var weather=Rect("Career weather",page,.75f,.121f,.20f,.050f);
            var wi=Rect("Weather icon",weather,0,.04f,.32f,.76f).gameObject.AddComponent<WeatherIcon>();wi.Kind=Match.Weather;wi.raycastTarget=false;
            Label(weather,MatchWeather.Temperature(Match.Weather),.36f,.1f,.64f,.64f,15,Ink,TextAnchor.MiddleRight);
            Label(page,"DENİZ",.045f,.440f,.50f,.069f,42,Ink,TextAnchor.MiddleLeft);
            var identityButton=Button(page,"YILMAZ "+Match.Profile.shirtNumber+"  ›",.04f,.490f,.56f,.075f,DevelopmentPanel,false,27);
            identityButton.GetComponent<Image>().color=Color.clear;PlaceButtonLabel(identityButton,0,0,1,1,TextAnchor.MiddleLeft);
            Label(page,ModernPlayerDevelopment.Club(Match.Profile)+"  /  "+ModernPlayerDevelopment.Identity(Match.Profile),.047f,.565f,.58f,.027f,11,Muted,TextAnchor.MiddleLeft);
            HeroMeter("GÜVEN",Match.Profile.trust,.68f,.376f);
            HeroMeter("KİMYA",Match.Profile.chemistry,.68f,.449f);
            HeroMeter("ODAK",Match.Profile.focus,.68f,.522f);

            var fixture=Card(page,"Match card",.04f,.607f,.92f,.119f);
            Label(fixture,"SIRADAKİ MAÇ",.04f,.065f,.55f,.20f,13,Ink,TextAnchor.MiddleLeft);
            Crest(fixture,.04f,.35f,.13f,.44f,Gold,"M");
            Label(fixture,ModernPlayerDevelopment.Club(Match.Profile),.19f,.36f,.34f,.27f,18,Ink,TextAnchor.MiddleLeft);
            Label(fixture,ModernCareer.Opponent(Match.Profile),.19f,.67f,.44f,.21f,13,Muted,TextAnchor.MiddleLeft);
            Panel(fixture,"Fixture divider",.64f,.17f,.002f,.68f,Border).raycastTarget=false;
            Label(fixture,ModernCareer.Week(Match.Profile)+". HAFTA",.69f,.20f,.28f,.26f,18,Ink,TextAnchor.MiddleLeft);
            Label(fixture,MatchWeather.Name(Match.Weather),.69f,.55f,.28f,.23f,11,Muted,TextAnchor.MiddleLeft);

            var season=Button(page,"SEZON & HEDEFLER",.04f,.732f,.60f,.078f,()=>SwitchTab("Merkez"),false,13);
            season.GetComponent<UnityEngine.UI.Image>().color=Bg;
            PlaceButtonLabel(season,.01f,.02f,.74f,.39f,TextAnchor.MiddleLeft);
            Label(season.transform,ModernCareer.Week(Match.Profile)+" / 8",.76f,.02f,.23f,.39f,15,Ink,TextAnchor.MiddleRight);
            int played=ModernCareer.Played(Match.Profile)%8;
            for(int i=0;i<8;i++)
            {
                var step=Panel(season.transform,"Season step "+i,i*.126f,.64f,.112f,.14f,i<played?Gold:Border);
                step.sprite=ModernProUI.Rounded;step.type=UnityEngine.UI.Image.Type.Sliced;step.raycastTarget=false;
            }
            var train=Button(page,"ANTRENMAN / GÖREV",.68f,.732f,.28f,.078f,()=>SwitchTab("Antrenman"),false,12);
            train.GetComponent<UnityEngine.UI.Image>().color=Surface;
            var start=Button(page,"MAÇA BAŞLA",.04f,.821f,.92f,.078f,StartCareerWithPreparation,true,30);
            Icon(start.transform,ClubIcon.Arrow,.86f,.30f,.08f,.40f,Bg);
        }
        private void HeroMeter(string name,int value,float x,float y)
        {
            var row=Rect(name+" hero meter",page,x,y,.27f,.066f);
            Label(row,name,0,.03f,.55f,.38f,14,Ink,TextAnchor.MiddleLeft);
            Label(row,value.ToString(),.53f,0,.47f,.73f,29,Ink,TextAnchor.MiddleRight);
            var track=Panel(row,"Smooth stat track",0,.82f,1,.105f,new Color(.16f,.25f,.21f,.9f));track.raycastTarget=false;
            track.sprite=ModernProUI.Rounded;track.type=UnityEngine.UI.Image.Type.Sliced;
            var fill=Panel(track.transform,"Value",0,0,Mathf.Clamp01(value/100f),1,Gold);fill.raycastTarget=false;fill.sprite=ModernProUI.Rounded;fill.type=UnityEngine.UI.Image.Type.Sliced;
        }

        private void WeatherBadge(Transform parent,float x,float y,float w,float h)
        {
            var panel=Card(parent,"Weather "+Match.Weather,x,y,w,h);
            var icon=Rect("Weather icon",panel,.04f,.14f,.20f,.70f).gameObject.AddComponent<WeatherIcon>();icon.Kind=Match.Weather;icon.raycastTarget=false;
            Label(panel,MatchWeather.Name(Match.Weather),.29f,.10f,.68f,.40f,11,Ink,TextAnchor.MiddleLeft);
            Label(panel,MatchWeather.Temperature(Match.Weather),.29f,.49f,.65f,.40f,11,Gold,TextAnchor.MiddleLeft);
        }
        private void Field()
        {
            Panel(page,"Score",.025f,.02f,.95f,.065f,new Color(.025f,.09f,.07f,.97f));
            Label(page,ModernPlayerDevelopment.Club(Match.Profile).Replace(" SK",""),.045f,.026f,.24f,.048f,20,Ink);
            Panel(page,"Score tile",.31f,.025f,.25f,.050f,Gold);fieldScore=Label(page,Match.Goals+" : "+Match.OpponentGoals,.31f,.026f,.25f,.048f,22,Bg);
            Label(page,expansionTournament?"KUPA":standalonePractice?"ANTRENMAN":standalone?"MEYDAN":ModernCareer.Opponent(Match.Profile).Replace(" FK","").Replace(" SK",""),.58f,.026f,.22f,.048f,16,Ink);
            Button(page,"II",.825f,.012f,.145f,.080f,Pause,false,20);
            fieldEvent=Label(page,"",.045f,.098f,.73f,.032f,12,Gold,TextAnchor.MiddleLeft);
            var icon=Rect("Corner weather",page,.82f,.091f,.055f,.038f).gameObject.AddComponent<WeatherIcon>();icon.Kind=Match.Weather;icon.raycastTarget=false;
            Label(page,MatchWeather.Temperature(Match.Weather),.88f,.10f,.09f,.027f,11,Muted);
            var r=Rect("Playfield",page,.025f,.142f,.95f,.665f);r.gameObject.AddComponent<RectMask2D>();
            Pitch=Rect("Pitch",r,0,0,1,1).gameObject.AddComponent<ModernPitch>();Pitch.Match=Match;
            Pitch.Changed=()=>{Play(touchSound);Save();Render();};
            Pitch.Strike=()=>Play(heartbeatSound);
            Panel(page,"Timer backing",.76f,.146f,.18f,.037f,Bg).raycastTarget=false;
            timer=Label(page,"",.76f,.147f,.18f,.034f,12,Gold);
            RenderFieldMatchRole();
            FieldControls();
        }
        private void FieldControls()
        {
            if(fieldControls){fieldControls.gameObject.SetActive(false);Destroy(fieldControls.gameObject);}
            fieldControls=Rect("Field controls",page,0,.815f,1,.175f);
            status=powerLabel=null;powerBar=null;fieldPass=fieldShot=fieldReady=null;
            Panel(fieldControls,"Bottom controls",.025f,0,.95f,1,Surface);
            status=Label(fieldControls,Instruction(),.06f,.035f,.88f,.30f,16,Ink);
            if(ReplayActive)
            {ReplayControls(fieldControls,false);return;}
            if(ExpansionFieldControls())return;
            if(Match.Phase==ModernPhase.Result)
            {
                if(standalonePractice)
                {
                    Button(fieldControls,"ÇALIŞMA ÖZETİ  →",.055f,.47f,.56f,.45f,()=>{if(Match.Next())Render();},true,17);
                    Button(fieldControls,"TEKRAR DENE",.645f,.47f,.30f,.45f,RetryStandalone,false,15);
                }
                else
                {
                    bool replay=Pitch&&Pitch.Stadium&&Pitch.Stadium.LastGoalReplay!=null;
                    Button(fieldControls,standalone?"GÖREV SONUCU   →":Match.Position<2?"SONRAKİ POZİSYON   →":"MAÇ ÖZETİ   →",.055f,.47f,replay?.56f:.89f,.45f,()=>{if(Match.Next()){Save();Render();}},true,replay?15:19);
                    if(replay)Button(fieldControls,"GOLÜ İZLE",.645f,.47f,.30f,.45f,PlayCurrentGoal,false,15);
                }
            }
            else if(Match.Phase==ModernPhase.Defend)
                Label(fieldControls,"YÖN + ZAMAN · BIRAKARAK MÜDAHALE",.06f,.55f,.88f,.25f,12,Gold);
            else if(Match.Phase==ModernPhase.Aim)
            {
                fieldShot=Button(fieldControls,Match.SelectedFinish==FootballFinish.Chip?"AŞIRTMA":"ŞUT",.055f,.39f,.43f,.43f,()=>{bool chip=Match.SelectedFinish==FootballFinish.Chip;Match.SelectPass(false);if(Match.CanSelectFinish(FootballFinish.Chip))Match.SelectFinish(chip?FootballFinish.Ground:FootballFinish.Chip);Pitch.Cancel();Render();if(Pitch)Pitch.Prepare3D();},!Match.PassSelected,19);
                fieldPass=Button(fieldControls,"PAS  ·  EFE",.515f,.39f,.43f,.43f,()=>{Match.SelectPass(true);Pitch.Cancel();Render();if(Pitch)Pitch.Prepare3D();},Match.PassSelected,18);
                fieldPass.interactable=Match.CanPass;
                powerLabel=Label(fieldControls,"GÜÇ  0%",.06f,.84f,.30f,.13f,10,Gold,TextAnchor.MiddleLeft);
                var track=Panel(fieldControls,"Power",.37f,.875f,.56f,.065f,Bg);powerBar=Panel(track.transform,"Power fill",0,0,0,1,Gold);
            }
            else if(Match.Phase==ModernPhase.Contact)
            {
                Label(fieldControls,"ORTA: DÜZ  ·  ALT: AŞIRTMA",.055f,.44f,.89f,.20f,13,Gold);
                Label(fieldControls,"SOL TEMAS → SAĞ FALSO",.055f,.69f,.89f,.18f,11,Muted);
            }
            else if(Match.Phase==ModernPhase.Receive&&(Match.CanSelectFinish(FootballFinish.Volley)||Match.CanSelectFinish(FootballFinish.Header)))
            {
                FootballFinish special=Match.CanSelectFinish(FootballFinish.Header)?FootballFinish.Header:FootballFinish.Volley;
                Button(fieldControls,"KONTROL",.055f,.47f,.43f,.45f,()=>{Pitch.Cancel();Match.SelectFinish(FootballFinish.Ground);Render();},Match.SelectedFinish==FootballFinish.Ground,18);
                Button(fieldControls,special==FootballFinish.Header?"KAFA":"GELİŞİNE",.515f,.47f,.43f,.45f,()=>{Pitch.Cancel();Match.SelectFinish(special);Render();},Match.SelectedFinish!=FootballFinish.Ground,18);
            }
            else
            {
                Label(fieldControls,Match.Phase==ModernPhase.Receive?(standalone&&activeChallenge!=null?activeChallenge.ContactHint:Match.ScenarioObjective):Match.Phase==ModernPhase.Rebound?Match.ReboundSource:"TOPUN VE OYUNCULARIN HAREKETİNİ İZLE",.055f,.44f,.89f,.28f,12,Gold);
                if(Match.Phase==ModernPhase.Receive)Label(fieldControls,"Beklersen güvenli kontrol yapılır",.055f,.74f,.89f,.17f,11,Muted);
            }
        }
        private void Summary()
        {
            Panel(page,"Result portrait backdrop",0,.102f,1,.326f,Surface).raycastTarget=false;
            Shade(page,0,.102f,1,.326f,.25f,1);
            // The career footballer belongs to the home side; never place him behind the opponent badge.
            Avatar(page,.060f,.175f,.25f,.12f,Match.Profile.outfit,true,true);
            Header("MAÇ SONU / HAFTA "+Compact(Match.Profile.matches+1),"MAÇ ÖZETİ",ClubIcon.Trophy);
            var scoreboard=Rect("Final score",page,.04f,.133f,.92f,.29f);
            Label(scoreboard,"MAÇ TAMAMLANDI",.045f,.065f,.48f,.10f,12,Muted,TextAnchor.MiddleLeft);
            WeatherBadge(scoreboard,.61f,.04f,.35f,.19f);
            Crest(scoreboard,.74f,.28f,.16f,.23f,Ink,"R");
            Label(scoreboard,Match.TeamHomeScore+" : "+Match.OpponentGoals,.30f,.265f,.40f,.30f,44,Gold);
            Label(scoreboard,ModernPlayerDevelopment.Club(Match.Profile),.035f,.56f,.32f,.12f,17,Ink);
            Label(scoreboard,"DENİZ · #"+Match.Profile.shirtNumber,.035f,.68f,.32f,.09f,13,Muted);
            Label(scoreboard,ModernCareer.Opponent(Match.Profile),.645f,.56f,.32f,.12f,17,Ink);
            Label(scoreboard,Match.TeamHomeScore>Match.OpponentGoals?"GALİBİYET BİZİM":Match.TeamHomeScore==Match.OpponentGoals?"SON ANA KADAR BİRLİKTE":"YENİ MAÇ, YENİ HİKÂYE",.04f,.77f,.92f,.15f,20,Ink);
            var stats=Card(page,"Match statistics",.04f,.425f,.92f,.180f);
            SummaryRow(stats,"GOL",Match.Goals.ToString(),.06f);
            SummaryRow(stats,"PAS ARASI",Match.Defended?"1":"0",.37f);
            SummaryRow(stats,"HOCA GÜVENİ","+"+CappedGain(Match.Profile.trust,Match.Defended?3:1),.68f);
            var rewards=Card(page,"Match rewards",.04f,.607f,.92f,.095f);
            Icon(rewards,ClubIcon.Coin,.045f,.26f,.085f,.47f,Gold);
            Label(rewards,"MAÇ KAZANCI",.16f,.15f,.40f,.22f,11,Muted,TextAnchor.MiddleLeft);
            Label(rewards,"+"+Match.Reward,.16f,.40f,.40f,.57f,27,Gold,TextAnchor.MiddleLeft);
            Label(rewards,"TAKİPÇİ",.61f,.15f,.32f,.22f,11,Muted);
            Label(rewards,"+"+(20+Match.Goals*35),.61f,.40f,.32f,.57f,27,Ink);
            Label(page,"Pas "+Match.CompletedPasses+"  ·  Top kazanma "+Match.WonBalls+"  ·  Not "+Match.PlayerRating.ToString("0.0"),.06f,.706f,.88f,.028f,14,Muted);
            PositionAnalysisSummary(page,.738f,.075f);
            Button(page,"TELEFONA DÖN",.04f,.818f,.92f,.075f,()=>ContinueMatchResult(),true,25);
            Button(page,"KARİYERE DÖN",.04f,.908f,.92f,.075f,()=>ContinueMatchResult(false),false,15);
        }
        private void Avatar(Transform parent,float x,float y,float w,float h,int kit,bool matchKit=false,bool bust=false,int view=0,bool kitPreview=false)
        {
            var r=Rect("Player portrait artwork",parent,x,y,w,h);var image=r.gameObject.AddComponent<ModernPortrait>();image.Outfit=kit;image.MatchKit=matchKit;image.Bust=bust;image.View=view;image.KitPreview=kitPreview;image.ShirtNumber=Match.Profile.shirtNumber;image.ClubId=Match.Profile.clubId;image.raycastTarget=false;
        }
        private void Nav()
        {
            Panel(page,"Navigation",0,.909f,1,.091f,Surface);
            string[] labels={"Kariyer","Telefon","Sosyal","Stil"};
            ClubIcon[] icons={ClubIcon.Football,ClubIcon.Phone,ClubIcon.Mail,ClubIcon.Shirt};
            for(int i=0;i<labels.Length;i++)
            {
                string label=labels[i];bool active=Tab==label;
                var button=Button(page,label.ToUpperInvariant(),.018f+i*.245f,.916f,.23f,.079f,()=>SwitchTab(label),false,12);
                button.GetComponent<UnityEngine.UI.Image>().color=active?Raised:Surface;
                PlaceButtonLabel(button,.04f,.59f,.92f,.31f,TextAnchor.MiddleCenter);
                button.GetComponentInChildren<UnityEngine.UI.Text>().color=active?Gold:Muted;
                Icon(button.transform,icons[i],.39f,.12f,.22f,.36f,active?Gold:Muted);
                if(active){var activeLine=Panel(button.transform,"Active tab",.28f,.01f,.44f,.025f,Gold);activeLine.raycastTarget=false;}
            }
        }
        public void SwitchTab(string tab) { if(Match.Phase!=ModernPhase.Home||transitionActive||resultCommitPending)return;ClearMatchPreparation();CloseModal();PausePhoneGame();ResetPhoneNavigation();Tab=tab;Render(); }
        public void SetFixture(ModernMatch fixture,string tab="Kariyer") { resultCommitPending=false;presentationSuspended=false;ClearMatchPreparation();PausePhoneGame();ResetPhoneNavigation();CloseModal();standalone=standalonePractice=false;careerSession=null;dribbleChoosing=false;expansionTournament=false;Match=fixture;Tab=tab;Render(); }
        private void Save() { if(Store!=null&&!standalone&&!Match.IsFixture)Store.Save(Match); }
        private void Pause()
        {
            if(Match.Paused)return;Match.Paused=true;if(Pitch)Pitch.Cancel();Save();
            Modal("OYUN DURAKLATILDI","Hazır olduğunda sahaya dön.\nOyunu kapatırsan bu pozisyon\nyeniden başlar.",()=>{Match.Paused=false;});
            if(standalone)Button(modal,"ÇALIŞMAYA DÖN",.09f,.74f,.82f,.078f,ReturnToCareer,false,19);
        }
        private void Settings()
        {
            if(Pitch){Pitch.FullPreview=fullPreview;Pitch.ReducedMotion=!motion;}
            CloseModal();
            modal=Rect("Settings",safe,0,0,1,1);Panel(modal,"Shade",0,0,1,1,new Color(0,0,0,.85f));Card(modal,"Settings card",.04f,.16f,.92f,.73f);
            Icon(modal,ClubIcon.Settings,.10f,.24f,.07f,.046f,Gold);
            Label(modal,"OYUN HİSSİ",.20f,.238f,.68f,.053f,25,Ink,TextAnchor.MiddleLeft);
            Label(modal,"Kendi ritminde oyna.",.10f,.300f,.80f,.035f,15,Muted,TextAnchor.MiddleLeft);
            Button(modal,"SES  ·  "+(sound?"AÇIK":"KAPALI"),.09f,.370f,.82f,.09f,()=>{sound=!sound;Settings();},false,20);
            Button(modal,"HAREKET  ·  "+(motion?"NORMAL":"AZALTILMIŞ"),.09f,.488f,.82f,.09f,()=>{motion=!motion;Settings();},false,19);
            Label(modal,"Ayarlar bu açık oyun oturumu için geçerlidir.",.09f,.756f,.82f,.025f,10,Muted);
            Button(modal,"YARDIM · "+(fullPreview?"ÖĞREN":"STANDART"),.09f,.595f,.82f,.075f,()=>{fullPreview=!fullPreview;Settings();},false,16);
            Button(modal,"GÖRÜNTÜ · "+ModernRenderQuality.Label,.09f,.678f,.82f,.075f,()=>{ModernRenderQuality.Current=(ModernGraphicsQuality)(((int)ModernRenderQuality.Current+1)%3);Settings();},false,17);
            Button(modal,"TAMAM",.09f,.794f,.82f,.075f,CloseModal,true,21);
        }
        private void Modal(string title,string body,Action close)
        {
            CloseModal();modal=Rect("Pause",safe,0,0,1,1);
            Panel(modal,"Shade",0,0,1,1,new Color(0,0,0,.84f));Card(modal,"Pause card",.04f,.25f,.92f,standalone?.60f:.49f);
            Label(modal,title,.08f,.29f,.84f,.065f,25,Gold);Label(modal,body,.10f,.39f,.80f,.16f,19,Ink);
            Button(modal,"DEVAM ET",.09f,.615f,.82f,.09f,()=>{CloseModal();close();},true,23);
        }
        private void CloseModal(){if(modal){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}modal=null;}
        private void OnApplicationFocus(bool focus){presentationSuspended=!focus;if(!focus){if(ReplayActive)PauseGoalReplay();PausePhoneGame();if(Match!=null&&Match.OnPitch&&Match.Phase!=ModernPhase.Result)Pause();}}
        private void OnApplicationPause(bool pause){presentationSuspended=pause;if(pause){if(ReplayActive)PauseGoalReplay();PausePhoneGame();if(Match!=null){if(Match.OnPitch&&Match.Phase!=ModernPhase.Result)Pause();else Save();}}}
        private void OnApplicationQuit(){if(Match!=null){SettleTournamentBeforeExit();if(resultCommitPending)Store.Save(careerSession??Match);else Save();}}
        private static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){return RetroUI.Rect(name,parent,x,y,w,h);}
        private static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color color){return RetroUI.Panel(parent,name,x,y,w,h,color);}
        private static RectTransform Card(Transform parent,string name,float x,float y,float w,float h,Color? fill=null)
        {
            var frame=Panel(parent,name,x,y,w,h,Border);frame.raycastTarget=false;
            frame.sprite=ModernProUI.Rounded;frame.type=UnityEngine.UI.Image.Type.Sliced;
            
            var inner=Panel(frame.transform,"Inset",0,0,1,1,fill??Surface);
            inner.sprite=ModernProUI.Rounded;inner.type=UnityEngine.UI.Image.Type.Sliced;
            inner.rectTransform.offsetMin=new Vector2(1,1);inner.rectTransform.offsetMax=new Vector2(-1,-1);inner.raycastTarget=false;
            return frame.rectTransform;
        }
        private static Text Label(Transform parent,string text,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=RetroUI.Label(parent,text,x,y,w,h,size,color,align);
            label.font=ModernProUI.Font(size>=20?2:size>=15?1:0)??label.font;
            label.fontStyle=FontStyle.Normal;
            return label;
        }
        private static Button Button(Transform parent,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action,bool primary,int size)
        {
            var image=Panel(parent,text,x,y,w,h,primary?Gold:Raised);Label(image.transform,text,.04f,.08f,.92f,.84f,size,primary?Bg:Ink);
            image.sprite=ModernProUI.Rounded;image.type=UnityEngine.UI.Image.Type.Sliced;
            var button=image.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var colors=button.colors;colors.highlightedColor=new Color(.94f,.94f,.94f);colors.pressedColor=new Color(.70f,.70f,.70f);colors.fadeDuration=.08f;button.colors=colors;
            button.navigation=new Navigation{mode=Navigation.Mode.None};return button;
        }
        private static void PlaceButtonLabel(Button button,float x,float y,float w,float h,TextAnchor alignment)
        {
            var label=button.GetComponentInChildren<UnityEngine.UI.Text>();var rect=label.rectTransform;
            rect.anchorMin=new Vector2(x,1-y-h);rect.anchorMax=new Vector2(x+w,1-y);rect.offsetMin=rect.offsetMax=Vector2.zero;label.alignment=alignment;
        }
        private static void Icon(Transform parent,ClubIcon kind,float x,float y,float w,float h,Color tint)
        {
            var icon=Rect("Icon "+kind,parent,x,y,w,h).gameObject.AddComponent<ModernClubIcon>();icon.Kind=kind;icon.color=tint;icon.raycastTarget=false;
        }
        private static void Backdrop(Transform parent,float x,float y,float w,float h,float opacity)
        {
            var art=Rect("Club room",parent,x,y,w,h).gameObject.AddComponent<ModernClubBackdrop>();art.color=new Color(1,1,1,opacity);art.raycastTarget=false;
        }
        private static string Compact(int value)
        {
            if(value>=1000000)return (value/1000000d).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+" Mn";
            if(value>=10000)return (value/1000d).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+" B";
            return value.ToString();
        }
        private static int CappedGain(int value,int gain){return Mathf.Clamp(100-value,0,gain);}
        private static void Segments(Transform parent,float x,float y,float w,float h,int value)
        {
            var rail=Rect("Segmented meter",parent,x,y,w,h);
            for(int i=0;i<10;i++)
            {
                var slot=Panel(rail,"Segment "+i,i*.1f,0,.088f,1,Border);slot.raycastTarget=false;
                float amount=Mathf.Clamp01(value/10f-i);
                if(amount>0){var fill=Panel(slot.transform,"Fill",0,0,amount,1,Gold);fill.raycastTarget=false;}
            }
        }
        private static void StatusRow(Transform parent,string name,int value,float x,float y,float w,float h)
        {
            var row=Rect(name,parent,x,y,w,h);Label(row,name,0,0,.32f,1,12,Ink,TextAnchor.MiddleLeft);
            Segments(row,.36f,.27f,.45f,.46f,value);Label(row,value.ToString(),.84f,0,.16f,1,14,Ink,TextAnchor.MiddleRight);
        }
        private void Bubble(string name,string sender,string message,float x,float y,float w,float h,bool outgoing)
        {
            var bubble=Card(page,name,x,y,w,h,outgoing?RetroUI.Hex(0xC3D6DE):RetroUI.Hex(0xDAE4E8));
            Label(bubble,sender,.055f,.09f,.89f,.20f,10,RetroUI.Hex(0x48565F),TextAnchor.MiddleLeft);
            Label(bubble,message,.055f,.32f,.89f,.59f,18,Bg,TextAnchor.MiddleLeft);
        }
        private void ChemistryNote(float y)
        {
            var note=Card(page,"Duo status",.04f,y,.92f,.055f);
            Icon(note,Match.Profile.chemistry>=60?ClubIcon.Check:ClubIcon.Football,.035f,.25f,.06f,.50f,Gold);
            Label(note,Match.Profile.chemistry>=60?"Yüksek kimya · Efe daha hızlı ve isabetli.":"Pas kullanılabilir · Kimya 60'ta Efe güçlenir.",.12f,.12f,.84f,.76f,12,Muted,TextAnchor.MiddleLeft);
        }
        private void ChoiceButton(string title,string effect,float x,float y,float w,float h,UnityEngine.Events.UnityAction action,bool primary)
        {
            var button=Button(page,title,x,y,w,h,action,primary,21);
            PlaceButtonLabel(button,.04f,.14f,.92f,.40f,TextAnchor.MiddleCenter);
            Label(button.transform,effect,.04f,.61f,.92f,.26f,14,primary?Bg:Muted);
        }
        private static void SummaryRow(Transform parent,string name,string value,float y)
        {
            Label(parent,name,.055f,y,.63f,.25f,17,Muted,TextAnchor.MiddleLeft);
            Label(parent,value,.73f,y,.21f,.25f,23,Ink,TextAnchor.MiddleRight);
            if(y<.6f){var rule=Panel(parent,"Row divider",.05f,y+.28f,.90f,.008f,Border);rule.raycastTarget=false;}
        }
    }
}
