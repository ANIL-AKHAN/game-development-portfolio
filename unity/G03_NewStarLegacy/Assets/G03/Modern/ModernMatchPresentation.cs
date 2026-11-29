using System;

namespace G03.Modern
{
    // Presentation data is a snapshot: advancing the career must not rewrite a played fixture.
    public sealed class ModernMatchPresentationContext
    {
        public readonly string Mode, Club, Opponent, Objective;
        public readonly int Week, ShirtNumber, ClubId, Wallet;
        public readonly WeatherKind Weather;
        public readonly ModernMatchRole Role;
        public ModernMatchPresentationContext(ModernProfile owner, string mode, string opponent, WeatherKind weather, string objective,ModernMatchRole role=ModernMatchRole.None)
        {
            Mode=mode;Club=ModernPlayerDevelopment.Club(owner);Opponent=opponent??"";Weather=weather;
            Objective=objective??"";Week=ModernCareer.Week(owner);ShirtNumber=owner.shirtNumber;ClubId=owner.clubId;Wallet=owner.coins;Role=role;
        }
        private ModernMatchPresentationContext(ModernMatchPresentationContext source,ModernMatchRole role)
        {Mode=source.Mode;Club=source.Club;Opponent=source.Opponent;Objective=source.Objective;Week=source.Week;ShirtNumber=source.ShirtNumber;ClubId=source.ClubId;Wallet=source.Wallet;Weather=source.Weather;Role=role;}
        public ModernMatchPresentationContext WithRole(ModernMatchRole role)=>new ModernMatchPresentationContext(this,role);
    }

    [Serializable]
    public sealed class ModernPresentationResult
    {
        public string matchId="", mode="", club="", opponent="", feedback="";
        public int week, weather, home, away, goals, passes, wonBalls, reward, shirtNumber=10, clubId;
        public double rating;
        public int matchRole;
        public ModernPositionAnalysis[] positionAnalyses;
        public static ModernPresentationResult Create(ModernMatch match, ModernMatchPresentationContext context, string mode)
        {
            return new ModernPresentationResult{matchId=match.MatchId,mode=mode,club=context==null?ModernPlayerDevelopment.Club(match.Profile):context.Club,
                opponent=context==null?ModernCareer.Opponent(match.Profile):context.Opponent,week=context==null?ModernCareer.Week(match.Profile):context.Week,
                weather=(int)match.Weather,home=match.TeamHomeScore,away=match.OpponentGoals,goals=match.Goals,passes=match.CompletedPasses,
                wonBalls=match.WonBalls,rating=match.PlayerRating,reward=mode=="LİG"?match.Reward:0,shirtNumber=match.Profile.shirtNumber,clubId=match.Profile.clubId,positionAnalyses=match.PositionAnalyses,matchRole=(int)match.ActiveRole,
                feedback=String.IsNullOrEmpty(match.CoachFeedback)?(match.Goals>0?"Bitiriciliğin fark yarattı. Sıradaki maça aynı odakla hazırlan.":"Bir sonraki pozisyon için ilk kontrolünü ve pas seçimini çalış."):match.CoachFeedback};
        }
        public static bool Valid(ModernPresentationResult r)
        {
            return r!=null&&!String.IsNullOrEmpty(r.matchId)&&r.matchId.Length<=80&&(r.mode=="LİG"||r.mode=="KUPA"||r.mode=="ANTRENMAN"||r.mode=="MEYDAN OKUMA")&&
                !String.IsNullOrEmpty(r.club)&&r.club.Length<=100&&!String.IsNullOrEmpty(r.opponent)&&r.opponent.Length<=120&&r.week>=1&&r.week<=8&&
                r.weather>=0&&r.weather<4&&r.home>=0&&r.home<=20&&r.away>=0&&r.away<=20&&r.goals>=0&&r.goals<=2&&r.passes>=0&&r.passes<=4&&r.wonBalls>=0&&r.wonBalls<=3&&
                !Double.IsNaN(r.rating)&&!Double.IsInfinity(r.rating)&&r.rating>=0&&r.rating<=10&&r.reward>=0&&r.reward<=1000000000&&r.shirtNumber>=1&&r.shirtNumber<=99&&r.clubId>=0&&r.clubId<=1&&
                r.feedback!=null&&r.feedback.Length<=600&&ModernPositionAnalysis.ValidArray(r.positionAnalyses)&&r.matchRole>=0&&r.matchRole<=3;
        }
    }
    public sealed partial class ModernRecord { public ModernPresentationResult presentationResult; }
    public sealed partial class ModernMatch
    {
        public ModernPresentationResult LastPresentationResult {get;set;}
    }
}
