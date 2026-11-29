using System;

namespace G03.Core
{
    [Serializable]
    public struct Point2
    {
        public double x, y;
        public Point2(double x, double y) { this.x = x; this.y = y; }
        public double Length { get { return Math.Sqrt(x * x + y * y); } }
        public static Point2 operator +(Point2 a, Point2 b) { return new Point2(a.x + b.x, a.y + b.y); }
        public static Point2 operator -(Point2 a, Point2 b) { return new Point2(a.x - b.x, a.y - b.y); }
        public static Point2 operator *(Point2 a, double b) { return new Point2(a.x * b, a.y * b); }
    }

    public enum ShotOutcome { None, Goal, Saved, Wide, Timeout }

    // Ground-plane first slice. Render projection never participates in the rules.
    public sealed class ShotSimulation
    {
        public const double StepSeconds = 1.0 / 120.0;
        public const double StrikeDelay = .5;
        public const double GoalX = 94, GoalBottom = 22, GoalTop = 42;
        public const double MaxFlightSeconds = 6, AimSeconds = 15;
        public Point2 Position { get; private set; }
        public Point2 Origin { get; private set; }
        public Point2 Velocity { get; private set; }
        public ShotOutcome Outcome { get; private set; }
        public double Time { get; private set; }
        public bool Fired { get; private set; }
        public double Power { get; private set; }
        public double FiredAt { get; private set; }
        public double ShotElapsed { get { return Fired ? Time - FiredAt : 0; } }
        public double FlightTime { get { return Math.Max(0, ShotElapsed - StrikeDelay); } }
        public string Reason { get; private set; }
        private double accumulator;

        public ShotSimulation(Point2 origin)
        {
            if (!Finite(origin.x) || !Finite(origin.y) || origin.x < 0 || origin.x >= GoalX || origin.y < 0 || origin.y > 64)
                throw new ArgumentOutOfRangeException("origin");
            Origin = Position = origin;
            Reason = "Nişan almak için topu geri çek.";
        }

        public static double KeeperY(double seconds) { return 32 + Math.Sin(seconds * 1.7) * 5; }
        public static double PowerFromPull(Point2 pull) { return Math.Min(1, pull.Length / 24); }
        public static bool Finite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }

        public bool Fire(Point2 pull)
        {
            if (Fired || Outcome != ShotOutcome.None) return false;
            double length = pull.Length;
            if (!Finite(length) || length < 1.2)
            {
                Reason = "Biraz daha geri çek; kısa dokunuş şut sayılmaz.";
                return false;
            }
            Power = PowerFromPull(pull);
            Velocity = pull * (-(18 + Power * 24) / length);
            Fired = true;
            FiredAt = Time;
            Reason = "Vuruş hazırlanıyor.";
            return true;
        }

        // Accumulator carries fractional time across frames: render Hz cannot change the result.
        public void Advance(double elapsed)
        {
            if (!Finite(elapsed) || elapsed < 0) throw new ArgumentOutOfRangeException("elapsed");
            if (Outcome != ShotOutcome.None) return;
            accumulator += elapsed;
            while (accumulator + 1e-10 >= StepSeconds && Outcome == ShotOutcome.None)
            {
                accumulator -= StepSeconds;
                Tick();
            }
        }

        private void Tick()
        {
            double previousTime = Time;
            Time += StepSeconds;
            if (!Fired)
            {
                if (Time + 1e-9 >= AimSeconds) Resolve(ShotOutcome.Timeout, "Şut süresi doldu.");
                return;
            }
            // The ball stays on the ground until the animated boot contacts it.
            if (ShotElapsed <= StrikeDelay + 1e-9) return;
            Reason = "Top oyunda.";
            Point2 before = Position;
            Point2 after = before + Velocity * StepSeconds;
            // Earliest segment crossing wins, even for sideways and backward shots.
            double hit = 2;
            int boundary = 0;
            CheckBoundary(before.x, after.x, GoalX, 1, ref hit, ref boundary);
            CheckBoundary(before.x, after.x, 0, 2, ref hit, ref boundary);
            CheckBoundary(before.y, after.y, 0, 3, ref hit, ref boundary);
            CheckBoundary(before.y, after.y, 64, 4, ref hit, ref boundary);
            if (hit <= 1)
            {
                Position = before + (after - before) * hit;
                Time = previousTime + StepSeconds * hit;
                if (boundary != 1 || Position.y <= GoalBottom || Position.y >= GoalTop)
                    Resolve(ShotOutcome.Wide, "Aut: top kale çerçevesinin dışına çıktı.");
                else if (Math.Abs(Position.y - KeeperY(Time)) <= 3.2)
                    Resolve(ShotOutcome.Saved, "Kurtarış: kaleci şut çizgisine yetişti.");
                else Resolve(ShotOutcome.Goal, "Gol! Top kalecinin erişemediği köşede.");
                return;
            }
            Position = after;
            // Flight limit is measured from firing, not time spent aiming.
            if (FlightTime + 1e-9 >= MaxFlightSeconds)
                Resolve(ShotOutcome.Timeout, "Top durduruldu: pozisyon süresi doldu.");
        }

        private static void CheckBoundary(double before, double after, double line, int id, ref double best, ref int boundary)
        {
            if (Math.Abs(after - before) < 1e-12) return;
            double ratio = (line - before) / (after - before);
            if (ratio >= 0 && ratio <= 1 && ratio < best) { best = ratio; boundary = id; }
        }

        private void Resolve(ShotOutcome result, string reason)
        {
            if (Outcome != ShotOutcome.None) return;
            Outcome = result;
            Reason = reason;
        }
    }
}
