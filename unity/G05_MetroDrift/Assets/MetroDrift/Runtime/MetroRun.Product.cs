using System;

namespace MetroDrift
{
    public sealed partial class MetroRun
    {
        public MetroRunDefinition Definition { get; private set; }
        readonly MetroRouteStream content;
        public MetroMode Mode => Definition.Mode;
        public bool IsStreamed => content != null;
        public float FinishDistance => Definition.Length;
        public float CurrentSpeed => Mode == MetroMode.Endless
            ? Math.Min(Definition.SpeedCap, Math.Max(1, Route.firstSpeed) + Math.Max(0, Distance) / 600f)
            : Distance < Route.accelerationAt ? Route.firstSpeed : Route.secondSpeed;
        public bool HasNextPowerChoice => Mode == MetroMode.Endless || ChoicesMade < Definition.PowerDistances.Length;
        public float NextPowerDistance => Mode == MetroMode.Endless
            ? Definition.FirstPowerDistance + ChoicesMade * Definition.PowerInterval
            : HasNextPowerChoice ? Definition.PowerDistances[ChoicesMade] : FinishDistance;
        public long GeneratedChunkCount => content?.GeneratedChunkCount ?? 0;
        public int LastChunkPattern => content?.LastChunkPattern ?? -1;
        public int CurrentChunkPattern => content?.PatternForDistance(Distance) ?? -1;
        public int PeakActiveItems => content?.PeakActiveItems ?? Items.Count;
        public int ContentRevision { get; private set; }
        public int Ducks, CoinCollections, Landings, Tricks, HazardClears, Combo, BestCombo;
        public MetroEndReason EndReason { get; private set; }
        public float GoalTarget => Definition.GoalTarget;
        public float GoalProgress
        {
            get
            {
                switch (Definition.Goal)
                {
                    case MetroCareerGoal.CoinCollections: return CoinCollections;
                    case MetroCareerGoal.HazardClears: return HazardClears;
                    case MetroCareerGoal.RoofDistance: return RoofDistance;
                    case MetroCareerGoal.WallRideDistance: return WallRideDistance;
                    case MetroCareerGoal.CleanManuals: return CleanManuals;
                    case MetroCareerGoal.PulseBest: return PulseBest;
                    default: return Distance;
                }
            }
        }
        public bool GoalCompleted => Mode != MetroMode.Endless && GoalProgress + .0001f >= GoalTarget;
        public int Stars => Mode != MetroMode.Career || !Won || !GoalCompleted ? 0 :
            1 + (HazardClears >= 2 && ShieldBlocks == 0 ? 1 + (CoinCollections >= Definition.StarCoinTarget ? 1 : 0) : 0);
        public event Action<MetroRunEvent> EventRaised;

