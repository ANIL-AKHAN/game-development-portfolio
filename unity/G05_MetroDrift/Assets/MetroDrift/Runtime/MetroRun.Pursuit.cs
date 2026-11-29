using UnityEngine;

namespace MetroDrift
{
    // Deterministic visual pursuit pressure. It never changes collision or run results.
    public sealed partial class MetroRun
    {
        public const float InitialPursuitPressure = .45f, PursuitShieldPressure = .30f;
        public const float PursuitRecoveryPerMeter = .0035f, PursuitSkillRecovery = .12f;
        float pursuitPressure = InitialPursuitPressure, pursuitLastImpactTime = -1, pursuitClosestPressure = InitialPursuitPressure;
        public float PursuitPressure => Mode == MetroMode.Legacy ? 0 : pursuitPressure;
        public int PursuitWarningStage => Mode == MetroMode.Legacy ? 0 : pursuitPressure >= .70f ? 3 : pursuitPressure >= .35f ? 2 : 1;
        public float PursuitClosestPressure => Mode == MetroMode.Legacy ? 0 : pursuitClosestPressure;
        public float PursuitCleanDistance { get; private set; }
        public int PursuitShieldAlerts { get; private set; }
        public int PursuitSkillRecoveries { get; private set; }

        void ObservePursuitEvent(MetroRunEventKind kind)
        {
            if (Mode == MetroMode.Legacy) return;
            if (kind == MetroRunEventKind.ShieldBlocked)
            {
                // Emit has a single source in Hit after the shield is consumed.
                // No frame polling: one shield block produces exactly one approach.
                pursuitPressure = Mathf.Clamp01(pursuitPressure + PursuitShieldPressure);
                pursuitLastImpactTime = Time; PursuitShieldAlerts++;
                pursuitClosestPressure = Mathf.Max(pursuitClosestPressure, pursuitPressure);
            }
            else if (kind == MetroRunEventKind.PulseChanged &&
                     (PulseLastAction == MetroPulseAction.TrickLanding ||
                      PulseLastAction == MetroPulseAction.GrindLanding ||
                      PulseLastAction == MetroPulseAction.WallRideLanding ||
                      PulseLastAction == MetroPulseAction.ManualCompleted))
            {
                // Pulse commit already verified safe collision and balanced landing.
                // Empty flat jumps cannot reach these committed skill actions.
                if (pursuitPressure > 0) PursuitSkillRecoveries++;
                pursuitPressure = Mathf.Max(0, pursuitPressure - PursuitSkillRecovery);
            }
        }
        void AdvancePursuit(float distanceDelta)
        {
            if (Mode == MetroMode.Legacy || Phase != RunPhase.Running ||
                Time == pursuitLastImpactTime || distanceDelta <= 0) return;
            PursuitCleanDistance += distanceDelta;
            pursuitPressure = Mathf.Max(0, pursuitPressure - distanceDelta * PursuitRecoveryPerMeter);
        }
    }
}
