using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroManualExit { None, Release, DistanceLimit, Jump, LaneExit, Duck, Impact, FocusLost, Interrupted }

    // Rules only. A hold gesture/keyboard adapter owns intent; this class owns eligibility.
    public sealed partial class MetroRun
    {
        public const float ManualEntryWindow = 1.2f, MinimumManualDistance = 3f, MaximumManualDistance = 20f;
        public const int CleanManualScore = 20;
        public bool Manualing { get; private set; }
        public float ManualDistance { get; private set; }
        public float CurrentManualDistance { get; private set; }
        public int ManualEntries { get; private set; }
        public int CleanManuals { get; private set; }
        public int ManualBonusScore { get; private set; }
        public MetroManualExit LastManualExit { get; private set; }
        public float ManualEntryRemaining => manualEligible ? Mathf.Max(0, manualEntryDeadline - Time) : 0;
        public bool ManualAvailable => Mode != MetroMode.Legacy && !TransferActive && manualEligible && Time <= manualEntryDeadline &&
            Phase == RunPhase.Running && Grounded && !Grinding && !WallRiding && DuckRemaining <= 0 &&
            Mathf.Abs(X - Target) <= .001f;
        bool manualEligible, manualAwardPending;
        float manualEntryDeadline;
        long manualSourceId, pendingManualSource;

        // Called only after the entire landing step's collision checks have passed.
        void GrantManualWindow(long sourceId)
        {
            if (Mode == MetroMode.Legacy || TransferActive || Phase != RunPhase.Running || !Grounded || Grinding || WallRiding) return;
            manualEligible = true; manualEntryDeadline = Time + ManualEntryWindow; manualSourceId = sourceId;
        }
        void ObserveManualEvent(MetroRunEventKind kind, long itemId)
        {
            if (kind == MetroRunEventKind.GrindLanded || kind == MetroRunEventKind.WallRideLanded)
                GrantManualWindow(itemId);
            else if (kind == MetroRunEventKind.Jump) InterruptManual(MetroManualExit.Jump);
            else if (kind == MetroRunEventKind.Duck) InterruptManual(MetroManualExit.Duck);
            else if (kind == MetroRunEventKind.GrindStarted || kind == MetroRunEventKind.WallRideStarted)
                InterruptManual(MetroManualExit.Interrupted);
        }
        public bool BeginManual()
        {
            if (Manualing || !ManualAvailable || manualAwardPending) return false;
            manualEligible = false; Manualing = true; CurrentManualDistance = 0;
            ManualEntries++; LastManualExit = MetroManualExit.None;
            Emit(MetroRunEventKind.ManualStarted, 1, manualSourceId);
            return true;
        }
        public void EndManual(MetroManualExit reason = MetroManualExit.Release)
        {
            bool deliberate = reason == MetroManualExit.Release || reason == MetroManualExit.DistanceLimit;
            if (!Manualing)
            {
                // A cancellation between release and the next simulation step also
                // cancels that release's staged reward.
                if (!deliberate) { manualEligible = manualAwardPending = false; pendingManualSource = 0; }
                return;
            }
            Manualing = false; LastManualExit = reason;
            manualAwardPending = deliberate && CurrentManualDistance + .0001f >= MinimumManualDistance;
            pendingManualSource = manualAwardPending ? manualSourceId : 0;
            Emit(MetroRunEventKind.ManualEnded, (int)reason, manualSourceId);
        }
        void InterruptManual(MetroManualExit reason)
        {
            EndManual(reason);
            manualEligible = manualAwardPending = false; pendingManualSource = 0;
        }
        void AdvanceManual(float distanceDelta)
        {
            if (TransferActive || !Grounded || Grinding || WallRiding)
            { InterruptManual(MetroManualExit.Interrupted); return; }
            if (!Manualing) return;
            if (Phase != RunPhase.Running || !Grounded || Grinding || WallRiding || DuckRemaining > 0 ||
                Mathf.Abs(X - Target) > .001f)
            { InterruptManual(MetroManualExit.Interrupted); return; }
            float added = Mathf.Clamp(distanceDelta, 0, Mathf.Max(0, MaximumManualDistance - CurrentManualDistance));
            CurrentManualDistance += added; ManualDistance += added;
            if (CurrentManualDistance + .0001f >= MaximumManualDistance) EndManual(MetroManualExit.DistanceLimit);
        }
        void ConfirmManualAward()
        {
            if (!manualAwardPending) return;
            long source = pendingManualSource;
            manualAwardPending = false; pendingManualSource = 0;
            if (Phase != RunPhase.Running || !Grounded || Grinding || WallRiding ||
                Mathf.Abs(X - Target) > .12f) return;
            CleanManuals++;
            ManualBonusScore = (int)Math.Min(int.MaxValue, (long)ManualBonusScore + CleanManualScore);
            Emit(MetroRunEventKind.ManualCompleted, CleanManualScore, source);
        }
    }
}
