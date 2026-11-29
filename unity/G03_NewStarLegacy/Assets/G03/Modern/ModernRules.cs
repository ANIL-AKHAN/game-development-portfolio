using System;

namespace G03.Modern
{
    public enum WeatherKind { Sunny, Rain, Snow, Sunset }
    // These values are persisted in v2 saves. New phases MUST be appended.
    public enum ModernPhase { Home, Receive, Aim, Kick, Flight, Result, Defend, Summary, Contact, ReturnPass, Rebound }
    public static class MatchWeather
    {
        public static WeatherKind ForMatch(int matches) { return (WeatherKind)(Math.Max(0, matches) % 4); }
        public static string Name(WeatherKind kind) { return new[] { "Güneşli", "Yağmurlu gece", "Karlı gece", "Gün batımı" }[(int)kind]; }
        public static string Temperature(WeatherKind kind) { return new[] { "18°C", "11°C", "−2°C", "16°C" }[(int)kind]; }
        public static string Effect(WeatherKind kind) { return new[] { "Dengeli zemin · top normal hızda", "Islak zemin · top %8 daha hızlı", "Yumuşak kar · top %12 daha yavaş", "Dengeli zemin · top normal hızda" }[(int)kind]; }
        public static double Speed(WeatherKind kind) { return kind == WeatherKind.Rain ? 1.08 : kind == WeatherKind.Snow ? .88 : 1; }
        public static bool Night(WeatherKind kind) { return kind == WeatherKind.Rain || kind == WeatherKind.Snow; }
    }

    [Serializable]
    public sealed partial class ModernProfile
    {
        public int version = 2, matches, goals, coins = 250, trust = 50, chemistry = 54, focus = 50, followers = 120, outfit;
        public int lastMessageMatch = -1;
        public int lastSocialMatch = -1;
        public int socialChoice;
        public string lastReward = "";
    }

    [Serializable]
    public sealed partial class ModernRecord
    {
        public int version = 2, phase, position, homeGoals, awayGoals = 1, weather;
        public int schemaVersion, scenarioCatalogVersion, scenarioVersion, completedPasses, wonBalls;
        public string scenarioId = "", firstScenarioId = "", secondScenarioId = "", defenseScenarioId = "";
        public bool reboundUsed, isFixture, passCompleted;
        public ScenarioFixture fixture;
        public bool duo, defended;
        public string matchId = "", result = "";
        public ModernProfile profile = new ModernProfile();
    }

