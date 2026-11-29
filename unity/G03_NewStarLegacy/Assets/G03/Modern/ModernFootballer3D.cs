using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace G03.Modern
{
    // Textured skinned human; deterministic match rules own all positions/outcomes.
    public sealed class ModernFootballer3D : MonoBehaviour
    {
        public Transform Root { get { return transform; } }
        public Transform Body { get; private set; }
        public Transform Head { get; private set; }
        public Transform LeftThigh { get; private set; }
        public Transform RightThigh { get; private set; }
        public Transform LeftShin { get; private set; }
        public Transform RightShin { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public Vector3 HeldBallAnchor { get { return (Palm(LeftHand)+Palm(RightHand))*.5f; } }
        public Vector3 KickContactPoint { get { return KickToe?KickToe.position+Root.forward*.035f+Root.up*.015f:Root.position; } }
        public Bounds PresentationBounds
        {
            get
            {
                var bounds=new Bounds(Root.position,Vector3.zero);
                for(int i=0;i<bones.Length;i++)if(bones[i])bounds.Encapsulate(bones[i].position);
                if(Head)bounds.Encapsulate(Head.position+Root.up*.17f);
                // Bounds.Expand adds to the full size: .20 leaves .10m of skin,
                // fingers/boots and hair clearance on either side of the skeleton.
                bounds.Expand(.20f);return bounds;
            }
        }
        public float PoseWorldMinY { get; private set; }
        public bool UsesSkinnedHuman { get { return model&&skinRenderers.Length>0; } }
        public int SourceBoneCount { get { return bones.Length; } }
        public Transform ClipBindingRoot { get { return sampleRoot?sampleRoot.transform:null; } }
        private static GameObject rigPrefab;
        private static AnimationClip idleClip,walkClip,runClip;
        private GameObject model;
        private GameObject sampleRoot;
        private Transform hips,leftArm,rightArm,leftForearm,rightForearm,leftFoot,rightFoot,rightToe,leftToe;
        private bool kickingLeft;
        private Vector3 leftRestLocal,rightRestLocal;
        private Quaternion leftRestRotation,rightRestRotation;
        private Transform KickToe=>kickingLeft?leftToe:rightToe;
        private Transform KickFoot=>kickingLeft?leftFoot:rightFoot;
        private Transform SupportFoot=>kickingLeft?rightFoot:leftFoot;
        private Transform KickThigh=>kickingLeft?LeftThigh:RightThigh;
        private Transform KickShin=>kickingLeft?LeftShin:RightShin;
        private Transform SupportThigh=>kickingLeft?RightThigh:LeftThigh;
        private Transform SupportShin=>kickingLeft?RightShin:LeftShin;
        private Transform[] bones=new Transform[0];
        private Quaternion[] idleRotations=new Quaternion[0];
        private Vector3[] idlePositions=new Vector3[0];
        private Quaternion[] frameIdleRotations=new Quaternion[0],frameWalkRotations=new Quaternion[0];
        private Vector3[] frameIdlePositions=new Vector3[0],frameWalkPositions=new Vector3[0];
        private Quaternion standingFootRotation;
        private Vector3 standingSupportFootLocal;
        private Quaternion standingSupportFootRotation;
        private bool motionReady;
        private float previousPoseTime,previousTargetSpeed,locomotionSpeed,gaitPhase,actionBlend,holdBlend;
        private bool supportFootPlanted;
        private Vector3 supportFootWorld;
        private Quaternion supportFootRotation;
        private Vector3 supportFootStartWorld;
        private Quaternion supportFootStartRotation;
        private bool kickStanceTargetReady;
        private Vector3 kickStanceBall;
        private float kickStanceRadius=.115f;
        private SkinnedMeshRenderer[] skinRenderers=new SkinnedMeshRenderer[0];
        private Vector3 hipsOrigin;
        private Vector3 modelPosition,modelScale;
        private Quaternion modelRotation;
        private Vector3 samplePosition,sampleScale;
        private Quaternion sampleRotation;
        private bool keeper;
        private ModernJerseyPrint jerseyPrint;
        public int ShirtNumber {get;private set;}
        public int ClubId {get;private set;}
        public static Color SkinColor => new Color(.69f,.52f,.40f);
        public static Color ShirtColor(int outfit){uint hex=outfit==1?0x244A3Du:outfit==2?0xA6CDD0u:outfit==3?0xDDD3B7u:outfit==4?0x4F948Eu:0xEDF0E4u;return Hex(hex);}
        public static Color ShortsColor(int outfit){return Hex(outfit==1?0xE4E7D7u:0x153B2Fu);}
        private static Color Hex(uint hex){return new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f);}
        private int celebrationStyle;
        public bool UsesSurfaceJerseyPrint => jerseyPrint!=null&&jerseyPrint.IsSurfaceBound;
        public SkinnedMeshRenderer JerseySurfaceRenderer => jerseyPrint==null?null:jerseyPrint.Surface;
        public Mesh JerseyOriginalMesh => jerseyPrint==null?null:jerseyPrint.OriginalMesh;
        public void SetShirtNumber(int number){ShirtNumber=Mathf.Clamp(number,1,99);if(jerseyPrint!=null)jerseyPrint.SetNumber(ShirtNumber);}
        public void SetClubIdentity(int clubId){ClubId=Mathf.Clamp(clubId,0,1);if(jerseyPrint!=null)jerseyPrint.SetClub(ClubId);}
        public void SetCelebrationStyle(int style){celebrationStyle=Mathf.Abs(style)%3;}
        private bool holdingBall;
        private Mesh[] floorMeshes;
        private List<Vector3>[] floorVertices;
        private readonly List<Material> ownedMaterials=new List<Material>(),shirtMaterials=new List<Material>(),shortsMaterials=new List<Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLibrary(){rigPrefab=null;idleClip=walkClip=runClip=null;}
        public static ModernFootballer3D Create(Transform parent,string name,int layer,Color shirt,Color shorts,Color skin,bool keeper=false,int number=10)
        {
            EnsureLibrary();var root=new GameObject(name);root.layer=layer;root.transform.SetParent(parent,false);
            string displayName=name.StartsWith("Deniz",StringComparison.OrdinalIgnoreCase)?"DENİZ":name.StartsWith("Efe",StringComparison.OrdinalIgnoreCase)?"EFE":"";
            var actor=root.AddComponent<ModernFootballer3D>();actor.Build(layer,shirt,shorts,keeper,number,displayName);return actor;
        }
        private static void EnsureLibrary()
        {
            if(rigPrefab)return;
            rigPrefab=Resources.Load<GameObject>("G03ProModel/FootballerRig");
            if(!rigPrefab)throw new InvalidOperationException("G03 real footballer missing. Export Footballer.fbx and run G03.Editor.G03FootballerImporter.Prepare; placeholder characters are not permitted.");
            foreach(var clip in Resources.LoadAll<AnimationClip>("G03ProModel/Footballer"))
            {
                if(clip.name.StartsWith("__preview__",StringComparison.Ordinal))continue;
                string n=clip.name.ToLowerInvariant();if(n.Contains("idle"))idleClip=clip;else if(n.Contains("walk"))walkClip=clip;else if(n.Contains("run"))runClip=clip;
            }
            if(!walkClip||!runClip)throw new InvalidOperationException("G03 footballer requires real walk and run takes.");
        }
        private void Build(int layer,Color shirt,Color shorts,bool isKeeper,int number,string displayName)
        {
            keeper=isKeeper;Body=new GameObject("Football body pose").transform;Body.SetParent(transform,false);Body.gameObject.layer=layer;
            model=Instantiate(rigPrefab,Body,false);model.name="Textured human footballer";
            modelPosition=model.transform.localPosition;modelRotation=model.transform.localRotation;modelScale=model.transform.localScale;
            // Importer wraps the original FBX root once; FBX clip paths are relative to that child.
            if(model.transform.childCount!=1)throw new InvalidOperationException("FootballerRig must contain exactly one original FBX binding root.");
            sampleRoot=model.transform.GetChild(0).gameObject;
            samplePosition=sampleRoot.transform.localPosition;sampleRotation=sampleRoot.transform.localRotation;sampleScale=sampleRoot.transform.localScale;
            foreach(var part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=layer;
            foreach(var animator in model.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var animation in model.GetComponentsInChildren<Animation>(true))animation.enabled=false;
            Head=Bone("Head");hips=Bone("Hips");LeftThigh=Bone("LeftUpLeg");RightThigh=Bone("RightUpLeg");LeftShin=Bone("LeftLeg");RightShin=Bone("RightLeg");
            leftArm=Bone("LeftArm");rightArm=Bone("RightArm");leftForearm=Bone("LeftForeArm");rightForearm=Bone("RightForeArm");
            LeftHand=Bone("LeftHand");RightHand=Bone("RightHand");
            leftFoot=Bone("LeftFoot");rightFoot=Bone("RightFoot");rightToe=Bone("RightToeBase");leftToe=Bone("LeftToeBase");
            skinRenderers=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(skinRenderers.Length==0)throw new InvalidOperationException("G03 footballer prefab has no skinned mesh.");
            if(keeper)
            {
                floorMeshes=new Mesh[skinRenderers.Length];floorVertices=new List<Vector3>[skinRenderers.Length];
                for(int i=0;i<skinRenderers.Length;i++){floorMeshes[i]=new Mesh{name="G03 keeper floor pose"};floorVertices[i]=new List<Vector3>(skinRenderers[i].sharedMesh.vertexCount);}
            }
            var unique=new List<Transform>();
            foreach(var renderer in skinRenderers)
            {
                renderer.updateWhenOffscreen=true;renderer.forceMatrixRecalculationPerRender=true;renderer.quality=SkinQuality.Bone4;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
                foreach(var bone in renderer.bones)if(bone&&!unique.Contains(bone))unique.Add(bone);
                var source=renderer.sharedMaterials;var instances=new Material[source.Length];
                for(int i=0;i<source.Length;i++)
                {
                    var material=new Material(source[i]){name=source[i].name+" instance"};instances[i]=material;ownedMaterials.Add(material);
                    string n=material.name.ToLowerInvariant();if(n.Contains("jersey")||n.Contains("shirt")||n.Contains("collar"))shirtMaterials.Add(material);if(n.Contains("short"))shortsMaterials.Add(material);
                }
                renderer.sharedMaterials=instances;
            }
            bones=unique.ToArray();idleRotations=new Quaternion[bones.Length];idlePositions=new Vector3[bones.Length];
            frameIdleRotations=new Quaternion[bones.Length];frameWalkRotations=new Quaternion[bones.Length];
            frameIdlePositions=new Vector3[bones.Length];frameWalkPositions=new Vector3[bones.Length];
            if(idleClip)Sample(idleClip,0);else NeutralStandingPose();
            hipsOrigin=hips.localPosition;
            standingFootRotation=Quaternion.Inverse(Root.rotation)*rightFoot.rotation;
            standingSupportFootLocal=Root.InverseTransformPoint(leftFoot.position);
            standingSupportFootRotation=Quaternion.Inverse(Root.rotation)*leftFoot.rotation;
            leftRestLocal=standingSupportFootLocal;rightRestLocal=Root.InverseTransformPoint(rightFoot.position);leftRestRotation=standingSupportFootRotation;rightRestRotation=standingFootRotation;
            for(int i=0;i<bones.Length;i++){idleRotations[i]=bones[i].localRotation;idlePositions[i]=bones[i].localPosition;}
            jerseyPrint=new ModernJerseyPrint(Root,skinRenderers,displayName,number);
            SetShirtNumber(number);SetClubIdentity(0);SetKit(shirt,shorts);Pose(0,Vector2.zero,0,0,0,1,0,false);
        }
        private Transform Bone(string name)
        {
            foreach(var bone in model.GetComponentsInChildren<Transform>(true)){string n=bone.name;int split=n.LastIndexOf(':');if(split>=0)n=n.Substring(split+1);if(n==name)return bone;}
            throw new InvalidOperationException("Missing football skeleton bone: "+name);
        }
        public void SetKit(Color shirt,Color shorts){foreach(var m in shirtMaterials)m.color=shirt;foreach(var m in shortsMaterials)m.color=shorts;if(jerseyPrint!=null)jerseyPrint.SetKit(shirt);}
        public void ResetMotionPresentation()
        {
            motionReady=false;previousPoseTime=previousTargetSpeed=locomotionSpeed=gaitPhase=actionBlend=holdBlend=0;
            supportFootPlanted=false;kickStanceTargetReady=false;
        }
        public void SetKickStanceTarget(Vector3 ballCenter,float radius=.115f)
        {
            if(keeper||!Finite(ballCenter)||float.IsNaN(radius)||float.IsInfinity(radius))return;
            kickStanceBall=ballCenter;kickStanceRadius=Mathf.Max(.01f,radius);kickStanceTargetReady=true;
        }
        public void SetKickingFoot(bool left)
        {
            if(kickingLeft==left)return;kickingLeft=left;supportFootPlanted=false;
            standingFootRotation=left?leftRestRotation:rightRestRotation;
            standingSupportFootLocal=left?rightRestLocal:leftRestLocal;
            standingSupportFootRotation=left?rightRestRotation:leftRestRotation;
        }
        public void Pose(float time,Vector2 velocity,float kick,float control,float dive,float diveDirection,float keeperReach,bool celebrate=false,bool holdingBall=false)
        {
            if(!model)return;if(jerseyPrint!=null)jerseyPrint.TouchFrame();this.holdingBall=keeper&&holdingBall;
            float targetSpeed=Mathf.Clamp01(velocity.magnitude/.55f);
            bool actionPose=(kick>0&&kick<.999f)||control>.7f||celebrate||(keeper&&(dive>.05f||holdingBall));
            float dt=motionReady?time-previousPoseTime:0;
            if(!motionReady||dt<0||dt>1.25f)
            {
                supportFootPlanted=false;
                locomotionSpeed=targetSpeed;actionBlend=actionPose?1:0;holdBlend=this.holdingBall?1:0;
                gaitPhase=Mathf.Repeat(time*1.6f,1);dt=0;motionReady=true;
            }
            else if(dt>0)
            {
                // Integrate a changing speed request on small clock steps, sampling
                // the clips only once below. A 30 Hz ramp must not gain a different
                // stride phase from the same ramp observed at 120 Hz.
                int steps=Mathf.Max(1,Mathf.CeilToInt(dt*120f));float step=dt/steps;
                for(int i=0;i<steps;i++)
                {
                    float request=Mathf.Lerp(previousTargetSpeed,targetSpeed,(i+.5f)/steps);
                    float previousSpeed=locomotionSpeed;
                    locomotionSpeed=Mathf.Lerp(locomotionSpeed,request,1-Mathf.Exp(-step/(request>locomotionSpeed?.085f:.14f)));
                    float averageSpeed=(previousSpeed+locomotionSpeed)*.5f;
                    gaitPhase=Mathf.Repeat(gaitPhase+step*averageSpeed*.55f*Mathf.Lerp(4.2f,3.1f,averageSpeed),1);
                }
                actionBlend=Mathf.Lerp(actionBlend,actionPose?1:0,1-Mathf.Exp(-dt/.055f));
                holdBlend=Mathf.Lerp(holdBlend,this.holdingBall?1:0,1-Mathf.Exp(-dt/.09f));
            }
            previousPoseTime=time;previousTargetSpeed=targetSpeed;float speed=locomotionSpeed;
            SampleLocomotion(time,speed,actionBlend);
            hips.localPosition=new Vector3(hipsOrigin.x,hips.localPosition.y,hipsOrigin.z);
            Body.localPosition=new Vector3(0,Mathf.Sin(time*2.1f)*.004f*(1-speed),0);Body.localRotation=Quaternion.Euler(speed*4,0,0);
            Turn(Head,Mathf.Sin(time*.65f)*1.5f*(1-speed),model.transform.up);
            if(control>0)
            {Turn(RightThigh,-24*control,model.transform.right);Turn(RightShin,31*control,model.transform.right);Turn(leftArm,-14*control,model.transform.forward);Turn(rightArm,21*control,model.transform.forward);}
            if(kick>0)
            {
                float intensity=Mathf.SmoothStep(0,1,Mathf.Clamp01(kick/.13f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.86f,1,kick)));
                float swing=kick<.48f?Mathf.Lerp(28,-66,Mathf.SmoothStep(0,1,kick/.48f)):Mathf.Lerp(-66,-8,Mathf.SmoothStep(0,1,(kick-.48f)/.52f));
                Turn(KickThigh,swing*intensity,model.transform.right);Turn(KickShin,(kick<.42f?41:8)*intensity,model.transform.right);
                Turn(SupportThigh,5*intensity,model.transform.right);Turn(SupportShin,6*intensity,model.transform.right);
                Turn(leftArm,-26*intensity,model.transform.forward);Turn(rightArm,18*intensity,model.transform.forward);Body.localRotation=Quaternion.Slerp(Body.localRotation,Quaternion.Euler(6,Mathf.Lerp(-10,11,kick),-3),intensity);
            }
            ApplyKickWeightShift(kick);
            if(keeper)
            {
                float side=diveDirection>=0?1:-1;
                // The imported model's origin is at its feet. Roll around the hips,
                // rather than rotating the whole human through the pitch plane.
                var rotation=Quaternion.Euler(4,0,-side*dive*76);var pivot=new Vector3(0,.96f,0);
                Body.localPosition+=pivot-rotation*pivot+new Vector3(side*dive*.30f,-dive*.60f+keeperReach*.08f,0);
                Body.localRotation=rotation;
                Turn(LeftShin,11+dive*15,model.transform.right);Turn(RightShin,12+dive*22,model.transform.right);
                PoseKeeperHands(dive,keeperReach,holdingBall);
            }
            if(celebrate)
            {
                float pulse=Mathf.Sin(time*5)*8;
                Turn(leftArm,celebrationStyle==1?-64:celebrationStyle==2?-94:-121,model.transform.forward);
                Turn(rightArm,(celebrationStyle==1?112:celebrationStyle==2?88:121)+pulse,model.transform.forward);
                Turn(rightForearm,celebrationStyle==1?-65:celebrationStyle==2?-18:-30,model.transform.right);
                Turn(Head,celebrationStyle==1?-15:-9,model.transform.right);
            }
        }
        public void PoseDribble(float progress,int side)
        {
            if(keeper||!Body)return;
            float load=Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI),feint=Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI*2);
            Body.localRotation*=Quaternion.Euler(4*load,-side*12*feint,-side*10*load);
            Turn(Head,side*6*feint,Root.up);
            Turn(leftArm,-side*14*load,model.transform.forward);
            Turn(rightArm,-side*14*load,model.transform.forward);
        }
        private void ApplyKickWeightShift(float kick)
        {
            if(keeper||!SupportFoot||kick<=0||kick>=.999f){supportFootPlanted=false;return;}
            float side=Vector3.Dot(SupportThigh.position-KickThigh.position,Root.right)>=0?1:-1;
            if(!supportFootPlanted)
            {
                supportFootStartWorld=SupportFoot.position;supportFootStartRotation=SupportFoot.rotation;
                if(kickStanceTargetReady)
                {
                    // Control can still translate/yaw the player during windup.
                    // Plant beside the fixed launch ball in pitch space, not at
                    // an old actor-root position that can cross the moving hips.
                    Vector3 forward=Root.parent?Root.parent.forward:Root.forward;
                    forward=Vector3.ProjectOnPlane(forward,Root.up).normalized;
                    Vector3 right=Vector3.Cross(Root.up,forward).normalized;
                    supportFootWorld=kickStanceBall-forward*.34f+right*(side*.23f)+Root.up*(standingSupportFootLocal.y-kickStanceRadius);
                    supportFootRotation=Quaternion.LookRotation(forward,Root.up)*standingSupportFootRotation;
                }
                else
                {
                    supportFootWorld=Root.TransformPoint(standingSupportFootLocal);
                    supportFootRotation=Root.rotation*standingSupportFootRotation;
                }
                supportFootPlanted=true;
            }
            // The source human has ~0.69m hip-to-ankle reach. A planted kicking
            // stance moves the pelvis over the support foot rather than trying
            // to stretch a straight leg to the launch point. The model/ball roots
            // stay owned by the simulation. Weight returns over the full follow-through.
            float load=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.48f,kick));
            float recover=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1,kick));
            Body.localPosition+=new Vector3(side*.10f,-.09f,.20f)*(load*recover);
            Vector3 kneeHint=SupportThigh.position+Root.forward*.45f+Root.right*(side*.10f)-Root.up*.15f;
            float plant=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.20f,kick));
            TwoBoneAim(SupportThigh,SupportShin,SupportFoot,Vector3.Lerp(supportFootStartWorld,supportFootWorld,plant),kneeHint);
            SupportFoot.rotation=Quaternion.Slerp(supportFootStartRotation,supportFootRotation,plant);
        }
        private void SampleLocomotion(float time,float speed,float stance)
        {
            if(idleClip)Sample(idleClip,Mathf.Repeat(time,idleClip.length));
            else for(int i=0;i<bones.Length;i++){bones[i].localRotation=idleRotations[i];bones[i].localPosition=idlePositions[i];}
            float movement=Mathf.SmoothStep(0,1,Mathf.Clamp01(speed/.18f))*(1-stance);
            if(movement<.0001f)return;
            for(int i=0;i<bones.Length;i++){frameIdleRotations[i]=bones[i].localRotation;frameIdlePositions[i]=bones[i].localPosition;}
            Sample(walkClip,gaitPhase*walkClip.length);
            for(int i=0;i<bones.Length;i++){frameWalkRotations[i]=bones[i].localRotation;frameWalkPositions[i]=bones[i].localPosition;}
            Sample(runClip,gaitPhase*runClip.length);
            float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.72f,speed));
            for(int i=0;i<bones.Length;i++)
            {
                Quaternion movingRotation=Quaternion.Slerp(frameWalkRotations[i],bones[i].localRotation,run);
                Vector3 movingPosition=Vector3.Lerp(frameWalkPositions[i],bones[i].localPosition,run);
                bones[i].localRotation=Quaternion.Slerp(frameIdleRotations[i],movingRotation,movement);
                bones[i].localPosition=Vector3.Lerp(frameIdlePositions[i],movingPosition,movement);
            }
        }
        public void AlignKickToBall(Vector3 ballCenter,float weight,float radius=.115f)
        {
            if(keeper||!KickFoot||!KickToe||weight<=0||float.IsNaN(weight)||float.IsInfinity(weight)||float.IsNaN(radius)||float.IsInfinity(radius)||!Finite(ballCenter))return;
            weight=Mathf.Clamp01(weight);radius=Mathf.Max(.01f,radius);
            Quaternion originalFootRotation=KickFoot.rotation;
            Quaternion plantedFootRotation=Root.rotation*standingFootRotation;
            KickFoot.rotation=plantedFootRotation;
            Vector3 ankleToContact=KickContactPoint-KickFoot.position;
            Vector3 targetContact=ballCenter-Root.forward*(radius*.9f);
            Vector3 targetAnkle=targetContact-ankleToContact;
            KickFoot.rotation=originalFootRotation;
            Vector3 ankle=Vector3.Lerp(KickFoot.position,targetAnkle,weight);
            float side=Vector3.Dot(KickThigh.position-SupportThigh.position,Root.right)>=0?1:-1;
            Vector3 kneeHint=KickThigh.position+Root.forward*.55f+Root.right*(side*.12f)-Root.up*.15f;
            TwoBoneAim(KickThigh,KickShin,KickFoot,ankle,kneeHint);
            KickFoot.rotation=Quaternion.Slerp(originalFootRotation,plantedFootRotation,weight);
        }
        private static bool Finite(Vector3 p)
        {return !float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z);}
        private static void Turn(Transform bone,float angle,Vector3 axis){bone.rotation=Quaternion.AngleAxis(angle,axis)*bone.rotation;}
        private static Vector3 Palm(Transform hand){return hand?hand.position+hand.up*.065f:Vector3.zero;}
        private void PoseKeeperHands(float dive,float reach,bool caught)
        {
            float height=Mathf.Lerp(Mathf.Lerp(.96f,1.68f,Mathf.Max(reach,dive*.45f)),1.13f,holdBlend);
            float forward=Mathf.Lerp(Mathf.Lerp(.25f,.43f,Mathf.Max(reach,dive)),.34f,holdBlend);
            Vector3 centre=Body.TransformPoint(new Vector3(0,height,forward));
            float separation=caught?.09f:Mathf.Lerp(.20f,.12f,Mathf.Max(reach,dive));
            // Named left/right in imported rigs can have the opposite X sign.
            // Use actual shoulder positions so the arms never cross the chest.
            float leftSide=Vector3.Dot(leftArm.position-rightArm.position,Body.right)>=0?1:-1;
            PoseHand(leftArm,leftForearm,LeftHand,centre+Body.right*(leftSide*separation),Body.TransformPoint(new Vector3(leftSide*.45f,1.18f,.10f)),caught?-Body.right*leftSide:Body.forward);
            PoseHand(rightArm,rightForearm,RightHand,centre-Body.right*(leftSide*separation),Body.TransformPoint(new Vector3(-leftSide*.45f,1.18f,.10f)),caught?Body.right*leftSide:Body.forward);
        }
        private static void PoseHand(Transform upper,Transform lower,Transform hand,Vector3 palmTarget,Vector3 elbowHint,Vector3 fingerDirection)
        {
            fingerDirection.Normalize();
            // Hands are real skinned wrist bones. The small offset is a palm
            // centre in metres, not a made-up body-local ball attachment.
            Vector3 wristTarget=palmTarget-fingerDirection*.065f;
            TwoBoneAim(upper,lower,hand,wristTarget,elbowHint);
            hand.rotation=Quaternion.FromToRotation(hand.up,fingerDirection)*hand.rotation;
        }
        private static void TwoBoneAim(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 hint)
        {
            Vector3 shoulder=upper.position;float upperLength=Vector3.Distance(shoulder,lower.position),lowerLength=Vector3.Distance(lower.position,end.position);
            Vector3 delta=target-shoulder;if(delta.sqrMagnitude<.000001f||upperLength<.001f||lowerLength<.001f)return;
            Vector3 direction=delta.normalized;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
            Vector3 bend=Vector3.ProjectOnPlane(hint-shoulder,direction).normalized;
            if(bend.sqrMagnitude<.001f)bend=Vector3.Cross(direction,Vector3.up).normalized;
            float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
            float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
            Vector3 elbow=shoulder+direction*along+bend*height;
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
        public void ConstrainKeeperToFloor(float floorWorldY,float heldBallRadius=0)
        {
            if(!keeper||floorMeshes==null)return;
            float minimum=float.PositiveInfinity;
            for(int r=0;r<skinRenderers.Length;r++)
            {
                var renderer=skinRenderers[r];renderer.BakeMesh(floorMeshes[r]);floorVertices[r].Clear();floorMeshes[r].GetVertices(floorVertices[r]);
                Matrix4x4 matrix=renderer.localToWorldMatrix;
                foreach(Vector3 vertex in floorVertices[r])minimum=Mathf.Min(minimum,matrix.MultiplyPoint3x4(vertex).y);
            }
            if(float.IsInfinity(minimum))return;
            float lowest=holdingBall?Mathf.Min(minimum,HeldBallAnchor.y-heldBallRadius):minimum;
            float correction=Mathf.Max(0,floorWorldY+.015f-lowest);
            if(correction>0)Body.position+=Vector3.up*correction;
            PoseWorldMinY=minimum+correction;
        }
        private void Sample(AnimationClip clip,float time)
        {
            clip.SampleAnimation(sampleRoot,time);
            model.transform.localPosition=modelPosition;model.transform.localRotation=modelRotation;model.transform.localScale=modelScale;
            sampleRoot.transform.localPosition=samplePosition;sampleRoot.transform.localRotation=sampleRotation;sampleRoot.transform.localScale=sampleScale;
        }
        private void NeutralStandingPose()
        {
            Vector3 down=transform.TransformDirection(Vector3.down),forward=transform.forward,right=transform.right;
            AimBone(LeftThigh,LeftShin,down-right*.025f);AimBone(RightThigh,RightShin,down+right*.025f);
            AimBone(LeftShin,Bone("LeftFoot"),down);AimBone(RightShin,Bone("RightFoot"),down);
            AimBone(leftArm,leftForearm,down-right*.10f+forward*.04f);AimBone(rightArm,rightForearm,down+right*.10f+forward*.04f);
            AimBone(leftForearm,Bone("LeftHand"),down+forward*.04f);AimBone(rightForearm,Bone("RightHand"),down+forward*.04f);
        }
        private static void AimBone(Transform bone,Transform tip,Vector3 direction)
        {bone.rotation=Quaternion.FromToRotation(tip.position-bone.position,direction.normalized)*bone.rotation;}
        private void LateUpdate(){if(jerseyPrint!=null)jerseyPrint.TouchFrame();}
        private void OnEnable(){if(jerseyPrint!=null)jerseyPrint.SetActive(true);}
        private void OnDisable(){if(jerseyPrint!=null)jerseyPrint.SetActive(false);}
        private void OnDestroy()
        {
            if(jerseyPrint!=null){jerseyPrint.Dispose();jerseyPrint=null;}
            foreach(var m in ownedMaterials)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}ownedMaterials.Clear();
            if(floorMeshes!=null)foreach(var mesh in floorMeshes)if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
        }
        public ModernActorPose CaptureReplayPose()
        {
            var pose=new ModernActorPose{active=gameObject.activeSelf,rootPosition=Root.localPosition,rootRotation=Root.localRotation,bodyPosition=Body.localPosition,bodyRotation=Body.localRotation,positions=new Vector3[bones.Length],rotations=new Quaternion[bones.Length]};
            for(int i=0;i<bones.Length;i++){pose.positions[i]=bones[i].localPosition;pose.rotations[i]=bones[i].localRotation;}
            return pose;
        }
        public void PoseAerialFinish(float kick,FootballFinish finish,Vector3 ballCenter)
        {
            if(kick<=0||kick>=1)return;
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.48f,kick))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1,kick)));
            if(finish==FootballFinish.Header)
            {
                // Head bone is inside the skull: meet the visible forehead surface,
                // including the ball radius, rather than placing the sphere in the hair.
                Vector3 delta=Root.InverseTransformVector(ballCenter-(Head.position+Root.forward*.20f+Root.up*.24f));
                delta.x=Mathf.Clamp(delta.x,-.50f,.50f);delta.z=Mathf.Clamp(delta.z,-.65f,.65f);delta.y=Mathf.Clamp(delta.y,0,.75f);
                Body.localPosition+=delta*weight;
                Turn(Head,14*weight,model.transform.right);Turn(leftArm,-38*weight,model.transform.forward);Turn(rightArm,38*weight,model.transform.forward);
                Turn(LeftShin,20*weight,model.transform.right);Turn(RightShin,24*weight,model.transform.right);
            }
            else if(finish==FootballFinish.Volley)
            {
                // Open the striking side so the rising knee does not hide the ball.
                // Replant the opposite ankle after shifting the pelvis.
                Body.localPosition+=new Vector3(kickingLeft?.18f:-.18f,0,0)*weight;
                Body.localRotation=Quaternion.Slerp(Body.localRotation,Quaternion.Euler(-7,0,kickingLeft?5:-5),weight);
                if(supportFootPlanted){Vector3 hint=SupportThigh.position+Root.forward*.45f-Root.up*.15f;TwoBoneAim(SupportThigh,SupportShin,SupportFoot,supportFootWorld,hint);SupportFoot.rotation=supportFootRotation;}
                Turn(leftArm,-12*weight,model.transform.forward);
            }
        }
        public void ApplyReplayPose(ModernActorPose a,ModernActorPose b,float blend)
        {
            gameObject.SetActive(a.active);if(!a.active)return;if(jerseyPrint!=null)jerseyPrint.TouchFrame();
            Root.localPosition=Vector3.Lerp(a.rootPosition,b.rootPosition,blend);Root.localRotation=Quaternion.Slerp(a.rootRotation,b.rootRotation,blend);
            Body.localPosition=Vector3.Lerp(a.bodyPosition,b.bodyPosition,blend);Body.localRotation=Quaternion.Slerp(a.bodyRotation,b.bodyRotation,blend);
            for(int i=0;i<bones.Length;i++){bones[i].localPosition=Vector3.Lerp(a.positions[i],b.positions[i],blend);bones[i].localRotation=Quaternion.Slerp(a.rotations[i],b.rotations[i],blend);}
        }
    }
}







