using System;
using System.Collections.Generic;
using G03.Core;

public static class G03CoreChecks
{
    private static readonly List<string> checks = new List<string>();
    private static void Expect(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
    }
    private static void Check(string name, Action action) { action(); checks.Add(name); }
    private static ShotSimulation Resolve(Point2 pull, double hz, Point2 origin)
    {
        var shot = new ShotSimulation(origin);
        shot.Fire(pull);
        for (int i = 0; i < hz * 22 && shot.Outcome == ShotOutcome.None; i++) shot.Advance(1 / hz);
        return shot;
    }
    private static CareerSession CompleteMatch()
    {
        var s = new CareerSession(new CareerProfile());
        s.StartMatch();
        s.Fire(new Point2(-24, -8)); s.Advance(8); s.ContinuePosition();
        s.Fire(new Point2(0, 24)); s.Advance(8); s.ContinuePosition();
        return s;
    }

    public static string[] Run()
    {
        checks.Clear();
        Check("No input ends in timeout exactly once", () => {
            var s = new CareerSession(new CareerProfile()); s.StartMatch(); s.Advance(16);
            Expect(s.Phase == MatchPhase.ShotResult && s.LastOutcome == ShotOutcome.Timeout, "idle result");
            s.Advance(100); Expect(s.Goals == 0 && s.PositionIndex == 0, "no implicit extra position");
        });
        Check("Zero / short / nonfinite pulls rejected without corrupting aim", () => {
            var shot = new ShotSimulation(new Point2(32, 8));
            Expect(!shot.Fire(new Point2()), "zero");
            Expect(!shot.Fire(new Point2(.1, .1)), "short");
            Expect(!shot.Fire(new Point2(double.NaN, 0)), "NaN");
            Expect(!shot.Fire(new Point2(double.PositiveInfinity, 0)), "Infinity");
            Expect(!shot.Fired && shot.Outcome == ShotOutcome.None, "still aiming");
            shot.Advance(16); Expect(shot.Outcome == ShotOutcome.Timeout, "invalid aim also expires");
        });
        Check("All directions terminate; results do not depend on 30/60/120 Hz", () => {
            var pulls = new[] { new Point2(-24,-8), new Point2(-24,-12), new Point2(24,0),
                new Point2(0,24), new Point2(0,-24), new Point2(-24,0), new Point2(20,-20), new Point2(-1.3,0) };
            foreach (Point2 pull in pulls)
            {
                var a = Resolve(pull, 30, new Point2(32, 8));
                foreach (double hz in new[] {60.0,120.0})
                {
                    var b = Resolve(pull, hz, new Point2(32, 8));
                    Expect(a.Outcome != ShotOutcome.None && a.Outcome == b.Outcome, "result at " + hz);
                    Expect((a.Position - b.Position).Length < 1e-7 && Math.Abs(a.Time - b.Time) < 1e-7, "trajectory at " + hz);
                }
            }
        });
        Check("All goal / save / wide outcomes reachable from actual player inputs", () => {
            bool goal = false, saved = false, wide = false;
            for (int y = 1; y < 64; y++)
            {
                var origin = new Point2(32, 8);
                Point2 toward = new Point2(94, y) - origin;
                var s = Resolve(toward * (-24 / toward.Length), 60, origin);
                goal |= s.Outcome == ShotOutcome.Goal;
                saved |= s.Outcome == ShotOutcome.Saved;
                wide |= s.Outcome == ShotOutcome.Wide;
            }
            Expect(goal && saved && wide, "reachable results");
        });
        Check("Deterministic randomized pulls: 1000 shots all finish and stay finite", () => {
            var random = new Random(603);
            for (int i = 0; i < 1000; i++)
            {
                Point2 pull = new Point2(random.NextDouble() * 100 - 50, random.NextDouble() * 100 - 50);
                var s = Resolve(pull, 60, CareerSession.OriginFor(i % 2));
                Expect(s.Outcome != ShotOutcome.None, "termination #" + i);
                Expect(ShotSimulation.Finite(s.Position.x) && ShotSimulation.Finite(s.Position.y), "finite #" + i);
                var outcome = s.Outcome; var position = s.Position;
                s.Advance(100); s.Fire(new Point2(-24,0));
                Expect(outcome == s.Outcome && (position - s.Position).Length == 0, "single result #" + i);
            }
        });
        Check("Late shot still receives full flight duration", () => {
            var shot = new ShotSimulation(new Point2(32, 8));
            shot.Advance(14.9); Expect(shot.Fire(new Point2(-1.3,0)), "late fire");
            shot.Advance(2); Expect(shot.Outcome != ShotOutcome.Timeout, "aim time is not flight time");
            shot.Advance(8); Expect(shot.Outcome != ShotOutcome.None, "eventual terminal result");
        });
        Check("Goal plane swept crossing uses keeper position at exact crossing time", () => {
            var shot = new ShotSimulation(new Point2(90,36));
            shot.Fire(new Point2(-24,0)); shot.Advance(1);
            Expect(shot.Outcome == ShotOutcome.Saved, "keeper covers center");
            Expect(Math.Abs(shot.Position.x - 94) < 1e-8, "exact goal plane");
        });
        Check("Two positions -> summary -> interview -> career; one reward only", () => {
            var s = CompleteMatch(); Expect(s.Phase == MatchPhase.Summary, "summary");
            int expectedReward = s.MatchReward;
            Expect(s.OpenInterview(), "interview");
            Expect(s.FinishInterview(false), "finish");
            Expect(!s.FinishInterview(false), "duplicate rejected");
            Expect(s.Career.matches == 1 && s.Career.coins == expectedReward + 75, "one exact reward");
            Expect(s.Career.goals == s.Goals, "career total");
            int coins = s.Career.coins, careerGoals = s.Career.goals;
            Expect(s.StartMatch() && s.Goals == 0 && s.PositionIndex == 0, "match resets");
            Expect(s.Career.coins == coins && s.Career.goals == careerGoals, "career preserved");
            Expect(!s.StartMatch(), "cannot restart active match");
        });
        Check("Team interview gives advertised trust; caps at 100", () => {
            var s = CompleteMatch(); s.Career.trust = 98;
            int reward = s.MatchReward;
            s.OpenInterview(); s.FinishInterview(true);
            Expect(s.Career.trust == 100 && s.Career.coins == reward, "trust capped / no sponsor bonus");
        });
        Check("Resume replays uncommitted flight but preserves committed results", () => {
            var s = new CareerSession(new CareerProfile()); s.StartMatch();
            s.Fire(new Point2(-24,-8)); s.Advance(.2);
            var resumed = CareerSession.Restore(s.Capture());
            Expect(resumed.Phase == MatchPhase.Aiming && !resumed.Shot.Fired && resumed.Goals == 0, "flight restart");
            Expect((resumed.Shot.Position - CareerSession.OriginFor(0)).Length == 0, "restart origin");
            s.Advance(8);
            resumed = CareerSession.Restore(s.Capture());
            Expect(resumed.Phase == MatchPhase.ShotResult && resumed.Goals == s.Goals && resumed.LastOutcome == s.LastOutcome, "committed result");
            resumed.ContinuePosition();
            Expect(resumed.PositionIndex == 1, "resume next position");
        });
        Check("Saved interview can finish once; finalized career restores without replay reward", () => {
            var s = CompleteMatch(); s.OpenInterview();
            var restored = CareerSession.Restore(s.Capture());
            Expect(restored.FinishInterview(false), "saved interview finish");
            int coins = restored.Career.coins;
            restored = CareerSession.Restore(restored.Capture());
            Expect(restored.Phase == MatchPhase.Career && !restored.FinishInterview(false), "already settled");
            Expect(restored.Career.coins == coins, "no repeat award");
        });
        Check("Malformed / future / impossible save states are rejected", () => {
            Expect(!CareerSession.IsValid(null), "null");
            var data = new SaveEnvelope(); data.version = 9; Expect(!CareerSession.IsValid(data), "future schema");
            data = new SaveEnvelope(); data.career.goals = 99; Expect(!CareerSession.IsValid(data), "impossible career goals");
            data = new SaveEnvelope(); data.session.phase = 100; Expect(!CareerSession.IsValid(data), "unknown phase");
            data = new SaveEnvelope(); data.session.phase = (int)MatchPhase.Summary; data.session.matchId = "x";
            Expect(!CareerSession.IsValid(data), "summary before second position");
            data = new SaveEnvelope(); data.session.phase = (int)MatchPhase.Flight; data.session.matchId = "paid";
            data.career.lastRewardId = "paid"; Expect(!CareerSession.IsValid(data), "settled active match");
        });
        Check("Negative and nonfinite elapsed time rejected", () => {
            foreach (double value in new[] {-1, double.NaN, double.PositiveInfinity})
            {
                bool caught = false;
                try { new ShotSimulation(new Point2(32,8)).Advance(value); } catch (ArgumentOutOfRangeException) { caught = true; }
                Expect(caught, "invalid elapsed time");
            }
        });
        Check("Run-up holds the ball until boot contact; release is single-use", () => {
            var shot = new ShotSimulation(new Point2(32,8));
            shot.Fire(new Point2(-24,-8));
            shot.Advance(.49);
            Expect((shot.Position - shot.Origin).Length == 0, "ball held through run-up");
            shot.Advance(.01);
            Expect((shot.Position - shot.Origin).Length == 0, "contact boundary");
            shot.Advance(ShotSimulation.StepSeconds);
            Expect((shot.Position - shot.Origin).Length > 0 && !shot.Fire(new Point2(-24,0)), "contact launches once");
        });
        Check("Player progresses from run to wind-up, contact, follow-through and idle", () => {
            var shot = new ShotSimulation(new Point2(32,8)); shot.Fire(new Point2(-24,-8));
            Expect(ShotMotion.Sample(shot,0).playerFrame >= 1 && ShotMotion.Sample(shot,0).playerFrame <= 3, "run");
            shot.Advance(.3); Expect(ShotMotion.Sample(shot,0).playerFrame == 4, "wind-up");
            shot.Advance(.2); Expect(ShotMotion.Sample(shot,0).playerFrame == 5, "contact");
            shot.Advance(.15); Expect(ShotMotion.Sample(shot,0).playerFrame == 6, "follow-through");
            shot.Advance(.2); Expect(ShotMotion.Sample(shot,0).playerFrame == 7, "recovery");
            shot.Advance(.3); Expect(ShotMotion.Sample(shot,0).playerFrame == 0, "idle after shot");
        });
        Check("Keeper catch reaches the real contact point, holds, then recovers", () => {
            var shot = new ShotSimulation(new Point2(90,36)); shot.Fire(new Point2(-24,0));
            double at, y; Expect(ShotMotion.GoalArrival(shot,out at,out y), "arrival prediction");
            shot.Advance(at - .1);
            var visual = ShotMotion.Sample(shot,0);
            Expect(visual.diveVisible && visual.willSave && visual.dive > .5, "anticipation");
            shot.Advance(.2); visual = ShotMotion.Sample(shot,0);
            Expect(shot.Outcome == ShotOutcome.Saved && (visual.keeperTarget - shot.Position).Length < 1e-7, "hands meet ball");
            Expect(ShotMotion.Sample(shot,.2).diveVisible, "hold catch");
            Expect(!ShotMotion.Sample(shot,1.2).diveVisible && ShotMotion.Sample(shot,1.2).recovery == 1, "recover");
        });
        Check("Keeper misses remain short of a goal; backward shots never trigger a save dive", () => {
            var shot = new ShotSimulation(new Point2(90,22.5)); shot.Fire(new Point2(-24,0)); shot.Advance(1);
            var visual = ShotMotion.Sample(shot,0);
            Expect(shot.Outcome == ShotOutcome.Goal && !visual.willSave && (visual.keeperTarget - shot.Position).Length > 1, "miss does not fake catch");
            shot = new ShotSimulation(new Point2(32,8)); shot.Fire(new Point2(24,0));
            Expect(!ShotMotion.Sample(shot,0).diveVisible, "no dive on backward shot");
        });
        Check("Animation sampling is time-based, deterministic and never mutates the simulation", () => {
            ShotVisualState? baseline = null;
            foreach (double hz in new[] {30.0,60.0,120.0})
            {
                var shot = new ShotSimulation(new Point2(32,8)); shot.Fire(new Point2(-24,-8));
                for (int i = 0; i < hz; i++) shot.Advance(1/hz);
                Point2 before = shot.Position; double time = shot.Time;
                var visual = ShotMotion.Sample(shot,0);
                Expect((before-shot.Position).Length == 0 && shot.Time == time, "read-only sample");
                if (baseline.HasValue) Expect(visual.playerFrame == baseline.Value.playerFrame && Math.Abs(visual.approach-baseline.Value.approach)<1e-8, "frame-rate independent animation");
                baseline = visual;
            }
        });
        Check("Receiving-player camera puts both starts below a centered horizontal goal", () => {
            for (int position = 0; position < 2; position++)
            {
                var ball = GoalCamera.Project(CareerSession.OriginFor(position), position);
                var left = GoalCamera.Project(new Point2(94,22),position);
                var right = GoalCamera.Project(new Point2(94,42),position);
                Expect(System.Math.Abs(ball.x-.5)<1e-9 && ball.y<.2, "ball bottom center");
                Expect(left.x<.5 && right.x>.5 && System.Math.Abs(left.y-right.y)<1e-9 && left.y>.75, "goal above and level");
                foreach(var world in new[]{CareerSession.OriginFor(position),new Point2(94,26),new Point2(78,42),new Point2(30,20)})
                    Expect((GoalCamera.Unproject(GoalCamera.Project(world,position),position)-world).Length<1e-7,"projection inverse preserves aim");
                var pull = GoalCamera.AimPull(GoalCamera.Unproject(new Point2(.5,-.02),position)-GoalCamera.Unproject(ball,position),position);
                Expect(ShotSimulation.PowerFromPull(pull)>.8,"full strength reachable with an on-screen downward pull");
                var shot = new ShotSimulation(CareerSession.OriginFor(position)); shot.Fire(pull);
                double arrival, target; Expect(ShotMotion.GoalArrival(shot,out arrival,out target) && System.Math.Abs(target-32)<1e-7,"straight downward gesture aims at goal center");
            }
        });
        return checks.ToArray();
    }
}
