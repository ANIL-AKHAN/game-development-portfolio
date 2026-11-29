using System;

namespace G03.Modern
{
    public sealed partial class ModernMatch
    {
        public bool ReboundUsed { get; private set; }
        public string ReboundSource { get; private set; }
        public double ReboundTimeRemaining { get { return Phase==ModernPhase.Rebound?Math.Max(0,1.8-Time):0; } }
        private double lastBlockX;

        private bool TryStartRebound(bool keeper)
        {
            if(ReboundUsed || scenario==null || !scenario.AllowRebound || launchedPass)return false;
            // Weak, central saves are held. Only a sufficiently hard, physical impact spills the ball.
            if(keeper ? Power<.78 || (BallHeight<.04 && Math.Abs(BallX-KeeperX)<.055) : Power<.65)return false;
            // The first shot has a real measured outcome even though the same attack continues.
            // Close it before a recovered second ball can create another committed contact.
            CompleteCoachAttempt(keeper?"KURTARIŞ! Kaleci topu sektirdi.":"BLOK! Savunmacı topu sektirdi.");
            ReboundUsed=true;ReboundSource=keeper?"KALECİDEN SEKTİ":"SAVUNMADAN SEKTİ";
            double impactX=keeper?KeeperX:lastBlockX;
            double side=Clamp((BallX-impactX)*2,-.20,.20);
            vx=Clamp(side+vx*.18,-.32,.32);vz=keeper?-.52:-.38;vy=keeper?.19:.15;curve=0;Spin=0;
            Phase=ModernPhase.Rebound;Time=0;PassSelected=false;
            Result=ReboundSource+" · İKİNCİ TOPU TAKİP ET";
            return true;
        }
        private void AdvanceRebound()
        {
            double x=BallX,z=BallZ,height=BallHeight;
            if(IntegrateFlight(ref x,ref z,ref height,ref vx,ref vz,ref vy,0))BounceCount++;
            BallX=x;BallZ=z;BallHeight=height;
            if(Math.Abs(BallX)>1.12 || BallZ<-.04)
            {Resolve("İKİNCİ TOP AUTA ÇIKTI. Sonraki fırsat seni bekliyor.");return;}
            double dx=BallX-PlayerX,dz=BallZ-(PlayerZ+.055);
            if(dx*dx+dz*dz<=.065*.065 && BallHeight<=.11)
            {
                if(IsFootballDepth){finish=FootballFinish.Ground;firstTimeStrike=false;launchHeight=0;}
                WonBalls++;Phase=ModernPhase.Aim;Time=0;Power=0;vx=vz=vy=curve=Spin=0;
                controlStartX=BallX;controlStartZ=BallZ;controlStartHeight=BallHeight;
                controlEndX=BallX;controlEndZ=BallZ;controlElapsed=0;
                Result="İKİNCİ TOP SENDE! Bu hücumun son vuruşu.";
                return;
            }
            if(Time>=1.8)Resolve("İKİNCİ TOPA YETİŞEMEDİN. Hücum tamamlandı.");
        }
    }
}
