using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
#endif
namespace G02
{
    public partial class SoloGameView:MonoBehaviour
    {
        protected virtual bool IsBotMode { get { return false; } }
        private bool HumanTurn { get { return !IsBotMode || round.CurrentPlayer == 0; } }
        public MatchController Controller { get; private set; }
        public bool CentreHosted;
        private int matchVersion;
        public float BotDelay = GamePacing.BotThinkSeconds;
        private RoundSession round;
        private Puzzle[] puzzles;
        private int puzzleIndex;
        private System.Random random;
        private RectTransform safeRoot,actions,stats,boardViewport,boardContent,boardFrame;
        private RectTransform wheelDisc;
        private Text category,message,wheel;
        private InputField solution;
        private Font font,boldFont;
        private Canvas canvas;
        private CanvasScaler scaler;
        private Camera gameCamera;
        private bool paused;
        private bool menuPaused,applicationPaused;
        private float actionWidth,viewportHeight;
        private string draft="";
        public string SolutionDraft {get{return draft;}set{draft=value??"";if(canvas!=null)Refresh();}}

        protected virtual void Awake()
        {
            gameCamera=Camera.main;
            if(gameCamera==null){var cameraObject=new GameObject("G02 Camera",typeof(Camera));cameraObject.transform.SetParent(transform,false);cameraObject.transform.localPosition=new Vector3(0,0,-10);cameraObject.tag="MainCamera";gameCamera=cameraObject.GetComponent<Camera>();gameCamera.orthographic=true;}
            gameCamera.clearFlags=CameraClearFlags.SolidColor;gameCamera.backgroundColor=StudioTheme.Navy;
            puzzles=PuzzlePack.Create();round=new RoundSession(puzzles[0],IsBotMode);random=new System.Random();
            if(IsBotMode){Controller=new MatchController(puzzles,round,Environment.TickCount);matchVersion=Controller.Version;}
            font=Resources.Load<Font>("G02/Nunito-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            boldFont=Resources.Load<Font>("G02/Nunito-Bold")??font;
            if(FindAnyObjectByType<EventSystem>()==null){var events=new GameObject("G02 EventSystem",typeof(EventSystem));events.transform.SetParent(transform,false);
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }
            var go=new GameObject("G02 Studio Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform,false);
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            go.AddComponent<FontAtlasRefresh>().Configure(font,boldFont);
            scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(480,900);scaler.matchWidthOrHeight=Screen.width>Screen.height?1:0;
            var backdrop=Node("Studio background",go.transform);Stretch(backdrop);
            if (UseMetalWheel) Panel(backdrop, MatchTheme.Background, MatchTheme.Stage, MatchTheme.Background, 0, 0);
            else
            {
                var image=backdrop.gameObject.AddComponent<RawImage>();image.texture=Resources.Load<Texture2D>("G02/studio-background");image.color=image.texture==null?StudioTheme.Navy:Color.white;image.raycastTarget=false;
            }
            safeRoot=Node("Safe area",go.transform);Stretch(safeRoot);
            var layout=safeRoot.gameObject.AddComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(16,16,12,12);layout.spacing=8;layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            var brand=Node("Brand",safeRoot);Height(brand.gameObject,64);
            if (UseMetalWheel) DrawMatchBrand(brand);
            else
            {
                var brandPanel=Node("Brand plaque",brand);Place(brandPanel,32,0,384,44);Panel(brandPanel,StudioTheme.SurfaceTop,StudioTheme.Navy,StudioTheme.Gold,20,2);
                var title=Label(brandPanel,"ÇARKIŞİFRE",30,StudioTheme.Ivory,true);Stretch(title.rectTransform);title.alignment=TextAnchor.MiddleCenter;
                var solo=Node("Solo badge",brand);Place(solo,IsBotMode?149:182,43,IsBotMode?150:84,20);Panel(solo,StudioTheme.Gold,StudioTheme.GoldShade,StudioTheme.Gold,9,1);
                var tag=Label(solo,IsBotMode?"BOTLU DENEME · 1/3":"SOLO",IsBotMode?10:12,StudioTheme.Navy,true);Stretch(tag.rectTransform);tag.alignment=TextAnchor.MiddleCenter;
            }
            stats=Node("Scores",safeRoot);Height(stats.gameObject,IsBotMode?82:62);
            boardFrame=Node("Letter board",safeRoot);
            if(UseMetalWheel) Panel(boardFrame,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,20,1.5f);
            else Panel(boardFrame,StudioTheme.Hex("0D8F95"),StudioTheme.Hex("064D58"),StudioTheme.Gold,20,3);
            var boardLayout=boardFrame.gameObject.AddComponent<LayoutElement>();boardLayout.minHeight=140;boardLayout.preferredHeight=244;boardLayout.flexibleHeight=0;
            var categoryPanel=Node("Category badge",boardFrame);categoryPanel.anchorMin=new Vector2(.1f,1);categoryPanel.anchorMax=new Vector2(.9f,1);categoryPanel.pivot=new Vector2(.5f,1);categoryPanel.sizeDelta=new Vector2(0,34);categoryPanel.anchoredPosition=new Vector2(0,-6);
            if(!UseMetalWheel) Panel(categoryPanel,StudioTheme.Teal,StudioTheme.Hex("2DCCC6"),StudioTheme.Gold,13,2);
            category=Label(categoryPanel,"",20,UseMetalWheel?MatchTheme.Text:StudioTheme.Navy,true);Stretch(category.rectTransform);category.alignment=TextAnchor.MiddleCenter;category.resizeTextForBestFit=true;category.resizeTextMinSize=15;category.resizeTextMaxSize=20;
            boardViewport=Node("Board viewport",boardFrame);Stretch(boardViewport);boardViewport.offsetMin=new Vector2(12,10);boardViewport.offsetMax=new Vector2(-12,-48);boardViewport.gameObject.AddComponent<RectMask2D>();
            var scroll=boardViewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=boardViewport;
            boardContent=Node("Letter cells",boardViewport);boardContent.anchorMin=new Vector2(0,1);boardContent.anchorMax=Vector2.one;boardContent.pivot=new Vector2(.5f,1);scroll.content=boardContent;
            var spacer=Node("Stage breathing room",safeRoot);spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight=1;
            var statePanel=Node("State message",safeRoot);Height(statePanel.gameObject,IsBotMode?48:32);
            if(UseMetalWheel) Panel(statePanel,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,12,1);
            else Panel(statePanel,StudioTheme.Surface,StudioTheme.Navy,StudioTheme.Hex("4270B8"),12,1);
            message=Label(statePanel,"",IsBotMode?13:15,UseMetalWheel?MatchTheme.Text:StudioTheme.Ivory);Stretch(message.rectTransform);message.rectTransform.offsetMin=new Vector2(8,0);message.rectTransform.offsetMax=new Vector2(-8,0);message.alignment=TextAnchor.MiddleCenter;
            actions=Node("Actions",safeRoot);actions.gameObject.AddComponent<LayoutElement>();
            Canvas.ForceUpdateCanvases();Refresh();
        }

        public void AttachMatch(MatchController controller)
        {
            if(!IsBotMode||controller==null)throw new ArgumentException("Bot oturumu gerekli.");
            if(Controller!=null)Controller.Stop();Controller=controller;round=controller.Session;matchVersion=controller.Version;draft="";
            if(canvas!=null)Refresh();
        }
        public void SetMenuPaused(bool value)
        {
            menuPaused=value;UpdatePause();
            var group=canvas.GetComponent<CanvasGroup>();
            if(group==null)group=canvas.gameObject.AddComponent<CanvasGroup>();
            group.interactable=!value;group.blocksRaycasts=!value;
            if(value&&solution!=null)solution.DeactivateInputField();
        }
        private void UpdatePause()
        {
            paused=menuPaused||applicationPaused;
            if(wheelInput!=null) wheelInput.interactable=!paused&&HumanTurn&&round.CanSpin;
            if(Controller!=null)Controller.SetPaused(paused);
        }
        protected virtual void OnDestroy(){if(Controller!=null)Controller.Stop();}

        private RectTransform Node(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
        private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        private static void Place(RectTransform r,float x,float y,float width,float height){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        private static void Height(GameObject go,float h){var e=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=h;}
        private StudioPanel Panel(RectTransform r,Color top,Color bottom,Color edge,float radius=15,float border=2){var p=r.gameObject.AddComponent<StudioPanel>();p.Top=top;p.Bottom=bottom;p.Edge=edge;p.Radius=radius;p.Border=border;p.raycastTarget=false;return p;}
        private Text Label(Transform parent,string value,int size,Color color,bool bold=false){var r=Node("Text",parent);var t=r.gameObject.AddComponent<Text>();t.font=bold?boldFont:font;t.fontSize=size;t.color=color;t.text=value;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        private static void Clear(Transform parent){foreach(Transform c in parent){c.gameObject.SetActive(false);Destroy(c.gameObject);}}
        private void Symbol(Transform parent,StudioSymbol.Shape shape,Color color,float x,float y,float w,float h){var r=Node(shape.ToString(),parent);Place(r,x,y,w,h);var s=r.gameObject.AddComponent<StudioSymbol>();s.Kind=shape;s.color=color;s.raycastTarget=false;}
        private Button Button(string title,float x,float y,float width,bool enabled,Action click,bool primary=false,float height=54)
        {
            var r=Node(title,actions);Place(r,x,y,width,height);
            var shadow=Node("Button depth",r);Stretch(shadow);shadow.anchoredPosition=new Vector2(0,-4);Panel(shadow,StudioTheme.Navy,StudioTheme.Navy,primary?StudioTheme.GoldShade:StudioTheme.Hex("1D77B0"),16,2);
            var face=Node("Button face",r);Stretch(face);
            if(UseMetalWheel)
            {
                var depth=shadow.GetComponent<StudioPanel>();
                depth.Top=depth.Bottom=depth.Edge=MatchTheme.Background;
                Panel(face,primary?MatchTheme.Mint:MatchTheme.Raised,primary?MatchTheme.MintShade:MatchTheme.Surface,primary?MatchTheme.Mint:MatchTheme.Edge,14,1.5f).raycastTarget=true;
            }
            else Panel(face,primary?StudioTheme.Gold:StudioTheme.SurfaceTop,primary?StudioTheme.Hex("F5B52E"):StudioTheme.Surface,primary?StudioTheme.Ivory:StudioTheme.Teal,16,2).raycastTarget=true;
            var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=face.GetComponent<StudioPanel>();button.interactable=enabled&&(HumanTurn||round.State==Phase.Result);
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,1,1,.93f);colors.pressedColor=new Color(.8f,.85f,.9f,1);colors.disabledColor=new Color(.45f,.55f,.65f,.7f);button.colors=colors;
            Color labelColor=UseMetalWheel?(primary?MatchTheme.Background:MatchTheme.Text):(primary?StudioTheme.Navy:StudioTheme.Ivory);
            int labelSize=primary&&(!UseMetalWheel||width>=190)?26:IsBotMode&&width<160?15:19;
            var text=Label(r,title=="Çarkı çevir"?"ÇARKI ÇEVİR":title,labelSize,labelColor,true);Stretch(text.rectTransform);text.alignment=TextAnchor.MiddleCenter;
            button.onClick.AddListener(delegate{if(!paused)click();});return button;
        }
        private void DrawStats(float width)
        {
            Clear(stats);float unit=(width-16)/3;
            if(IsBotMode){
                for(int i=0;i<3;i++){
                    bool active=round.CurrentPlayer==i;var r=Node("Player "+i,stats);Place(r,i*(unit+8),0,unit,82);
                    if(UseMetalWheel) Panel(r,MatchTheme.ScoreTop,MatchTheme.ScoreBottom,active?MatchTheme.ScoreActive:MatchTheme.ScoreEdge,14,active?3:1);
                    else Panel(r,active?StudioTheme.SurfaceTop:StudioTheme.Surface,StudioTheme.Navy,active?StudioTheme.Gold:StudioTheme.Hex("457EAD"),14,active?3:1);
                    Color muted=UseMetalWheel?MatchTheme.ScoreMuted:StudioTheme.Muted;
                    Color activeName=UseMetalWheel?MatchTheme.ScoreInk:StudioTheme.Gold;
                    if(CentreHosted){var legend=Node("Player selection color",r);Place(legend,7,11,6,6);Color seatColor=PlayerSelectionColor(i);Panel(legend,seatColor,seatColor,MatchTheme.ScoreInk,3,.6f);}
                    var name=Label(r,round.PlayerName(i)+(i>0?" · BOT":"")+(active?"  ◀":""),12,active?activeName:muted,true);Place(name.rectTransform,2,4,unit-(CentreHosted&&i>0?40:4),20);name.alignment=TextAnchor.MiddleCenter;
                    if(CentreHosted&&i>0){var marker=Label(r,"",12,UseMetalWheel?MatchTheme.ScoreInk:StudioTheme.Gold,true);marker.name="Bot Move Marker";Place(marker.rectTransform,unit-39,4,37,20);marker.alignment=TextAnchor.MiddleCenter;marker.enabled=false;botMoveMarkers[i]=marker;}
                    var score=Label(r,round.PlayerPoints(i).ToString("N0"),24,UseMetalWheel?MatchTheme.ScoreInk:StudioTheme.Ivory,true);Place(score.rectTransform,2,22,unit-4,38);score.alignment=TextAnchor.MiddleCenter;
                    var bank=Label(r,"Kasa "+round.PlayerBank(i).ToString("N0"),12,muted);Place(bank.rectTransform,2,59,unit-4,20);bank.alignment=TextAnchor.MiddleCenter;
                }return;
            }
            for(int i=0;i<3;i++){
                var r=Node("Score "+i,stats);Place(r,i*(unit+8),0,unit,62);Panel(r,StudioTheme.SurfaceTop,StudioTheme.Navy,StudioTheme.Gold,14,1.5f);
                var label=Label(r,i==0?"CAN":i==1?"TUR PUANI":"KASA",12,StudioTheme.Muted,true);Place(label.rectTransform,0,4,unit,19);label.alignment=TextAnchor.MiddleCenter;
                if(i==0){for(int h=0;h<3;h++)Symbol(r,StudioSymbol.Shape.Heart,h<round.Lives?StudioTheme.Coral:StudioTheme.Hex("53658B"),10+h*19,29,17,19);
                    var value=Label(r,round.Lives+"/3",18,StudioTheme.Ivory,true);Place(value.rectTransform,unit-43,25,40,29);value.alignment=TextAnchor.MiddleCenter;
                }else{var value=Label(r,(i==1?round.Points:round.Bank).ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("tr-TR")),24,StudioTheme.Ivory,true);Place(value.rectTransform,2,19,unit-4,40);value.alignment=TextAnchor.MiddleCenter;}
            }
        }
        private void DrawBoard(float width)
        {
            Clear(boardContent);category.text=round.Puzzle.Category.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
            string answer=round.Puzzle.Answer;string display=round.Board;
            var words=answer.Split(' ');int max=1;foreach(string word in words)max=Mathf.Max(max,Mathf.Min(11,word.Length));
            int totalRows=0;foreach(string word in words)totalRows+=Mathf.CeilToInt(word.Length/11f);
            float available=Mathf.Max(80,boardViewport.rect.height);
            float cell=Mathf.Clamp(Mathf.Min(48,(width-38-(max-1)*5)/max,(available-8)/Mathf.Max(1,totalRows)-7),26,48);float rowHeight=cell+7;int row=0,offset=0;
            foreach(string word in words){
                for(int start=0;start<word.Length;start+=11){int length=Mathf.Min(11,word.Length-start);float rowWidth=length*cell+(length-1)*5;
                    for(int i=0;i<length;i++){
                        char original=answer[offset+start+i];char shown=display[offset+start+i];var r=Node("Cell "+(offset+start+i),boardContent);Place(r,(width-24-rowWidth)*.5f+i*(cell+5),row*rowHeight+4,cell,cell);
                        if(UseMetalWheel)
                        {
                            int owner=round.GuessedBy(original);
                            Color fill=shown=='_'?MatchTheme.Background:PlayerSelectionColor(owner);
                            Panel(r,fill,fill,owner>=0?PlayerSelectionColor(owner):shown=='_'?MatchTheme.Edge:MatchTheme.Lavender,7,owner>=0?3:1.2f);
                        }
                        else Panel(r,shown=='_'?StudioTheme.Hex("FFF1D2"):StudioTheme.Ivory,StudioTheme.Hex("E7D8B5"),shown=='_'?StudioTheme.Hex("C3AF7E"):StudioTheme.Gold,7,1.2f);
                        var text=Label(r,shown=='_'?"":original.ToString(),Mathf.RoundToInt(cell*.64f),UseMetalWheel?SelectionInk:StudioTheme.Navy,true);Stretch(text.rectTransform);text.alignment=TextAnchor.MiddleCenter;
                        if(CentreHosted&&!studioReduced&&studioBoardRound==round.RoundId&&studioBoard.Length==display.Length&&studioBoard[offset+start+i]=='_'&&shown!='_')r.gameObject.AddComponent<StudioTileReveal>().View=this;
                    }row++;
                }offset+=word.Length+1;
            }
            boardContent.sizeDelta=new Vector2(0,row*rowHeight+8);boardContent.anchoredPosition=Vector2.zero;
            studioBoardRound=round.RoundId;studioBoard=display;
        }
        private void DrawWheel(float width)
        {
            float diameter=WheelDiameter();float x=(width-diameter)*.5f;
            wheelDisc=Node("Wheel disc",actions);Place(wheelDisc,x,4,diameter,diameter);wheelDisc.pivot=new Vector2(.5f,.5f);wheelDisc.anchoredPosition=new Vector2(width*.5f,-(diameter*.5f+4));
            var graphic=wheelDisc.gameObject.AddComponent<WheelGraphic>();graphic.CasinoStyle=UseMetalWheel;graphic.raycastTarget=false;
            wheelLabelLayout=wheelDisc.gameObject.AddComponent<HorizontalWheelLabels>();
            wheelLabelLayout.Configure(boldFont);
            if(round.Slice>=0)wheelDisc.localRotation=Quaternion.Euler(0,0,Wheel.CenterAngle(round.Slice));
            else if(UseMetalWheel) wheelDisc.localRotation=Quaternion.Euler(0,0,Wheel.CenterAngle(0));
            wheelLabelLayout.Align();
            if(UseMetalWheel)
            {
                DrawMetalWheelControls(width,diameter);
                wheel=Label(actions,round.Slice<0?"":"Son dilim: "+Wheel.Label(round.Slice),13,MatchTheme.Muted);
                Place(wheel.rectTransform,0,diameter+6,width,22);wheel.alignment=TextAnchor.MiddleCenter;
                return;
            }
            var hub=Node("Wheel hub",actions);Place(hub,width*.5f-28,diameter*.5f-24,56,56);Panel(hub,StudioTheme.SurfaceTop,StudioTheme.Navy,StudioTheme.Gold,28,3);Symbol(hub,StudioSymbol.Shape.Star,StudioTheme.Gold,11,11,34,34);
            Symbol(actions,StudioSymbol.Shape.Pointer,StudioTheme.Navy,width*.5f-16,-2,32,39);
            Symbol(actions,StudioSymbol.Shape.Pointer,StudioTheme.Gold,width*.5f-12,-2,24,31);
            wheel=Label(actions,round.Slice<0?"Çevir, harfleri bul, şifreyi çöz.":"Son dilim: "+Wheel.Label(round.Slice),13,StudioTheme.Muted);Place(wheel.rectTransform,0,diameter+7,width,22);wheel.alignment=TextAnchor.MiddleCenter;
        }
        private void Refresh()
        {
            if(Controller!=null)matchVersion=Controller.Version;
            solution=null;Clear(actions);wheel=null;wheelDisc=null;
            float width=safeRoot.rect.width-32;if(width<100)width=448;actionWidth=width;
            viewportHeight=safeRoot.rect.height;
            var brand=(RectTransform)safeRoot.Find("Brand");bool compact=viewportHeight<800;
            brand.gameObject.SetActive(true);
            message.transform.parent.gameObject.SetActive(true);
            wheelInput=null;
            Height(brand.gameObject,compact?52:64);brand.Find("Solo badge").gameObject.SetActive(!compact);
            DrawStats(width);
            if(IsBotMode){brand.Find("Solo badge").GetComponentInChildren<Text>().text="BOTLU DENEME · "+round.RoundNumber+"/3";message.text="SIRA: "+round.PlayerName(round.CurrentPlayer)+" · TUR "+round.RoundNumber+"/3\n"+round.Message;}
            else message.text=round.Message;
            if(round.State==Phase.Decision||round.State==Phase.Spinning){
                float diameter=WheelDiameter();
                Height(actions.gameObject,diameter+(UseMetalWheel?88:164));DrawWheel(width);
                if(!UseMetalWheel) Button("Çarkı çevir",0,diameter+34,width,round.CanSpin,StartSpin,true,62);
                float columns=IsBotMode?3:2;float cell=(width-(columns-1)*12)/columns;
                float buttonTop=diameter+(UseMetalWheel?30:108);
                Button("Sesli al · 250",0,buttonTop,cell,round.CanBuyVowel,delegate{if(Human(MatchAction.BuyVowel))Refresh();});
                Button("Çöz",cell+12,buttonTop,cell,round.State==Phase.Decision,delegate{if(Human(MatchAction.OpenSolution)){Refresh();solution.ActivateInputField();}},UseMetalWheel);
                if(IsBotMode)Button("Pas",2*(cell+12),buttonTop,cell,round.State==Phase.Decision,delegate{if(Human(MatchAction.Pass))Refresh();});
            }else if(round.State==Phase.Solution){
                Height(actions.gameObject,142);var r=Node("Solution input",actions);Place(r,0,0,width,62);Panel(r,StudioTheme.Ivory,StudioTheme.Hex("E7D8B5"),StudioTheme.Teal,13,2).raycastTarget=true;
                solution=r.gameObject.AddComponent<InputField>();solution.targetGraphic=r.GetComponent<StudioPanel>();solution.interactable=HumanTurn;
                var text=Label(r,"",23,StudioTheme.Navy);Stretch(text.rectTransform);text.rectTransform.offsetMin=new Vector2(14,5);text.rectTransform.offsetMax=new Vector2(-14,-5);text.alignment=TextAnchor.MiddleLeft;
                solution.textComponent=text;solution.lineType=InputField.LineType.SingleLine;solution.characterLimit=180;solution.text=draft;
                var placeholder=Label(r,"Cümleyi buraya yaz…",20,StudioTheme.Hex("4D5C78"));Stretch(placeholder.rectTransform);placeholder.rectTransform.offsetMin=new Vector2(14,5);placeholder.rectTransform.offsetMax=new Vector2(-14,-5);placeholder.alignment=TextAnchor.MiddleLeft;solution.placeholder=placeholder;
                var send=Button("Gönder",0,82,(width-12)/2,!String.IsNullOrWhiteSpace(draft),Submit,true);
                solution.onValueChanged.AddListener(delegate(string value){draft=value;send.interactable=!String.IsNullOrWhiteSpace(value);});
                solution.onEndEdit.AddListener(delegate(string value){if(round.State==Phase.Solution&&solution!=null&&solution.touchScreenKeyboard!=null&&solution.touchScreenKeyboard.status==TouchScreenKeyboard.Status.Done)Submit();});
                Button("İptal",(width+12)/2,82,(width-12)/2,true,delegate{if(Human(MatchAction.CancelSolution))Refresh();});
            }else if(round.State==Phase.Result){
                Height(actions.gameObject,180);var r=Node("Round result",actions);Place(r,0,0,width,100);Panel(r,StudioTheme.SurfaceTop,StudioTheme.Navy,StudioTheme.Gold,18,2);
                string result=IsBotMode?round.PlayerName(round.CurrentPlayer)+" TURU KAZANDI!\nTur kazancı +"+round.Award+" · Kasa "+round.Bank+"\nSonraki başlangıç: "+round.PlayerName(round.RoundNumber%3): (round.Won?"ŞİFRE ÇÖZÜLDÜ!":"YENİDEN DENE")+"\nBu tur +"+round.Award+"   ·   Toplam kasa "+round.Bank;
                if(round.MatchComplete)result=MatchRanking();
                if(UseMetalWheel){var face=r.GetComponent<StudioPanel>();face.Top=MatchTheme.Raised;face.Bottom=MatchTheme.Surface;face.Edge=MatchTheme.Lavender;}
                var text=Label(r,result,IsBotMode?20:23,UseMetalWheel?MatchTheme.Text:StudioTheme.Ivory,true);Stretch(text.rectTransform);text.alignment=TextAnchor.MiddleCenter;
                Button(round.MatchComplete?"Yeniden yarış":"Yeni tur",0,118,width,true,delegate{int next=round.MatchComplete?0:(puzzleIndex+1)%puzzles.Length;if(Human(round.MatchComplete?MatchAction.RestartMatch:MatchAction.NextRound,next:puzzles[next])){puzzleIndex=next;draft="";Refresh();}},true,60);
            }else{
                string letters=round.State==Phase.Vowel?Turkish.Vowels:Turkish.Alphabet;if(round.State==Phase.Consonant)foreach(char c in Turkish.Vowels)letters=letters.Replace(c.ToString(),"");
                int rows=(letters.Length+5)/6;Height(actions.gameObject,rows*64+8);
                for(int i=0;i<letters.Length;i++){char c=letters[i];float cell=(width-50)/6;var letterButton=Button(round.WasGuessed(c)?c+" ✓":c.ToString(),(i%6)*(cell+10),(i/6)*64,cell,round.CanGuess(c),delegate{if(Human(MatchAction.Guess,c))Refresh();});StyleLetterButton(letterButton,c);}
            }
            FitSolutionBoard(brand);
            Canvas.ForceUpdateCanvases();DrawLetterOwnership(width);
            Canvas.ForceUpdateCanvases();DrawBoard(width);
            if(Controller!=null&&round.State==Phase.Spinning) UpdateWheelSpinVisual();
        }

        private void FitSolutionBoard(RectTransform brand)
        {
            const float regularBoardMinimum = 140f;
            const float compactBoardMinimum = 100f;
            var boardLayout = boardFrame.GetComponent<LayoutElement>();
            boardLayout.minHeight = regularBoardMinimum;

            var scrollSurface = boardViewport.GetComponent<Image>();
            if (scrollSurface != null) scrollSurface.raycastTarget = false;
            if (round.State != Phase.Solution) return;

            var layout = safeRoot.GetComponent<VerticalLayoutGroup>();
            float boardSpace = viewportHeight - layout.padding.vertical - layout.spacing * (safeRoot.childCount - 1);
            foreach (RectTransform child in safeRoot)
            {
                if (child != boardFrame) boardSpace -= LayoutUtility.GetMinHeight(child);
            }

            if (boardSpace >= regularBoardMinimum) return;

            // Free space for the scrollable puzzle and the full-size solution controls.
            if (boardSpace < compactBoardMinimum)
            {
                boardSpace += LayoutUtility.GetMinHeight(brand) + layout.spacing;
                brand.gameObject.SetActive(false);
            }

            if (boardSpace < compactBoardMinimum)
            {
                var status = (RectTransform)message.transform.parent;
                boardSpace += LayoutUtility.GetMinHeight(status) + layout.spacing;
                status.gameObject.SetActive(false);
            }

            boardLayout.minHeight = Mathf.Clamp(boardSpace, compactBoardMinimum, regularBoardMinimum);
            if (scrollSurface == null)
            {
                scrollSurface = boardViewport.gameObject.AddComponent<Image>();
                scrollSurface.color = Color.clear;
            }
            scrollSurface.raycastTarget = true;
        }

        private float WheelDiameter()
        {
            if(UseMetalWheel) return Mathf.Clamp(viewportHeight-488,132,Mathf.Max(132,Mathf.Min(366,actionWidth-24)));
            return Mathf.Clamp(safeRoot.rect.height-(IsBotMode?654:618),IsBotMode?132:160,270);
        }
        private void Submit(){if(Human(MatchAction.Submit,text:draft)){draft="";Refresh();}}
        private void StartSpin(){if(IsBotMode){if(Human(MatchAction.Spin))Refresh();return;}int token=round.Spin(Wheel.FromTicket(random.Next(Wheel.TicketCount)));if(token==0)return;Guid id=round.RoundId;Refresh();StartCoroutine(AnimateSpin(id,token));}
        private bool Human(MatchAction action,char letter='\0',string text=null,Puzzle next=null)
        {
            if(paused)return false;
            if(IsBotMode)return Controller.Human(action,letter,text);
            switch(action){case MatchAction.Guess:return round.Guess(letter);case MatchAction.BuyVowel:return round.BuyVowel();case MatchAction.OpenSolution:return round.OpenSolution();case MatchAction.CancelSolution:return round.CancelSolution();case MatchAction.Submit:return round.Submit(text);case MatchAction.NextRound:return round.NewRound(next);default:return false;}
        }
        private string MatchRanking()
        {
            long best=Math.Max(round.PlayerBank(0),Math.Max(round.PlayerBank(1),round.PlayerBank(2)));string winners="";
            for(int i=0;i<3;i++)if(round.PlayerBank(i)==best)winners+=(winners.Length>0?" / ":"")+round.PlayerName(i);
            return "YARIŞMA BİTTİ · "+winners+"\nSEN "+round.PlayerBank(0)+"  ·  ADA "+round.PlayerBank(1)+"  ·  EFE "+round.PlayerBank(2);
        }
        private IEnumerator AnimateSpin(Guid id,int token)
        {
            float elapsed=0;while(elapsed<GamePacing.SpinSeconds){if(!paused)elapsed+=Time.unscaledDeltaTime;if(wheel!=null)wheel.text="Çark dönüyor…";if(wheelDisc!=null){float p=Mathf.Clamp01(elapsed/GamePacing.SpinSeconds);wheelDisc.localRotation=Quaternion.Euler(0,0,(1-Mathf.Pow(1-p,3))*(GamePacing.SpinDegrees+Wheel.CenterAngle(round.Slice)));}yield return null;}
            if(round.CompleteSpin(id,token))Refresh();
        }
        private void OnApplicationPause(bool value){applicationPaused=value;UpdatePause();}
        private void Update()
        {
            if(Controller!=null){
                Controller.BotDelay=BotDelay;Controller.Advance(Time.unscaledDeltaTime);
                if(matchVersion!=Controller.Version){matchVersion=Controller.Version;Refresh();}
                if(round.State==Phase.Spinning) UpdateWheelSpinVisual();
            }
            TickStudio();
            if(round==null||!HumanTurn||round.State!=Phase.Solution||solution==null||!solution.isFocused||paused)return;
#if ENABLE_INPUT_SYSTEM
            bool enter=Keyboard.current!=null&&(Keyboard.current.enterKey.wasPressedThisFrame||Keyboard.current.numpadEnterKey.wasPressedThisFrame);
#else
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            if(enter)Submit();
        }
        private void LateUpdate()
        {
            if(safeRoot==null||Screen.width==0||Screen.height==0)return;Rect area=Screen.safeArea;scaler.matchWidthOrHeight=Screen.width>Screen.height?1:0;
            float maxWidth=480*canvas.scaleFactor;if(maxWidth>0&&area.width>maxWidth){float center=area.center.x;area.xMin=center-maxWidth*.5f;area.xMax=center+maxWidth*.5f;}
            if (round.State == Phase.Solution && TouchScreenKeyboard.visible)
            {
                float keyboardHeight = TouchScreenKeyboard.area.height;
                if (keyboardHeight <= 0) keyboardHeight = Screen.height * .4f;
                if (keyboardHeight < Screen.height * .75f) area.yMin = Mathf.Max(area.yMin, keyboardHeight);
            }
            safeRoot.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safeRoot.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);safeRoot.offsetMin=safeRoot.offsetMax=Vector2.zero;
            if(Mathf.Abs(safeRoot.rect.width-32-actionWidth)>1||Mathf.Abs(safeRoot.rect.height-viewportHeight)>1){bool focus=solution!=null&&solution.isFocused;Refresh();if(focus&&solution!=null)solution.ActivateInputField();}
        }
    }
}
