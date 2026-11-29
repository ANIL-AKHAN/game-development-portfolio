using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    public partial class MetroPresentation : MonoBehaviour
    {
        public Camera followCamera;
        public Transform rider, body, board, shield;
        public Transform[] courseObjects, stationModules;
        public Transform[] overheadSigns;
        public MetroStationFlow stationFlow;
        public Transform multiplierHalo;
        public Transform contactShadow;
        Renderer contactRenderer;
        MaterialPropertyBlock contactProperties;
        [Header("Presentation scale — collision rules stay in route units")]
        public float laneWidth=1.872f, heightScale=1.6f, distanceScale=1.4f;
        public float cameraDistance=6.8f, cameraHeight=3.05f;
        public float cameraAimHeight=1.4f, cameraLookAhead=11.5f;
        public float stancePitch, stanceYaw;
        public bool neonTheme;
        public bool ReducedCameraMotion;
        public float lateralResponse=48, verticalResponse=18;
        float previousTime, followX, followY, lastFootLift;
        string runId;
        bool snapPose;
        float poseDelta;
        bool bodyWasGrounded=true;
        float bodyLaunchTime,bodyLaunchY;
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();
        readonly List<Leg> legs=new List<Leg>();
        Vector3 bodyRest,boardRest;
        bool[] previouslyCollected;
        float[] collectedAt;
        Vector3[] collectedFrom;
        (Renderer renderer, int itemIndex)[] tunnelRoofs;
        Transform[] openingMarkers;
        readonly List<Transform> wheels=new List<Transform>();
        readonly List<Quaternion> wheelRest=new List<Quaternion>();
        public float PushAmount { get; private set; }
        public MetroSkateMotion.Pose Motion { get; private set; }
        public float LastMagnetFlight { get; private set; }=-10;
        public MetroPowerVisuals PowerVisuals { get; private set; }
        public MetroSkateEffects SkateEffects { get; private set; }
        public MetroRouteViewPool RoutePool { get; private set; }
        public MetroTransferCueView TransferCues { get; private set; }
        MetroLivingStation livingStation;
        MetroPursuitView pursuitView;
        MetroOutdoorStation outdoorStation;
        MetroCitySetpieceView citySetpieceView;
        Leg pushLeg;
        public Transform PushingFoot=>pushLeg?.foot;
        class Leg{public Transform thigh,shin,foot;public float upper,lower,launchTime;public Vector3 target,boardTarget,pole,solvedTarget,lastRootTarget,launchTarget;public Quaternion footRotation,boardFootRotation,lastFootRotation,launchFootRotation;public bool wasGrounded=true;}
        void Awake()
        {
            livingStation=GetComponent<MetroLivingStation>();
            pursuitView=GetComponent<MetroPursuitView>();
            outdoorStation=GetComponent<MetroOutdoorStation>();
            citySetpieceView=GetComponent<MetroCitySetpieceView>();
            contactProperties=new MaterialPropertyBlock();
            bodyRest=body.localPosition;boardRest=board.localPosition;
            InitializeStreetMotion();
            InitializeWallStyle();
            foreach(var t in body.GetComponentsInChildren<Transform>()){if(!bones.ContainsKey(t.name)){bones.Add(t.name,t);rest.Add(t.name,t.localRotation);}}
            foreach(string side in new[]{"L","R"})if(bones.TryGetValue("Thigh"+side,out var thigh)&&bones.TryGetValue("Shin"+side,out var shin)&&bones.TryGetValue("Foot"+side,out var foot)){
                Vector3 hip=thigh.position,knee=shin.position,ankle=foot.position;
                legs.Add(new Leg{thigh=thigh,shin=shin,foot=foot,upper=Vector3.Distance(hip,knee),lower=Vector3.Distance(knee,ankle),target=rider.InverseTransformPoint(ankle),boardTarget=board.InverseTransformPoint(ankle),pole=rider.InverseTransformDirection((knee-(hip+ankle)*.5f).normalized),footRotation=Quaternion.Inverse(rider.rotation)*foot.rotation,boardFootRotation=Quaternion.Inverse(board.rotation)*foot.rotation});
            }
            foreach(var t in board.GetComponentsInChildren<Transform>())if(t.name.StartsWith("Wheel")){wheels.Add(t);wheelRest.Add(t.localRotation);}
            foreach(var leg in legs){leg.lastRootTarget=leg.target;leg.lastFootRotation=leg.footRotation;if(pushLeg==null||leg.target.z<pushLeg.target.z)pushLeg=leg;}
            if(contactShadow)contactRenderer=contactShadow.GetComponent<Renderer>();
            previouslyCollected=new bool[courseObjects.Length];collectedAt=new float[courseObjects.Length];collectedFrom=new Vector3[courseObjects.Length];
            var roofs = new List<(Renderer renderer, int itemIndex)>();
            var markers = new List<Transform>();
            for (int i = 0; i < courseObjects.Length; i++)
            {
                var courseObject = courseObjects[i];
                var marker = courseObject.Find("Low opening entrance marker");
                if (marker) markers.Add(marker);
                var actionCue = courseObject.Find("Route action cue");
                if (actionCue) markers.Add(actionCue);
                foreach (var renderer in courseObject.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name.StartsWith("Tunnel roof panel")) roofs.Add((renderer, i));
            }
            tunnelRoofs = roofs.ToArray();
            openingMarkers = markers.ToArray();
            RoutePool = new MetroRouteViewPool(this);
            PowerVisuals = GetComponent<MetroPowerVisuals>();
            if (!PowerVisuals) PowerVisuals = gameObject.AddComponent<MetroPowerVisuals>();
            SkateEffects=GetComponent<MetroSkateEffects>();
            if(!SkateEffects)SkateEffects=gameObject.AddComponent<MetroSkateEffects>();
            TransferCues=GetComponent<MetroTransferCueView>();
            if(!TransferCues)TransferCues=gameObject.AddComponent<MetroTransferCueView>();
        }
        public void ResetRun(){runId=null;ResetWallStyle();if(RoutePool!=null)RoutePool.Hide();if(PowerVisuals)PowerVisuals.Clear();if(SkateEffects)SkateEffects.Clear();if(TransferCues)TransferCues.Hide();}
        public void Sync(MetroRun s)
        {
            float x=s.X*laneWidth,y=s.Y*heightScale;
            float cameraY=y;
            if(ReducedCameraMotion){s.SurfaceAt(s.X,s.Distance,out float surface,out _,out _);cameraY=surface*heightScale;}
            snapPose=runId!=s.Id;
            if(runId!=s.Id){runId=s.Id;previousTime=s.Time;followX=x;followY=Mathf.Min(cameraY,2.4f);Array.Clear(previouslyCollected,0,previouslyCollected.Length);for(int i=0;i<collectedAt.Length;i++)collectedAt[i]=-10;}
            float dt=Mathf.Max(0,s.Time-previousTime);previousTime=s.Time;followX=Mathf.Lerp(followX,x,1-Mathf.Exp(-lateralResponse*dt));followY=Mathf.Lerp(followY,Mathf.Min(cameraY,2.4f),1-Mathf.Exp(-verticalResponse*dt));
            poseDelta=dt;
            followCamera.transform.position=new Vector3(followX-.12f,cameraHeight+followY,-Mathf.Max(cameraDistance,3.2f/followCamera.aspect));
            followCamera.transform.LookAt(new Vector3(followX,cameraAimHeight+followY,cameraLookAhead));
            float steering=MetroSkateMotion.Steering(s);rider.position=new Vector3(x,y,0);rider.rotation=Quaternion.Euler(-Mathf.Atan(s.Slope*heightScale/distanceScale)*Mathf.Rad2Deg,steering*7,-steering*8);
            ApplyStreetRootPose(s,dt,snapPose);
            ApplyCityTrickRootPose(s);
            shield.gameObject.SetActive(s.Shield||s.Time-s.LastImpactTime<.24f);
            // The board's gold field now communicates x2 without the old floating text halo.
            if(multiplierHalo)multiplierHalo.gameObject.SetActive(false);
            if(s.IsStreamed) RoutePool.Sync(s);
            else { RoutePool.Hide();
            for(int i=0;i<courseObjects.Length;i++){var o=s.Items[i];var g=courseObjects[i];
                if(o.collected&&!previouslyCollected[i]){previouslyCollected[i]=true;collectedAt[i]=s.Time;collectedFrom[i]=g.position;if(o.kind==ItemKind.Coin&&s.Effects[0]>0)LastMagnetFlight=s.Time;}
                bool flight=o.kind==ItemKind.Coin&&o.collected&&s.Time-collectedAt[i]<.25f;
                bool permanent = o.kind == ItemKind.Tunnel || o.kind == ItemKind.Overhead || o.kind == ItemKind.LuggageCart;
                g.gameObject.SetActive((!o.collected||flight||permanent)&&o.z+o.length-s.Distance> -5&&o.z-s.Distance<125);
                g.position=new Vector3(o.lane*laneWidth,ItemHeight(o,heightScale),(o.z-s.Distance)*distanceScale);
                g.localScale=Vector3.one;if(flight){float p=Mathf.Clamp01((s.Time-collectedAt[i])/.25f);g.position=Vector3.Lerp(collectedFrom[i],rider.position+Vector3.up*.85f,p*p)+Vector3.up*(Mathf.Sin(p*Mathf.PI)*.25f);g.localScale=Vector3.one*Mathf.Lerp(1,.12f,p);}
                if(o.kind==ItemKind.Coin)g.localRotation=Quaternion.Euler(0,s.Distance*4,0);if(o.kind==ItemKind.Power){g.localRotation=Quaternion.Euler(0,Mathf.Sin(s.Time*2)*17,0);g.position+=Vector3.up*(Mathf.Sin(s.Time*3)*.08f);}}
            }
            if(stationFlow)stationFlow.Sync(s,distanceScale);
            if(livingStation)livingStation.Sync(s);
            if(pursuitView)pursuitView.Sync(s,this);
            if(outdoorStation)outdoorStation.Sync(s,distanceScale,ReducedCameraMotion);
            if(citySetpieceView)citySetpieceView.Sync(s,this);
            if(TransferCues)TransferCues.Sync(s,this);
            if(!s.IsStreamed)UpdateTunnelVisibility(s);
            if(contactShadow){s.SurfaceAt(s.X,s.Distance,out float surface,out _,out _);float height=Mathf.Max(0,s.Y-surface);contactShadow.position=new Vector3(x,surface*heightScale+.009f,0);contactShadow.localScale=new Vector3(.78f,1.28f,1)*(1+height*.20f);contactProperties.SetColor("_Color",new Color(0,0,0,Mathf.Exp(-height*1.5f)*.55f));contactRenderer.SetPropertyBlock(contactProperties);}
            Animate(s);
            PowerVisuals.Sync(s,rider,board);
            SkateEffects.Sync(s,this);
        }
        public static float ItemHeight(RouteItem item, float scale)
        {
            if (item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) return 0;
            float height = item.y * scale;
            if (item.kind == ItemKind.Coin || item.kind == ItemKind.Power) height += .88f;
            return height;
        }
        void UpdateTunnelVisibility(MetroRun run)
        {
            foreach (var marker in openingMarkers)
                marker.gameObject.SetActive(marker.position.z >= -.55f);
            foreach (var (roof, itemIndex) in tunnelRoofs)
            {
                if (!roof.gameObject.activeInHierarchy) continue;
                var tunnel = run.Items[itemIndex];
                bool playerUnderRoof = Mathf.Abs(run.X - tunnel.lane) <= .52f &&
                                       run.Distance >= tunnel.z - .22f &&
                                       run.Distance <= tunnel.z + tunnel.length + 1.8f &&
                                       run.Y < tunnel.y;
                var panel = roof.transform;
                Bounds bounds = roof.localBounds;
                Vector3 feet = panel.InverseTransformPoint(rider.position);
                bool directlyAbove = Mathf.Abs(feet.x - bounds.center.x) <= bounds.extents.x &&
                                     Mathf.Abs(feet.z - bounds.center.z) <= bounds.extents.z + .07f &&
                                     feet.y < bounds.min.y;
                Vector3 start = panel.InverseTransformPoint(followCamera.transform.position);
                Vector3 target = panel.InverseTransformPoint(rider.position + Vector3.up * 1.02f);
                Vector3 line = target - start;
                var ray = new Ray(start, line.normalized);
                bool occludes = bounds.IntersectRay(ray, out float distance) && distance < line.magnitude;
                Vector3 trackLook = panel.InverseTransformPoint(rider.position + Vector3.up * .72f + Vector3.forward * 4.4f);
                Vector3 routeLine = trackLook - start;
                bool hidesRoute = roof.bounds.center.z < 1 &&
                                  bounds.IntersectRay(new Ray(start, routeLine.normalized), out float routeDistance) &&
                                  routeDistance < routeLine.magnitude;
                roof.enabled = !playerUnderRoof && !directlyAbove && !occludes && !hidesRoute;
            }
        }
        void Animate(MetroRun s)
        {
            foreach(var b in bones)b.Value.localRotation=rest[b.Key];
            Motion=MetroSkateMotion.Sample(s);var pose=Motion;float tuck=pose.Tuck,pop=pose.Pop,landing=pose.Landing,turn=pose.Turn;int trick=Mathf.Max(0,s.Jumps-1)%3;
            PushAmount=pose.Push;
            float bob=s.Grounded?Mathf.Sin(s.Time*7)*.008f:0,carve=MetroSkateMotion.Steering(s),balance=Mathf.Sin(s.Time*2.1f);
            if(snapPose){bodyWasGrounded=s.Grounded;bodyLaunchTime=s.Time-.1f;}if(!s.Grounded&&bodyWasGrounded){bodyLaunchTime=s.Time;bodyLaunchY=body.localPosition.y;}
            Vector3 desired=bodyRest+new Vector3(balance*.008f,pose.BodyLift+bob*(1-pose.Crouch),-.08f*pose.Crouch)+ManualWeightOffset;if(!s.Grounded&&s.Time-bodyLaunchTime<.1f)desired.y=Mathf.Lerp(bodyLaunchY,desired.y,Mathf.SmoothStep(0,1,Mathf.Clamp01((s.Time-bodyLaunchTime)/.1f)));body.localPosition=snapPose?desired:Vector3.Lerp(body.localPosition,desired,1-Mathf.Exp(-32*poseDelta));bodyWasGrounded=s.Grounded;
            if(s.Grounded&&PushAmount>0){var b=body.localPosition;b.y=Mathf.Min(b.y,desired.y+.006f);body.localPosition=b;}
            board.localPosition=boardRest+Vector3.up*pose.BoardLift;
            board.localRotation=s.WallRiding||s.TransferAirborne?Quaternion.identity:s.TrickActive?Quaternion.Euler(-pop*13,trick==1?turn*360:0,trick==0?turn*360:trick==2?-turn*360:0):Quaternion.Euler(Mathf.Sin(s.Time*5)*.7f,carve*3,-carve*5+balance*1.2f);
            ApplyCityTrickBoardPose(s);
            ApplyStreetBoardPose(s);
            ApplyWallStyleBoardPose(s);
            ApplyTransferBoardPose(s);
            float swing = Mathf.Sin(turn * Mathf.PI) * (trick == 2 ? -1 : 1);
            if (bones.TryGetValue("Spine", out var spine))
            {
                spine.localRotation *= Quaternion.Euler(pop*4.6f+landing*5.7f-tuck*4.6f+PushAmount*5+balance*.9f,carve*9-swing*14,-carve*4);
                float stance = 1 - pose.Crouch;
                spine.rotation = Quaternion.AngleAxis(stanceYaw * stance, rider.up) *
                                 Quaternion.AngleAxis(pose.Crouch * 43 + stancePitch * stance, rider.right) * spine.rotation;
            }
            ApplyStreetSpinePose(spine);
            if (bones.TryGetValue("Head", out var head))
            {
                head.localRotation *= Quaternion.Euler(0,-carve*6+swing*7,balance*1.8f);
                head.rotation = Quaternion.AngleAxis(-stanceYaw * .65f * (1-pose.Crouch), rider.up) *
                                Quaternion.AngleAxis(-pose.Crouch * 23 - stancePitch * .45f * (1-pose.Crouch), rider.right) * head.rotation;
            }
            foreach(var pair in bones){if(pair.Key.StartsWith("UpperArm")){float side=pair.Key.EndsWith("L")?-1:1;pair.Value.localRotation*=Quaternion.Euler(PushAmount*side*10+balance*2+pose.Crouch*23+swing*side*16+(s.Grinding?balance*6:0),0,side*(tuck*10+PushAmount*5-pose.Crouch*16+(s.Grinding?14:0))+carve*5);}
                if(pair.Key.StartsWith("Forearm"))pair.Value.localRotation*=Quaternion.Euler(PushAmount*12+Mathf.Sin(s.Time*2.1f)*2+pose.Crouch*21+tuck*11,0,0);}
            ApplyCitySecondaryPose(s,carve);
            ApplyWallStyleUpperPose(s);
            ApplyTransferUpperPose(s);
            lastFootLift=pose.FootLift;foreach(var leg in legs)Solve(leg,lastFootLift,s.Grounded||s.WallRiding||s.TransferAirborne,leg==pushLeg?pose.PushOffset:Vector3.zero,pose.Catch,s.TransferAirborne?0:leg==pushLeg?pose.Flick:0,s.Time);
            for(int i=0;i<wheels.Count;i++)wheels[i].localRotation=wheelRest[i]*Quaternion.AngleAxis(-s.Distance*distanceScale/.065f*Mathf.Rad2Deg,Vector3.forward);
        }
        void Solve(Leg l,float lift,bool grounded,Vector3 push,float catchAmount,float flick,float simulationTime)
        {
            Vector3 hip=l.thigh.position,target=grounded?board.TransformPoint(l.boardTarget):rider.TransformPoint(l.target+Vector3.up*lift);
            if(grounded)target+=rider.TransformVector(new Vector3(Mathf.Sign(l.target.x)*push.x,push.y,push.z));
            else {target+=rider.TransformVector(new Vector3(Mathf.Sign(l.target.x)*flick*.025f,0,0));target=Vector3.Lerp(target,board.TransformPoint(l.boardTarget),catchAmount);}
            if(snapPose){l.wasGrounded=grounded;l.lastRootTarget=l.target;l.lastFootRotation=l.footRotation;l.launchTime=simulationTime-.1f;}
            if(!grounded&&l.wasGrounded){l.launchTarget=l.lastRootTarget;l.launchFootRotation=l.lastFootRotation;l.launchTime=simulationTime;}
            float elapsed=simulationTime-l.launchTime;
            float launch=grounded?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.10f));if(!grounded&&elapsed<.10f)target=Vector3.Lerp(rider.TransformPoint(l.launchTarget),target,launch);
            Vector3 dir=target-hip;
            float d=Mathf.Clamp(dir.magnitude,Mathf.Abs(l.upper-l.lower)+.001f,l.upper+l.lower-.001f);dir.Normalize();
            Vector3 pole=rider.TransformDirection(l.pole);pole=(pole-dir*Vector3.Dot(pole,dir)).normalized;
            float along=(l.upper*l.upper+d*d-l.lower*l.lower)/(2*d),h=Mathf.Sqrt(Mathf.Max(0,l.upper*l.upper-along*along));Vector3 knee=hip+dir*along+pole*h;
            l.thigh.rotation=Quaternion.FromToRotation(l.shin.position-hip,knee-hip)*l.thigh.rotation;
            l.shin.rotation=Quaternion.FromToRotation(l.foot.position-l.shin.position,target-l.shin.position)*l.shin.rotation;
            Quaternion foot=(grounded?board.rotation*l.boardFootRotation:Quaternion.Slerp(rider.rotation*l.footRotation,board.rotation*l.boardFootRotation,catchAmount))*Quaternion.Euler(grounded?Mathf.Max(0,-push.y)*120:0,0,flick*8);
            l.foot.rotation=!grounded&&elapsed<.10f?Quaternion.Slerp(rider.rotation*l.launchFootRotation,foot,launch):foot;l.solvedTarget=target;l.lastRootTarget=rider.InverseTransformPoint(target);l.lastFootRotation=Quaternion.Inverse(rider.rotation)*l.foot.rotation;l.wasGrounded=grounded;
        }
        public float MaxFootError()
        {
            float max=0;foreach(var l in legs){max=Mathf.Max(max,Vector3.Distance(l.foot.position,l.solvedTarget));}return max;
        }
    }
}
