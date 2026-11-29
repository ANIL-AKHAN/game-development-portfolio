using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace G02
{
    public enum CentreScreen { Lobby, Rules, Playing, Final, Paused, ConfirmExit, Results, Options, ConfirmNew, Room, Profile, Career, EditProfile }

    // Owns screen navigation and the lifetime of exactly one local match view.
    public sealed partial class CompetitionCentre : MonoBehaviour
    {
        public CentreScreen ScreenState { get; private set; }
        public BotGameView GameView { get; private set; }
        [SerializeField] private Sprite matchLogo;
        internal Sprite MatchLogo => matchLogo;
        public MatchController Match { get { return GameView == null ? null : GameView.Controller; } }
        private RectTransform safe, content;
        private Canvas canvas;
        private CanvasScaler scaler;
        private Font regular, bold;
        private float lastWidth, lastHeight;
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

        private void Awake()
        {
            if(Camera.main==null){var camera=new GameObject("Centre Camera",typeof(Camera));camera.transform.SetParent(transform,false);camera.tag="MainCamera";camera.transform.localPosition=new Vector3(0,0,-10);camera.GetComponent<Camera>().backgroundColor=MatchTheme.Background;camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;}
            if(FindAnyObjectByType<EventSystem>()==null){var events=new GameObject("Centre EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));events.transform.SetParent(transform,false);events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            regular=Resources.Load<Font>("G02/Nunito-Regular");bold=Resources.Load<Font>("G02/Nunito-Bold");
            var root=Node("Centre Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
            root.gameObject.AddComponent<FontAtlasRefresh>().Configure(regular,bold);
            scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(480,900);scaler.matchWidthOrHeight=0;
            root.gameObject.AddComponent<GraphicRaycaster>();
            safe=Node("Centre Safe Area",root);Stretch(safe);
            content=Node("Centre Content",safe);Stretch(content);
            SetupModules();Canvas.ForceUpdateCanvases();Show(CentreScreen.Lobby);
        }

        private void Update()
        {
            if(ScreenState==CentreScreen.Playing&&Match!=null&&Match.Session.MatchComplete){Match.PrepareFinal();GameView.gameObject.SetActive(false);Show(Match.Final!=null?CentreScreen.Final:CentreScreen.Results);}
            UpdateFinal();
            UpdateModules();
        }
        private void LateUpdate()
        {
            if(safe==null||Screen.width==0||Screen.height==0)return;
            scaler.matchWidthOrHeight=Screen.width>Screen.height?1:0;
            var area=Screen.safeArea;float max=480*canvas.scaleFactor;
            if((ScreenState==CentreScreen.Final&&finalInput!=null||ScreenState==CentreScreen.EditProfile&&profileInput!=null)&&TouchScreenKeyboard.visible){float keyboardHeight=TouchScreenKeyboard.area.height;if(keyboardHeight<=0)keyboardHeight=Screen.height*.4f;if(keyboardHeight<Screen.height*.75f)area.yMin=Mathf.Max(area.yMin,keyboardHeight);}
            if(max>0&&area.width>max){float centre=area.center.x;area.xMin=centre-max*.5f;area.xMax=centre+max*.5f;}
            safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
            if(Mathf.Abs(safe.rect.width-lastWidth)>1||Mathf.Abs(safe.rect.height-lastHeight)>1)Draw();
            FinalViewReady();
        }
        private void OnDestroy(){SaveProgress();CloseRoom();if(careerFillSprite!=null)Destroy(careerFillSprite);if(Match!=null)Match.Stop();}
        private void Show(CentreScreen screen){ScreenState=screen;if(screen==CentreScreen.Results){if(Match!=null&&resultMatch!=Match.MatchId){resultMatch=Match.MatchId;resultReceipt=null;resultAnimation=0;careerFailure=false;}SettleCareer();}Draw();}

        public void StartMatch()
        {
            StartMatchFromScreen(false);
        }

        private void StartMatchFromScreen(bool confirmed)
        {
            if (confirmed && ScreenState != CentreScreen.ConfirmNew) return;
            if (!confirmed && ScreenState != CentreScreen.Lobby && ScreenState != CentreScreen.Rules &&
                ScreenState != CentreScreen.Results && ScreenState != CentreScreen.Career) return;

            bool pendingCareer = !TrySettleCareerBeforeReplacement();
            bool hasExistingSave = PersistenceEnabled && saved != null && ScreenState != CentreScreen.Results;
            if (!confirmed && (pendingCareer || hasExistingSave))
            {
                confirmReturnsToResults = ScreenState == CentreScreen.Results;
                warnCareerDiscard = pendingCareer;
                Show(CentreScreen.ConfirmNew);
                return;
            }
            if (pendingCareer)
            {
                careerFailure = false;
                careerNotice = careerStore?.Notice ?? "";
            }
            ReleaseMatch();
            var root=new GameObject("Centre Bot Match");root.transform.SetParent(transform,false);root.SetActive(false);
            GameView=root.AddComponent<BotGameView>();GameView.CentreHosted=true;root.SetActive(true);
            int seed=Environment.TickCount;var pack=PuzzlePack.CreateVariedMatch(seed,PreferencesEnabled?PlayerPrefs.GetString("G02.Recent","").Split('|'):null);GameView.AttachMatch(new MatchController(pack,seed:seed,withFinal:true));
            if(PreferencesEnabled){var history=new System.Collections.Generic.List<string>(PlayerPrefs.GetString("G02.Recent","").Split('|'));foreach(var p in pack){history.Remove(p.Id);history.Add(p.Id);}while(history.Count>24)history.RemoveAt(0);PlayerPrefs.SetString("G02.Recent",String.Join("|",history.ToArray()));PlayerPrefs.Save();}
            Match.SetDifficulty(difficulty);
            finalDraft="";finalCategory="";finalHumanSequence=0;lastFinal=null;
            Show(CentreScreen.Playing);
            SaveProgress();
        }
        public void PauseMatch()
        {
            if((ScreenState!=CentreScreen.Playing&&ScreenState!=CentreScreen.Final)||GameView==null)return;
            pausedFrom=ScreenState;
            GameView.SetMenuPaused(true);SaveProgress();Show(CentreScreen.Paused);
        }
        public void ResumeMatch()
        {
            if(ScreenState!=CentreScreen.Paused||GameView==null)return;
            GameView.SetMenuPaused(false);if(applicationPaused)Match.SetPaused(true);Show(pausedFrom);
        }
        private void ReleaseMatch()
        {
            if(GameView==null)return;
            GameView.Controller.Stop();GameView.gameObject.SetActive(false);Destroy(GameView.gameObject);GameView=null;
        }
        private void ReturnToLobby(){SaveProgress();ReleaseMatch();Show(CentreScreen.Lobby);}

        private void Draw()
        {
            RememberFinalSelection();
            RememberProfileFocus();
            foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            float w=safe.rect.width,h=safe.rect.height;if(w<100)w=480;if(h<200)h=900;lastWidth=w;lastHeight=h;
            if(ScreenState==CentreScreen.Playing){
                ActionButton("Duraklat",w-82,12,66,44,PauseMatch,false,12);
                return;
            }
            if(ScreenState==CentreScreen.Paused||ScreenState==CentreScreen.ConfirmExit){DrawPause(w,h);return;}
            var background=Node("Menu Studio Background",content);
            Stretch(background);
            Panel(background,MatchTheme.Background,MatchTheme.Stage,MatchTheme.Background,0,0);
            background.GetComponent<StudioPanel>().raycastTarget=true;
            if(ScreenState==CentreScreen.Final){DrawFinal(w,h);return;}
            if(ScreenState==CentreScreen.Options||ScreenState==CentreScreen.ConfirmNew){DrawOptions(w,h);return;}
            if(ScreenState==CentreScreen.Room){DrawRoom(w,h);return;}
            if(ScreenState==CentreScreen.Profile){DrawProfile(w,h);return;}
            if(ScreenState==CentreScreen.Career){DrawCareer(w,h);return;}
            if(ScreenState==CentreScreen.EditProfile){DrawEditProfile(w,h);return;}
            bool compact=h<800;Header(w,compact);
            if(ScreenState==CentreScreen.Lobby)DrawLobby(w,h,compact);
            else if(ScreenState==CentreScreen.Rules)DrawRules(w,h,compact);
            else DrawResults(w,h,compact);
        }
        private void Header(float w,bool compact)
        {
            DrawCentreLogo("Centre Brand",w*.26f,18,w*.48f,54);
            TextAt(content,"Yarışma Merkezi",24,80,w-48,32,22,MatchTheme.Lavender,true);
        }
        private void DrawCentreLogo(string name,float x,float y,float width,float height)
        {
            var logo=Box(name,x,y,width,height,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,height*.5f);
            if(MatchLogo==null)
            {
                TextAt(logo,"LOGO ALANI",0,0,width,height,13,MatchTheme.Muted,true);
                return;
            }
            var art=Node("Logo Sprite",logo);
            Place(art,10,4,width-20,height-8);
            var image=art.gameObject.AddComponent<Image>();
            image.sprite=MatchLogo;
            image.preserveAspect=true;
            image.raycastTarget=false;
        }
        private void DrawLobby(float w,float h,bool compact)
        {
            ActionButton("Profilim",24,116,108,48,OpenProfile,false,16);
            ActionButton("Kariyerim",w-132,116,108,48,OpenCareer,false,16);
            float diameter=compact?146:198;
            WheelEmblem(w*.5f-diameter*.5f,154,diameter);
            var badge=Box("Bot Trial Badge",w*.5f-93,120,186,27,MatchTheme.Mint,MatchTheme.MintShade,MatchTheme.Mint,13);
            TextAt(badge,"BOTLU DENEME",0,0,186,27,14,MatchTheme.Background,true);
            float y=compact?308:364,ph=compact?184:212;
            var lobby=Box("Contestant Lobby",24,y,w-48,ph,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,24);
            var heading=Box("Match Format",38,y+14,w-76,42,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,16);
            TextAt(heading,"3 tur + final · En yüksek kasa kazanır",0,0,w-76,42,18,MatchTheme.Text,true);
            float cw=(w-100)/3,cy=y+74,ch=ph-94;
            for(int seat=0;seat<3;seat++){
                var card=Box("Lobby Seat "+seat,38+seat*(cw+12),cy,cw,ch,MatchTheme.Raised,MatchTheme.Background,seat==0?MatchTheme.Mint:MatchTheme.Edge,16);
                TextAt(card,seat==0?"SEN":seat==1?"ADA · BOT":"EFE · BOT",2,8,cw-4,30,seat==0?21:16,seat==0?MatchTheme.Mint:MatchTheme.Text,true);
                DrawSeatIcon(card,cw*.5f-28,compact?32:50,56,seat>0);
            }
            if(PersistenceEnabled){
                if(saved!=null)ActionButton("DEVAM ET",24,h-220,(w-60)/2,48,ContinueSaved,true,18);
                ActionButton("Ayarlar",saved!=null?w/2+6:24,h-220,saved!=null?(w-60)/2:w-48,48,()=>Show(CentreScreen.Options),false,18);
            }else TextAt(content,"Sen ve iki bot, aynı panoda yarışıyorsunuz.",30,h-210,w-60,40,17,MatchTheme.Muted);
            Footer(w,h,"BOTLARLA DENE",StartMatch,"Nasıl oynanır",()=>{if(ScreenState==CentreScreen.Lobby)Show(CentreScreen.Rules);});
        }
        private void DrawRules(float w,float h,bool compact)
        {
            TextAt(content,"Nasıl oynanır",24,compact?134:160,w-48,46,28,MatchTheme.Text,true);
            string[] rules={"Doğru harf: puan kazan, sıran sürsün.","Yanlış, pas veya iflas: sıra değişir.\nİflas tur puanını sıfırlar.","Sesli harf: 250 tur puanı.\nSesli için ayrıca puan verilmez.","3 tur sonunda en yüksek kasa kazanır."};
            float y=compact?192:230,gap=compact?80:100;
            for(int i=0;i<rules.Length;i++){
                var card=Box("Rule "+(i+1),24,y+i*gap,w-48,gap-10,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,16);
                TextAt(card,(i+1).ToString(),8,0,44,gap-10,28,MatchTheme.Mint,true);
                TextAt(card,rules[i],62,5,w-126,gap-20,compact?16:19,MatchTheme.Text,true,TextAnchor.MiddleLeft);
            }
            Footer(w,h,"ANLADIM, BAŞLA",StartMatch,"Ana menü",()=>{if(ScreenState==CentreScreen.Rules)Show(CentreScreen.Lobby);});
        }
        private void DrawResults(float w,float h,bool compact)
        {
            if(Match==null){ReturnToLobby();return;}
            TextAt(content,"Yarışma tamamlandı",24,124,w-48,34,24,MatchTheme.Text,true);
            TextAt(content,Match.WinnerText(),30,160,w-60,compact?46:64,compact?24:29,MatchTheme.Mint,true);
            TextAt(content,compact&&Match.Final!=null?"3 tur · Kasa · Final bonusu +"+Match.Final.Bonus:"3 tur · Ana maç kasası",24,compact?204:228,w-48,compact?22:26,16,MatchTheme.Muted);
            if(Match.Final!=null&&!compact)TextAt(content,"Final bonusu +"+Match.Final.Bonus+" · Kasalar korunur",24,258,w-48,24,14,MatchTheme.Muted);
            float baseY=h-366,cw=(w-76)/3;
            int[] order=Match.Ranking();int[] positions={order[1],order[0],order[2]};
            for(int i=0;i<3;i++){
                int seat=positions[i],rank=Match.RankOf(seat);float height=(compact?62:128)+(rank==1?24:rank==2?12:0);
                Color top=rank==1?MatchTheme.Mint:rank==2?MatchTheme.Lavender:MatchTheme.Raised;
                Color bottom=rank==1?MatchTheme.MintShade:rank==2?MatchTheme.Lavender:MatchTheme.Surface;
                float x=28+i*(cw+10),y=baseY-height;
                Color ink=rank==3?MatchTheme.Text:MatchTheme.Background;
                var podium=Box("Podium Seat "+seat,x,y,cw,height,top,bottom,top,18);
                var cap=Box("Podium Cap "+seat,x,y-5,cw,18,top,top,MatchTheme.Text,9);
                TextAt(content,Match.Session.PlayerName(seat)+(seat>0?" · BOT":""),x-3,y-(compact?36:45),cw+6,compact?30:34,17,MatchTheme.Text,true);
                TextAt(podium,rank.ToString(),0,compact?13:8,cw,compact?26:48,compact?18:32,ink,true);
                if(!compact)TextAt(podium,"Toplam kasa",3,height-70,cw-6,24,13,ink,true);
                TextAt(podium,Match.Session.PlayerBank(seat).ToString("N0",TurkishCulture),2,height-(compact?32:44),cw-4,compact?30:40,compact?20:26,ink,true);
            }
            Box("Podium Stage",22,baseY,w-44,16,MatchTheme.Raised,MatchTheme.Background,MatchTheme.Metal,8);
            DrawCareerResult(w,h-338);
            Footer(w,h,"YENİDEN YARIŞ",StartMatch,"Ana menü",()=>{if(ScreenState==CentreScreen.Results)ReturnToLobby();});
        }
        private void DrawPause(float w,float h)
        {
            var scrim=Node("Pause Input Blocker",content);Stretch(scrim);var image=scrim.gameObject.AddComponent<Image>();image.color=new Color(.08f,.055f,.13f,.94f);image.raycastTarget=true;
            bool confirm=ScreenState==CentreScreen.ConfirmExit;float y=Mathf.Max(90,(h-380)*.5f);
            Box("Pause Panel",24,y,w-48,380,MatchTheme.Raised,MatchTheme.Background,MatchTheme.Mint,24);
            TextAt(content,confirm?"Maçtan çıkılsın mı?":"Yarışma duraklatıldı",42,y+24,w-84,66,27,MatchTheme.Text,true);
            TextAt(content,confirm?(PersistenceEnabled?"Maçın kaydedilir.\nAna menüden devam edebilirsin.":"Bu maç kaydedilmiyor.\nMenüye dönersen mevcut maç biter."):"Çark ve botlar bekliyor.\nHazır olduğunda devam et.",44,y+106,w-88,96,20,MatchTheme.Muted);
            ActionButton(confirm?"Maçı bitir":"Devam et",44,y+218,w-88,60,()=>{if(confirm){if(ScreenState==CentreScreen.ConfirmExit)ReturnToLobby();}else ResumeMatch();},true,24);
            ActionButton(confirm?"Vazgeç":"Ana menü",44,y+294,w-88,54,()=>{if(confirm){if(ScreenState==CentreScreen.ConfirmExit)Show(CentreScreen.Paused);}else if(ScreenState==CentreScreen.Paused)Show(CentreScreen.ConfirmExit);},false,21);
        }
        private void Footer(float w,float h,string primary,Action first,string secondary,Action second)
        {ActionButton(primary,24,h-154,w-48,68,first,true,27);ActionButton(secondary,38,h-70,w-76,50,second,false,22);}
        private void WheelEmblem(float x,float y,float size)
        {
            var disc=Node("Lobby Wheel",content);Place(disc,x,y,size,size);var wheel=disc.gameObject.AddComponent<WheelGraphic>();wheel.CasinoStyle=true;wheel.raycastTarget=false;
            disc.gameObject.AddComponent<HorizontalWheelLabels>().Configure(bold);
            float hubDiameter=SapphireWheelArtwork.Hub!=null?SapphireWheelArtwork.HubDiameter:.24f;
            var hub=Node("Lobby Wheel Hub",content);Place(hub,x+size*(1-hubDiameter)*.5f,y+size*(1-hubDiameter)*.5f,size*hubDiameter,size*hubDiameter);hub.gameObject.AddComponent<WheelHubGraphic>().raycastTarget=false;
            var pointer=Node("Lobby Pointer",content);Place(pointer,x+size*.45f,y-3,size*.1f,size*.12f);var symbol=pointer.gameObject.AddComponent<StudioSymbol>();symbol.Kind=StudioSymbol.Shape.Pointer;symbol.color=StudioTheme.Hex("D7E3EF");symbol.raycastTarget=false;
            if(SapphireWheelArtwork.AddPointer(content,x,y,size))symbol.enabled=false;
        }
        private void DrawSeatIcon(Transform parent,float x,float y,float size,bool robot)
        {
            if(robot){
                IconBox(parent,x+8,y+13,size-16,size-23,MatchTheme.Text,10);IconBox(parent,x+12,y+17,size-24,size-31,MatchTheme.Background,7);
                IconBox(parent,x+17,y+24,7,8,MatchTheme.Text,4);IconBox(parent,x+32,y+24,7,8,MatchTheme.Text,4);
                IconBox(parent,x+26,y+4,4,12,MatchTheme.Text,1);IconBox(parent,x+23,y,10,10,MatchTheme.Text,5);
                IconBox(parent,x+1,y+24,5,13,MatchTheme.Text,2);IconBox(parent,x+50,y+24,5,13,MatchTheme.Text,2);
            }else{
                IconBox(parent,x+16,y,24,24,MatchTheme.Text,12);IconBox(parent,x+20,y+4,16,16,MatchTheme.Background,8);
                IconBox(parent,x+4,y+29,48,27,MatchTheme.Text,13);IconBox(parent,x+9,y+34,38,22,MatchTheme.Background,10);
            }
        }
        private void IconBox(Transform parent,float x,float y,float w,float h,Color colour,float radius)
        {var rect=Node("Seat Icon",parent);Place(rect,x,y,w,h);Panel(rect,colour,colour,colour,radius,0);}
        private void Star(Transform parent,float x,float y,float size,Color color)
        {var rect=Node("Star",parent);Place(rect,x,y,size,size);var symbol=rect.gameObject.AddComponent<StudioSymbol>();symbol.Kind=StudioSymbol.Shape.Star;symbol.color=color;symbol.raycastTarget=false;}
        private RectTransform Box(string name,float x,float y,float w,float h,Color top,Color bottom,Color edge,float radius)
        {var rect=Node(name,content);Place(rect,x,y,w,h);Panel(rect,top,bottom,edge,radius,2);return rect;}
        private static void Panel(RectTransform rect,Color top,Color bottom,Color edge,float radius,float border)
        {var panel=rect.gameObject.AddComponent<StudioPanel>();panel.Top=top;panel.Bottom=bottom;panel.Edge=edge;panel.Radius=radius;panel.Border=border;panel.raycastTarget=false;}
        private Button ActionButton(string name,float x,float y,float w,float h,Action action,bool primary,int size)
        {
            var rect=Box(name,x,y,w,h,primary?MatchTheme.Mint:MatchTheme.Raised,primary?MatchTheme.MintShade:MatchTheme.Surface,primary?MatchTheme.Mint:MatchTheme.Edge,17);
            var panel=rect.GetComponent<StudioPanel>();panel.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=panel;button.onClick.AddListener(()=>action());
            var colours=button.colors;colours.pressedColor=new Color(.78f,.85f,.95f);colours.highlightedColor=new Color(.95f,.98f,1);button.colors=colours;
            TextAt(rect,name,6,0,w-12,h,size,primary?MatchTheme.Background:MatchTheme.Text,true);return button;
        }
        private Text TextAt(Transform parent,string value,float x,float y,float w,float h,int size,Color color,bool heavy=false,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            var rect=Node("Text",parent);Place(rect,x,y,w,h);var text=rect.gameObject.AddComponent<Text>();text.font=heavy?bold:regular;text.text=value;text.fontSize=size;text.color=color;text.raycastTarget=false;text.alignment=alignment;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;return text;
        }
        private static RectTransform Node(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
        private static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        private static void Place(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
    }
}
