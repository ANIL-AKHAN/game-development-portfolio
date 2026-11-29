using System;

namespace G03.Modern
{
    public enum FootballFinish { Ground, Volley, Header, Chip }
    public enum FootballAction { Control, ThroughRun, Volley, Header, Chip, ScreenedPass }

    // Deterministic football rules only. No rendering, clocks, input devices or file IO.
    public sealed partial class ModernMatch
    {
        private FootballFinish finish;
        private bool firstTimeStrike;
        private double launchHeight, oldKeeperDepth=1;
        public bool IsFootballDepth { get { return scenario!=null && (ModernScenarioCatalog.IsDepth(scenario.Id)||ModernScenarioCatalog.IsExpansion(scenario.Id)); } }
        // Versioned fixtures retain their original outcome contract. Real chosen-identity careers
        // use development in every match, including the original opportunity geometries.
        public bool UsesDevelopment { get { return IsFootballDepth || (!IsFixture&&Profile.identityChosen); } }
        public bool StrikingLeftFoot { get; private set; }
        public bool UsingWeakFoot { get { return UsesDevelopment && Profile.identityChosen && finish!=FootballFinish.Header &&
            StrikingLeftFoot!=(Profile.strongFoot==1); } }
        public FootballFinish SelectedFinish { get { return finish; } }
        public double LaunchBallHeight { get { return launchHeight; } }
        public double KeeperZ { get; private set; } = 1;
        public double KeeperVelocityZ { get; private set; }
        public bool KeeperRushing { get; private set; }
        public double ReceiveProgress { get { return Clamp(Time/1.6,0,1); } }
        public bool FirstTimeAvailable { get { return !Paused && Phase==ModernPhase.Receive && IsFootballDepth &&
            (ScenarioId=="first-time-volley" || ScenarioId=="high-cross-header" || ScenarioId=="set-corner") && Time>=1.35 && Time<=1.95; } }
        public FootballAction ActionKind { get {
            if(finish==FootballFinish.Header)return FootballAction.Header;
            if(finish==FootballFinish.Volley)return FootballAction.Volley;
            if(finish==FootballFinish.Chip)return FootballAction.Chip;
            if(ScenarioId=="through-run")return FootballAction.ThroughRun;
            if(ScenarioId=="screened-pass")return FootballAction.ScreenedPass;
            return FootballAction.Control;
        } }
        public double PassLaneRisk { get {
            double a=Defender1Active?LaneDistance(Defender1X,Defender1Z):10;
            double b=Defender2Active?LaneDistance(Defender2X,Defender2Z):10;
            return Clamp(1-Math.Min(a,b)/.18,0,1);
        } }
        public bool CanSelectFinish(FootballFinish value)
        {
            if(!IsFootballDepth || Paused || Dribbling || (Phase!=ModernPhase.Receive && Phase!=ModernPhase.Aim))return false;
            if(value==FootballFinish.Ground)return true;
            if(value==FootballFinish.Chip)return Phase==ModernPhase.Aim && !PassSelected;
            return Phase==ModernPhase.Receive &&
                (value==FootballFinish.Volley && ScenarioId=="first-time-volley" || value==FootballFinish.Header && (ScenarioId=="high-cross-header"||ScenarioId=="set-corner"));
        }
        public bool SelectFinish(FootballFinish value)
        {
            if(!CanSelectFinish(value))return false;
            finish=value;return true;
        }
        private void ResetFootballDepth()
        {
            firstTimeStrike=false;launchHeight=0;KeeperVelocityZ=0;KeeperRushing=false;
            StrikingLeftFoot=UsesDevelopment&&Profile.strongFoot==1;
            KeeperZ=oldKeeperDepth=1;
            finish=FootballFinish.Ground;
            if(!IsFootballDepth)return;
            if(ScenarioId=="first-time-volley")finish=FootballFinish.Volley;
            if(ScenarioId=="high-cross-header"||ScenarioId=="set-corner")finish=FootballFinish.Header;
            if(ScenarioId=="keeper-chip"){finish=FootballFinish.Chip;KeeperZ=oldKeeperDepth=.81;}
        }
        private void UpdateDepthService(double progress)
        {
            if(!IsFootballDepth)return;
            if(ScenarioId=="high-cross-header"||ScenarioId=="set-corner")
                BallHeight=.19 + scenario.IncomingHeight*(1-progress)+Math.Sin(progress*Math.PI)*.08;
            else if(ScenarioId=="first-time-volley")
                BallHeight=.05 + scenario.IncomingHeight*(1-progress)+Math.Sin(progress*Math.PI)*.055;
        }
        private void BeginFirstTime()
        {
            firstTimeStrike=true;
            // A ground selection keeps the service's natural foot/header action; FirstTouch is the control alternative.
            finish=ScenarioId=="high-cross-header"||ScenarioId=="set-corner"?FootballFinish.Header:FootballFinish.Volley;
            touchTimingError=Time-1.6;
            TouchQuality=Clamp(1-Math.Abs(Time-1.6)/.45+ModernPlayerDevelopment.ControlBonus(Profile),0,1);
            TouchEscapeQuality=1;controlElapsed=.14;
        }
        private void CommitDepthFoot()
        {
            if(!UsesDevelopment)return;
            StrikingLeftFoot=ResolveStrikingFoot();
        }
        private bool ResolveStrikingFoot()
        {
            double side=BallX-PlayerX;
            return side<-.06?true:side>.06?false:Profile.strongFoot==1;
        }
        private void ConfigureDepthLaunch()
        {
            launchHeight=firstTimeStrike?BallHeight:0;
            BallHeight=launchHeight;
        }
        private void ApplyDepthTrajectory(double x,double z,double targetZ,double contactY,bool pass,
            ref double velocityX,ref double velocityZ,ref double velocityY,ref double accelerationX)
        {
            if(!UsesDevelopment)return;
            double bonus=pass?1:ModernPlayerDevelopment.ShotPower(Profile);
            velocityX*=bonus;velocityZ*=bonus;
            if(pass)accelerationX*=1-ModernPlayerDevelopment.PassAccuracy(Profile);
            else if(IsFootballDepth&&finish==FootballFinish.Header)
            {velocityY=.02-contactY*.30;accelerationX*=.18;velocityX*=.82;velocityZ*=.82;}
            else if(IsFootballDepth&&finish==FootballFinish.Volley)
            {
                velocityY=.10-contactY*.37;accelerationX*=.75;
                double quality=Phase==ModernPhase.Receive?Clamp(1-Math.Abs(Time-1.6)/.45+ModernPlayerDevelopment.ControlBonus(Profile),0,1):TouchQuality;
                double timing=.78+.22*quality;velocityX*=timing;velocityZ*=timing;
            }
            else if(IsFootballDepth&&finish==FootballFinish.Chip)
            {
                // Ballistic landing at requested depth; contact below center adds a controlled arc.
                velocityX*=.77;velocityZ*=.77;
                double duration=Math.Max(.20,(targetZ-z)/Math.Max(.05,velocityZ));
                velocityY=.55*duration+Clamp(-contactY,-.5,1)*.10;
            }
            bool weak=Profile.identityChosen && finish!=FootballFinish.Header &&
                ((Phase==ModernPhase.Aim||Phase==ModernPhase.Receive?ResolveStrikingFoot():StrikingLeftFoot)!=(Profile.strongFoot==1));
            if(!pass&&weak)
            {
                velocityX*=.90;velocityZ*=.90;
                // Slightly less forgiving off-center contact, with no random outcome roll.
                accelerationX*=1.06;velocityY-=contactY*.012;
            }
            if(Profile.expansionEnabled||IsExpansion)
            {
                accelerationX*=ModernExpansionCareer.CurveMultiplier(Profile,pass);
                double signatureSpeed=pass?ModernExpansionCareer.PassSpeedMultiplier(Profile):ModernExpansionCareer.ShotSpeedMultiplier(Profile);
                velocityX*=signatureSpeed;velocityZ*=signatureSpeed;
            }
            if(ModernPlayerDevelopment.ComboReady(Profile)&&PassCompleted&&!pass)
            {velocityX*=1.025;velocityZ*=1.025;}
        }
        private double LaneDistance(double x,double z)
        {
            double dx=TeammateX-BallX,dz=TeammateZ-BallZ,d=dx*dx+dz*dz;
            double t=d>1e-12?Clamp(((x-BallX)*dx+(z-BallZ)*dz)/d,0,1):0;
            return Math.Sqrt(Math.Pow(x-BallX-dx*t,2)+Math.Pow(z-BallZ-dz*t,2));
        }
        private void DepthMateTarget(ref double x,ref double z)
        {
            if(!IsFootballDepth || ScenarioId!="through-run")return;
            // Runner advances before the pass; after release follows only the observed ball.
            double run=Clamp(MotionTime-1.0,0,2.2);
            z=Clamp(teammateBaseZ+run*.11,teammateBaseZ,.77);
            x=teammateBaseX+Math.Sin(MotionTime*.7)*.055;
            if(Phase==ModernPhase.Flight && launchedPass && Time>=.12 && vz>.001)
            {double eta=Clamp((z-BallZ)/vz,0,.8);x=Clamp(BallX+vx*eta,teammateBaseX-.24,teammateBaseX+.24);}
        }
        private void DepthDefenderTarget(ref double x,ref double z,double baseX,double baseZ,double delay)
        {
            if(!IsFootballDepth || !((Phase==ModernPhase.Aim && Time>=delay) || Phase==ModernPhase.Receive && Time>=1.1))return;
            // Defend the visible ball-to-runner lane, never the player's unreleased aim vector.
            double dz=TeammateZ-BallZ;
            double t=Math.Abs(dz)>.01?Clamp((baseZ-BallZ)/dz,.15,.85):.5;
            x=Clamp(BallX+(TeammateX-BallX)*t,baseX-.22,baseX+.22);
            z=Clamp(BallZ+dz*t,baseZ-.09,baseZ+.06);
        }
        private void MoveKeeperDepth()
        {
            oldKeeperDepth=KeeperZ;
            if(!IsFootballDepth){KeeperZ=1;KeeperVelocityZ=0;KeeperRushing=false;return;}
            double target=ScenarioId=="keeper-chip"?.81:.98;
            bool rushing=ScenarioId=="keeper-rush" || ScenarioId=="through-run";
            if(rushing && (Phase==ModernPhase.Receive || Phase==ModernPhase.Aim || Phase==ModernPhase.Contact || Phase==ModernPhase.Kick))
                target=Clamp(BallZ+.22,.69,.89);
            if(Phase==ModernPhase.Flight && !launchedPass && flightElapsed>=Reaction)
            {
                // Read only observed ball samples already acquired by MoveKeeper. High balls trigger recovery.
                target=observedHeight>.17 || observedVy>.25?.98:rushing?Clamp(observedZ+.12,.69,.93):target;
            }
            if(Phase==ModernPhase.Result || Phase==ModernPhase.ReturnPass || Phase==ModernPhase.Rebound)target=.98;
            double desired=Clamp((target-KeeperZ)*3,-.19,.19);
            KeeperVelocityZ+=Clamp(desired-KeeperVelocityZ,-.65*Step,.65*Step);
            KeeperZ=Clamp(KeeperZ+KeeperVelocityZ*Step,.67,1);
            KeeperRushing=KeeperVelocityZ<-.015;
        }
        private bool TryDepthKeeperIntercept(double oldX,double oldZ,double oldHeight)
        {
            if(!IsFootballDepth || launchedPass)return false;
            double hit;
            if(!Swept(oldX-(KeeperX-KeeperVelocity*Step),oldZ-oldKeeperDepth,
                BallX-KeeperX,BallZ-KeeperZ,KeeperDiving?.135:.105,out hit))return false;
            double h=oldHeight+(BallHeight-oldHeight)*hit;
            if(h<Math.Max(0,KeeperHeight-.035) || h>KeeperHeight+.125)return false;
            BallX=oldX+(BallX-oldX)*hit;BallZ=oldZ+(BallZ-oldZ)*hit;BallHeight=h;
            if(!TryStartRebound(true))Resolve("KURTARIŞ! Kaleci çıkıp topun yolunu kesti.");
            return true;
        }
    }
}
