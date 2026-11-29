using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroPulseAction { HazardClear, TrickLanding, GrindLanding, WallRideLanding, ManualCompleted, City180Landing, BoardslideLanding, TransferLanding }
    public enum MetroPulseBreak { Timeout, Impact, UnbalancedLanding, Abandoned, Failed }

    // Active-clock scoring, kept separate from the older clean-hazard mission counters.
    public sealed partial class MetroRun
    {
        public const float PulseWindowSeconds = 5f;
        public const int PulseActionBaseScore = 10, PulseMaxMultiplier = 4;
        public int PulseChain { get; private set; }
        public int PulseBest { get; private set; }
        public int PulseBonusScore { get; private set; }
        public int PulseMultiplier => PulseChain <= 0 ? 1 : Math.Min(PulseMaxMultiplier, 1 + (PulseChain - 1) / 2);
        public float PulseTimeRemaining => PulseChain > 0 ? Mathf.Max(0, pulseDeadline - Time) : 0;
        public int PulseLastAward { get; private set; }
        public float PulseLastActionTime { get; private set; } = -10;
        public MetroPulseAction PulseLastAction { get; private set; }
        float pulseDeadline;
        bool pulseInterruptedThisStep, pulseJumpInFlight, pulseAirRisk;
        bool pulseTrickLanded, pulseAnyLanding, pulseLandingBalanced;
        long pulseDeparturePlatform, pulseLandingPlatform;
        struct PendingPulse { public MetroPulseAction Kind; public long ItemId; }
        // Covers the validated 96-item live window plus landing events without a
        // growing per-run ledger. Only the occupied prefix is read or cleared.
        readonly PendingPulse[] pulsePending = new PendingPulse[128];
        int pulsePendingCount;

        long PulsePlatformAt(float x, float z)
        {
            SurfaceAt(x, z, out _, out _, out int index);
            return index >= 0 && index < Items.Count && Items[index].kind == ItemKind.Platform ? Items[index].instanceId : 0;
        }
        void BeginMasteryStep()
        {
            pulseInterruptedThisStep = false; pulsePendingCount = 0;
            pulseTrickLanded = pulseAnyLanding = false;
        }
        void AdvanceMasteryClock()
        {
            if (Mode != MetroMode.Legacy && PulseChain > 0 && Time > pulseDeadline + .0001f)
                BreakPulse(MetroPulseBreak.Timeout, false);
        }
        void ObserveMasteryEvent(MetroRunEventKind kind, long itemId)
        {
            if (Mode == MetroMode.Legacy) return;
            switch (kind)
            {
                case MetroRunEventKind.Jump:
                    pulseJumpInFlight = true; pulseAirRisk = false;
                    pulseDeparturePlatform = PulsePlatformAt(X, Distance);
                    break;
                case MetroRunEventKind.WallRideStarted:
                case MetroRunEventKind.GrindStarted:
                    pulseJumpInFlight = pulseAirRisk = false;
                    break;
                case MetroRunEventKind.HazardCleared:
                    // Flight stays live until this step commits its landing, so a
                    // safe hazard exit and landing in the same step remain eligible.
                    if (pulseJumpInFlight) pulseAirRisk = true;
                    QueuePulse(MetroPulseAction.HazardClear, itemId);
                    break;
                case MetroRunEventKind.TrickLanded:
                    pulseTrickLanded = true; pulseLandingPlatform = itemId;
                    break;
                case MetroRunEventKind.Land:
                    pulseAnyLanding = true;
                    pulseLandingBalanced = Mathf.Abs(X - Target) <= .12f && VelocityY >= -Route.jumpSpeed * 1.4f;
                    break;
                case MetroRunEventKind.ManualCompleted:
                    QueuePulse(MetroPulseAction.ManualCompleted, itemId);
                    break;
                case MetroRunEventKind.WallRideLanded:
                    QueuePulse(MetroPulseAction.WallRideLanding, itemId);
                    break;
                case MetroRunEventKind.GrindLanded:
                    QueuePulse(MetroPulseAction.GrindLanding, itemId);
                    break;
                case MetroRunEventKind.TransferLanded:
                    QueuePulse(MetroPulseAction.TransferLanding, itemId);
                    break;
            }
        }
        void QueuePulse(MetroPulseAction kind, long itemId)
        {
            if (Mode == MetroMode.Legacy || pulseInterruptedThisStep) return;
            for (int i = 0; i < pulsePendingCount; i++)
                if (pulsePending[i].Kind == kind && pulsePending[i].ItemId == itemId) return;
            if (pulsePendingCount == pulsePending.Length) return;
            pulsePending[pulsePendingCount++] = new PendingPulse { Kind = kind, ItemId = itemId };
        }
        void CommitMasteryActions()
        {
            if (Mode == MetroMode.Legacy) return;
            if (pulseAnyLanding && !pulseLandingBalanced)
            { BreakPulse(MetroPulseBreak.UnbalancedLanding, true); return; }
            bool changedPlatform = pulseDeparturePlatform != pulseLandingPlatform &&
                                   (pulseDeparturePlatform > 0 || pulseLandingPlatform > 0);
            if (pulseTrickLanded && pulseJumpInFlight && (pulseAirRisk || changedPlatform))
            {
                QueuePulse(MetroPulseAction.TrickLanding, pulseLandingPlatform);
                if (!pulseInterruptedThisStep && Phase == RunPhase.Running) GrantManualWindow(pulseLandingPlatform);
            }
            if (!pulseInterruptedThisStep && Phase == RunPhase.Running)
            {
                for (int i = 0; i < pulsePendingCount; i++)
                {
                    PulseChain = (int)Math.Min(int.MaxValue, (long)PulseChain + 1);
                    PulseBest = Math.Max(PulseBest, PulseChain);
                    PulseLastAward = PulseActionBaseScore * PulseMultiplier;
                    PulseBonusScore = (int)Math.Min(int.MaxValue, (long)PulseBonusScore + PulseLastAward);
                    PulseLastActionTime = Time; PulseLastAction = pulsePending[i].Kind;
                    pulseDeadline = Time + PulseWindowSeconds;
                    Emit(MetroRunEventKind.PulseChanged, PulseLastAward, pulsePending[i].ItemId);
                }
            }
            pulsePendingCount = 0;
            if (pulseAnyLanding) pulseJumpInFlight = pulseAirRisk = false;
            pulseTrickLanded = pulseAnyLanding = false;
        }
        void BreakPulse(MetroPulseBreak reason, bool interrupted)
        {
            if (Mode == MetroMode.Legacy) return;
            bool hadChain = PulseChain > 0;
            PulseChain = 0; pulseDeadline = 0; PulseLastAward = 0;
            if (interrupted)
            {
                pulseInterruptedThisStep = true; pulsePendingCount = 0;
                pulseJumpInFlight = pulseAirRisk = pulseTrickLanded = pulseAnyLanding = false;
            }
            if (hadChain) Emit(MetroRunEventKind.PulseBroken, (int)reason);
        }
        void FinishMastery(bool won)
        {
            if (!won) BreakPulse(MetroPulseBreak.Failed, true);
            pulsePendingCount = 0; pulseJumpInFlight = pulseAirRisk = pulseTrickLanded = pulseAnyLanding = false;
        }
    }
}
