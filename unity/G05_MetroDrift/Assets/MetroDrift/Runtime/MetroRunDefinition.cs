using System;

namespace MetroDrift
{
    public enum MetroMode { Legacy, Career, Endless, Daily, Training }
    public enum MetroCareerGoal { ReachFinish, CoinCollections, HazardClears, RoofDistance, WallRideDistance, CleanManuals, PulseBest }
    public enum MetroEndReason { None, Completed, Collision, Abandoned, ObjectiveFailed }

    // Session content is immutable and independent from live scene objects and profile I/O.
    public sealed class MetroRunDefinition
    {
        public readonly string Id, Title;
        public readonly MetroMode Mode;
        public readonly int CareerIndex, Family, Seed, FirstClearReward, RouteRevision;
        public readonly float Length, FirstPowerDistance, PowerInterval, SpeedCap;
        public readonly float[] PowerDistances;
        public readonly RouteItem[] Items;
        public readonly MetroCareerGoal Goal;
        public readonly float GoalTarget;
        public int StarCoinTarget => Mode == MetroMode.Career ? Math.Max(8, (int)Math.Ceiling(Length / 30)) : 0;
        public string StarHint => Mode == MetroMode.Career ? "2★: 2 temiz geçiş, darbesiz · 3★: " + StarCoinTarget + " çip simgesi" : "";
        public string ObjectiveLabel
        {
            get
            {
                string target = GoalTarget.ToString("0");
                switch (Goal)
                {
                    case MetroCareerGoal.CoinCollections: return target + " çip simgesi topla";
                    case MetroCareerGoal.HazardClears: return target + " engeli zıplayarak/eğilerek temiz geç";
                    case MetroCareerGoal.WallRideDistance: return target + " m duvar sürüşü yap";
                    case MetroCareerGoal.CleanManuals: return target + " temiz manual tamamla";
                    case MetroCareerGoal.PulseBest: return "PULSE zincirini " + target + " yap";
                    case MetroCareerGoal.RoofDistance: return target + " m üst yolda sür";
                    default: return "Bitişe ulaş";
                }
            }
        }
        public MetroRunDefinition(string id, string title, MetroMode mode, int careerIndex, int family,
            float length, int reward, RouteItem[] items, float[] powers, int seed = 0, float firstPowerDistance = 0, float powerInterval = 0, float speedCap = 0, MetroCareerGoal goal = MetroCareerGoal.ReachFinish, float goalTarget = 0, int routeRevision = 1)
        {
            if(routeRevision<1||routeRevision>MetroTransferChunks.Revision)throw new ArgumentOutOfRangeException(nameof(routeRevision));
            RouteRevision=routeRevision;
            Id = id; Title = title; Mode = mode; CareerIndex = careerIndex; Family = family;
            Length = length; FirstClearReward = reward; Seed = seed;
            FirstPowerDistance = firstPowerDistance; PowerInterval = powerInterval; SpeedCap = speedCap;
            if (goal != MetroCareerGoal.ReachFinish && (goalTarget <= 0 || float.IsNaN(goalTarget) || float.IsInfinity(goalTarget)))
                throw new ArgumentOutOfRangeException(nameof(goalTarget));
            Goal = goal;
            GoalTarget = mode == MetroMode.Endless ? 0 : goal == MetroCareerGoal.ReachFinish ? length : goalTarget;
            Items = items ?? Array.Empty<RouteItem>();
            PowerDistances = powers ?? Array.Empty<float>();
        }
        public static MetroRunDefinition Legacy(MetroRoute route) => new MetroRunDefinition(
            "legacy-360", "Deneme rotası", MetroMode.Legacy, -1, 0, route.finish, 0,
            Array.Empty<RouteItem>(), route.powerDistances);
    }
}
