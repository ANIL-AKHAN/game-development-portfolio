using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroWallrideExit { None, WallEnd, Jump, LaneExit, Interrupted }

    // Canonical simulation contact; scene geometry never decides attachment or payment.
    public sealed partial class MetroRun
    {
        public const float WallRideCatchTolerance = .25f, MinimumCleanWallRideDistance = 3f;
        public const int CleanWallRideScore = 30;
        public bool WallRiding { get; private set; }
        public long WallRideId { get; private set; }
        public int WallRideLane { get; private set; }
        public float WallRideHeight { get; private set; }
        public float WallRideDistance { get; private set; }
        public float CurrentWallRideDistance { get; private set; }
        public int WallRideEntries { get; private set; }
        public int CleanWallRideLandings { get; private set; }
        public int WallRideBonusScore { get; private set; }
        public MetroWallrideExit LastWallRideExit { get; private set; }
        public bool WallRideLandingPending => pendingWallRide != 0;
        long pendingWallRide, landedWallRide;

        bool TryCatchWallRide(float oldY, float newY, float oldZ, float oldX, float stepSpeed)
        {
            if (Mode == MetroMode.Legacy || Grounded || Grinding || WallRiding || VelocityY > 0 || oldY <= newY) return false;
            foreach (var wall in Items)
            {
                if (wall.kind != ItemKind.WallRide || wall.wallRideUsed || wall.instanceId <= 0 ||
                    Math.Abs(wall.lane) != 1 || wall.height <= 0 || wall.length <= 0 || Target != wall.lane ||
                    oldY < wall.height || newY > wall.height) continue;
                float fraction = Mathf.Clamp01((oldY - wall.height) / (oldY - newY));
                float crossingZ = Mathf.Lerp(oldZ, Distance, fraction);
                float crossingX = Mathf.Lerp(oldX, X, fraction);
                if (crossingZ < wall.z || crossingZ > wall.z + wall.length ||
                    Mathf.Abs(crossingX - wall.lane) > WallRideCatchTolerance ||
                    Mathf.Abs(X - wall.lane) > WallRideCatchTolerance) continue;
                SurfaceAt(X, Distance, out float floor, out _, out _);
                if (wall.height < floor + .15f) continue;
                wall.wallRideUsed = true;
                CancelTransfer();
                // Starting another skill cannot preserve an older pending landing.
                InterruptGrind();
                pendingWallRide = landedWallRide = 0;
                WallRiding = true; WallRideId = wall.instanceId; WallRideLane = wall.lane; WallRideHeight = wall.height;
                float end = wall.z + wall.length;
                CurrentWallRideDistance = Mathf.Max(0, Mathf.Min(Distance, end) - crossingZ);
                WallRideDistance += CurrentWallRideDistance; WallRideEntries++; LastWallRideExit = MetroWallrideExit.None;
                Grounded = false; Y = wall.height; VelocityY = 0; TrickActive = false;
                DuckRemaining = 0; Landing = 0; Surface = -1; Slope = 0;
                Emit(MetroRunEventKind.WallRideStarted, 1, wall.instanceId);
                if (Distance > end)
                {
                    EndWallRide(MetroWallrideExit.WallEnd, true);
                    float falling = (Distance - end) / Mathf.Max(.001f, stepSpeed);
                    Y = wall.height - Route.gravity * .5f * falling * falling;
                    VelocityY = -Route.gravity * falling;
                    SurfaceAt(X, Distance, out floor, out float floorSlope, out int floorId);
                    if (Y <= floor) { Land(floor, floorId); Surface = floorId; Slope = floorSlope; }
                }
                return true;
            }
            return false;
        }

        bool AdvanceWallRide(ref float dt, ref float oldZ)
        {
            if (!WallRiding) return false;
            RouteItem active = null;
            foreach (var item in Items)
                if (item.kind == ItemKind.WallRide && item.instanceId == WallRideId) { active = item; break; }
            if (active == null || Target != WallRideLane || oldZ < active.z - .001f)
            { EndWallRide(MetroWallrideExit.Interrupted, false); return false; }
            float end = active.z + active.length;
            float ridden = Mathf.Max(0, Mathf.Min(Distance, end) - Mathf.Max(oldZ, active.z));
            CurrentWallRideDistance += ridden; WallRideDistance += ridden;
            Y = WallRideHeight; VelocityY = 0; Grounded = false; Surface = -1; Slope = 0;
            if (Distance <= end) return true;
            float remaining = Distance > oldZ ? Mathf.Clamp01((Distance - end) / (Distance - oldZ)) : 0;
            dt *= remaining; oldZ = Mathf.Max(oldZ, end);
            EndWallRide(MetroWallrideExit.WallEnd, true);
            return false;
        }

        void EndWallRide(MetroWallrideExit reason, bool canLandCleanly)
        {
            if (!WallRiding)
            { if (!canLandCleanly) pendingWallRide = landedWallRide = 0; return; }
            long wall = WallRideId;
            pendingWallRide = canLandCleanly && CurrentWallRideDistance + .0001f >= MinimumCleanWallRideDistance ? wall : 0;
            landedWallRide = 0;
            WallRiding = false; WallRideId = 0; LastWallRideExit = reason;
            Grounded = false; VelocityY = 0; TrickActive = false; Surface = -1; Slope = 0;
            Emit(MetroRunEventKind.WallRideEnded, (int)reason, wall);
        }
        void InterruptWallRide() => EndWallRide(MetroWallrideExit.Interrupted, false);
        void PrepareWallRideLanding()
        {
            long wall = pendingWallRide; pendingWallRide = 0;
            if (wall == 0 || Mode == MetroMode.Legacy || Mathf.Abs(X - Target) > .12f ||
                VelocityY < -Route.jumpSpeed * 1.4f || Phase != RunPhase.Running) return;
            landedWallRide = wall;
        }
        void ConfirmWallRideLanding()
        {
            long wall = landedWallRide; landedWallRide = 0;
            if (wall == 0 || Phase != RunPhase.Running) return;
            CleanWallRideLandings++;
            WallRideBonusScore = (int)Math.Min(int.MaxValue, (long)WallRideBonusScore + CleanWallRideScore);
            Emit(MetroRunEventKind.WallRideLanded, CleanWallRideScore, wall);
        }
    }
}