    // World units: x in [-1,1] across the pitch, z in [0,1] from striker to goal.
    // Presentation may ease and light this state, but cannot choose a goal/save.
    public sealed partial class ModernMatch
    {
        public ModernProfile Profile;
        public ModernPhase Phase { get; private set; }
        public WeatherKind Weather { get; private set; }
        public int Position { get; private set; }
        public int Goals { get; private set; }
        public int OpponentGoals { get; private set; }
        public string MatchId { get; private set; }
        public string Result { get; private set; }
        public bool Duo { get; private set; }
        public bool Defended { get; private set; }
        public bool Paused;
        public double Time { get; private set; }
        public double BallX { get; private set; }
        public double BallZ { get; private set; }
        public double KeeperX { get; private set; }
        public double TouchQuality { get; private set; }
        public double Power { get; private set; }
        public double TargetX { get; private set; }
        public double LaunchX { get; private set; }
        public double LaunchZ { get; private set; }
        public double KeeperVelocity { get; private set; }
        public double MotionTime { get; private set; }
        public double BallHeight { get; private set; }
        public double BallVelocityX { get { return vx; } }
        public double BallVelocityZ { get { return vz; } }
        public double BallVelocityY { get { return vy; } }
        public double Spin { get; private set; }
        public double ContactX { get; private set; }
        public double ContactY { get; private set; }
        public int BounceCount { get; private set; }
        public double TargetZ { get; private set; }
        public double ReceiveX { get; private set; }
        public double ReceiveZ { get; private set; }
        public double PlayerX { get; private set; }
        public double PlayerZ { get; private set; }
        public double PlayerVelocityX { get; private set; }
        public double PlayerVelocityZ { get; private set; }
        public double TeammateX { get; private set; }
        public double TeammateZ { get; private set; }
        public double TeammateVelocityX { get; private set; }
        public double TeammateVelocityZ { get; private set; }
        public double Defender1X { get; private set; }
        public double Defender1Z { get; private set; }
        public double Defender2X { get; private set; }
        public double Defender2Z { get; private set; }
        public double Defender1VelocityX { get; private set; }
        public double Defender1VelocityZ { get; private set; }
        public double Defender2VelocityX { get; private set; }
        public double Defender2VelocityZ { get; private set; }
        public bool Defender1Active { get; private set; }
        public bool Defender2Active { get; private set; }
        public double KeeperHeight { get; private set; }
        public bool KeeperDiving { get; private set; }
        public bool PassSelected { get; private set; }
        public bool PassCompleted { get; private set; }
        public bool Controlling { get { return controlElapsed < .14; } }
        public bool CanPass { get { return Phase == ModernPhase.Aim && !Controlling && !Dribbling && ScenarioId!="set-penalty" && (!PassCompleted || IsChainAttack && ChainPasses<2); } }
        public int Scenario { get; private set; }
        public string ScenarioName { get { return scenario == null ? "AÇIK OYUN" : scenario.Name; } }
        public string ScenarioId { get { return scenario == null ? "open-play" : scenario.Id; } }
        public int ScenarioVersion { get { return scenario == null ? 1 : scenario.Version; } }
        public string ScenarioObjective { get { return scenario == null ? "Boşluğu seç ve çerçeveyi bul." : scenario.Objective; } }
        public string ScenarioFailureHint { get { return scenario == null ? "Bir sonraki fırsatta boşluğu ara." : scenario.FailureHint; } }
        public int ScenarioMinute { get { int value=scenario == null ? 62 : scenario.Minute; return !IsFixture&&Profile.expansionEnabled?ModernExpansionCareer.ContextMinute(Profile,value):value; } }
        public RivalStyle OpponentStyle { get { return scenario == null ? RivalStyle.LineKeeper : scenario.Style; } }
        public bool IsFixture { get; private set; }
        public ScenarioFixture ActiveFixture { get; private set; }
        public int CompletedPasses { get; private set; }
        public int WonBalls { get; private set; }
        public double PlayerRating { get { return Clamp(5 + Goals*1.5 + CompletedPasses*.4 + WonBalls*.3 - OpponentGoals*.3, 0, 10); } }
        public double TouchWindow { get { return (Weather == WeatherKind.Rain ? .75 : Weather == WeatherKind.Snow ? .84 : .80) + (Clamp(Profile.focus,0,100)-50)*.002; } }
        public double TouchLeftX { get { return Clamp(ReceiveX-.23,-.78,.78); } }
        public double TouchRightX { get { return Clamp(ReceiveX+.23,-.78,.78); } }
        public double TouchLeftZ { get { return ReceiveZ; } }
        public double TouchRightZ { get { return ReceiveZ; } }
        public double TouchLeftClearance { get { return RunClearance(TouchLeftX,TouchLeftZ); } }
        public double TouchRightClearance { get { return RunClearance(TouchRightX,TouchRightZ); } }
        public int PreferredTouchSide { get { return TouchLeftClearance>=TouchRightClearance?-1:1; } }
        public double TouchEscapeQuality { get; private set; }
        public double DefenseDirectionX { get { return (scenario != null && scenario.Id == "cutback-clearance") || SimulationIndex%2==1 ? -.4472135955 : .4472135955; } }
        public double DefenseDirectionY { get { return -.894427191; } }
        public double DefenseQuality { get; private set; }
        private int SimulationIndex { get { return IsFixture && ActiveFixture!=null ? ActiveFixture.Seed : Profile.matches; } }
        private int OpponentExperience { get { return IsFixture ? SimulationIndex%16 : Profile.matches; } }
        public double AimDepth { get { return PassSelected ? TeammateZ : 1; } }
        public const double GoalHalfWidth = .65;
        public const double GoalHeight = .30;
        public const double KeeperAcceleration = 1.75;
        public bool CanPostSocial { get { return Phase == ModernPhase.Home && !Paused &&
            (Profile.socialChoice == 0 || Profile.lastSocialMatch < Profile.matches); } }
        public double Reaction { get { return Math.Max(.18, .38 - OpponentExperience * .008 + (OpponentStyle==RivalStyle.LineKeeper?.04:OpponentStyle==RivalStyle.Presser?-.025:0)); } }
        public double KeeperSpeed { get { return Math.Min(.66, .40 + OpponentExperience * .012); } }
        public int Reward { get { return 100 + Goals * 50 + (Defended ? 25 : 0); } }
        public bool OnPitch { get { return Phase != ModernPhase.Home && Phase != ModernPhase.Summary; } }
        private double accumulator, flightDuration, vx, vz, vy, keeperError, curve;
        private double incomingX, incomingZ, defenderBase1X, defenderBase1Z, defenderBase2X, defenderBase2Z;
        private double teammateBaseX, teammateBaseZ, returnX, returnZ, returnDuration, returnElapsed;
        private double keeperVerticalVelocity, flightElapsed, observedX, observedVx, observedVz, observedZ, observedHeight, observedVy, observeIn;
        private double oldDefender1X, oldDefender1Z, oldDefender2X, oldDefender2Z;
        private double controlElapsed = .14, controlStartX, controlStartZ, controlStartHeight, controlEndX, controlEndZ;
        private bool launchedPass;
        private ModernScenario scenario;
        private int scenarioCatalogVersion = 1;
        private string firstScenarioId, secondScenarioId, defenseScenarioId;
        partial void InitializeContent();
        partial void CompleteCareerMatch();
        partial void CompleteFixture();
        partial void CaptureContent(ModernRecord record);
        partial void RestoreContent(ModernRecord record);
        static partial void ValidateContent(ModernRecord record, ref bool valid);
        public const double Step = 1.0 / 120;
        public ModernMatch(ModernProfile profile = null)
        {
            Profile = profile ?? new ModernProfile();
            Phase = ModernPhase.Home;
            Weather = MatchWeather.ForMatch(Profile.matches);
            MatchId = ""; Result = "";
            InitializeContent();
        }
        public static double Clamp(double v, double low, double high) { return Math.Max(low, Math.Min(high, v)); }
        public bool Start()
        {
            if (Phase != ModernPhase.Home || Paused) return false;
            LockMatchRole();
            MatchId = Guid.NewGuid().ToString("N");
            Weather = MatchWeather.ForMatch(Profile.matches);
            IsFixture = false; ActiveFixture = null; scenarioCatalogVersion = 1;
            firstScenarioId = Profile.identityChosen && Profile.matches%3==0 ? ModernScenarioCatalog.DepthForMatch(Profile.matches).Id : ModernScenarioCatalog.AttackForMatch(Profile.matches,0).Id;
            secondScenarioId = ModernScenarioCatalog.AttackForMatch(Profile.matches,1).Id;
            if(Profile.expansionEnabled){firstScenarioId=ModernExpansionCareer.AttackId(Profile,0,firstScenarioId);secondScenarioId=ModernExpansionCareer.AttackId(Profile,1,secondScenarioId);}
            int startingAwayGoals=Profile.expansionEnabled?ModernExpansionCareer.ContextAwayGoals(Profile):Profile.matches==0?1:ModernScenarioCatalog.Find(firstScenarioId,1).AwayGoals;
            firstScenarioId=RoleOpportunity(firstScenarioId,0);secondScenarioId=RoleOpportunity(secondScenarioId,1);
            ResetExpansionMatch();
            defenseScenarioId = ModernScenarioCatalog.DefenseForMatch(Profile.matches).Id;
            Goals = Position = CompletedPasses = WonBalls = 0;
            OpponentGoals = startingAwayGoals; ContextHomeGoals=Profile.expansionEnabled?ModernExpansionCareer.ContextHomeLead(Profile):0; Defended = false;
            Duo = Profile.chemistry >= 60;
            BeginAttack(); return true;
        }
        public bool StartFixture(ScenarioFixture fixture)
        {
            if(Phase!=ModernPhase.Home || Paused || !ModernScenarioCatalog.ValidFixture(fixture))return false;
            LockMatchRole();
            ActiveFixture=new ScenarioFixture {Id=fixture.Id,Version=fixture.Version,Seed=fixture.Seed,
                Weather=fixture.Weather,AwayGoals=fixture.AwayGoals,SingleOpportunity=fixture.SingleOpportunity};
            IsFixture=true;scenarioCatalogVersion=fixture.Version;ResetExpansionMatch();ContextHomeGoals=0;
            MatchId=Guid.NewGuid().ToString("N");Weather=fixture.Weather;
            firstScenarioId=fixture.Id;secondScenarioId=ModernScenarioCatalog.AttackForMatch(fixture.Seed,1).Id;
            defenseScenarioId=ModernScenarioCatalog.DefenseForMatch(fixture.Seed).Id;
            Goals=CompletedPasses=WonBalls=0;OpponentGoals=fixture.AwayGoals;Defended=false;Duo=Profile.chemistry>=60;
            Position=ModernScenarioCatalog.Find(fixture.Id,fixture.Version).IsDefense?2:0;
            if(Position==2){defenseScenarioId=fixture.Id;BeginDefense();}else BeginAttack();
            return true;
        }
        private ModernScenario ResolveScenario(int position)
        {
            if(IsFixture && ActiveFixture!=null && (position==0 || ModernScenarioCatalog.Find(ActiveFixture.Id,ActiveFixture.Version).IsDefense))
                return ModernScenarioCatalog.Find(ActiveFixture.Id,ActiveFixture.Version);
            if(scenarioCatalogVersion==0)return ModernScenarioCatalog.Legacy((Profile.matches*2+Math.Min(position,1))%5);
            string id=position==0?firstScenarioId:position==1?secondScenarioId:defenseScenarioId;
            return ModernScenarioCatalog.Find(id,1) ?? (position==2?ModernScenarioCatalog.DefenseForMatch(Profile.matches):ModernScenarioCatalog.AttackForMatch(Profile.matches,position));
        }
        private void BeginDefense()
        {
            scenario=ResolveScenario(2);ResetFootballDepth();Scenario=scenario.Index;
            Phase=ModernPhase.Defend;Time=accumulator=MotionTime=0;
            BallX=-.7;BallZ=.48;BallHeight=vx=vz=vy=Spin=0;
            PlayerX=.07;PlayerZ=.43;PlayerVelocityX=PlayerVelocityZ=0;
            TeammateX=scenario.TeammateX;TeammateZ=scenario.TeammateZ;
            Defender1X=scenario.Defender1X;Defender1Z=scenario.Defender1Z;
            Defender2X=scenario.Defender2X;Defender2Z=scenario.Defender2Z;
            defenderBase1X=Defender1X;defenderBase1Z=Defender1Z;defenderBase2X=Defender2X;defenderBase2Z=Defender2Z;
            teammateBaseX=TeammateX;teammateBaseZ=TeammateZ;
            KeeperDiving=false;PassSelected=false;controlElapsed=.14;DefenseQuality=0;ReboundUsed=false;
            Result="HALKA BULUŞUNCA OK YÖNÜNE KAYDIR";
        }
        private void BeginAttack()
        {
            Phase = ModernPhase.Receive; Time = accumulator = 0;
            MotionTime = 0;
            scenario = ResolveScenario(Position);
            ResetFootballDepth();ResetExpansionOpportunity();
            Scenario = scenario.Index;
            ReceiveX = scenario.ReceiveX; ReceiveZ = scenario.ReceiveZ;
            incomingX = scenario.IncomingX; incomingZ = scenario.IncomingZ;
            BallX = incomingX; BallZ = incomingZ; BallHeight = scenario.IncomingHeight;
            PlayerX = ReceiveX - .10; PlayerZ = ReceiveZ - .13;
            if(IsStationarySetPiece)PlayerX=ReceiveX+(Profile.strongFoot==1?.10:-.10);
            PlayerVelocityX = PlayerVelocityZ = TeammateVelocityX = TeammateVelocityZ = 0;
            teammateBaseX = scenario.TeammateX;
            teammateBaseZ = scenario.TeammateZ;
            TeammateX = teammateBaseX; TeammateZ = teammateBaseZ;
            ApplyRoleStartingGeometry();
            defenderBase1X = scenario.Defender1X; defenderBase2X = scenario.Defender2X;
            defenderBase1Z = scenario.Defender1Z; defenderBase2Z = scenario.Defender2Z;
            Defender1X = defenderBase1X; Defender1Z = defenderBase1Z;
            Defender2X = defenderBase2X; Defender2Z = defenderBase2Z;
            Defender1Active = Defender2Active = !(!IsFixture && Profile.matches == 0 && Position == 0);
            if(ScenarioId=="set-penalty")Defender1Active=Defender2Active=false;
            else if(!IsFixture&&Profile.expansionEnabled&&ModernExpansionCareer.ContextDefenderCount(Profile)==1)Defender2Active=false;
            Defender1VelocityX = Defender1VelocityZ = Defender2VelocityX = Defender2VelocityZ = 0;
            KeeperX = Position == 0 ? -.08 : .06;
            TouchQuality = Power = KeeperVelocity = KeeperHeight = keeperVerticalVelocity = 0;
            KeeperDiving = PassSelected = PassCompleted = launchedPass = false;
            Spin = ContactX = ContactY = vx = vz = vy = curve = flightElapsed = 0;
            BounceCount = 0;
            ReboundUsed = false; ReboundSource = "";
            TouchEscapeQuality = DefenseQuality = 0;
            controlElapsed = .14;
            LaunchX = LaunchZ = TargetX = TargetZ = 0;
            Result = Position == 1 && Duo ? "EFE HAZIR · DUVAR PASI SEÇEBİLİRSİN" : ScenarioName + " · İLK DOKUNUŞ";
        }
        public bool FirstTouch(double swipeX)
        {
            if (Phase != ModernPhase.Receive || Paused || !Finite(swipeX)) return false;
            if (Time < 1.20) { Result = IsStationarySetPiece?"Hazırlanınca vuruş yönünü seç.":"Top yaklaşınca kaydır."; return false; }
            if(IsStationarySetPiece)return PrepareStationaryBall();
            touchTimingError=Time-1.6;
            double timingQuality = Clamp(1 - Math.Abs(Time - 1.6) / TouchWindow, 0, 1);
            double clearance = swipeX < 0 ? TouchLeftClearance : swipeX > 0 ? TouchRightClearance : RunClearance(ReceiveX,ReceiveZ);
            TouchEscapeQuality = Clamp((clearance-.10)/.65,0,1);
            TouchQuality = Clamp(timingQuality*(.65+.35*TouchEscapeQuality)+(UsesDevelopment?ModernPlayerDevelopment.ControlBonus(Profile):0),0,1);
            finish = IsFootballDepth && ScenarioId=="keeper-chip" ? FootballFinish.Chip : FootballFinish.Ground; firstTimeStrike = false;
            controlStartX = BallX; controlStartZ = BallZ; controlStartHeight = BallHeight;
            controlEndX = Clamp(ReceiveX + Clamp(swipeX, -.23, .23) * (.45 + .55 * TouchQuality), -.78, .78);
            controlEndZ = ReceiveZ+(1-TouchEscapeQuality)*.045; controlElapsed = 0;
            Phase = ModernPhase.Aim; Time = accumulator = 0;
            Result = TouchEscapeQuality<.45 ? "BASKI VAR · Pasla boşluğa çıkabilirsin." : TouchQuality >= .75 ? "Kusursuz kontrol! Köşeyi seç." : "Top sende. Hedefin tersine çek ve bırak.";
            return true;
        }
        public bool SelectPass(bool selected)
        {
            if (Phase != ModernPhase.Aim || Paused || Controlling || Dribbling || (selected && !CanPass)) return false;
            PassSelected = selected;
            if(selected && IsFootballDepth)finish=FootballFinish.Ground;
            Result = selected ? "EFE'YE PAS · Topu hedefin tersine çek." : "ŞUT · Hedefin tersine çek ve bırak.";
            return true;
        }
        public double PreviewTargetX(double pullX, double pullY)
        {
            if (!Finite(pullX) || !Finite(pullY) || pullY <= 0) return BallX;
            return BallX - pullX / pullY * 1.35 * (AimDepth - BallZ) / Math.Max(.10, 1 - BallZ);
        }
        public bool Fire(double pullX, double pullY)
        {
            if ((Phase != ModernPhase.Aim && !FirstTimeAvailable) || Paused || !Finite(pullX) || !Finite(pullY)) return false;
            if (Controlling || Dribbling) { Result = Dribbling?"Çalım hareketi tamamlanıyor…":"İlk kontrol tamamlanıyor…"; return false; }
            double length = Math.Sqrt(pullX * pullX + pullY * pullY);
            if (!Finite(length) || length < .035) { Result = "Biraz daha geri çek."; return false; }
            // screen drag down is positive y; its opposite is forward in pitch depth.
            if (pullY < .018) { Result = "Kaleye vurmak için topu aşağı doğru çek."; return false; }
            if(Phase==ModernPhase.Receive)BeginFirstTime();
            CommitDepthFoot();
            Power = Clamp(length / .23, 0, 1);
            TargetX = PreviewTargetX(pullX, pullY); TargetZ = AimDepth;
            LaunchX = BallX; LaunchZ = BallZ;
            Phase = ModernPhase.Contact; Time = accumulator = 0;
            Result = "TOPA DOKUN · Altı yükseltir, yanlar falso verir.";
            return true;
        }
        public bool Strike(double contactX, double contactY)
        {
            if (Phase != ModernPhase.Contact || Paused || !Finite(contactX) || !Finite(contactY) ||
                contactX * contactX + contactY * contactY > 1.000001) return false;
            ContactX = contactX; ContactY = contactY; Spin = -contactX;
            launchedPass = PassSelected;
            LaunchVelocity(LaunchX, LaunchZ, TargetX, TargetZ, Power, contactX, contactY, launchedPass,
                out vx, out vz, out vy, out curve, out flightDuration);
            ConfigureDepthLaunch();
            CaptureCoachAttempt();
            // Stable scouting error; no late outcome roll and no input-reading before flight.
            keeperError = Math.Sin((SimulationIndex + 1) * 17.3 + Position * 7.1) * Math.Max(.025, .11 - OpponentExperience * .003);
            Phase = ModernPhase.Kick; Time = accumulator = 0; Result = "VURUŞ";
            flightElapsed = 0; observeIn = 0; KeeperDiving = false;
            returnX = Clamp(BallX + (BallX > TeammateX ? .16 : -.16), -.76, .76);
            returnZ = Math.Min(.54, BallZ + .20);
            RoleReturnTarget();
            // Choose a visible running lane, never alter the ball to guarantee the return.
            double otherRun = Clamp(BallX - (BallX > TeammateX ? .16 : -.16), -.76, .76);
            if (RunClearance(returnX, returnZ) < .22 && RunClearance(otherRun, returnZ) > RunClearance(returnX, returnZ))
                returnX = otherRun;
            return true;
        }
        private double RunClearance(double x, double z)
        {
            double a = Defender1Active ? Math.Sqrt((x-Defender1X)*(x-Defender1X)+(z-Defender1Z)*(z-Defender1Z)) : 10;
            double b = Defender2Active ? Math.Sqrt((x-Defender2X)*(x-Defender2X)+(z-Defender2Z)*(z-Defender2Z)) : 10;
            return Math.Min(a,b);
        }
        public bool Intercept()
        {
            // Legacy one-tap teaching aid is confined to the first career match.
            if(Profile.matches!=0 || IsFixture)return false;
            return DefendDirectional(DefenseDirectionX*.12,DefenseDirectionY*.12);
        }
        public bool DefendDirectional(double swipeX,double swipeY)
        {
            if (Phase != ModernPhase.Defend || Paused || !Finite(swipeX) || !Finite(swipeY)) return false;
            double length=Math.Sqrt(swipeX*swipeX+swipeY*swipeY);
            if(!Finite(length) || length<.035){Result="Ok yönüne kısa bir kaydırma yap.";return false;}
            double angle=Clamp((swipeX*DefenseDirectionX+swipeY*DefenseDirectionY)/length,-1,1);
            double timing=Clamp(1-Math.Abs(Time-1.65)/.38,0,1);
            DefenseQuality=timing*Math.Max(0,angle);
            Defended = Math.Abs(Time - 1.65) <= .38 && angle>=.78;
            if(Defended)WonBalls++;
            if (!Defended) OpponentGoals++;
            Resolve(Defended ? "PAS ARASI! Açıyı okuyup skoru korudun." : angle<.78 ? "AÇI KAÇTI! Kaydırmanı ok yönüne hizala." : "ZAMANLAMA! Halka birleştiğinde müdahale et.");
            return true;
        }
        public bool Next()
        {
            if (Phase != ModernPhase.Result) return false;
            if(IsFixture && ActiveFixture.SingleOpportunity){Position=3;Phase=ModernPhase.Summary;Time=accumulator=0;return true;}
            Position++;
            if (Position < 2) BeginAttack();
            else if (Position == 2) BeginDefense();
            else { Phase = ModernPhase.Summary; Time = accumulator = 0; }
            return true;
        }
        public bool Finish()
        {
            if (Phase != ModernPhase.Summary || Profile.lastReward == MatchId) return false;
            if(IsFixture)
            {CompleteFixture();Phase=ModernPhase.Home;ActiveRole=ModernMatchRole.None;Time=accumulator=0;return true;}
            Profile.coins = Math.Min(1000000000,Profile.coins + Reward); Profile.goals += Goals; Profile.matches++;
            Profile.trust = Math.Min(100, Profile.trust + (Defended ? 3 : 1));
            Profile.followers = Math.Min(1000000000, Profile.followers + 20 + Goals * 35);
            Profile.lastReward = MatchId;
            CompleteCareerMatch();
            Phase = ModernPhase.Home; Weather = MatchWeather.ForMatch(Profile.matches);
            ActiveRole=ModernMatchRole.None;
            Time = accumulator = 0; return true;
        }
        public bool Message(bool team)
        {
            if (Phase != ModernPhase.Home || Profile.lastMessageMatch == Profile.matches) return false;
            Profile.lastMessageMatch = Profile.matches;
            if (team) { Profile.chemistry = Math.Min(100, Profile.chemistry + 8); Profile.trust = Math.Min(100, Profile.trust + 2); }
            else { Profile.focus = Math.Min(100, Profile.focus + 6); Profile.followers = Math.Min(1000000000, Profile.followers + 50); }
            return true;
        }
        public bool PostSocial(bool team)
        {
            if (!CanPostSocial) return false;
            Profile.lastSocialMatch = Profile.matches;
            Profile.socialChoice = team ? 1 : 2;
            if (team)
            {
                Profile.trust = Math.Min(100, Profile.trust + 2);
                Profile.chemistry = Math.Min(100, Profile.chemistry + 3);
                Profile.followers = Math.Min(1000000000, Profile.followers + 25);
            }
            else
            {
                Profile.followers = Math.Min(1000000000, Profile.followers + 60);
                Profile.focus = Math.Max(0, Profile.focus - 3);
            }
            return true;
        }
        public void Advance(double elapsed)
        {
            if (!Finite(elapsed) || elapsed < 0) throw new ArgumentOutOfRangeException("elapsed");
            if (Paused || !OnPitch || Phase == ModernPhase.Result) return;
            accumulator += elapsed;
            while (accumulator + 1e-10 >= Step)
            {
                accumulator -= Step; Tick();
                if (Phase == ModernPhase.Result) { accumulator = 0; break; }
            }
        }
        private void Tick()
        {
            Time += Step; MotionTime += Step;
            MoveActors();
            MoveKeeper();
            MoveKeeperDepth();
            if (Phase == ModernPhase.Receive)
            {
                double t = Clamp(Time / 1.6, 0, 1);
                BallX = incomingX + (ReceiveX - incomingX) * t;
                BallZ = incomingZ + (ReceiveZ - incomingZ) * t;
                BallHeight = scenario.IncomingHeight>.06 ? scenario.IncomingHeight*(1-t)+Math.Sin(t*Math.PI)*.16 : Math.Sin(t*Math.PI)*.025;
                UpdateDepthService(t);
                if(IsStationarySetPiece){BallX=ReceiveX;BallZ=ReceiveZ;BallHeight=0;}
                if (Time >= 2.5)
                {
                    double remaining = accumulator;
                    FirstTouch(0); accumulator = remaining;
                    TouchQuality = IsStationarySetPiece?1:.4; Result = IsStationarySetPiece?"TOP SABİT · Hedefi seç, çek ve bırak.":"Güvenli kontrol. Şimdi çek ve bırak.";
                }
            }
            else if (Phase == ModernPhase.Aim)
            {
                if(Dribbling){AdvanceDribble();return;}
                if (Controlling)
                {
                    controlElapsed = Math.Min(.14, controlElapsed + Step);
                    double f = controlElapsed / .14;
                    f = f * f * (3 - 2 * f);
                    BallX = controlStartX + (controlEndX - controlStartX) * f;
                    BallZ = controlStartZ + (controlEndZ - controlStartZ) * f;
                    BallHeight = controlStartHeight * (1 - f);
                }
                if (Time >= 15) Resolve("Süre doldu. Sonraki fırsat seni bekliyor.");
            }
            else if (Phase == ModernPhase.Contact && Time >= 8)
            {
                double remaining = accumulator;
                Strike(0, 0); accumulator = remaining;
            }
            else if (Phase == ModernPhase.Kick && Time >= .30)
            { Phase = ModernPhase.Flight; Time = 0; }
            else if (Phase == ModernPhase.Flight)
            {
                AdvanceBall();
            }
            else if (Phase == ModernPhase.ReturnPass)
            {
                AdvanceReturn();
            }
            else if(Phase==ModernPhase.Rebound) AdvanceRebound();
            else if (Phase == ModernPhase.Defend)
            {
                BallX = -.7 + 1.4 * Clamp(Time / 3, 0, 1); BallZ = .48;
                if (Time >= 3) { OpponentGoals++; Resolve("Pas geçti. Atlas golü buldu."); }
            }
        }
        private void AdvanceBall()
        {
            flightElapsed += Step;
            double oldX = BallX, oldZ = BallZ, oldHeight = BallHeight;
            double x = BallX, z = BallZ, height = BallHeight;
            if (IntegrateFlight(ref x, ref z, ref height, ref vx, ref vz, ref vy, curve)) BounceCount++;
            BallX = x; BallZ = z; BallHeight = height;
            if(TryDepthKeeperIntercept(oldX,oldZ,oldHeight))return;
            if (Blocked(oldX, oldZ, oldHeight))
            {if(!TryStartRebound(false))Resolve("BLOK! Savunmacı topun yolunu kapattı.");return;}
            if (launchedPass)
            {
                double hit;
                if (Swept(oldX - TeammateX + TeammateVelocityX * Step, oldZ - TeammateZ + TeammateVelocityZ * Step,
                    BallX - TeammateX, BallZ - TeammateZ, Duo ? .125 : .105, out hit) &&
                    oldHeight + (BallHeight - oldHeight) * hit <= .15)
                {
                    BeginReturn(); return;
                }
                if (BallZ > teammateBaseZ + .23 || Math.Abs(BallX) > 1.15 || flightElapsed > 3)
                    Resolve("PAS KAÇTI! Efe'nin koşu yolunu hedefle.");
                return;
            }
            if (BallZ >= 1 - 1e-8)
            {
                if (Math.Abs(BallX) > GoalHalfWidth) Resolve("AUT! Bir sonraki şutta çerçeveyi bul.");
                else if (BallHeight > GoalHeight) Resolve("ÜSTTEN AUT! Topun daha merkezine vur.");
                else if (!IsFootballDepth && Math.Abs(BallX - KeeperX) <= (KeeperDiving ? .135 : .105) &&
                    BallHeight >= Math.Max(0, KeeperHeight - .035) && BallHeight <= KeeperHeight + .125)
                {if(!TryStartRebound(true))Resolve("KURTARIŞ! Kaleci topu tuttu.");}
                else { Goals++; Resolve("GOOOL! Tribünler ayağa kalktı."); }
            }
            else if (Math.Abs(BallX) > 1.35 || flightElapsed > 5) Resolve("AUT! Bir sonraki şutta çerçeveyi bul.");
        }
        private void BeginReturn()
        {
            CompleteCoachAttempt("PAS TAMAM · Efe topu kontrol etti.");
            if(!PassCompleted || IsChainAttack)CompletedPasses++;
            if(IsChainAttack)ChainPasses++;
            PassCompleted = true; PassSelected = false;
            Phase = ModernPhase.ReturnPass; Time = 0;
            BallX = TeammateX; BallZ = TeammateZ; BallHeight = .02;
            double dx = returnX - BallX, dz = returnZ - BallZ;
            returnDuration = Math.Max(.38, Math.Sqrt(dx * dx + dz * dz) / ((Duo ? 1.08 : .95) * MatchWeather.Speed(Weather)));
            vx = dx / returnDuration; vz = dz / returnDuration; vy = .16; curve = 0; Spin = 0; returnElapsed = 0;
            Result = Duo ? "İKİLİ KİMYA! Efe tek dokunuşla çıkarıyor." : "EFE GERİ BIRAKIYOR · Boşluğa koş!";
        }
        private void AdvanceReturn()
        {
            double oldX = BallX, oldZ = BallZ, oldHeight = BallHeight;
            double dt = Math.Min(Step, returnDuration - returnElapsed);
            BallX += vx * dt; BallZ += vz * dt; returnElapsed += dt;
            BallHeight = .02 + Math.Sin(Math.PI * Clamp(returnElapsed / returnDuration, 0, 1)) * .065;
            if (Blocked(oldX, oldZ, oldHeight)) { Resolve("PAS KESİLDİ! Savunma dönüş yolunu kapattı."); return; }
            if (returnElapsed >= returnDuration - 1e-8)
            {
                BallX = returnX; BallZ = returnZ; BallHeight = 0;
                Phase = ModernPhase.Aim; Time = 0; Power = 0; vx = vz = vy = 0;
                if(IsChainAttack)CompleteChainReturn();
                else Result = "DUVAR PASI! Açıyı buldun. Şimdi şut.";
            }
        }
        private bool Blocked(double oldX, double oldZ, double oldHeight)
        {
            double hit;
            if (Defender1Active && Swept(oldX - oldDefender1X, oldZ - oldDefender1Z,
                BallX - Defender1X, BallZ - Defender1Z, .065, out hit) && oldHeight + (BallHeight - oldHeight) * hit <= .14+WallJumpHeight)
            {lastBlockX=Defender1X;return true;}
            if (Defender2Active && Swept(oldX - oldDefender2X, oldZ - oldDefender2Z,
                BallX - Defender2X, BallZ - Defender2Z, .065, out hit) && oldHeight + (BallHeight - oldHeight) * hit <= .14+WallJumpHeight)
            {lastBlockX=Defender2X;return true;}
            return false;
        }
        // Relative swept segment: catches a fast ball crossing a moving defender between simulation ticks.
        private static bool Swept(double ax, double az, double bx, double bz, double radius, out double fraction)
        {
            double dx = bx - ax, dz = bz - az, length = dx * dx + dz * dz;
            fraction = length <= 1e-16 ? 0 : Clamp(-(ax * dx + az * dz) / length, 0, 1);
            double x = ax + dx * fraction, z = az + dz * fraction;
            return x * x + z * z <= radius * radius;
        }
        private void Resolve(string reason) { CompleteCoachAttempt(reason); Result = reason; Phase = ModernPhase.Result; Time = 0; }
        private static bool Finite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        public ModernRecord Capture()
        {
            var record=new ModernRecord { profile = Profile, phase = (int)Phase, position = Position, homeGoals = Goals,
                awayGoals = OpponentGoals, weather = (int)Weather, matchId = MatchId, duo = Duo, defended = Defended, result = Result,
                schemaVersion=1,scenarioCatalogVersion=scenarioCatalogVersion,scenarioId=ScenarioId,scenarioVersion=ScenarioVersion,
                firstScenarioId=firstScenarioId,secondScenarioId=secondScenarioId,defenseScenarioId=defenseScenarioId,
                isFixture=IsFixture,fixture=ActiveFixture,reboundUsed=ReboundUsed,passCompleted=PassCompleted,completedPasses=CompletedPasses,wonBalls=WonBalls };
            record.presentationResult=ModernPresentationResult.Valid(LastPresentationResult)?LastPresentationResult:null;
            CaptureContent(record);CaptureExpansion(record);CaptureRole(record);return record;
        }
        public static bool Valid(ModernRecord r)
        {
            if (r == null || r.version != 2 || r.profile == null || r.profile.version != 2) return false;
            var p = r.profile;
            bool valid=Enum.IsDefined(typeof(ModernPhase), r.phase) && r.weather >= 0 && r.weather < 4 &&
                r.position >= 0 && r.position <= 3 && r.homeGoals >= 0 && r.homeGoals <= 2 && r.awayGoals >= 0 && r.awayGoals <= 2 &&
                p.matches >= 0 && p.matches <= 1000000 && p.goals >= 0 && p.goals <= p.matches * 2 && p.coins >= 0 && p.coins <= 1000000000 &&
                p.chemistry >= 0 && p.chemistry <= 100 && p.trust >= 0 && p.trust <= 100 && p.focus >= 0 && p.focus <= 100 &&
                p.outfit >= 0 && p.outfit <= 4 && p.followers >= 0 && p.followers <= 1000000000 && p.lastMessageMatch >= -1 && p.lastMessageMatch <= p.matches &&
                p.lastSocialMatch >= -1 && p.lastSocialMatch <= p.matches && p.socialChoice >= 0 && p.socialChoice <= 2 &&
                (p.socialChoice == 0 || p.lastSocialMatch >= 0) &&
                (r.phase == 0 || (!String.IsNullOrEmpty(r.matchId) && r.matchId != p.lastReward)) &&
                (r.phase != (int)ModernPhase.Summary || r.position == 3) &&
                r.schemaVersion>=0&&r.schemaVersion<=1&&r.scenarioCatalogVersion>=0&&r.scenarioCatalogVersion<=1&&
                r.completedPasses>=0&&r.completedPasses<=(p.expansionEnabled||ModernScenarioCatalog.IsExpansion(r.scenarioId)?4:2)&&r.wonBalls>=0&&r.wonBalls<=3&&
                (!r.isFixture||ModernScenarioCatalog.ValidFixture(r.fixture));
            if(valid && r.schemaVersion==1 && r.phase!=0)
            {
                valid=ModernScenarioCatalog.Find(r.scenarioId,r.scenarioVersion)!=null && r.scenarioVersion==r.scenarioCatalogVersion;
                if(r.scenarioCatalogVersion==1)
                    valid &= ModernScenarioCatalog.Find(r.firstScenarioId,1)!=null && ModernScenarioCatalog.Find(r.secondScenarioId,1)!=null && ModernScenarioCatalog.Find(r.defenseScenarioId,1)!=null;
                if(r.scenarioCatalogVersion==1 && r.position<3)
                    valid &= r.scenarioId==(r.position==0?r.firstScenarioId:r.position==1?r.secondScenarioId:r.defenseScenarioId);
            }
            if(valid && (r.phase==(int)ModernPhase.Receive || r.phase==(int)ModernPhase.Aim || r.phase==(int)ModernPhase.Contact ||
                r.phase==(int)ModernPhase.Kick || r.phase==(int)ModernPhase.Flight || r.phase==(int)ModernPhase.ReturnPass || r.phase==(int)ModernPhase.Rebound))
                valid=r.position<2;
            if(valid)ValidateContent(r,ref valid);
            if(valid)valid=ValidExpansionRecord(r);
            if(valid)valid=ValidRole(r);
            return valid;
        }
        public static ModernMatch Restore(ModernRecord r)
        {
            if (!Valid(r)) throw new ArgumentException("Geçersiz modern kayıt");
            // Some deserializers fill absent v2 integer fields with zero rather than initializers.
            // Choice 0 means no post exists, so the first week must remain available after migration.
            if (r.profile.socialChoice == 0) r.profile.lastSocialMatch = -1;
            var m = new ModernMatch(r.profile) { Phase = (ModernPhase)r.phase, Weather = (WeatherKind)r.weather,
                Position = r.position, Goals = r.homeGoals, OpponentGoals = r.awayGoals, MatchId = r.matchId,
                Duo = r.duo, Defended = r.defended, Result = r.result ?? "",IsFixture=r.isFixture,ActiveFixture=r.fixture,
                scenarioCatalogVersion=r.schemaVersion==0?0:r.scenarioCatalogVersion,firstScenarioId=r.firstScenarioId,
                secondScenarioId=r.secondScenarioId,defenseScenarioId=r.defenseScenarioId,CompletedPasses=r.completedPasses,WonBalls=r.wonBalls };
            m.scenario=r.schemaVersion==1?ModernScenarioCatalog.Find(r.scenarioId,r.scenarioVersion):m.ResolveScenario(m.Position);
            m.RestoreRole(r);
            bool used=r.reboundUsed || m.Phase==ModernPhase.Rebound;
            if (m.Phase == ModernPhase.Receive || m.Phase == ModernPhase.Aim || m.Phase == ModernPhase.Kick || m.Phase == ModernPhase.Flight || m.Phase == ModernPhase.Contact || m.Phase == ModernPhase.ReturnPass || m.Phase==ModernPhase.Rebound) m.BeginAttack();
            if (m.Phase == ModernPhase.Defend) m.BeginDefense();
            m.ReboundUsed=used;
            m.PassCompleted=r.passCompleted;
            if (m.Phase == ModernPhase.Home) m.Weather = MatchWeather.ForMatch(m.Profile.matches);
            m.LastPresentationResult=ModernPresentationResult.Valid(r.presentationResult)?r.presentationResult:null;
            m.RestoreContent(r);m.RestoreExpansion(r);
            return m;
        }
    }
}
