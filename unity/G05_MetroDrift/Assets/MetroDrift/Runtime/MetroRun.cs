using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Rules use canonical coordinates; no scene object or renderer is read here.
    public sealed partial class MetroRun
    {
        public readonly MetroRoute Route;
        public readonly List<RouteItem> Items = new List<RouteItem>();
        public readonly string Id = Guid.NewGuid().ToString("N");
        public RunPhase Phase = RunPhase.Ready;
        public float Distance, Time, X, Y, VelocityY, JumpElapsed, Landing, Slope, RoofDistance, Invulnerable;
        public int Target, Jumps, PlatformLandings, Surface = -1;
        public const float DuckDuration = .96f;
        public float DuckRemaining { get; private set; }
        public int ChoicesMade { get; private set; }
        public float Crouch
        {
            get
            {
                if (!Grounded || DuckRemaining <= 0) return 0;
                float lower = Mathf.Clamp01((DuckDuration - DuckRemaining) / .12f);
                float rise = Mathf.Clamp01(DuckRemaining / .17f);
                return Mathf.SmoothStep(0, 1, Mathf.Min(lower, rise));
            }
        }
        public float LastImpactTime=-10;
        public bool Grounded = true, TrickActive, Won, Paid;
        public string Reason = "";
        public MetroRun(MetroRoute route)
        {
            Route = route; Definition = MetroRunDefinition.Legacy(route);
            for (int i = 0; i < route.items.Count; i++)
            {
                var c = route.items[i].Copy(); c.collected = c.passed = c.hit = false;
                c.templateIndex = i; c.instanceId = i + 1; Items.Add(c);
            }
        }
        public void Step(float dt)
        {
            if(Phase!=RunPhase.Running||dt<=0)return;
            BeginMasteryStep();
            RefreshContent();
            float speed = CurrentSpeed;
            float checkpoint = NextPowerDistance;
            bool choosing = checkpoint < FinishDistance && Distance + speed * dt >= checkpoint;
            if (choosing) dt = Mathf.Max(0, (checkpoint - Distance) / speed);
            float oldCrouch = Crouch;
            float oldTime = Time;
            DuckRemaining = Mathf.Max(0, DuckRemaining - dt);
            Time+=dt;Landing=Mathf.Max(0,Landing-dt);Invulnerable=Mathf.Max(0,Invulnerable-dt);
            AdvanceMasteryClock();
            for(int i=0;i<3;i++)Effects[i]=Mathf.Max(0,Effects[i]-dt);
            var before=new Vector3(X,Y+.5f,Distance);
            float nextDistance=choosing ? checkpoint : Mathf.Min(FinishDistance, Distance + speed * dt);
            PrepareBranchStep(nextDistance);
            if (!AdvanceMovement(dt, speed, nextDistance)) return;
            AdvanceTransfer();
            AdvanceManual(Distance-before.z);
            AdvanceCityTricks();
            var after=new Vector3(X,Y+.5f,Distance);
            foreach(var o in Items){if(o.collected||o.kind==ItemKind.Platform||o.kind==ItemKind.GrindRail||o.kind==ItemKind.WallRide||o.kind==ItemKind.BranchDivider||MetroDynamicCatalog.IsDynamic(o.kind)||o.z+o.length<Distance-3||o.z>Distance+4)continue;
                if(o.kind==ItemKind.Coin||o.kind==ItemKind.Power) CollectPickup(o, before, after);
                else if (o.kind == ItemKind.Tunnel || o.kind == ItemKind.Overhead)
                {
                    // Sweep the rider's head across the complete opening, including both lips.
                    var headBefore = before + Vector3.up * (.72f - .50f * oldCrouch);
                    var headAfter = after + Vector3.up * (.72f - .50f * Crouch);
                    bool roofHit = Swept(headBefore, headAfter, new Vector3(o.lane - .55f, o.y, o.z - .32f),
                                        new Vector3(o.lane + .55f, o.y + o.height + 1.22f, o.z + o.length + .32f));
                    bool sideHit = o.kind == ItemKind.Tunnel && HitsTunnelSide(before, after, o);
                    if (roofHit || sideHit)
                    {
                        string reason = sideHit ? "Tünelin yan duvarına çarptın. Şeridini tünelden önce değiştir." :
                                        o.kind == ItemKind.Tunnel ? "Alçak tünelin altında eğil." : "Servis kapısının altında eğil.";
                        EndWithLoss(reason);
                        return;
                    }
                }
                else if (o.kind == ItemKind.LuggageCart)
                {
                    if (Swept(before, after, new Vector3(o.lane - .48f, o.y - .5f, o.z - .32f),
                              new Vector3(o.lane + .48f, o.y + o.height + .5f, o.z + o.length + .32f)))
                    {
                        o.hit = true;
                        if (!Hit("Bavul arabasına çarptın. Üzerinden zıpla veya şerit değiştir.")) return;
                        o.collected = true;
                    }
                }
                else if(Swept(before,after,new Vector3(o.lane-.52f,o.y-.5f,o.z-.65f),new Vector3(o.lane+.52f,o.y+o.height+.5f,o.z+.65f))){o.hit=true;if(!Hit(o.kind==ItemKind.Block?"Bakım kasasına çarptın. Şerit değiştir.":"Bariyere çarptın. Zıpla veya şerit değiştir."))return;o.collected=true;}
            }
            if (!CheckDynamicCollisions(oldTime, before, after, oldCrouch)) return;
            if (!CheckBranchDivider(before, after)) return;
            ConfirmTransferLanding();
            ConfirmGrindLanding();
            ConfirmWallRideLanding();
            ConfirmManualAward();
            ConfirmCityTrickAwards();
            RecordHazardPasses(before.z, before.x);
            RecordDynamicPasses(oldTime, before, after);
            ConfirmBranchProgress();
            CommitMasteryActions();
            AdvancePursuit(Distance-before.z);
            if(Distance>=FinishDistance) CompleteAtFinish();
            else if (choosing)
            {
                EndManual(MetroManualExit.Interrupted);
                // Accepted discrete180 freezes with the simulation clock. Only
                // the ongoing finger hold is cancelled at the card boundary.
                CancelBoardslide();
                Phase = RunPhase.PowerChoice;
            }
        }
        static bool HitsTunnelSide(Vector3 from, Vector3 to, RouteItem tunnel)
        {
            const float sideCenter = .45f;
            const float widthWithBoard = .15f;
            const float wallTopWithCenterOffset = .875f;
            float end = tunnel.z + tunnel.length;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = tunnel.lane + side * sideCenter;
                if (Swept(from, to, new Vector3(x - widthWithBoard, 0, tunnel.z - .20f),
                          new Vector3(x + widthWithBoard, wallTopWithCenterOffset, end + .20f)))
                    return true;
            }
            return false;
        }
        bool Hit(string reason){CancelTransfer();BreakPulse(MetroPulseBreak.Impact,true);InterruptCityTricks();InterruptGrind();InterruptWallRide();InterruptManual(MetroManualExit.Impact);if(Invulnerable>0)return true;if(Shield){Effects[2]=0;Invulnerable=1;ShieldBlocks++;LastImpactTime=Time;Combo=0;Emit(MetroRunEventKind.ShieldBlocked);return true;}EndWithLoss(reason);return false;}
        void EndWithLoss(string reason)
        {
            CancelTransfer();
            InterruptCityTricks();
            InterruptGrind();
            InterruptWallRide();
            InterruptManual(MetroManualExit.Impact);
            BreakPulse(MetroPulseBreak.Impact,true);
            Reason = reason;
            EndReason = MetroEndReason.Collision; Combo = 0;
            Phase = RunPhase.Result;
            Won = false; Emit(MetroRunEventKind.Ended);
        }
        static bool Swept(Vector3 from,Vector3 to,Vector3 lo,Vector3 hi){float enter=0,exit=1;for(int k=0;k<3;k++){float d=to[k]-from[k];if(Mathf.Abs(d)<1e-10f){if(from[k]<lo[k]||from[k]>hi[k])return false;continue;}float a=(lo[k]-from[k])/d,b=(hi[k]-from[k])/d;if(a>b){float t=a;a=b;b=t;}enter=Mathf.Max(enter,a);exit=Mathf.Min(exit,b);if(enter>exit)return false;}return enter<=1&&exit>=0;}
    }
}
