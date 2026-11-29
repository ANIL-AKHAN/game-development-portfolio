using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MetroDrift
{
    [Flags]
    public enum MetroSkateEffectKind
    {
        None=0, Takeoff=1, Landing=2, Carve=4, Grind=8,
        WallContact=16, WallExit=32, City180=64, Boardslide=128
    }

    // Presentation only. A fixed pool and the run clock replace free-running
    // particle emitters: replaying Sync cannot create another effect instance.
    [DisallowMultipleComponent]
    public sealed class MetroSkateEffects : MonoBehaviour
    {
        public const int PoolSize=22, CategoryCount=8;
        const float TakeoffSeconds=.32f, LandingSeconds=.48f, ExitSeconds=.40f;
        const float Inactive=-100000;
        static readonly Color Cyan=new Color(.06f,.84f,1,1);
        static readonly Color Magenta=new Color(.94f,.10f,.68f,1);
        static readonly Color Contact=new Color(.70f,.89f,1,1);
        readonly LineRenderer[] lines=new LineRenderer[PoolSize];
        readonly Vector3[] spark=new Vector3[3];
        readonly Vector3[] ribbon=new Vector3[16];
        readonly Vector3[] arc=new Vector3[24];
        readonly Vector3[] ring=new Vector3[32];
        Transform root;
        Material material;
        string runId;
        int previousJumps, previousLandings, lastWallLane;
        bool wasWall, focused=true, background, rebaseline;
        float previousTime, takeoffAt=Inactive, landingAt=Inactive, exitAt=Inactive;
        float landingDistance;
        Vector3 landingOrigin;

        public bool ReducedEffects;
        public float VisualTime {get;private set;}
        public int RendererCount=>root?PoolSize:0;
        public int ActiveRendererCount {get;private set;}
        public int PeakActiveRendererCount {get;private set;}
        public MetroSkateEffectKind VisibleKinds {get;private set;}
        public int TakeoffBursts {get;private set;}
        public int LandingBursts {get;private set;}
        public int WallExitBursts {get;private set;}
        public Transform EffectRoot=>root;
        public Vector3 WallSparkOrigin {get;private set;}
        public Vector3 GrindSparkOrigin {get;private set;}

        public void Sync(MetroRun run,MetroPresentation view)
        {
            if(run==null||!view||!view.board||!view.rider){Clear();return;}
            EnsureCreated();
            bool fresh=runId!=run.Id||run.Time<previousTime;
            if(fresh)
            {
                Clear();runId=run.Id;
                previousJumps=run.Jumps;previousLandings=run.Landings;
                wasWall=run.WallRiding;lastWallLane=run.WallRideLane;
            }
            VisualTime=run.Time;
            previousTime=run.Time;
            bool active=isActiveAndEnabled&&focused&&!background&&run.Phase==RunPhase.Running;
            Hide();
            if(!active)
            {
                ResetTransient();Observe(run);return;
            }
            if(rebaseline){Observe(run);ResetTransient();rebaseline=false;}

            root.position=view.board.position;
            // The root follows the rider bank, but not automatic deck kickflips.
            root.rotation=view.rider.rotation;
            root.localScale=Vector3.one;
            if(!fresh&&run.Jumps>previousJumps)
            {takeoffAt=run.Time;TakeoffBursts++;}
            if(!fresh&&run.Landings>previousLandings&&run.Grounded&&!run.Grinding&&!run.WallRiding)
            {
                landingAt=run.Time;landingDistance=run.Distance;
                run.SurfaceAt(run.X,run.Distance,out float surface,out _,out _);
                landingOrigin=new Vector3(run.X*view.laneWidth,surface*view.heightScale+.026f,0);
                LandingBursts++;
            }
            if(!fresh&&wasWall&&!run.WallRiding&&
               run.LastWallRideExit!=MetroWallrideExit.Interrupted)
            {exitAt=run.Time;WallExitBursts++;}
            if(run.WallRiding)lastWallLane=run.WallRideLane;
            Observe(run);

            float takeoffAge=run.Time-takeoffAt,landingAge=run.Time-landingAt,exitAge=run.Time-exitAt;
            if(takeoffAge>=0&&takeoffAge<TakeoffSeconds)
                DrawTakeoff(takeoffAge);
            if(landingAge>=0&&landingAge<LandingSeconds)
                DrawLanding(run,view,landingAge);
            float steering=MetroSkateMotion.Steering(run);
            if(run.Grounded&&!run.Grinding&&!run.Manualing&&Mathf.Abs(steering)>.12f&&run.Crouch<.4f)
                DrawCarve(steering);
            if(run.Grinding&&!run.Boardsliding)DrawSparks(view,6,MetroSkateEffectKind.Grind,1);
            if(run.WallRiding)DrawSparks(view,10,MetroSkateEffectKind.WallContact,lastWallLane);
            if(exitAge>=0&&exitAge<ExitSeconds)DrawWallExit(exitAge);
            if(run.City180Active)Draw180(run.City180Progress);
            if(run.Boardsliding)DrawBoardslide(view);
            PeakActiveRendererCount=Mathf.Max(PeakActiveRendererCount,ActiveRendererCount);
        }

        void Observe(MetroRun run)
        {previousJumps=run.Jumps;previousLandings=run.Landings;wasWall=run.WallRiding;}

        void EnsureCreated()
        {
            if(root)return;
            Shader shader=Resources.Load<Shader>("MetroPowerField");
            if(!shader)throw new InvalidOperationException("MetroPowerField is required for skateboard movement effects.");
            material=new Material(shader){name="Runtime skateboard contact accents",hideFlags=HideFlags.DontSave};
            root=new GameObject("Skate movement effects pool").transform;
            root.SetParent(transform,false);
            for(int i=0;i<PoolSize;i++)
            {
                LineRenderer line=new GameObject("Skate effect "+i).AddComponent<LineRenderer>();
                line.transform.SetParent(root,false);line.sharedMaterial=material;
                line.useWorldSpace=false;
                line.positionCount=i>=6&&i<14?3:i>=14&&i<18?24:i==2||i==3?32:16;
                line.loop=i==2||i==3;line.alignment=LineAlignment.View;
                line.numCornerVertices=1;line.numCapVertices=line.loop?0:1;
                line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
                line.lightProbeUsage=LightProbeUsage.Off;line.reflectionProbeUsage=ReflectionProbeUsage.Off;
                line.enabled=false;lines[i]=line;
            }
        }

        // At most one renderer per category survives reduced-effects mode.
        void Show(int index,MetroSkateEffectKind kind,Vector3[] points,Color tint,float alpha,float width)
        {
            LineRenderer line=lines[index];line.SetPositions(points);
            tint.a=alpha*(ReducedEffects?.48f:1);
            Color end=tint;end.a=line.loop?tint.a:0;
            line.startColor=tint;line.endColor=end;
            line.widthMultiplier=width*(ReducedEffects?.72f:1);
            line.enabled=true;ActiveRendererCount++;VisibleKinds|=kind;
        }

        void DrawTakeoff(float age)
        {
            float p=age/TakeoffSeconds,fade=Mathf.Sin(Mathf.PI*Mathf.Clamp01(p));
            for(int side=0;side<(ReducedEffects?1:2);side++)
            {
                float sign=side==0?-1:1;
                for(int j=0;j<ribbon.Length;j++)
                {
                    float u=j/(float)(ribbon.Length-1);
                    ribbon[j]=new Vector3(sign*(.17f+u*.10f),-.045f-u*.10f,-.28f-u*(.55f+.60f*p));
                }
                Show(side,MetroSkateEffectKind.Takeoff,ribbon,side==0?Cyan:Magenta,.72f*fade,.045f*(1-p));
            }
        }

        void DrawLanding(MetroRun run,MetroPresentation view,float age)
        {
            float p=age/LandingSeconds,fade=1-p;
            Vector3 center=landingOrigin-Vector3.forward*((run.Distance-landingDistance)*view.distanceScale);
            for(int layer=0;layer<(ReducedEffects?1:2);layer++)
            {
                float radius=.22f+p*(ReducedEffects?.36f:.69f)+layer*.085f;
                for(int j=0;j<ring.Length;j++)
                {
                    float angle=j*Mathf.PI*2/ring.Length;
                    Vector3 world=center+new Vector3(Mathf.Cos(angle)*radius,layer*.006f,Mathf.Sin(angle)*radius*1.12f);
                    ring[j]=root.InverseTransformPoint(world);
                }
                Show(2+layer,MetroSkateEffectKind.Landing,ring,layer==0?Cyan:Magenta,.48f*fade,.038f*fade);
            }
        }

        void DrawCarve(float steering)
        {
            float strength=Mathf.Abs(steering),direction=Mathf.Sign(steering);
            for(int side=0;side<(ReducedEffects?1:2);side++)
            {
                float sign=side==0?-1:1;
                for(int j=0;j<ribbon.Length;j++)
                {
                    float p=j/(float)(ribbon.Length-1);
                    ribbon[j]=new Vector3(sign*.23f-direction*p*p*.27f*strength,-.052f,-.20f-p*.82f);
                }
                Show(4+side,MetroSkateEffectKind.Carve,ribbon,side==0?Cyan:Magenta,.48f*strength,.038f);
            }
        }

        void DrawSparks(MetroPresentation view,int first,MetroSkateEffectKind kind,int lane)
        {
            bool wall=kind==MetroSkateEffectKind.WallContact;
            Vector3 contact=wall&&view.WallStyleActive?view.WallStyleSupportAfter:view.RearSupportWorld;
            Vector3 away=wall?-Vector3.right*lane:Vector3.up;
            // The wall bank makes guessed deck-local offsets point into the
            // opaque wall. Start at the real support and move only 4-8cm toward
            // free space/camera, so the accents survive the ordinary depth test.
            Vector3 originWorld=contact+away*(wall?.075f:.045f)+Vector3.back*.040f;
            if(wall)WallSparkOrigin=originWorld;else GrindSparkOrigin=originWorld;
            int count=ReducedEffects?1:4;
            for(int i=0;i<count;i++)
            {
                // Every streak is anchored to a contact surface, not flying around the body.
                float phase=Mathf.Repeat(VisualTime*(wall?7:9)+i*.271f,1);
                float side=(i%2==0?-1:1),spread=(i+1)*.025f;
                Vector3 origin=originWorld+(wall?Vector3.up*((i-1.5f)*.01f):Vector3.right*(side*.035f))+Vector3.back*(i*.008f);
                Vector3 tail=Vector3.back*(.30f+phase*.46f)+Vector3.up*(.065f+spread*.5f)+
                    (wall?away*(.12f+spread):Vector3.right*(side*(.12f+spread)));
                spark[0]=root.InverseTransformPoint(origin);
                spark[1]=root.InverseTransformPoint(origin+tail*.46f+Vector3.up*.018f);
                spark[2]=root.InverseTransformPoint(origin+tail);
                Show(first+i,kind,spark,wall?(i%2==0?Magenta:Cyan):Contact,
                    (.62f+.28f*Mathf.Sin(phase*Mathf.PI)),.032f*(1-phase*.40f));
            }
        }

        void DrawWallExit(float age)
        {
            float p=age/ExitSeconds,fade=1-p;
            for(int layer=0;layer<(ReducedEffects?1:2);layer++)
            {
                for(int j=0;j<arc.Length;j++)
                {
                    float u=j/(float)(arc.Length-1),angle=(-.25f+u*.95f)*Mathf.PI;
                    arc[j]=new Vector3(lastWallLane*(.15f+Mathf.Sin(angle)*(.28f+p*.25f)),
                        -.06f+Mathf.Sin(u*Mathf.PI)*.15f,-.20f-Mathf.Cos(angle)*(.35f+layer*.08f));
                }
                Show(14+layer,MetroSkateEffectKind.WallExit,arc,layer==0?Cyan:Magenta,.55f*fade,.035f*fade);
            }
        }

        void Draw180(float progress)
        {
            float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(progress));
            for(int side=0;side<(ReducedEffects?1:2);side++)
            {
                for(int j=0;j<arc.Length;j++)
                {
                    float p=j/(float)(arc.Length-1),angle=progress*Mathf.PI*2-p*1.6f+side*Mathf.PI;
                    // PULSE C is 1.236m long: the former .48m radius was inside
                    // its opaque deck. This small outline stays outside the
                    // silhouette and just above it without covering the rider.
                    arc[j]=new Vector3(Mathf.Cos(angle)*.38f,.035f+p*.055f,Mathf.Sin(angle)*.70f);
                }
                Show(16+side,MetroSkateEffectKind.City180,arc,side==0?Cyan:Magenta,.72f*envelope,.043f);
            }
        }

        void DrawBoardslide(MetroPresentation view)
        {
            for(int i=0;i<(ReducedEffects?1:4);i++)
            {
                float sign=i%2==0?-1:1;
                // Actual deck tips rotate with the boardslide, rather than a forward-facing fake trail.
                Vector3 tip=root.InverseTransformPoint(view.board.TransformPoint(new Vector3(0,-.035f,sign*.38f)));
                for(int j=0;j<ribbon.Length;j++)
                {
                    float p=j/(float)(ribbon.Length-1);
                    ribbon[j]=tip+new Vector3(sign*p*.04f,.012f*Mathf.Sin(p*Mathf.PI),-p*(.55f+i*.08f));
                }
                Show(18+i,MetroSkateEffectKind.Boardslide,ribbon,i%2==0?Cyan:Magenta,.62f,.030f);
            }
        }

        void ResetTransient(){takeoffAt=landingAt=exitAt=Inactive;}
        void Hide()
        {
            ActiveRendererCount=0;VisibleKinds=MetroSkateEffectKind.None;
            WallSparkOrigin=GrindSparkOrigin=Vector3.zero;
            if(!root)return;
            for(int i=0;i<lines.Length;i++)if(lines[i])lines[i].enabled=false;
        }
        public void Clear()
        {
            runId=null;previousTime=0;VisualTime=0;wasWall=false;lastWallLane=0;
            previousJumps=previousLandings=0;TakeoffBursts=LandingBursts=WallExitBursts=0;
            PeakActiveRendererCount=0;rebaseline=false;ResetTransient();Hide();
        }
        public void Suspend(){rebaseline=true;ResetTransient();Hide();}
        void OnApplicationFocus(bool focus){focused=focus;if(!focus)Suspend();}
        void OnApplicationPause(bool paused){background=paused;if(paused)Suspend();}
        void OnDisable(){Clear();}
        void OnDestroy()
        {
            if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
            if(root){if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}
        }
    }
}
