using System;

namespace G03.Modern
{
    public enum ModernPhoneReflexState { Idle,Playing,Paused,Finished }

    // Independent toy rules: no career, match, Unity clock, saves or rewards.
    public sealed class ModernPhoneReflex
    {
        public const double Duration=30,TargetRadius=.09;
        public ModernPhoneReflexState State {get;private set;}
        public double Remaining {get;private set;}=Duration;
        public int Score {get;private set;}
        public double TargetX {get;private set;}=.5;
        public double TargetY {get;private set;}=.5;
        public int TargetVersion {get;private set;}
        private readonly uint initialSeed;
        private uint random;
        public ModernPhoneReflex(int seed=2019){initialSeed=unchecked((uint)seed);if(initialSeed==0)initialSeed=2019;random=initialSeed;}
        public void Start()
        {
            Remaining=Duration;Score=0;random=initialSeed;State=ModernPhoneReflexState.Playing;
            TargetX=TargetY=.5;NextTarget();
        }
        public void Advance(double seconds)
        {
            if(State!=ModernPhoneReflexState.Playing||double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<=0)return;
            Remaining=Math.Max(0,Remaining-seconds);
            if(Remaining<=1e-9){Remaining=0;State=ModernPhoneReflexState.Finished;}
        }
        public bool TryHit(double x,double y,int expectedVersion)
        {
            if(State!=ModernPhoneReflexState.Playing||Remaining<=0||expectedVersion!=TargetVersion||double.IsNaN(x)||double.IsNaN(y)||double.IsInfinity(x)||double.IsInfinity(y))return false;
            double dx=x-TargetX,dy=y-TargetY;
            if(dx*dx+dy*dy>TargetRadius*TargetRadius)return false;
            Score=Score>int.MaxValue-10?int.MaxValue:Score+10;NextTarget();return true;
        }
        public bool Pause(){if(State!=ModernPhoneReflexState.Playing)return false;State=ModernPhoneReflexState.Paused;return true;}
        public bool Resume(){if(State!=ModernPhoneReflexState.Paused)return false;State=ModernPhoneReflexState.Playing;return true;}
        private double RandomUnit(){random^=random<<13;random^=random>>17;random^=random<<5;return random/(double)uint.MaxValue;}
        private void NextTarget()
        {
            double oldX=TargetX,oldY=TargetY;
            for(int i=0;i<16;i++)
            {
                TargetX=.16+.68*RandomUnit();TargetY=.16+.68*RandomUnit();
                double dx=TargetX-oldX,dy=TargetY-oldY;if(dx*dx+dy*dy>=.07)break;
            }
            double finalX=TargetX-oldX,finalY=TargetY-oldY;
            if(finalX*finalX+finalY*finalY<.07){TargetX=oldX<.5?.84:.16;TargetY=oldY<.5?.84:.16;}
            unchecked{TargetVersion++;}
        }
    }
}
