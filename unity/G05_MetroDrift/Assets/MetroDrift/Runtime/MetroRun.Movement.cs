using System;
using UnityEngine;

namespace MetroDrift
{
    public sealed partial class MetroRun
    {
        public bool Move(int direction)
        {
            if(Phase!=RunPhase.Running)return false;
            if(Mathf.Abs(X-Target)>.001f){ObserveRejectedTransferMove(direction);return false;}
            int next=Mathf.Clamp(Target+Math.Sign(direction),-1,1);
            if(next==Target||!CanMoveInBranch(next)){ObserveRejectedTransferMove(direction);return false;}
            ObserveTransferMove(next);
            CancelCityTricks();InterruptManual(MetroManualExit.LaneExit);if(Grinding)EndGrind(MetroGrindExit.LaneExit,true);if(WallRiding)EndWallRide(MetroWallrideExit.LaneExit,true);Target=next;return true;
        }
        public bool Jump()
        {
            if(Phase!=RunPhase.Running||(!Grounded&&!WallRiding))return false;
            if(WallRiding)TryArmTransfer();
            if(WallRiding)EndWallRide(MetroWallrideExit.Jump,true);
            if(Grinding)EndGrind(MetroGrindExit.Jump,true);
            if (DuckRemaining > 0)
            {
                // An explicit upward swipe can leave a slide once the roof is behind us.
                // Keep the duck through the lip and the short approach instead of lifting
                // the rider into a low ceiling. This never queues or performs an auto-jump.
                float speed = CurrentSpeed;
                foreach (var item in Items)
                {
                    if (item.kind != ItemKind.Tunnel && item.kind != ItemKind.Overhead) continue;
                    if (Mathf.Abs(X - item.lane) > .60f) continue;
                    if (Distance >= item.z - .32f - speed * .18f &&
                        Distance <= item.z + item.length + .40f) return false;
                }
                DuckRemaining = 0;
            }
            Grounded=false;VelocityY=Route.jumpSpeed;Jumps++;JumpElapsed=0;TrickActive=true;Landing=0;Emit(MetroRunEventKind.Jump);return true;
        }
        public bool Duck()
        {
            if(Phase==RunPhase.Running)CancelCityTricks();
            if (Phase != RunPhase.Running || !Grounded || DuckRemaining > 0 || Grinding || WallRiding) return false;
            DuckRemaining = DuckDuration;
            Ducks++; Emit(MetroRunEventKind.Duck);
            return true;
        }

        public void SurfaceAt(float x,float z,out float height,out float slope,out int id)
        {
            height=0;slope=0;id=-1;
            if(Grinding && Mathf.Abs(x-GrindLane)<=GrindCatchTolerance){
                foreach(var rail in Items)if(rail.kind==ItemKind.GrindRail&&rail.instanceId==GrindRailId&&z>=rail.z&&z<=rail.z+rail.length){height=rail.height;break;}
            }
            for(int i=0;i<Items.Count;i++){var o=Items[i];if(o.kind!=ItemKind.Platform||Mathf.Abs(x-o.lane)>.44f||z<o.z||z>o.z+o.length)continue;
                float p=Mathf.Min(1,(z-o.z)/o.ramp),h=o.height*p;if(h>=height){height=h;slope=p<1?o.height/o.ramp:0;id=i;}}
        }

        private bool AdvanceMovement(float dt, float speed, float nextDistance)
        {
            float oldX = X, oldZ = Distance;
            Distance = nextDistance;
            X = Mathf.MoveTowards(X, Target, dt / Route.laneSeconds);
            if(Grinding)
            {
                SurfaceAt(X,Distance,out float railSurface,out _,out _);
                if(railSurface>GrindHeight+.025f && !Hit("Rayın önündeki yükseltilmiş platforma çarptın."))return false;
            }
            if(WallRiding)
            {
                SurfaceAt(X,Distance,out float wallSurface,out _,out _);
                if(wallSurface>WallRideHeight+.025f && !Hit("Duvar sürüşünün önündeki platforma çarptın."))return false;
            }
            if(AdvanceWallRide(ref dt,ref oldZ))return true;
            if(AdvanceGrind(ref dt,ref oldZ))return true;
            SurfaceAt(oldX, oldZ, out float oldSurface, out _, out int oldSurfaceId);
            SurfaceAt(X, Distance, out float height, out float slope, out int id);
            float rise = speed * dt * .18f + .008f;
            if (Grounded)
            {
                if (height > Y + rise)
                {
                    if (!Hit("Platformun yanına çarptın. Ön rampayı kullan veya üstüne zıpla.")) return false;
                    X = oldX;
                    Target = Mathf.RoundToInt(oldX);
                    SurfaceAt(X, Distance, out height, out slope, out id);
                }
                if (height >= Y - .025f && height <= Y + rise)
                {
                    Y = height;
                    VelocityY = 0;
                }
                else if (height < Y - .025f)
                {
                    InterruptManual(MetroManualExit.Interrupted);
                    Grounded = false;
                    TrickActive = false;
                    VelocityY = 0;
                }
            }
            if (!Grounded)
            {
                float previous = Y;
                Y += VelocityY * dt - Route.gravity * .5f * dt * dt;
                VelocityY -= Route.gravity * dt;
                if (TrickActive) JumpElapsed += dt;
                if(TryCatchWallRide(previous,Y,oldZ,oldX,speed))return true;
                if(TryCatchGrind(previous,Y,oldZ,oldX,speed))return true;
                bool continuousSurface = id == oldSurfaceId || height <= oldSurface + rise;
                if (VelocityY <= 0 && (previous >= height - .001f || continuousSurface && previous >= oldSurface - .001f) && Y <= height)
                    Land(height, id);
                else if (id >= 0 && Y < height - .025f && previous < height - .01f)
                {
                    if (!Hit("Tahta platform seviyesine ulaşmadan yan duvara çarptı.")) return false;
                    X = oldX;
                    Target = Mathf.RoundToInt(oldX);
                    SurfaceAt(X, Distance, out height, out slope, out id);
                }
                if (Y < 0) Land(0, -1);
            }
            Surface = Grounded ? id : -1;
            Slope = Grounded ? slope : 0;
            if (Grounded && id >= 0) RoofDistance += Distance - oldZ;
            return true;
        }

        void Land(float h,int id)
        {
            if(!Grounded)
            {
                Landing=.26f;Landings++;if(id>=0)PlatformLandings++;
                if(TrickActive){Tricks++;Emit(MetroRunEventKind.TrickLanded,1,id>=0&&id<Items.Count?Items[id].instanceId:0);}
                Emit(MetroRunEventKind.Land);
                PrepareTransferLanding(id);
                PrepareGrindLanding();
                PrepareWallRideLanding();
            }
            Grounded=true;Y=h;VelocityY=0;TrickActive=false;
        }
    }
}
