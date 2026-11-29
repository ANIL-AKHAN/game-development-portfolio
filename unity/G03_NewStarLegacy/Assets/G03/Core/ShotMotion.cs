using System;

namespace G03.Core
{
    public struct ShotVisualState
    {
        public int playerFrame, keeperFrame;
        public double approach, dive, recovery;
        public bool diveVisible, willSave;
        public Point2 keeperStart, keeperTarget;
    }

    // Deterministic presentation samples. It never awards a goal or changes a collision.
    public static class ShotMotion
    {
        public const double KeeperLead = .34;
        public static int RunFrame(double seconds) { return 1 + ((int)Math.Floor(seconds * 11) % 3 + 3) % 3; }
        public static double Clamp(double value, double min, double max) { return Math.Max(min, Math.Min(max, value)); }
        public static double Smooth(double value) { double p = Clamp(value, 0, 1); return p * p * (3 - 2 * p); }

        public static bool GoalArrival(ShotSimulation shot, out double time, out double targetY)
        {
            time = targetY = 0;
            if (shot == null || !shot.Fired || shot.Velocity.x <= 0) return false;
            double travel = (ShotSimulation.GoalX - shot.Origin.x) / shot.Velocity.x;
            if (travel > ShotSimulation.MaxFlightSeconds) return false;
            targetY = shot.Origin.y + shot.Velocity.y * travel;
            if (targetY <= ShotSimulation.GoalBottom || targetY >= ShotSimulation.GoalTop) return false;
            time = shot.FiredAt + ShotSimulation.StrikeDelay + travel;
            return true;
        }

        public static ShotVisualState Sample(ShotSimulation shot, double resultAge)
        {
            var state = new ShotVisualState();
            if (shot == null) return state;
            double elapsed = shot.ShotElapsed + Math.Max(0, resultAge);
            if (shot.Fired)
            {
                state.approach = Smooth(elapsed / .28);
                state.playerFrame = elapsed < .28 ? RunFrame(elapsed) : elapsed < .5 ? 4 :
                    elapsed < .62 ? 5 : elapsed < .8 ? 6 : elapsed < 1.02 ? 7 : 0;
            }
            state.keeperStart = new Point2(ShotSimulation.GoalX, ShotSimulation.KeeperY(shot.Time));
            state.keeperTarget = state.keeperStart;
            state.keeperFrame = shot.Fired && shot.ShotElapsed < ShotSimulation.StrikeDelay ? 4 : RunFrame(shot.Time);
            double impactTime, targetY;
            if (!GoalArrival(shot, out impactTime, out targetY)) return state;
            double anchorY = ShotSimulation.KeeperY(impactTime);
            state.willSave = Math.Abs(targetY - anchorY) <= 3.2;
            double remaining = impactTime - shot.Time;
            if (remaining > KeeperLead) return state;
            state.keeperStart = new Point2(ShotSimulation.GoalX, ShotSimulation.KeeperY(impactTime - KeeperLead));
            // A miss stays short of the ball; a catch reaches its real contact point.
            double reachY = state.willSave ? targetY : anchorY + Clamp(targetY - anchorY, -3.2, 3.2);
            state.keeperTarget = new Point2(ShotSimulation.GoalX, reachY);
            state.dive = Smooth(1 - remaining / KeeperLead);
            state.recovery = shot.Outcome != ShotOutcome.None ? Smooth((resultAge - .45) / .7) : 0;
            state.diveVisible = state.dive > .12 && state.recovery < .8;
            state.keeperFrame = state.diveVisible ? state.dive < .88 ? 5 : 6 : state.recovery > 0 && state.recovery < 1 ? 7 : 0;
            return state;
        }
    }
}
