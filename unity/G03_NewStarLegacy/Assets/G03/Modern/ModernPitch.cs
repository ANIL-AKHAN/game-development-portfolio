using System;
using G03.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Modern
{
    // Modern Pro: true 3D stadium behind a projection-aligned gesture overlay.
    // All input goes through the same projection used to draw the ball.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernPitch : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler, IEndDragHandler
    {
        public ModernPitch(){useLegacyMeshGeneration=false;}
        public ModernMatch Match;
        public bool Preview;
        public Action Changed;
        public Action Strike;
        public float VisualTime;
        public bool ReducedMotion;
        public bool FullPreview = true;
        public Vector2 ContactCenter { get { return P(.5f, .81f); } }
        public float ContactRadius { get { return Mathf.Min(rectTransform.rect.width * .18f, rectTransform.rect.height * .14f); } }
        public float PullPower { get { return dragging ? Mathf.Clamp01(pull.magnitude / .23f) : 0; } }
        public bool Dragging { get { return dragging; } }
        private VertexHelper mesh;
        private Vector2 start, pull;
        private int pointer;
        private bool dragging;
        private bool contactPointer;
        private readonly double[] strideDistance = new double[5];
        private readonly Vector2[] lastPositions = new Vector2[5];
        private readonly int[] actorOrder = { 0, 1, 2, 3, 4 };
        private bool poseReady;
        private double lastMotionTime;
        private float keeperFacing = 1;
        private Vector2 contactPoint;
        private float resultPoseTime;
        private ModernPhase gesturePhase;
        private int gesturePosition;
        private string gestureMatchId;
        private readonly Vector3[] flightTrail = new Vector3[8];
        private int trailCount;
        private double trailSampleTime = -1;
        private ModernPhase trailPhase;
        private readonly Vector3[] previewPoints = new Vector3[17];
        private Vector4 previewInput;
        private double previewBallX, previewBallZ, previewDepth, previewPower, previewTarget;
        private bool previewCached, previewAim;
        private WeatherKind previewWeather;
        public ModernStadium3D Stadium { get; private set; }
        private RawImage stadiumImage;
        private bool preparing;
        private readonly Vector3[] renderCorners=new Vector3[4];
        private Vector2 lastInputViewport;
        private Rect lastInputSafeArea;
        public override Texture mainTexture { get { return Texture2D.whiteTexture; } }
        public void Prepare3D()
        {
            if(preparing || !isActiveAndEnabled || rectTransform.rect.width<1 || rectTransform.rect.height<1)return;
            preparing=true;
            try
            {
                var viewport=rectTransform.rect.size;
                if(lastInputViewport.sqrMagnitude>0&&((viewport-lastInputViewport).sqrMagnitude>.25f||lastInputSafeArea!=Screen.safeArea))Cancel();
                lastInputViewport=viewport;lastInputSafeArea=Screen.safeArea;
                if(!Stadium)
                {
                    var root=new GameObject("Modern Pro 3D stadium");
                    var app=GetComponentInParent<ModernApplication>();
                    if(app)root.transform.SetParent(app.transform,false);
                    Stadium=root.AddComponent<ModernStadium3D>();
                }
                if(!stadiumImage)
                {
                    var go=new GameObject("Modern Pro stadium view",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
                    go.transform.SetParent(transform.parent,false);
                    stadiumImage=go.GetComponent<RawImage>();stadiumImage.raycastTarget=false;
                }
                var imageRect=stadiumImage.rectTransform;
                imageRect.anchorMin=rectTransform.anchorMin;imageRect.anchorMax=rectTransform.anchorMax;
                imageRect.pivot=rectTransform.pivot;imageRect.sizeDelta=rectTransform.sizeDelta;
                imageRect.anchoredPosition=rectTransform.anchoredPosition;
                imageRect.localRotation=rectTransform.localRotation;imageRect.localScale=rectTransform.localScale;
                int pitchIndex=transform.GetSiblingIndex();
                stadiumImage.transform.SetSiblingIndex(Mathf.Max(0,pitchIndex-(stadiumImage.transform.GetSiblingIndex()<pitchIndex?1:0)));
                Stadium.gameObject.SetActive(true);
                Stadium.Bind(Match,Match!=null?Match.Profile:null);
                Stadium.FramingLocked=dragging||contactPointer||(Match!=null&&Match.Phase==ModernPhase.Contact);
                Vector2 physical=ModernRenderQuality.PhysicalSize(rectTransform,canvas,renderCorners);
                Vector2Int target=ModernRenderQuality.Fit(physical,ModernRenderQuality.Current);
                Stadium.EnsureTarget(target.x,target.y);
                Stadium.RenderFrame(VisualTime,ReducedMotion);
                stadiumImage.texture=Stadium.TargetTexture;
                stadiumImage.enabled=true;
                SetVerticesDirty();
            }
            finally{preparing=false;}
        }
        protected override void OnDestroy()
        {
            if(stadiumImage)
            {
                if(Application.isPlaying)Destroy(stadiumImage.gameObject);else DestroyImmediate(stadiumImage.gameObject);
            }
            if(Stadium){if(Application.isPlaying)Destroy(Stadium.gameObject);else DestroyImmediate(Stadium.gameObject);}
            base.OnDestroy();
        }
        private WeatherKind Weather { get { return Match != null ? Match.Weather : WeatherKind.Sunny; } }
        private Vector2 P(float x, float y) { var r = rectTransform.rect; return new Vector2(r.xMin + x * r.width, r.yMin + (1-y)*r.height); }
        public Vector2 World(double x, double z)
        {
            if(!Stadium)Prepare3D();
            if(Stadium)
            {
                Vector2 uv=Stadium.WorldToViewport(x,z,0);
                var r=rectTransform.rect;return new Vector2(r.xMin+uv.x*r.width,r.yMin+uv.y*r.height);
            }
            return P(.5f+(float)x*.35f,.85f-(float)z*.52f);
        }

        private Vector2 Event(PointerEventData e)
        {
            Vector2 local; RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out local);
            return local;
        }
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e)
        {
            if (Preview || Match == null || Match.Paused || (Stadium&&Stadium.IsReplayPlaying) || e.button != PointerEventData.InputButton.Left || dragging) return;
            if (Match.Phase == ModernPhase.Defend)
            {
                start=Event(e);BeginGesture(e.pointerId,false);pull=Vector2.zero;
                SetVerticesDirty();return;
            }
            if (Match.Phase == ModernPhase.Contact)
            {
                Vector2 hit = Event(e) - ContactCenter;
                if (hit.sqrMagnitude > ContactRadius * ContactRadius) return;
                BeginGesture(e.pointerId, true); contactPoint = hit / ContactRadius;
                SetVerticesDirty(); return;
            }
            if (Match.Phase != ModernPhase.Aim && Match.Phase != ModernPhase.Receive) return;
            start = Event(e);
            if (Match.Phase == ModernPhase.Aim && Vector2.Distance(start, World(Match.BallX, Match.BallZ)) > 48) return;
            BeginGesture(e.pointerId, false); pull = Vector2.zero;
        }
        private void BeginGesture(int id,bool contact)
        { pointer=id;dragging=true;contactPointer=contact;gesturePhase=Match.Phase;gesturePosition=Match.Position;gestureMatchId=Match.MatchId; }
        private bool GestureValid()
        { return Match!=null&&!Match.Paused&&Match.Phase==gesturePhase&&Match.Position==gesturePosition&&Match.MatchId==gestureMatchId; }
        public void OnDrag(PointerEventData e)
        {
            if (!dragging || pointer != e.pointerId) return;
            if(!GestureValid()){Cancel();return;}
            if (contactPointer) { contactPoint = Vector2.ClampMagnitude((Event(e) - ContactCenter) / ContactRadius, 1); SetVerticesDirty(); return; }
            Vector2 delta = Event(e) - start;
            pull = new Vector2(delta.x, -delta.y) / rectTransform.rect.width;
            SetVerticesDirty();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (!dragging || pointer != e.pointerId) return;
            if(!GestureValid()){Cancel();return;}
            if (contactPointer)
            {
                Vector2 hit = (Event(e) - ContactCenter) / ContactRadius;
                Cancel();
                if (hit.sqrMagnitude <= 1 && Match.Phase == ModernPhase.Contact && Match.Strike(hit.x, hit.y))
                { if (Strike != null) Strike(); if (Changed != null) Changed(); }
                return;
            }
            OnDrag(e); Vector2 value = pull; Cancel();
            bool changed = false;
            if(Match.Phase==ModernPhase.Defend)
            {
                changed=value.magnitude>=.025f?Match.DefendDirectional(value.x,value.y):Match.Profile.matches==0&&Match.Intercept();
            }
            else if (Match.Phase == ModernPhase.Receive && value.magnitude >= .025f)
                changed=Match.SelectedFinish==FootballFinish.Volley||Match.SelectedFinish==FootballFinish.Header?Match.Fire(value.x,value.y):Match.FirstTouch(value.x);
            else if (Match.Phase == ModernPhase.Aim)
            {
                changed = Match.Fire(value.x, value.y);
            }
            if (changed && Changed != null) Changed();
        }
        public void OnEndDrag(PointerEventData e) { if (dragging && pointer == e.pointerId) Cancel(); }
        public void Cancel() { dragging = contactPointer = false; pull = Vector2.zero; previewCached=false; SetVerticesDirty(); }
        protected override void OnDisable() { Cancel(); if(stadiumImage)stadiumImage.enabled=false; if(Stadium)Stadium.gameObject.SetActive(false); base.OnDisable(); }
        private void Update()
        {
            if(dragging&&!GestureValid())Cancel();
            if (Match == null || !Match.Paused) VisualTime += Time.unscaledDeltaTime;
            if(Match!=null&&Match.Phase==ModernPhase.Result&&!Match.Paused)resultPoseTime+=Time.unscaledDeltaTime;
            else if(Match==null||Match.Phase!=ModernPhase.Result)resultPoseTime=0;
            Prepare3D();
            UpdateTrail();
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); mesh = vh;
            if (rectTransform.rect.width <= 0 || rectTransform.rect.height <= 0) return;
            if(!Stadium||Match==null||Preview||Stadium.IsReplayPlaying)return;
            Vector2 ground=World(Match.BallX,Match.BallZ);
            Vector2 ball=Elevated(Match.BallX,Match.BallZ,Match.BallHeight);
            if(dragging&&Match.Phase==ModernPhase.Aim&&pull.y>.01f)
            {
                DrawFlightPreview(true,Vector2.zero);
                Vector2 handle=start+new Vector2(pull.x,-pull.y)*rectTransform.rect.width;
                Line(ball,handle,4,H(0x071613));Line(ball,handle,2,H(0xBDFA43));
                Disc(handle,7,H(0x071613));Ring(handle,5,5,H(0xBDFA43));
            }
            if(Match.Phase==ModernPhase.Contact)DrawFlightPreview(false,dragging&&contactPointer?contactPoint:Vector2.zero);
            if(Match.Phase==ModernPhase.Receive)
            {
                DrawFirstTouch();
                if(dragging&&Match.SelectedFinish!=FootballFinish.Ground&&pull.y>.018f)DrawFlightPreview(true,Vector2.zero);
            }
            if(Match.Phase==ModernPhase.Defend)DrawDefense();
            if(Match.Phase==ModernPhase.Rebound)
            {
                TargetRing(ground,18,6);
                Vector2 player=World(Match.PlayerX,Match.PlayerZ);
                if(Vector2.Distance(player,ground)>24)Arrow(player+Vector2.up*7,Vector2.Lerp(player,ground,.36f),2,H(0xBDFA43));
            }
            if(Match.Phase==ModernPhase.Aim)
            {
                TargetRing(ground,14,5);
                if(Match.Time<.65&&!Match.PassCompleted&&!Match.ReboundUsed)DrawTouchQuality(World(Match.PlayerX,Match.PlayerZ),Match.TouchQuality);
            }
            DrawTrail();
            if(Match.Phase==ModernPhase.Contact)DrawContact();
        }

        private void DrawStands(bool night)
        {
            // Five close terraces fill the former skyline. Larger front-row figures keep the
            // audience readable on compact phones without changing the pitch projection.
            Box(0,.118f,1,.178f,H(night?0x142A33u:0x36574Cu));
            Box(0,.114f,1,.008f,H(night?0x52707Au:0x779382u));
            for(int row=0;row<5;row++)
            {
                float y=.132f+row*.028f;
                Box(0,y+.022f,1,.005f,H(night?0x263D46u:0x547064u));
                int count=48-row*3;
                float torso=.010f+row*.0018f,head=torso*.60f;
                for(int col=0;col<count;col++)
                {
                    float x=(col+.32f+(row%2)*.42f)/count;
                    uint shirt=(col+row*3)%7==0?0xE8C56Au:(col+row)%3==0?0x9C3C4Bu:(col+row)%3==1?0xCCD8D0u:0x537C96u;
                    bool scarf=(col+row*5)%9==0;
                    float cheer=scarf?Mathf.Sin(VisualTime*2.5f+col)*.0013f:0;
                    Box(x-head*.5f,y+cheer,head,.008f,H((col+row)%4==0?0xD6AC86u:0xBC8A68u));
                    Box(x-torso*.5f,y+.008f+cheer,torso,.014f,H(shirt));
                    if(scarf)
                    {
                        Box(x-torso*.85f,y+.001f+cheer,torso*.22f,.014f,H(0xC69C78));
                        Box(x+torso*.63f,y+.001f+cheer,torso*.22f,.014f,H(0xC69C78));
                        Box(x-torso*.85f,y+cheer,torso*1.7f,.004f,H(0xE8C56A));
                    }
                }
            }
            Box(0,.275f,1,.021f,H(0x182F35));
            Box(0,.275f,1,.004f,H(0xCCD8D0));
            for(int i=0;i<10;i++)
            {
                Box(i/10f+.009f,.283f,.080f,.006f,H(i%2==0?0xDCA23Fu:0x9EBBB8u));
                Box(i/10f+.098f,.279f,.002f,.017f,H(0x4C6570));
            }
        }
        private Vector2 Elevated(double x,double z,double height)
        {
            if(!Stadium)Prepare3D();
            if(!Stadium)return World(x,z);
            var uv=Stadium.WorldToViewport(x,z,height);var r=rectTransform.rect;
            return new Vector2(r.xMin+uv.x*r.width,r.yMin+uv.y*r.height);
        }
        private void DrawFirstTouch()
        {
            Vector2 receiving=World(Match.ReceiveX,Match.ReceiveZ);
            if(Match.IsStationarySetPiece){TargetRing(receiving,14,5);return;}
            bool choosing=dragging&&gesturePhase==ModernPhase.Receive&&Math.Abs(pull.x)>.025f;
            int selected=choosing?Math.Sign(pull.x):0;
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 at=World(side<0?Match.TouchLeftX:Match.TouchRightX,side<0?Match.TouchLeftZ:Match.TouchRightZ);
                double clearance=side<0?Match.TouchLeftClearance:Match.TouchRightClearance;
                bool open=side==Match.PreferredTouchSide||Math.Abs(Match.TouchLeftClearance-Match.TouchRightClearance)<.03;
                float radius=selected==side?23:19;
                Color ink=open?H(0xBDFA43):H(0xA4B4BD);
                Ring(at,radius+1.5f,8.5f,H(0x071613));Ring(at,radius,7,ink);
                Arrow(receiving+(at-receiving)*.35f,receiving+(at-receiving)*.70f,2.1f,ink);
                // Clearance is spatial evidence from the model, not a promise of successful possession.
                int marks=clearance>=.55?3:clearance>=.32?2:clearance>.10?1:0;
                for(int i=0;i<3;i++)
                {
                    Vector2 dot=at+new Vector2((i-1)*7,-13);
                    Disc(dot,3,H(0x071613));if(i<marks)Disc(dot,1.7f,ink);
                }
                if(selected==side)Ring(at,radius+4,11,H(0xBDFA43));
            }
            double remaining=Math.Abs(Match.Time-1.6);
            float radiusTiming=Mathf.Lerp(46,15,1-(float)ModernMatch.Clamp(remaining/Math.Max(.1,Match.TouchWindow),0,1));
            TargetRing(receiving,radiusTiming,radiusTiming*.32f);
        }
        private void DrawTouchQuality(Vector2 at,double quality)
        {
            float scale=Mathf.Min(rectTransform.rect.width/430f,rectTransform.rect.height/570f);
            Vector2 center=at+Vector2.up*92*scale;
            for(int i=0;i<3;i++)
            {
                Vector2 mark=center+new Vector2((i-1)*9,0)*scale;
                Disc(mark,4*scale,H(0x071613));
                if(quality>=(i+1)/3.0-.05)Disc(mark,2.5f*scale,H(0xBDFA43));
            }
        }
        private void DrawDefense()
        {
            Vector2 center=World(.07,.48);
            Vector2 direction=new Vector2((float)Match.DefenseDirectionX,-(float)Match.DefenseDirectionY).normalized;
            TargetRing(center,25,14);
            float remaining=Mathf.Abs((float)Match.Time-1.65f);
            float rr=25+remaining*50;
            Ring(center,rr,rr*.56f,new Color(.85f,.95f,.92f,.7f));
            // Keep the directional cue beside the player: its head must remain visible on compact screens.
            Vector2 cue=center+Vector2.right*Mathf.Min(64,rectTransform.rect.width*.18f);
            Line(center+Vector2.right*28,cue,1,new Color(.96f,.86f,.58f,.38f));
            Arrow(cue-direction*22,cue+direction*34,5,H(0x071613));
            Arrow(cue-direction*22,cue+direction*34,2.5f,H(0xBDFA43));
            if(dragging&&gesturePhase==ModernPhase.Defend&&pull.sqrMagnitude>.0002f)
            {
                Vector2 swipe=new Vector2(pull.x,-pull.y).normalized;
                float length=Mathf.Min(60,pull.magnitude*rectTransform.rect.width);
                Arrow(center,center+swipe*length,2,H(0xBDFA43));
            }
        }
        private void DrawFlightPreview(bool aiming,Vector2 contact)
        {
            Vector4 input=new Vector4(pull.x,pull.y,contact.x,contact.y);
            if(!previewCached||previewAim!=aiming||previewInput!=input||previewBallX!=Match.BallX||previewBallZ!=Match.BallZ||
                previewDepth!=Match.AimDepth||previewPower!=Match.Power||previewTarget!=Match.TargetX||previewWeather!=Weather)
            {
                for(int i=0;i<previewPoints.Length;i++)
                {
                    double fraction=i/(double)(previewPoints.Length-1);
                    var p=aiming?Match.PreviewFlight(pull.x,pull.y,contact.x,contact.y,fraction):Match.PreviewFlight(contact.x,contact.y,fraction);
                    previewPoints[i]=p.Valid?new Vector3((float)p.X,(float)p.Z,(float)p.Height):new Vector3(float.NaN,0,0);
                }
                previewCached=true;previewAim=aiming;previewInput=input;previewBallX=Match.BallX;previewBallZ=Match.BallZ;
                previewDepth=Match.AimDepth;previewPower=Match.Power;previewTarget=Match.TargetX;previewWeather=Weather;
            }
            // These samples use the model's same launch, gravity, curve and bounce integration.
            // They show the shot, not a prediction of a defender or keeper's future decision.
            int visibleSamples=FullPreview?previewPoints.Length:5;
            for(int i=1;i<visibleSamples;i++)
            {
                Vector3 point=previewPoints[i];if(float.IsNaN(point.x))continue;
                Vector2 at=Elevated(point.x,point.y,point.z);
                Disc(at,3.6f,H(0x071613));Disc(at,2.1f,H(0xBDFA43));
                if(!aiming&&i%4==0&&point.z>.025f)
                {
                    Vector2 ground=World(point.x,point.y);
                    Line(ground,at,1,new Color(.96f,.86f,.58f,.23f));
                    Ellipse(ground,3.3f,1.5f,new Color(.05f,.12f,.13f,.55f));
                }
                if(FullPreview&&i==previewPoints.Length-1)TargetRing(at,10,5);
            }
        }
        private void UpdateTrail()
        {
            if(Match==null||Preview||(Match.Phase!=ModernPhase.Flight&&Match.Phase!=ModernPhase.ReturnPass&&Match.Phase!=ModernPhase.Rebound))
            {trailCount=0;trailSampleTime=-1;return;}
            if(trailPhase!=Match.Phase||Match.MotionTime<trailSampleTime) {trailCount=0;trailSampleTime=-1;}
            trailPhase=Match.Phase;
            if(trailSampleTime>=0&&Match.MotionTime-trailSampleTime<.04)return;
            if(trailCount==flightTrail.Length)
            { for(int i=1;i<trailCount;i++)flightTrail[i-1]=flightTrail[i];trailCount--; }
            flightTrail[trailCount++]=new Vector3((float)Match.BallX,(float)Match.BallZ,(float)Match.BallHeight);
            trailSampleTime=Match.MotionTime;
        }
        private void DrawTrail()
        {
            if(ReducedMotion||Match==null||(Match.Phase!=ModernPhase.Flight&&Match.Phase!=ModernPhase.ReturnPass&&Match.Phase!=ModernPhase.Rebound))return;
            // Only previously observed model positions appear here; no synthetic trailing arc.
            for(int i=0;i<trailCount-1;i++)
            {
                Vector3 point=flightTrail[i];float strength=(i+1)/(float)flightTrail.Length;
                Vector2 at=Elevated(point.x,point.y,point.z);
                Disc(at,1.2f+strength,new Color(.97f,.94f,.79f,.12f+strength*.42f));
            }
        }
        private void DrawGoal(bool front)
        {
            var left=World(-ModernMatch.GoalHalfWidth,1); var right=World(ModernMatch.GoalHalfWidth,1);
            float height=rectTransform.rect.height*.375f*(float)ModernMatch.GoalHeight;
            Vector2 lift=new Vector2(0,height), back=new Vector2(5,12);
            if(front) { Line(left,left+lift,3.5f,Color.white); Line(right,right+lift,3.5f,Color.white); Line(left+lift,right+lift,3.5f,Color.white); return; }
            Quad(left+back,right+back,right+back+lift,left+back+lift,new Color(.66f,.8f,.72f,.13f));
            for(int i=0;i<=20;i++) { Vector2 p=Vector2.Lerp(left,right,i/20f); Line(p+back,p+back+lift,.8f,new Color(.86f,.94f,.92f,.65f)); }
            for(int i=0;i<=6;i++) Line(left+back+lift*i/6f,right+back+lift*i/6f,.8f,new Color(.86f,.94f,.92f,.65f));
            Line(left,left+back,1.5f,Color.white); Line(right,right+back,1.5f,Color.white);
            Line(left+lift,left+back+lift,1.5f,Color.white); Line(right+lift,right+back+lift,1.5f,Color.white);
        }
        private Vector2 ActorPosition(int index)
        {
            if(Match==null||Preview||!Match.OnPitch)
            {
                if(index==0)return new Vector2(0,.06f);
                if(index==1)return new Vector2(-.72f,.40f);
                if(index==2)return new Vector2(-.58f,.61f);
                if(index==3)return new Vector2(.59f,.68f);
                return new Vector2(0,1);
            }
            if(index==0)return new Vector2((float)Match.PlayerX,(float)Match.PlayerZ);
            if(index==1)return new Vector2((float)Match.TeammateX,(float)Match.TeammateZ);
            if(index==2)return new Vector2((float)Match.Defender1X,(float)Match.Defender1Z);
            if(index==3)return new Vector2((float)Match.Defender2X,(float)Match.Defender2Z);
            return new Vector2((float)Match.KeeperX,1);
        }
        private Vector2 ActorVelocity(int index)
        {
            if(Match==null||Preview||!Match.OnPitch)return Vector2.zero;
            if(index==0)return new Vector2((float)Match.PlayerVelocityX,(float)Match.PlayerVelocityZ);
            if(index==1)return new Vector2((float)Match.TeammateVelocityX,(float)Match.TeammateVelocityZ);
            if(index==2)return new Vector2((float)Match.Defender1VelocityX,(float)Match.Defender1VelocityZ);
            if(index==3)return new Vector2((float)Match.Defender2VelocityX,(float)Match.Defender2VelocityZ);
            return new Vector2((float)Match.KeeperVelocity,0);
        }
        private void UpdateStrides()
        {
            if(Match==null)return;
            bool reset=!poseReady||Match.MotionTime<lastMotionTime;
            for(int i=0;i<5;i++)
            {
                Vector2 position=ActorPosition(i);
                float distance=Vector2.Distance(position,lastPositions[i]);
                if(reset||distance>.3f)strideDistance[i]=0;
                else strideDistance[i]+=distance;
                lastPositions[i]=position;
            }
            poseReady=true;lastMotionTime=Match.MotionTime;
            if(Math.Abs(Match.KeeperVelocity)>.005)keeperFacing=Math.Sign(Match.KeeperVelocity);
        }
        private void DrawActors()
        {
            // Draw far feet first. A runner may pass in front of a defender without sprite-layer popping.
            for(int i=0;i<5;i++)actorOrder[i]=i;
            for(int i=1;i<5;i++)
            {
                int actor=actorOrder[i],j=i-1;
                while(j>=0&&ActorPosition(actorOrder[j]).y<ActorPosition(actor).y){actorOrder[j+1]=actorOrder[j];j--;}
                actorOrder[j+1]=actor;
            }
            for(int order=0;order<5;order++)
            {
                int actor=actorOrder[order];
                if(Match!=null&&!Preview&&Match.OnPitch&&((actor==2&&!Match.Defender1Active)||(actor==3&&!Match.Defender2Active)))continue;
                Vector2 at=ActorPosition(actor),velocity=ActorVelocity(actor);
                bool moving=velocity.sqrMagnitude>.0003f;
                int frame=moving?8+(int)(strideDistance[actor]/.024)%8:0;
                float angle=moving?Mathf.Clamp(-velocity.x*7,-4,4):0;
                bool mirror=velocity.x<-.012f;
                float lift=0;
                if(Match!=null&&!Preview&&Match.OnPitch)
                {
                    if(actor==0)
                    {
                        if(Match.Phase==ModernPhase.Kick)
                        {
                            frame=Match.Time<.12?4:RetroPitchArt.KickPlantFrame;
                            float preparation=Mathf.Clamp01((float)Match.Time/.30f);
                            angle=Mathf.Lerp(-5,2,preparation);
                        }
                        else if(Match.Phase==ModernPhase.Flight&&Match.Time<.18)
                        {frame=Match.Time<.06?RetroPitchArt.KickContactFrame:RetroPitchArt.KickFollowFrame;angle=4*(1-(float)Match.Time/.18f);}
                        else if(Match.Phase==ModernPhase.Receive&&!moving&&Match.Time>1.15)
                            frame=RetroPitchArt.ControlReadyFrame;
                        else if(Match.Phase==ModernPhase.Aim&&Match.Controlling)
                            frame=RetroPitchArt.ControlReadyFrame;
                        else if(Match.Phase==ModernPhase.Defend&&!moving)
                            frame=RetroPitchArt.ControlReadyFrame;
                        else if(Match.Phase==ModernPhase.Result&&Match.Position==2&&resultPoseTime<.70f)
                        {
                            frame=resultPoseTime<.34f&&Match.Defended?RetroPitchArt.TackleFrame:RetroPitchArt.ControlReadyFrame;
                            mirror=Match.DefenseDirectionX<0;
                            angle=resultPoseTime<.34f&&Match.Defended?(float)-Math.Sign(Match.DefenseDirectionX)*7:0;
                        }
                        else if(Match.Phase==ModernPhase.Contact||Match.Phase==ModernPhase.Aim)frame=moving?frame:0;
                        if(Match.Phase==ModernPhase.Kick||Match.Phase==ModernPhase.Flight)mirror=Match.TargetX<Match.LaunchX;
                    }
                    if(actor==4)
                    {
                        lift=(float)Match.KeeperHeight;
                        if(Match.KeeperDiving)
                        {
                            frame=5;mirror=keeperFacing<0;
                            angle=keeperFacing*Mathf.Clamp(lift*28,0,7);
                            if(Match.Phase==ModernPhase.Result)
                            {
                                // Result has no gameplay clock: only settle the pose, never alter the save outcome.
                                lift*=Mathf.Clamp01(1-resultPoseTime/.24f);
                                frame=resultPoseTime<.45f?(Match.Result.StartsWith("KURTARIŞ")?6:5):resultPoseTime<.75f?4:Match.Result.StartsWith("KURTARIŞ")?7:0;
                                if(resultPoseTime>=.45f){angle=0;mirror=false;}
                            }
                        }
                        else if(!moving)frame=Match.OpponentStyle==RivalStyle.LineKeeper?0:4;
                        if(Match.Phase==ModernPhase.Rebound&&!Match.KeeperDiving&&Match.Time<.75)
                        {frame=4;angle=0;mirror=false;}
                        if(Match.Phase==ModernPhase.Result&&!Match.KeeperDiving&&Match.Result.StartsWith("KURTARIŞ"))
                        {frame=7;angle=0;mirror=false;}
                    }
                    else if((actor==2||actor==3)&&!moving&&Match.OpponentStyle==RivalStyle.Presser&&
                        (Match.Phase==ModernPhase.Aim||Match.Phase==ModernPhase.Contact))
                        frame=RetroPitchArt.ControlReadyFrame;
                }
                float scale=2.6f*Mathf.Lerp(1,.57f,Mathf.Clamp01(at.y));
                if(actor==0)TargetRing(World(at.x,at.y),22*scale/2.6f,7*scale/2.6f);
                if(actor==1&&Match!=null&&Match.PassSelected)
                {TargetRing(World(at.x,at.y),19,6);Vector2 p=World(at.x,at.y)+new Vector2(0,38*scale);Line(p+new Vector2(-6,6),p,2,H(0xBDFA43));Line(p,p+new Vector2(6,6),2,H(0xBDFA43));}
                DrawActor(at.x,at.y,actor==4?2:actor==2||actor==3?1:0,scale,frame,angle,mirror,lift);
            }
        }
        private void TargetRing(Vector2 at,float rx,float ry)
        { Ring(at,rx+1.3f,ry+1.3f,H(0x071613));Ring(at,rx,ry,H(0xBDFA43)); }
        private Vector2 HeldBallPosition()
        {
            // A caught ball belongs to the keeper's hand through landing and recovery.
            // Match coordinates and the decided result remain untouched by this presentation anchor.
            float scale=2.6f*.57f*Mathf.Min(rectTransform.rect.width/430f,rectTransform.rect.height/570f);
            float lift=(float)Match.KeeperHeight*Mathf.Clamp01(1-resultPoseTime/.24f);
            Vector2 anchor=World(Match.KeeperX,1)+Vector2.up*(rectTransform.rect.height*.375f*lift);
            if(!Match.KeeperDiving)return anchor+Vector2.up*18*scale;
            if(resultPoseTime>=.45f)return anchor+Vector2.up*(resultPoseTime<.75f?12:18)*scale;
            Vector2 glove=new Vector2(26*keeperFacing,8)*scale;
            float angle=keeperFacing*Mathf.Clamp((float)Match.KeeperHeight*28,0,7)*Mathf.Deg2Rad;
            return anchor+new Vector2(glove.x*Mathf.Cos(angle)-glove.y*Mathf.Sin(angle),glove.x*Mathf.Sin(angle)+glove.y*Mathf.Cos(angle));
        }
        private void DrawBall(Vector2 at,float radius,float rotation)
        {
            Disc(at,radius+1,H(0x071613));Disc(at,radius,H(0xD4DBD6));
            Disc(at+new Vector2(-radius*.08f,radius*.12f),radius*.88f,H(0xF7F4E6));
            Disc(at,radius*.26f,H(0x24313A));
            for(int i=0;i<5;i++)
            {
                float a=rotation+i*Mathf.PI*.4f;
                Vector2 p=at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.72f;
                Disc(p,radius*.15f,H(0x24313A));
                if(radius>20)Line(at+(p-at)*.32f,p,Mathf.Max(1,radius*.016f),H(0x87948F));
            }
        }
        private void DrawContact()
        {
            Box(.12f,.625f,.76f,.36f,new Color(.035f,.065f,.085f,.96f));
            Vector2 center=ContactCenter;float radius=ContactRadius;
            Vector2 selectedContact=dragging&&contactPointer?contactPoint:Vector2.zero;
            Color quiet=H(0xA4B4BD),active=H(0xBDFA43);
            float hintScale=Mathf.Clamp(rectTransform.rect.width/430f,.65f,1.25f);
            // Side contact produces opposite spin. Small directional glyphs reinforce the
            // Turkish instruction without adding another touch target or covering the goal.
            CurveArrow(P(.205f,.79f),1,hintScale,selectedContact.x<-.15f?active:quiet);
            CurveArrow(P(.795f,.79f),-1,hintScale,selectedContact.x>.15f?active:quiet);
            Vector2 liftBase=P(.795f,.93f),liftTop=liftBase+Vector2.up*radius*.47f;
            Color loftColor=selectedContact.y<-.15f?active:quiet;
            Line(liftBase+Vector2.left*10*hintScale,liftBase+Vector2.right*10*hintScale,2,quiet);
            Arrow(liftBase+Vector2.up*4*hintScale,liftTop,2.2f,loftColor);
            float loft=Mathf.Clamp01(-selectedContact.y);
            for(int i=0;i<4;i++)
                Line(liftBase+new Vector2(-7*hintScale,7*hintScale+i*5*hintScale),liftBase+new Vector2(7*hintScale,7*hintScale+i*5*hintScale),1.7f,i<Mathf.CeilToInt(loft*4)?active:new Color(.64f,.71f,.74f,.20f));
            Vector2 low=P(.205f,.91f);
            Arrow(low+Vector2.left*12*hintScale,low+Vector2.right*12*hintScale,2,selectedContact.sqrMagnitude<.025f?active:quiet);
            Disc(center+new Vector2(0,-4),radius+8,new Color(0,0,0,.3f));
            Ring(center,radius+6,radius+6,H(0xDCA23F));
            DrawBall(center,radius,0);
            // The cross is a target guide, not a slider: one contact point determines lift and spin.
            Color guide=new Color(.16f,.23f,.27f,.48f);
            for(int i=-6;i<=6;i++)
            {
                if(i==0)continue;
                Disc(center+new Vector2(i*radius/8,0),1.2f,guide);
                Disc(center+new Vector2(0,i*radius/8),1.2f,guide);
            }
            if(dragging&&contactPointer)
            {
                Vector2 selected=center+contactPoint*radius;
                Disc(selected,8,H(0x071613));Ring(selected,6,6,H(0xBDFA43));
            }
            else {Ring(center,10,10,H(0xBDFA43));Ring(center,12,12,H(0x071613));}
        }
        private void CurveArrow(Vector2 center,float direction,float scale,Color color)
        {
            Vector2 a=center+new Vector2(-12*direction,-9)*scale;
            Vector2 b=center+new Vector2(-12*direction,12)*scale;
            Vector2 c=center+new Vector2(13*direction,10)*scale;
            Vector2 previous=a;
            for(int i=1;i<=12;i++)
            {
                float t=i/12f;Vector2 next=(1-t)*(1-t)*a+2*(1-t)*t*b+t*t*c;
                if(i==12)Arrow(previous,next,2.2f*scale,color);else Line(previous,next,2.2f*scale,color);
                previous=next;
            }
        }
        private void Arrow(Vector2 from,Vector2 to,float thickness,Color color)
        {
            Line(from,to,thickness,color);
            Vector2 direction=(to-from).normalized,normal=new Vector2(-direction.y,direction.x);
            float wing=Mathf.Max(4,thickness*2.8f);
            Line(to,to-direction*wing+normal*wing*.6f,thickness,color);
            Line(to,to-direction*wing-normal*wing*.6f,thickness,color);
        }
        private void DrawActor(double x,double z,int kit,float scale,int frame,float angle,bool mirror=false,float height=0)
        {
            scale *= Mathf.Min(rectTransform.rect.width/430f, rectTransform.rect.height/570f);
            Vector2 ground=World(x,z);Ellipse(ground+new Vector2(4,-1),13*scale,3.8f*scale,new Color(.02f,.06f,.06f,.35f));
            Vector2 foot=ground+Vector2.up*(rectTransform.rect.height*.375f*height);
            Vector2 size=new Vector2(64,48)*scale, origin=foot-new Vector2(32,16)*scale;
            Rect uv=RetroPitchArt.SpriteUV(kit,frame);
            if(mirror)uv=new Rect(uv.xMax,uv.yMin,-uv.width,uv.height);
            Vector2[] corners={origin,origin+new Vector2(size.x,0),origin+size,origin+new Vector2(0,size.y)};
            if(angle!=0) { float c=Mathf.Cos(angle*Mathf.Deg2Rad),s=Mathf.Sin(angle*Mathf.Deg2Rad); for(int i=0;i<4;i++){ Vector2 p=corners[i]-foot; corners[i]=foot+new Vector2(p.x*c-p.y*s,p.x*s+p.y*c); } }
            Textured(corners,uv,Color.white);
        }
        private void FieldBox(double l,double near,double r,double far,Color color)
        { Line(World(l,near),World(r,near),2,color); Line(World(l,near),World(l,far),2,color); Line(World(r,near),World(r,far),2,color); }
        private static Color H(uint color) { return RetroUI.Hex(color); }
        private void Box(float x,float y,float w,float h,Color color) { Quad(P(x,y+h),P(x+w,y+h),P(x+w,y),P(x,y),color); }
        private void Gradient(float x,float y,float w,float h,Color top,Color bottom)
        {
            int i=mesh.currentVertCount; var uv=RetroPitchArt.WhiteUV;
            mesh.AddVert(P(x,y+h),bottom,uv); mesh.AddVert(P(x+w,y+h),bottom,uv); mesh.AddVert(P(x+w,y),top,uv); mesh.AddVert(P(x,y),top,uv);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }
        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int i=mesh.currentVertCount; var uv=RetroPitchArt.WhiteUV;
            mesh.AddVert(a,color,uv);mesh.AddVert(b,color,uv);mesh.AddVert(c,color,uv);mesh.AddVert(d,color,uv);mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
        private void Textured(Vector2[] p,Rect uv,Color color)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(p[0],color,new Vector2(uv.xMin,uv.yMin));mesh.AddVert(p[1],color,new Vector2(uv.xMax,uv.yMin));mesh.AddVert(p[2],color,new Vector2(uv.xMax,uv.yMax));mesh.AddVert(p[3],color,new Vector2(uv.xMin,uv.yMax));mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
        private void Line(Vector2 a,Vector2 b,float thickness,Color color)
        { Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*thickness*.5f;Quad(a-n,b-n,b+n,a+n,color); }
        private void Ellipse(Vector2 p,float rx,float ry,Color color)
        { for(int i=0;i<20;i++){float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;Quad(p,p+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry),p+new Vector2(Mathf.Cos(b)*rx,Mathf.Sin(b)*ry),p,color);} }
        private void Disc(Vector2 p,float radius,Color color) { Ellipse(p,radius,radius,color); }
        private void Ring(Vector2 p,float rx,float ry,Color color)
        { for(int i=0;i<30;i++){float a=i*Mathf.PI/15,b=(i+1)*Mathf.PI/15;Line(p+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry),p+new Vector2(Mathf.Cos(b)*rx,Mathf.Sin(b)*ry),1.8f,color);} }
    }

    // Smooth geometry icons stay independent of OS emoji/font support.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WeatherIcon : MaskableGraphic
    {
        public WeatherKind Kind;
        public WeatherIcon(){useLegacyMeshGeneration=false;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            bool sun=Kind==WeatherKind.Sunny||Kind==WeatherKind.Sunset;
            Color ink=RetroUI.Hex(sun?0xF2C56Fu:0xDCE8EEu);
            var m=new ProIconMesh(vh,rectTransform.rect,ink);
            if(sun)
            {
                m.Disc(.5f,.54f,.21f);
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;m.Line(.5f+Mathf.Cos(a)*.30f,.54f+Mathf.Sin(a)*.30f,.5f+Mathf.Cos(a)*.40f,.54f+Mathf.Sin(a)*.40f,.04f);}
                if(Kind==WeatherKind.Sunset)m.Line(.12f,.18f,.88f,.18f,.045f);
            }
            else
            {
                m.Disc(.30f,.63f,.16f);m.Disc(.50f,.73f,.20f);m.Disc(.70f,.62f,.16f);m.Line(.28f,.52f,.73f,.52f,.14f);
                for(int i=0;i<3;i++)
                {
                    float x=.26f+i*.24f;
                    if(Kind==WeatherKind.Rain)m.Line(x,.34f,x-.045f,.17f,.042f);
                    else{m.Line(x,.35f,x,.15f,.035f);m.Line(x-.085f,.30f,x+.085f,.20f,.035f);m.Line(x+.085f,.30f,x-.085f,.20f,.035f);}
                }
            }
        }
    }
}
