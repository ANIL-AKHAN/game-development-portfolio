using System;

namespace MetroDrift
{
    public enum MetroRunEventKind { Jump, Duck, Coin, PowerChosen, Land, TrickLanded, HazardCleared, ShieldBlocked, Ended, GrindStarted, GrindEnded, GrindLanded, PulseChanged, PulseBroken, WallRideStarted, WallRideEnded, WallRideLanded, ManualStarted, ManualEnded, ManualCompleted, City180Started, City180Landed, BoardslideStarted, BoardslideLanded, TransferStarted, TransferCaught, TransferLanded }
    public readonly struct MetroRunEvent
    {
        public readonly MetroRunEventKind Kind;
        public readonly long ItemId;
        public readonly float Distance, Time;
        public readonly int Amount;
        public MetroRunEvent(MetroRunEventKind kind, float distance, float time, int amount = 1, long itemId = 0)
        { Kind = kind; Distance = distance; Time = time; Amount = amount; ItemId = itemId; }
    }
    [Serializable]
    public sealed class MetroRunSummary
    {
        public string RunId, DefinitionId;
        public MetroMode Mode;
        public MetroEndReason EndReason;
        public MetroCareerGoal Goal;
        public float GoalProgress, GoalTarget;
        public bool GoalCompleted;
        public int Stars;
        public int CareerIndex = -1, Seed, Score, Chips, Jumps, Ducks, CoinCollections, Landings, Tricks;
        public int HazardClears, Combo, BestCombo, MagnetCoins, BonusChips, ShieldBlocks, Choices;
        public bool Won;
        public float Distance, ActiveTime, RoofDistance;
        public float GrindDistance;
        public int GrindEntries, CleanGrindLandings, GrindBonusScore;
        public int PulseBest, PulseBonusScore;
        public float WallRideDistance;
        public int WallRideEntries, CleanWallRideLandings, WallRideBonusScore;
        public float ManualDistance;
        public int ManualEntries, CleanManuals, ManualBonusScore;
        public int City180Entries, CleanCity180s, BoardslideEntries, CleanBoardslides, CityTrickBonusScore;
        public float BoardslideDistance;
        public int TransferStarts, TransferCatches, CleanTransfers, TransferBonusScore;
    }
}
