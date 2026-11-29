using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroTransferState { None, Armed, RailAttached, AwaitFloor, LandingCandidate }

    // One explicitly linked wall -> physical flight -> rail -> floor token.
    // Presentation, input adapters and persistence never determine payment.
    public sealed partial class MetroRun
    {
        public const int CleanTransferScore = 60;
        public MetroTransferState TransferState { get; private set; }
        public bool TransferActive => TransferState != MetroTransferState.None;
        public bool TransferAirborne => TransferState == MetroTransferState.Armed;
        public bool TransferRailAttached => TransferState == MetroTransferState.RailAttached;
        public long TransferPairId { get; private set; }
        public long TransferSourceWallId { get; private set; }
        public long TransferTargetRailId { get; private set; }
        public int TransferSourceLane { get; private set; }
        public float TransferLaunchTime { get; private set; }
        public float TransferLaunchDistance { get; private set; }
        public float TransferProgress => TransferAirborne
            ? Mathf.Clamp01((Time - TransferLaunchTime) / Mathf.Max(.001f, transferFlightSeconds))
            : TransferRailAttached ? 1 : 0;
        public int TransferStarts { get; private set; }
        public int TransferCatches { get; private set; }
        public int CleanTransfers { get; private set; }
        public int TransferBonusScore { get; private set; }
        bool transferMovedInward;
        float transferFlightSeconds, transferTargetEnd, transferExitTime;

        // Called only for an accepted ordinary Jump, before ending wall contact.
        bool TryArmTransfer()
        {
            if (Mode == MetroMode.Legacy || Definition.RouteRevision != 3 || Phase != RunPhase.Running || !WallRiding ||
                TransferActive || CurrentWallRideDistance + .0001f < MinimumCleanWallRideDistance ||
                Route.gravity <= 0 || Route.jumpSpeed <= 0) return false;
            RouteItem source = null;
            foreach (var item in Items)
                if (item.kind == ItemKind.WallRide && item.instanceId == WallRideId)
                { source = item; break; }
            if (source == null || source.transferPairId <= 0 ||
                Distance < source.transferLaunchStart - .0001f || Distance > source.transferLaunchEnd + .0001f ||
                !MetroTransferChunks.TryFindTarget(Items, source, out var target)) return false;
            TransferState = MetroTransferState.Armed;
            TransferPairId = source.transferPairId;
            TransferSourceWallId = source.instanceId;
            TransferTargetRailId = target.instanceId;
            TransferSourceLane = source.lane;
            TransferLaunchTime = Time; TransferLaunchDistance = Distance;
            transferMovedInward = false; transferTargetEnd = target.z + target.length;
            float discriminant = Route.jumpSpeed * Route.jumpSpeed + 2 * Route.gravity * (source.height - target.height);
            transferFlightSeconds = (Route.jumpSpeed + Mathf.Sqrt(Mathf.Max(0, discriminant))) / Route.gravity;
            transferExitTime = 0;
            TransferStarts = (int)Math.Min(int.MaxValue, (long)TransferStarts + 1);
            InterruptCityTricks(); InterruptManual(MetroManualExit.Interrupted);
            Emit(MetroRunEventKind.TransferStarted, 1, TransferSourceWallId);
            return true;
        }

        // The one accepted inward lane change is required; Jump never steers itself.
        void ObserveTransferMove(int next)
        {
            if (TransferState == MetroTransferState.Armed)
            {
                if (!transferMovedInward && next == 0 && Target == TransferSourceLane)
                    transferMovedInward = true;
                else CancelTransfer();
            }
            // EndGrind owns an attached token's exit before it suppresses the
            // normal rail award. Do not clear that ownership ahead of its hook.
            else if (TransferState == MetroTransferState.AwaitFloor || TransferState == MetroTransferState.LandingCandidate)
                CancelTransfer();
        }
        void ObserveRejectedTransferMove(int direction)
        {
            if (TransferState == MetroTransferState.Armed && Math.Sign(direction) != -TransferSourceLane)
                CancelTransfer();
        }

        // Invoked AFTER the normal descending-plane catch, never instead of it.
        void ObserveTransferRailCatch(RouteItem rail)
        {
            if (TransferState != MetroTransferState.Armed) return;
            if (!transferMovedInward || rail.instanceId != TransferTargetRailId ||
                rail.transferPairId != TransferPairId || rail.lane != 0)
            { CancelTransfer(); return; }
            pendingWallRide = landedWallRide = 0;
            pendingGrindRail = landedGrindRail = 0;
            TransferState = MetroTransferState.RailAttached;
            TransferCatches = (int)Math.Min(int.MaxValue, (long)TransferCatches + 1);
            Emit(MetroRunEventKind.TransferCaught, 1, rail.instanceId);
        }

        // Return true whenever this physical rail belonged to the transfer, even
        // on a failed exit: its old ordinary25 must never be resurrected.
        bool ObserveTransferRailExit(long rail, MetroGrindExit reason, bool canLandCleanly)
        {
            if (TransferState != MetroTransferState.RailAttached || rail != TransferTargetRailId) return false;
            if (reason == MetroGrindExit.RailEnd && canLandCleanly &&
                CurrentGrindDistance + .0001f >= MinimumCleanGrindDistance)
            { TransferState = MetroTransferState.AwaitFloor; transferExitTime = Time; }
            else CancelTransfer();
            return true;
        }

        void AdvanceTransfer()
        {
            if (TransferState == MetroTransferState.Armed &&
                (Time - TransferLaunchTime > transferFlightSeconds + .15f || Distance > transferTargetEnd + .001f))
                CancelTransfer();
            else if (TransferState == MetroTransferState.AwaitFloor && Time - transferExitTime > 2f)
                CancelTransfer();
        }

        // Land is not a reward boundary. All collision sweeps must still pass.
        void PrepareTransferLanding(int floorId)
        {
            if (!TransferActive) return;
            if (TransferState == MetroTransferState.AwaitFloor && floorId < 0 &&
                Phase == RunPhase.Running && Mathf.Abs(X - Target) <= .12f &&
                VelocityY >= -Route.jumpSpeed * 1.4f)
                TransferState = MetroTransferState.LandingCandidate;
            else CancelTransfer();
        }
        void ConfirmTransferLanding()
        {
            if (TransferState != MetroTransferState.LandingCandidate) return;
            long rail = TransferTargetRailId;
            bool clean = Phase == RunPhase.Running && Grounded && !Grinding && !WallRiding &&
                !pulseInterruptedThisStep && Mathf.Abs(X - Target) <= .12f;
            CancelTransfer();
            if (!clean) return;
            CleanTransfers = (int)Math.Min(int.MaxValue, (long)CleanTransfers + 1);
            TransferBonusScore = (int)Math.Min(int.MaxValue, (long)TransferBonusScore + CleanTransferScore);
            Emit(MetroRunEventKind.TransferLanded, CleanTransferScore, rail);
        }
        void CancelTransfer()
        {
            TransferState = MetroTransferState.None;
            TransferPairId = TransferSourceWallId = TransferTargetRailId = 0;
            TransferSourceLane = 0; TransferLaunchTime = TransferLaunchDistance = 0;
            transferFlightSeconds = transferTargetEnd = transferExitTime = 0;
            transferMovedInward = false;
        }
    }
}
