using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroGrindExit { None, RailEnd, Jump, LaneExit, Interrupted }

    // Simulation-only rail contact. Scene renderers never determine catch or payment.
    public sealed partial class MetroRun
    {
        public const float GrindCatchTolerance = .28f, MinimumCleanGrindDistance = 3f;
        public const int CleanGrindScore = 25;
        public bool Grinding { get; private set; }
        public long GrindRailId { get; private set; }
        public int GrindLane { get; private set; }
        public float GrindHeight { get; private set; }
        public float GrindDistance { get; private set; }
        public float CurrentGrindDistance { get; private set; }
        public int GrindEntries { get; private set; }
        public int CleanGrindLandings { get; private set; }
        public int GrindBonusScore { get; private set; }
        public MetroGrindExit LastGrindExit { get; private set; }
        public bool GrindLandingPending => pendingGrindRail != 0;
        long pendingGrindRail, landedGrindRail;

        bool TryCatchGrind(float oldY, float newY, float oldZ, float oldX, float stepSpeed)
        {
            if (Mode == MetroMode.Legacy || Grounded || VelocityY > 0 || oldY <= newY) return false;
            foreach (var rail in Items)
            {
                if (rail.kind != ItemKind.GrindRail || rail.grindUsed || rail.instanceId <= 0 ||
                    rail.height <= 0 || rail.length <= 0 || Target != rail.lane ||
                    oldY < rail.height || newY > rail.height) continue;
                float fraction = Mathf.Clamp01((oldY - rail.height) / (oldY - newY));
                float crossingZ = Mathf.Lerp(oldZ, Distance, fraction);
                float crossingX = Mathf.Lerp(oldX, X, fraction);
                if (crossingZ < rail.z || crossingZ > rail.z + rail.length ||
                    Mathf.Abs(crossingX - rail.lane) > GrindCatchTolerance ||
                    Mathf.Abs(X - rail.lane) > GrindCatchTolerance) continue;
                SurfaceAt(X, Distance, out float surface, out _, out _);
                if (rail.height < surface + .10f) continue;
                rail.grindUsed = true;
                pendingGrindRail = landedGrindRail = 0;
                Grinding = true; GrindRailId = rail.instanceId; GrindLane = rail.lane; GrindHeight = rail.height;
                float end=rail.z+rail.length;
                CurrentGrindDistance = Mathf.Max(0, Mathf.Min(Distance,end) - crossingZ);
                GrindDistance += CurrentGrindDistance; GrindEntries++; LastGrindExit = MetroGrindExit.None;
                Grounded = true; Y = rail.height; VelocityY = 0; TrickActive = false; DuckRemaining = 0; Landing = 0; Surface = -1; Slope = 0;
                Emit(MetroRunEventKind.GrindStarted, 1, rail.instanceId);
                ObserveTransferRailCatch(rail);
                if(Distance>end)
                {
                    EndGrind(MetroGrindExit.RailEnd,true);
                    float falling=(Distance-end)/Mathf.Max(.001f,stepSpeed);
                    Y=rail.height-Route.gravity*.5f*falling*falling;VelocityY=-Route.gravity*falling;
                    SurfaceAt(X,Distance,out float floor,out float floorSlope,out int floorId);
                    if(Y<=floor){Land(floor,floorId);Surface=floorId;Slope=floorSlope;}
                }
                return true;
            }
            return false;
        }

        // Returns true while the whole step remains on the rail. At a natural exit,
        // only the remaining part of dt is passed to normal falling physics.
        bool AdvanceGrind(ref float dt, ref float oldZ)
        {
            if (!Grinding) return false;
            RouteItem active = null;
            foreach (var item in Items) if (item.kind == ItemKind.GrindRail && item.instanceId == GrindRailId) { active = item; break; }
            if (active == null || Target != GrindLane || oldZ<active.z-.001f)
            {
                EndGrind(MetroGrindExit.Interrupted, false); return false;
            }
            float end = active.z + active.length;
            float ridden = Mathf.Max(0, Mathf.Min(Distance, end) - Mathf.Max(oldZ, active.z));
            CurrentGrindDistance += ridden; GrindDistance += ridden;
            Y = GrindHeight; VelocityY = 0; Grounded = true; Surface = -1; Slope = 0;
            if (Distance <= end) return true;
            float remaining = Distance > oldZ ? Mathf.Clamp01((Distance - end) / (Distance - oldZ)) : 0;
            dt *= remaining; oldZ = Mathf.Max(oldZ, end);
            EndGrind(MetroGrindExit.RailEnd, true);
            return false;
        }
        void EndGrind(MetroGrindExit reason, bool canLandCleanly)
        {
            if (!Grinding) { if (!canLandCleanly) pendingGrindRail = 0; return; }
            long rail = GrindRailId;
            bool transferred = ObserveTransferRailExit(rail, reason, canLandCleanly);
            pendingGrindRail = !transferred && canLandCleanly && CurrentGrindDistance + .0001f >= MinimumCleanGrindDistance ? rail : 0;
            Grinding = false; GrindRailId = 0; LastGrindExit = reason;
            Grounded = false; VelocityY = 0; TrickActive = false; Surface = -1; Slope = 0;
            Emit(MetroRunEventKind.GrindEnded, (int)reason, rail);
        }
        void InterruptGrind() { EndGrind(MetroGrindExit.Interrupted, false);landedGrindRail=0; }
        void PrepareGrindLanding()
        {
            long rail = pendingGrindRail; pendingGrindRail = 0;
            if (rail == 0 || Mode == MetroMode.Legacy || Mathf.Abs(X - Target) > .12f ||
                VelocityY < -Route.jumpSpeed * 1.4f || Phase != RunPhase.Running) return;
            landedGrindRail=rail;
        }
        void ConfirmGrindLanding()
        {
            // Landing occurs during movement; confirm only after this step's swept
            // collision checks have passed, so landing inside an obstacle never pays.
            long rail=landedGrindRail;landedGrindRail=0;
            if(rail==0||Phase!=RunPhase.Running)return;
            CleanGrindLandings++;
            GrindBonusScore = (int)Math.Min(int.MaxValue, (long)GrindBonusScore + CleanGrindScore);
            Emit(MetroRunEventKind.GrindLanded, CleanGrindScore, rail);
        }
    }
}
