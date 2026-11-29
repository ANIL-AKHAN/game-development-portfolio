using System;
using UnityEngine;
using UnityEngine.UI;
namespace G02
{
    internal static class MatchTheme
    {
        internal static readonly Color Background = StudioTheme.Hex("1D1830");
        internal static readonly Color Stage = StudioTheme.Hex("302047");
        internal static readonly Color Surface = StudioTheme.Hex("322747");
        internal static readonly Color Raised = StudioTheme.Hex("453461");
        internal static readonly Color Edge = StudioTheme.Hex("8066A2");
        internal static readonly Color Lavender = StudioTheme.Hex("C5A3FF");
        internal static readonly Color Mint = StudioTheme.Hex("8AF4DC");
        internal static readonly Color MintShade = StudioTheme.Hex("68CFBC");
        internal static readonly Color Metal = StudioTheme.Hex("D9B785");
        internal static readonly Color Text = StudioTheme.Hex("F6F0FF");
        internal static readonly Color Muted = StudioTheme.Hex("C9BDDF");
        internal static readonly Color ScoreTop = StudioTheme.Hex("F3DFC5");
        internal static readonly Color ScoreBottom = StudioTheme.Hex("E4C29A");
        internal static readonly Color ScoreInk = StudioTheme.Hex("392335");
        internal static readonly Color ScoreMuted = StudioTheme.Hex("694254");
        internal static readonly Color ScoreEdge = StudioTheme.Hex("9B6643");
        internal static readonly Color ScoreActive = StudioTheme.Hex("B86D15");
    }

    public partial class SoloGameView
    {
        private bool UseMetalWheel => CentreHosted && IsBotMode;
        private WheelSpinInput wheelInput;
        private HorizontalWheelLabels wheelLabelLayout;
        private bool wheelDragPreview;
        private float wheelPreviewBase, wheelPreviewAngle;
        private float wheelPreviewDirection = 1;
        private float spinVisualStart, spinVisualTravel;
        private int spinVisualToken;
        private Guid spinVisualRound;

        private void PreviewWheelDrag(float delta)
        {
            if (paused || !HumanTurn || !round.CanSpin || wheelDisc == null) return;
            if (!wheelDragPreview)
            {
                wheelDragPreview = true;
                wheelPreviewBase = wheelDisc.localEulerAngles.z;
                wheelPreviewAngle = wheelPreviewBase;
            }
            wheelPreviewAngle += delta;
            if (Mathf.Abs(delta) > .001f) wheelPreviewDirection = Mathf.Sign(delta);
            wheelDisc.localRotation = Quaternion.Euler(0, 0, wheelPreviewAngle);
            wheelLabelLayout.Align();
        }

        private void CancelWheelDrag()
        {
            if (!wheelDragPreview) return;
            if (wheelDisc != null) wheelDisc.localRotation = Quaternion.Euler(0, 0, wheelPreviewBase);
            if (wheelLabelLayout != null) wheelLabelLayout.Align();
            wheelDragPreview = false;
        }

        private void ReleaseWheelDrag(float velocity)
        {
            if (!UseMetalWheel || paused || !HumanTurn || !round.CanSpin || Controller == null) return;
            float speed = Mathf.Clamp(Mathf.Abs(velocity), 0, 1800);
            float duration = speed <= 540f
                ? Mathf.Lerp(MatchController.MinimumSpinDuration, GamePacing.SpinSeconds, speed / 540f)
                : Mathf.Lerp(GamePacing.SpinSeconds, MatchController.MaximumSpinDuration, (speed - 540f) / 1260f);
            float start = wheelDisc == null ? 0 : wheelDisc.localEulerAngles.z;
            if (!Controller.HumanSpin(duration))
            {
                CancelWheelDrag();
                return;
            }
            float direction = velocity < 0 ? -1 : 1;
            if (speed < 1 && wheelDragPreview) direction = wheelPreviewDirection;
            wheelDragPreview = false;
            float target = Wheel.CenterAngle(round.Slice);
            int turns = Mathf.RoundToInt(speed * duration / 1080f);
            float remainder = Mathf.Repeat(direction * (target - start), 360);
            spinVisualStart = start;
            spinVisualTravel = direction * (turns * 360 + remainder);
            spinVisualRound = round.RoundId;
            spinVisualToken = round.PendingSpinToken;
            Refresh();
        }

