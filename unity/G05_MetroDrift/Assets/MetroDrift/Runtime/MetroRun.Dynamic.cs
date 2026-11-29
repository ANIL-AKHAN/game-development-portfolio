using System;
using UnityEngine;

namespace MetroDrift
{
    // No renderer determines a hit. Clipped linear inequalities test the
    // player's complete vertical span against the same panel/body sampled by its view.
    public sealed partial class MetroRun
    {
        public int DynamicHazardsCleared {get;private set;}
        public int DynamicShieldBlocks {get;private set;}

        bool CheckDynamicCollisions(float oldTime,Vector3 before,Vector3 after,float oldCrouch)
        {
            if(Mode==MetroMode.Legacy)return true;
            float duration=Mathf.Max(0,Time-oldTime);
            // NormalGame steps1/120; direct rule tests may submit larger intervals.
            int slices=Mathf.Clamp(Mathf.CeilToInt(duration/.01f),1,1024);
            foreach(var item in Items)
            {
                if(!MetroDynamicCatalog.IsDynamic(item.kind)||item.collected)continue;
                var first=MetroDynamicCatalog.Pose(this,item,oldTime);
                var last=MetroDynamicCatalog.Pose(this,item,Time);
                float extent=item.kind==ItemKind.TimedGate?item.length:first.Length;
                float low=Mathf.Min(first.Z,last.Z)-1,high=Mathf.Max(first.Z+extent,last.Z+extent)+1;
                if(Mathf.Max(before.z,after.z)<low||Mathf.Min(before.z,after.z)>high)continue;
                bool collision=false;
                for(int slice=0;slice<slices&&!collision;slice++)
                {
                    float a=slice/(float)slices,b=(slice+1f)/slices;
                    var poseA=MetroDynamicCatalog.Pose(this,item,Mathf.Lerp(oldTime,Time,a));
                    var poseB=MetroDynamicCatalog.Pose(this,item,Mathf.Lerp(oldTime,Time,b));
                    var playerA=Vector3.Lerp(before,after,a);var playerB=Vector3.Lerp(before,after,b);
                    float crouchA=Mathf.Lerp(oldCrouch,Crouch,a),crouchB=Mathf.Lerp(oldCrouch,Crouch,b);
                    collision=MovingBodyOverlap(playerA,playerB,crouchA,crouchB,poseA,poseB);
                    if(!collision&&item.kind==ItemKind.TimedGate)
                    {
                        // The fixed lintel is visible above the opening, so jumping
                        // over a closed panel does not pass through an invisible void.
                        var lintelA=new MetroDynamicPose(poseA.X,poseA.Z,2.4f,.30f,item.length,.55f,poseA.Phase);
                        var lintelB=new MetroDynamicPose(poseB.X,poseB.Z,2.4f,.30f,item.length,.55f,poseB.Phase);
                        collision=MovingBodyOverlap(playerA,playerB,crouchA,crouchB,lintelA,lintelB);
                        for(int side=-1;side<=1&&!collision;side+=2)
                        {
                            var postA=new MetroDynamicPose(poseA.X+side*.45f,poseA.Z,0,2.7f,item.length,.15f,poseA.Phase);
                            var postB=new MetroDynamicPose(poseB.X+side*.45f,poseB.Z,0,2.7f,item.length,.15f,poseB.Phase);
                            collision=MovingBodyOverlap(playerA,playerB,crouchA,crouchB,postA,postB);
                        }
                    }
                }
                if(!collision)continue;
                item.hit=true;
                if(item.kind==ItemKind.MovingCart)
                {
                    int blocks=ShieldBlocks;
                    if(!Hit("Hareketli bavul arabasına çarptın. Zıpla veya açık yolu seç."))return false;
                    DynamicShieldBlocks+=ShieldBlocks-blocks;item.collected=true;
                }
                else
                {
                    EndWithLoss(item.kind==ItemKind.MovingTrain?"Yaklaşan trene çarptın. Açık yolu seç.":"Hareketli servis kapısına çarptın. Açıklığı beklemeden açık yolu seç.");
                    return false;
                }
            }
            return true;
        }

        static bool MovingBodyOverlap(Vector3 before,Vector3 after,float crouchBefore,float crouchAfter,MetroDynamicPose first,MetroDynamicPose last)
        {
            float enter=0,exit=1;
            if(!ClipRange(before.x-first.X,after.x-last.X,-first.HalfWidth,first.HalfWidth,ref enter,ref exit)||
               !ClipRange(before.z-first.Z,after.z-last.Z,-.32f,first.Length+.32f,ref enter,ref exit))return false;
            float topA=before.y+.72f-.50f*crouchBefore,topB=after.y+.72f-.50f*crouchAfter;
            float feetA=before.y-.50f+.02f,feetB=after.y-.50f+.02f;
            return ClipAtLeast(topA-first.Bottom,topB-last.Bottom,0,ref enter,ref exit)&&
                   ClipAtLeast(first.Bottom+first.Height-feetA,last.Bottom+last.Height-feetB,0,ref enter,ref exit)&&enter<=exit;
        }
        static bool ClipRange(float from,float to,float lo,float hi,ref float enter,ref float exit)
        {return ClipAtLeast(from,to,lo,ref enter,ref exit)&&ClipAtLeast(-from,-to,-hi,ref enter,ref exit);}
        static bool ClipAtLeast(float from,float to,float minimum,ref float enter,ref float exit)
        {
            float delta=to-from;
            if(Mathf.Abs(delta)<1e-8f)return from>=minimum;
            float crossing=(minimum-from)/delta;
            if(delta>0)enter=Mathf.Max(enter,crossing);else exit=Mathf.Min(exit,crossing);
            return enter<=exit&&exit>=0&&enter<=1;
        }

        void RecordDynamicPasses(float oldTime,Vector3 before,Vector3 after)
        {
            if(Mode==MetroMode.Legacy)return;
            foreach(var item in Items)
            {
                if(!MetroDynamicCatalog.IsDynamic(item.kind)||item.passed||item.hit)continue;
                var first=MetroDynamicCatalog.Pose(this,item,oldTime);var last=MetroDynamicCatalog.Pose(this,item,Time);
                float extent=item.kind==ItemKind.TimedGate?item.length:first.Length;
                float from=before.z-(first.Z+extent+.65f),to=after.z-(last.Z+extent+.65f);
                if(from>=0||to<0||to<=from)continue;
                item.passed=true;
                float fraction=-from/(to-from),crossingX=Mathf.Lerp(before.x,after.x,fraction),hazardX=Mathf.Lerp(first.X,last.X,fraction);
                if(Mathf.Abs(crossingX-hazardX)>.45f)continue;
                DynamicHazardsCleared++;HazardClears++;Combo++;BestCombo=Math.Max(BestCombo,Combo);
                Emit(MetroRunEventKind.HazardCleared,1,item.instanceId);
            }
        }
    }
}
