using System;

namespace G03.Core
{
    public enum MatchPhase { Career, Aiming, Flight, ShotResult, Summary, Interview }

    [Serializable]
    public sealed class CareerProfile
    {
        public int version = 1;
        public int matches, goals, coins, trust = 50;
        public string lastRewardId = "";
    }

    [Serializable]
    public sealed class SessionSnapshot
    {
        public int version = 1;
        public string matchId = "";
        public int phase, position, goals;
        public int outcome;
    }

    // The complete resumable unit is written together; no separate reward/save race.
    [Serializable]
    public sealed class SaveEnvelope
    {
        public int version = 1;
        public CareerProfile career = new CareerProfile();
        public SessionSnapshot session = new SessionSnapshot();
    }

    public sealed class CareerSession
    {
        public CareerProfile Career { get; private set; }
        public MatchPhase Phase { get; private set; }
        public ShotSimulation Shot { get; private set; }
        public int PositionIndex { get; private set; }
        public int Goals { get; private set; }
        public ShotOutcome LastOutcome { get; private set; }
        public string MatchId { get; private set; }
        public const int AppearanceReward = 100, GoalReward = 50;
        public const int TeamTrustBonus = 4, SponsorCoinsBonus = 75;
        public int MatchReward { get { return AppearanceReward + Goals * GoalReward; } }

        public CareerSession(CareerProfile career)
        {
            Career = career ?? new CareerProfile();
            Phase = MatchPhase.Career;
            MatchId = "";
        }

        public static Point2 OriginFor(int index) { return index == 0 ? new Point2(32, 8) : new Point2(52, 48); }

        public bool StartMatch()
        {
            if (Phase != MatchPhase.Career) return false;
            MatchId = Guid.NewGuid().ToString("N");
            PositionIndex = Goals = 0;
            BeginPosition();
            return true;
        }

        private void BeginPosition()
        {
            Shot = new ShotSimulation(OriginFor(PositionIndex));
            LastOutcome = ShotOutcome.None;
            Phase = MatchPhase.Aiming;
        }

        public bool Fire(Point2 pull)
        {
            if (Phase != MatchPhase.Aiming || !Shot.Fire(pull)) return false;
            Phase = MatchPhase.Flight;
            return true;
        }

        public void Advance(double elapsed)
        {
            if (Phase != MatchPhase.Aiming && Phase != MatchPhase.Flight) return;
            Shot.Advance(elapsed);
            if (Shot.Outcome == ShotOutcome.None) return;
            LastOutcome = Shot.Outcome;
            if (LastOutcome == ShotOutcome.Goal) Goals++;
            Phase = MatchPhase.ShotResult;
        }

        public bool ContinuePosition()
        {
            if (Phase != MatchPhase.ShotResult) return false;
            if (PositionIndex == 0) { PositionIndex = 1; BeginPosition(); }
            else Phase = MatchPhase.Summary;
            return true;
        }

        public bool OpenInterview()
        {
            if (Phase != MatchPhase.Summary) return false;
            Phase = MatchPhase.Interview;
            return true;
        }

        public bool FinishInterview(bool teamChoice)
        {
            if (Phase != MatchPhase.Interview || MatchId == Career.lastRewardId) return false;
            Career.matches++;
            Career.goals += Goals;
            Career.coins += MatchReward + (teamChoice ? 0 : SponsorCoinsBonus);
            if (teamChoice) Career.trust = Math.Min(100, Career.trust + TeamTrustBonus);
            Career.lastRewardId = MatchId;
            Phase = MatchPhase.Career;
            Shot = null;
            return true;
        }

        public SaveEnvelope Capture()
        {
            return new SaveEnvelope {
                career = Career,
                session = new SessionSnapshot {
                    matchId = MatchId, phase = (int)Phase, position = PositionIndex,
                    goals = Goals, outcome = (int)LastOutcome
                }
            };
        }

        public static bool IsValid(SaveEnvelope data)
        {
            if (data == null || data.version != 1 || data.career == null || data.session == null) return false;
            CareerProfile c = data.career;
            SessionSnapshot s = data.session;
            if (c.version != 1 || s.version != 1 || c.matches < 0 || c.goals < 0 ||
                c.matches > 1000000 || c.goals > c.matches * 2 || c.coins < 0 ||
                c.coins > 1000000000 || c.trust < 0 || c.trust > 100) return false;
            if (!Enum.IsDefined(typeof(MatchPhase), s.phase) || s.position < 0 || s.position > 1 ||
                s.goals < 0 || s.goals > s.position + 1 || !Enum.IsDefined(typeof(ShotOutcome), s.outcome)) return false;
            MatchPhase p = (MatchPhase)s.phase;
            if (p != MatchPhase.Career && (String.IsNullOrEmpty(s.matchId) || s.matchId == c.lastRewardId)) return false;
            if ((p == MatchPhase.Summary || p == MatchPhase.Interview) && s.position != 1) return false;
            if (p == MatchPhase.ShotResult && s.outcome == (int)ShotOutcome.None) return false;
            if ((p == MatchPhase.Aiming || p == MatchPhase.Flight) && (s.outcome != 0 || s.goals > s.position)) return false;
            return true;
        }

        public static CareerSession Restore(SaveEnvelope data)
        {
            if (!IsValid(data)) throw new ArgumentException("Invalid or unsupported save.");
            var session = new CareerSession(data.career) {
                MatchId = data.session.matchId, PositionIndex = data.session.position,
                Goals = data.session.goals, Phase = (MatchPhase)data.session.phase,
                LastOutcome = (ShotOutcome)data.session.outcome
            };
            // An interrupted uncommitted shot replays from its initial position, never as an invented result.
            if (session.Phase == MatchPhase.Aiming || session.Phase == MatchPhase.Flight) session.BeginPosition();
            return session;
        }
    }
}