        private void UpdateWheelSpinVisual()
        {
            if (wheel != null) wheel.text = "Çark dönüyor…";
            if (wheelDisc == null) return;
            if (spinVisualRound != round.RoundId || spinVisualToken != round.PendingSpinToken)
            {
                spinVisualRound = round.RoundId;
                spinVisualToken = round.PendingSpinToken;
                spinVisualStart = 0;
                spinVisualTravel = GamePacing.SpinDegrees + Wheel.CenterAngle(round.Slice);
            }
            float eased = 1 - Mathf.Pow(1 - Controller.SpinProgress, 3);
            wheelDisc.localRotation = Quaternion.Euler(0, 0, spinVisualStart + eased * spinVisualTravel);
            if (wheelLabelLayout != null) wheelLabelLayout.Align();
        }

        private void DrawMatchBrand(RectTransform brand)
        {
            var logo = Node("Match Logo", brand);
            logo.anchorMin = new Vector2(.25f, 1);
            logo.anchorMax = new Vector2(.73f, 1);
            logo.pivot = new Vector2(.5f, 1);
            logo.sizeDelta = new Vector2(0, 42);
            Panel(logo, MatchTheme.Surface, MatchTheme.Background, MatchTheme.Edge, 21, 1.5f);
            var sprite = GetComponentInParent<CompetitionCentre>()?.MatchLogo;
            if (sprite != null)
            {
                var art = Node("Logo Sprite", logo);
                Stretch(art);
                art.offsetMin = new Vector2(10, 4);
                art.offsetMax = new Vector2(-10, -4);
                var image = art.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else
            {
                var placeholder = Label(logo, "LOGO ALANI", 12, MatchTheme.Muted, true);
                Stretch(placeholder.rectTransform);
                placeholder.alignment = TextAnchor.MiddleCenter;
            }

            var badge = Node("Solo badge", brand);
            Place(badge, 0, 42, 170, 20);
            var title = Label(badge, "", 11, MatchTheme.Muted, true);
            Stretch(title.rectTransform);
            title.alignment = TextAnchor.MiddleLeft;
        }

        private void DrawMetalWheelControls(float width, float diameter)
        {
            var rim = wheelDisc.GetComponent<WheelGraphic>();
            rim.raycastTarget = true;
            wheelInput = wheelDisc.gameObject.AddComponent<WheelSpinInput>();
            wheelInput.targetGraphic = rim;
            wheelInput.transition = Selectable.Transition.None;
            wheelInput.Configure(StartSpin, !paused && HumanTurn && round.CanSpin);
            wheelInput.ConfigureGesture(ReleaseWheelDrag, PreviewWheelDrag, CancelWheelDrag);

            float hubSize = diameter * (SapphireWheelArtwork.Hub!=null?SapphireWheelArtwork.HubDiameter:.38f);
            float center = width * .5f;
            var hub = Node("Wheel hub", actions);
            Place(hub, center - hubSize * .5f, 4 + (diameter - hubSize) * .5f, hubSize, hubSize);
            hub.gameObject.AddComponent<WheelHubGraphic>().raycastTarget = false;

            if (round.State != Phase.Spinning)
            {
                var arrow = Node("Spin arrow", hub);
                Place(arrow, hubSize * .37f, hubSize * .17f, hubSize * .26f, hubSize * .26f);
                var icon = arrow.gameObject.AddComponent<StudioSymbol>();
                icon.Kind = StudioSymbol.Shape.Spin;
                icon.color = MatchTheme.Mint;
                icon.raycastTarget = false;
            }

            if (round.State == Phase.Decision && HumanTurn && round.CanSpin)
            {
                var hint = Label(hub, "Dokun", Mathf.Clamp(Mathf.RoundToInt(hubSize * .16f), 10, 18), SelectionInk, true);
                Place(hint.rectTransform, 0, hubSize * .48f, hubSize, hubSize * .25f);
                hint.alignment = TextAnchor.MiddleCenter;
                if (hubSize >= 69f)
                {
                    var drag = Label(hub, "veya sürükle", Mathf.Clamp(Mathf.RoundToInt(hubSize * .105f), 9, 12), MatchTheme.Muted);
                    Place(drag.rectTransform, 0, hubSize * .69f, hubSize, hubSize * .19f);
                    drag.alignment = TextAnchor.MiddleCenter;
                }
            }
            Symbol(actions, StudioSymbol.Shape.Pointer, MatchTheme.Background, center - 17, -2, 34, 39);
            Symbol(actions, StudioSymbol.Shape.Pointer, MatchTheme.Metal, center - 14, -2, 28, 35);
            Symbol(actions, StudioSymbol.Shape.Pointer, StudioTheme.Hex("F9E3BB"), center - 9, -1, 18, 25);
            if(SapphireWheelArtwork.AddPointer(actions,(width-diameter)*.5f,4,diameter))
                foreach(Transform child in actions){var oldPointer=child.GetComponent<StudioSymbol>();if(oldPointer!=null&&oldPointer.Kind==StudioSymbol.Shape.Pointer)oldPointer.enabled=false;}
        }

        private string studioName="YARIŞMACI",studioBoard="";private bool studioReduced;
        private Guid studioBoardRound,studioTurnRound;private int studioTurn=-1;private float studioAge;
        private GameObject studioIcon;
        private readonly Text[] botMoveMarkers=new Text[3];
        private Text botMoveFeedback;
        private long shownBotSequence;
        private float botFeedbackAge;
        private Guid botFeedbackRound;
        private RectTransform letterOwnership;
        private static readonly Color SelectionInk=StudioTheme.Hex("172236");
        private static readonly Color SelectionUnknown=StudioTheme.Hex("E8E1D5");

        public static Color PlayerSelectionColor(int seat)
        { return seat==0?StudioTheme.Hex("68DCCB"):seat==1?StudioTheme.Hex("F4C66B"):seat==2?StudioTheme.Hex("C7B1EF"):SelectionUnknown; }

        private string LetterOwnerName(int seat)
        { return seat==0?"SEN":seat>=0?round.PlayerName(seat):"✓"; }

        private void DrawLetterOwnership(float width)
        {
            if(!CentreHosted||!IsBotMode)return;
            if(letterOwnership==null)
            {
                letterOwnership=Node("Letter ownership",boardFrame);
                letterOwnership.anchorMin=Vector2.zero;letterOwnership.anchorMax=new Vector2(1,0);
                letterOwnership.pivot=new Vector2(.5f,0);letterOwnership.sizeDelta=new Vector2(-24,56);letterOwnership.anchoredPosition=new Vector2(0,6);
                var hit=letterOwnership.gameObject.AddComponent<Image>();hit.color=Color.clear;
                letterOwnership.gameObject.AddComponent<RectMask2D>();
                var scroll=letterOwnership.gameObject.AddComponent<ScrollRect>();scroll.horizontal=true;scroll.vertical=false;scroll.inertia=false;scroll.viewport=letterOwnership;
            }
            Clear(letterOwnership);
            bool full=boardFrame.rect.height>160,visible=boardFrame.rect.height>130;
            letterOwnership.gameObject.SetActive(visible);
            letterOwnership.sizeDelta=new Vector2(-24,full?56:28);
            boardViewport.offsetMin=new Vector2(12,visible?(full?68:40):10);
            if(!visible)return;
            var content=Node("Letter history content",letterOwnership);Place(content,0,0,width-24,full?56:28);
            var trayScroll=letterOwnership.GetComponent<ScrollRect>();trayScroll.enabled=!full;trayScroll.content=content;
            letterOwnership.GetComponent<Image>().raycastTarget=!full;
            float cell=full?(width-24-28)/15f:36;
            int count=0,focusIndex=-1;var latest=Controller==null?null:Controller.LastBotFeedback;
            for(int i=0;i<Turkish.Alphabet.Length;i++)
            {
                char c=Turkish.Alphabet[i];int owner=round.GuessedBy(c);bool used=round.WasGuessed(c);
                if(!full&&!used)continue;
                int index=full?i:count++;
                if(latest!=null&&latest.Round==round.RoundId&&latest.Letter==c)focusIndex=index;
                var tile=Node("Letter history "+c,content);Place(tile,(full?index%15:index)*(cell+2),full?(index/15)*28:0,cell,26);
                Color face=used?PlayerSelectionColor(owner):Turkish.IsVowel(c)?MatchTheme.Raised:MatchTheme.Surface;
                Panel(tile,face,face,used?PlayerSelectionColor(owner):MatchTheme.Edge,4,used?1.5f:.6f);
                var glyph=Label(tile,c.ToString(),12,used?SelectionInk:MatchTheme.Muted,true);Place(glyph.rectTransform,0,0,cell,used?16:26);glyph.alignment=TextAnchor.MiddleCenter;
                if(used){var name=Label(tile,LetterOwnerName(owner),8,SelectionInk,true);Place(name.rectTransform,0,15,cell,11);name.alignment=TextAnchor.MiddleCenter;}
                if(used&&full)AddLetterPulse(tile,c);
            }
            if(!full){float contentWidth=Mathf.Max(width-24,count*(cell+2)-2);content.sizeDelta=new Vector2(contentWidth,28);float focus=Mathf.Max(0,focusIndex*(cell+2)-(width-24)+cell+2);content.anchoredPosition=new Vector2(-Mathf.Min(focus,contentWidth-(width-24)),0);}
        }

        private void StyleLetterButton(Button button,char letter)
        {
            if(!CentreHosted||!IsBotMode)return;
            int owner=round.GuessedBy(letter);bool used=round.WasGuessed(letter);
            var face=button.targetGraphic as StudioPanel;if(face==null)return;
            Color fill=used?PlayerSelectionColor(owner):Turkish.IsVowel(letter)?MatchTheme.Raised:MatchTheme.Surface;
            face.Top=face.Bottom=fill;face.Edge=used?PlayerSelectionColor(owner):MatchTheme.Edge;
            // Used tiles remain readable while the Button stays non-interactable.
            if(used){var colors=button.colors;colors.disabledColor=Color.white;button.colors=colors;}
            var label=button.GetComponentInChildren<Text>();
            label.color=used?SelectionInk:MatchTheme.Text;
            if(used){label.text=letter+"\n"+LetterOwnerName(owner);label.fontSize=13;AddLetterPulse((RectTransform)button.transform,letter);}
            face.SetVerticesDirty();
        }

        private void AddLetterPulse(RectTransform tile,char letter)
        {
            var latest=Controller==null?null:Controller.LastBotFeedback;
            if(studioReduced||latest==null||latest.Round!=round.RoundId||latest.Letter!=letter)return;
            var pulse=tile.gameObject.AddComponent<StudioLetterPulse>();pulse.View=this;pulse.Letter=letter;
        }

        public float LetterPulseScale(char letter)
        {
            var receipt=Controller==null?null:Controller.LastBotFeedback;
            if(studioReduced||receipt==null||receipt.Round!=round.RoundId||receipt.Letter!=letter||botFeedbackAge>=2.5f)return 1;
            return 1+.025f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(botFeedbackAge/2.5f));
        }
        public bool StudioMotionReduced{get{return studioReduced;}}
        public bool StudioPaused{get{return paused;}}
        public void ConfigureStudio(string playerName,bool reduced){studioName=playerName;studioReduced=reduced;}
        private void TickStudio()
        {
            if(!CentreHosted||!IsBotMode||round==null||message==null)return;
            if(botMoveFeedback==null){botMoveFeedback=Label(message.transform.parent,"",14,MatchTheme.Mint,true);botMoveFeedback.name="Bot Move Feedback";var feedbackRect=botMoveFeedback.rectTransform;feedbackRect.anchorMin=new Vector2(0,1);feedbackRect.anchorMax=new Vector2(1,1);feedbackRect.pivot=new Vector2(.5f,1);feedbackRect.sizeDelta=new Vector2(-16,23);feedbackRect.anchoredPosition=new Vector2(0,-1);botMoveFeedback.alignment=TextAnchor.MiddleCenter;botMoveFeedback.enabled=false;}
            var receipt=Controller==null?null:Controller.LastBotFeedback;
            if(botFeedbackRound!=round.RoundId){botFeedbackRound=round.RoundId;shownBotSequence=0;botFeedbackAge=2.5f;}
            if(receipt!=null&&receipt.Round==round.RoundId&&receipt.Sequence!=shownBotSequence){shownBotSequence=receipt.Sequence;botFeedbackAge=0;}
            else if(!paused)botFeedbackAge+=Time.unscaledDeltaTime;
            bool feedbackVisible=receipt!=null&&receipt.Round==round.RoundId&&botFeedbackAge<2.5f;
            botMoveFeedback.enabled=feedbackVisible;
            botMoveFeedback.text=feedbackVisible?receipt.Message:"";
            for(int i=1;i<botMoveMarkers.Length;i++)if(botMoveMarkers[i]!=null){bool show=feedbackVisible&&receipt.Actor==i;botMoveMarkers[i].enabled=show;botMoveMarkers[i].text=show?(receipt.Letter!='\0'?receipt.Letter+(receipt.Successful?" ✓":" ×"):receipt.Action==MatchAction.Spin?"ÇARK":receipt.Action==MatchAction.Pass?"PAS":"ÇÖZ"):"";}
            if(studioTurnRound!=round.RoundId||studioTurn!=round.TurnId){studioTurnRound=round.RoundId;studioTurn=round.TurnId;studioAge=0;}
            if(!paused)studioAge+=Time.unscaledDeltaTime;
            var panel=message.transform.parent.GetComponent<StudioPanel>();bool active=!feedbackVisible&&round.State!=Phase.Result&&studioAge<.8f;
            if(studioIcon==null){Symbol(panel.transform,StudioSymbol.Shape.Star,MatchTheme.Mint,8,12,24,24);studioIcon=panel.transform.Find("Star").gameObject;}
            studioIcon.SetActive(active);message.rectTransform.offsetMin=new Vector2(active?40:8,0);
            message.font=active?boldFont:font;message.fontSize=active?15:13;
            Color border = active ? MatchTheme.Lavender : MatchTheme.Edge;
            if (panel.Edge != border)
            {
                panel.Edge = border;
                panel.SetVerticesDirty();
            }
            panel.transform.localScale=active&&!studioReduced?Vector3.one*(.98f+.02f*Mathf.Clamp01(studioAge/.25f)):Vector3.one;
            if(active)message.text=(round.CurrentPlayer==0?"SIRADA SEN VARSIN · "+studioName:"SIRADA "+round.PlayerName(round.CurrentPlayer)+" · BOT")+"\n"+round.Message;
            else message.text="SIRA: "+round.PlayerName(round.CurrentPlayer)+" · TUR "+round.RoundNumber+"/3\n"+round.Message;
            message.rectTransform.offsetMax=new Vector2(-8,feedbackVisible?-23:0);
            if(feedbackVisible)message.text="SIRA: "+round.PlayerName(round.CurrentPlayer)+" · TUR "+round.RoundNumber+"/3";
        }
    }
    public sealed class StudioTileReveal:MonoBehaviour
    {
        public SoloGameView View;private float elapsed;
        private void Update()
        {
            if(View==null||View.StudioMotionReduced){transform.localRotation=Quaternion.identity;Destroy(this);return;}
            if(View.StudioPaused)return;elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/.16f);transform.localRotation=Quaternion.Euler(0,80*(1-t)*(1-t),0);if(t>=1)Destroy(this);
        }
    }
    public sealed class StudioLetterPulse:MonoBehaviour
    {
        public SoloGameView View;public char Letter;
        private void Update(){if(View!=null)transform.localScale=Vector3.one*View.LetterPulseScale(Letter);}
    }
}