        public MetroRun(MetroRoute route, MetroRunDefinition definition)
        {
            Route = route ?? throw new ArgumentNullException(nameof(route));
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (definition.Mode == MetroMode.Legacy)
            {
                for (int i = 0; i < route.items.Count; i++)
                {
                    var item = route.items[i].Copy(); item.templateIndex = i; item.instanceId = i + 1;
                    item.collected = item.passed = item.hit = false; Items.Add(item);
                }
                return;
            }
            content = new MetroRouteStream(definition, route);
            RefreshContent();
        }
        public bool RefreshContent()
        {
            if (content == null || !content.Refresh(Distance, Items)) return false;
            ContentRevision++;
            return true;
        }
        void Emit(MetroRunEventKind kind, int amount = 1, long itemId = 0)
        { ObserveMasteryEvent(kind,itemId); ObserveManualEvent(kind,itemId); ObservePursuitEvent(kind); ObserveCityTrickEvent(kind,itemId); EventRaised?.Invoke(new MetroRunEvent(kind, Distance, Time, amount, itemId)); }
        void RecordHazardPasses(float oldDistance, float oldX)
        {
            foreach (var item in Items)
            {
                if (item.passed || item.kind == ItemKind.Coin || item.kind == ItemKind.Power || item.kind == ItemKind.Platform || item.kind == ItemKind.GrindRail || item.kind == ItemKind.WallRide || item.kind == ItemKind.BranchDivider || MetroDynamicCatalog.IsDynamic(item.kind)) continue;
                float exit = item.z + item.length + .65f;
                if (Distance <= exit) continue;
                item.passed = true;
                // Only an exit plane actually crossed this step can create a clean-pass
                // event. A replay seek or joining the lane after the exit cannot farm it.
                if (oldDistance >= exit || Distance <= oldDistance) continue;
                float fraction = (exit - oldDistance) / (Distance - oldDistance);
                float crossingX = oldX + (X - oldX) * fraction;
                if (item.hit || Math.Abs(crossingX - item.lane) > .45f) continue;
                HazardClears++; Combo++; BestCombo = Math.Max(BestCombo, Combo);
                Emit(MetroRunEventKind.HazardCleared, 1, item.instanceId);
            }
        }
        void CompleteAtFinish()
        {
            CancelTransfer();
            InterruptCityTricks();
            InterruptGrind();
            InterruptWallRide();
            InterruptManual(MetroManualExit.Interrupted);
            Won = Mode != MetroMode.Career || GoalCompleted;
            FinishMastery(Won);
            EndReason = Won ? MetroEndReason.Completed : MetroEndReason.ObjectiveFailed;
            Reason = Won ? "İstasyon rotasını tamamladın." : "Bölüm hedefi eksik: " + Definition.ObjectiveLabel + ".";
            Phase = RunPhase.Result;
            Emit(MetroRunEventKind.Ended);
        }
        public void Abort()
        {
            if (Phase == RunPhase.Result || Phase == RunPhase.Ready) return;
            CancelTransfer();
            InterruptCityTricks();
            InterruptGrind();
            InterruptWallRide();
            InterruptManual(MetroManualExit.Interrupted);
            BreakPulse(MetroPulseBreak.Abandoned,true);
            Won = false; Reason = "Koşu sonlandırıldı."; EndReason = MetroEndReason.Abandoned;
            Phase = RunPhase.Result; Combo = 0; Emit(MetroRunEventKind.Ended);
        }
        public MetroRunSummary CreateSummary() => new MetroRunSummary
        {
            RunId = Id, DefinitionId = Definition.Id, Mode = Mode, CareerIndex = Definition.CareerIndex,
            Seed = Definition.Seed, Won = Won, EndReason = EndReason, Score = Score, Distance = Distance,
            Goal = Definition.Goal, GoalProgress = GoalProgress, GoalTarget = GoalTarget,
            GoalCompleted = GoalCompleted, Stars = Stars,
            Chips = Chips, ActiveTime = Time, Jumps = Jumps, Ducks = Ducks, CoinCollections = CoinCollections,
            Landings = Landings, Tricks = Tricks, HazardClears = HazardClears, Combo = Combo, BestCombo = BestCombo,
            RoofDistance = RoofDistance, MagnetCoins = MagnetCoins, BonusChips = BonusChips,
            ShieldBlocks = ShieldBlocks, Choices = ChoicesMade,
            GrindDistance = GrindDistance, GrindEntries = GrindEntries, CleanGrindLandings = CleanGrindLandings, GrindBonusScore = GrindBonusScore,
            PulseBest = PulseBest, PulseBonusScore = PulseBonusScore,
            WallRideDistance = WallRideDistance, WallRideEntries = WallRideEntries,
            CleanWallRideLandings = CleanWallRideLandings, WallRideBonusScore = WallRideBonusScore,
            ManualDistance = ManualDistance, ManualEntries = ManualEntries, CleanManuals = CleanManuals, ManualBonusScore = ManualBonusScore,
            City180Entries = City180Entries, CleanCity180s = CleanCity180s, BoardslideEntries = BoardslideEntries,
            CleanBoardslides = CleanBoardslides, CityTrickBonusScore = CityTrickBonusScore, BoardslideDistance = BoardslideDistance,
            TransferStarts = TransferStarts, TransferCatches = TransferCatches,
            CleanTransfers = CleanTransfers, TransferBonusScore = TransferBonusScore
        };
    }
}
