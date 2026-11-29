using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    // Pure model acceptance checks. Actual legacy JSON and uGUI interactions are covered by G03ModernChecks.
    public static class G03SocialShotChecks
    {
        public static string[] Run()
        {
            var passed=new List<string>();
            Check(ModernMatch.GoalHalfWidth==.65 && ModernMatch.GoalHeight==.30,
                "Shot/social: enlarged goal dimensions have one model contract",passed);
            var shot=Ready();Aim(shot,.58);shot.Strike(0,0);shot.Advance(5);
            Check(shot.Goals==1 && shot.BallX>.5 && shot.BallX<ModernMatch.GoalHalfWidth,
                "Shot/social: a physical shot in the newly widened goal area scores",passed);
            var outside=Ready();Aim(outside,.70);outside.Strike(0,0);outside.Advance(5);
            Check(outside.Goals==0 && outside.Result.StartsWith("AUT"),
                "Shot/social: outside the enlarged post remains out",passed);
            var central=Ready();Aim(central,0);central.Strike(0,0);central.Advance(.60);
            Check(central.BallHeight>.06 && central.BallHeight<.10,
                "Shot/social: default centre shot has a visible natural physical arc",passed);
            var pass=Ready();pass.SelectPass(true);Aim(pass,pass.TeammateX);pass.Strike(0,0);pass.Advance(.60);
            Check(pass.Phase==ModernPhase.Flight && pass.BallHeight<.01,
                "Shot/social: default pass remains on the ground",passed);
            var high=Ready();Aim(high,0);high.Strike(0,-1);high.Advance(5);
            Check(high.Goals==0 && high.BallHeight>ModernMatch.GoalHeight && high.Result.StartsWith("ÜSTTEN AUT"),
                "Shot/social: a strong lower contact can still clear the crossbar",passed);
            var curveLeft=Ready();Aim(curveLeft,0);curveLeft.Strike(.6,0);curveLeft.Advance(.80);
            var curveRight=Ready();Aim(curveRight,0);curveRight.Strike(-.6,0);curveRight.Advance(.80);
            Check(curveLeft.BallX<-.065 && curveRight.BallX>.065,
                "Shot/social: side contact produces readable signed curvature",passed);

            for(int weather=0;weather<4;weather++)
            {
                var preview=Ready(weather);double pullX=-.045,pullY=.23,cx=.35,cy=-.45,t=.35;
                var aimSample=preview.PreviewFlight(pullX,pullY,cx,cy,t);
                preview.Fire(pullX,pullY);
                double beforeX=preview.BallX,beforeZ=preview.BallZ,beforeTime=preview.Time,beforeKeeper=preview.KeeperX;
                var contactSample=preview.PreviewFlight(cx,cy,t);
                bool unchanged=preview.BallX==beforeX && preview.BallZ==beforeZ && preview.Time==beforeTime && preview.KeeperX==beforeKeeper && preview.Phase==ModernPhase.Contact;
                Check(unchanged && aimSample.Valid && contactSample.Valid && Same(aimSample,contactSample),
                    "Shot/social: Aim/Contact preview is identical and read-only in weather "+weather,passed);
                double dx=preview.TargetX-preview.LaunchX,dz=preview.TargetZ-preview.LaunchZ;
                double duration=Math.Max(.18,Math.Sqrt(dx*dx+dz*dz)/((.48+.67*preview.Power)*MatchWeather.Speed(preview.Weather)));
                int ticks=(int)Math.Floor(duration*t/ModernMatch.Step+1e-10);
                preview.Strike(cx,cy);preview.Advance(.30+ticks*ModernMatch.Step);
                Check(Math.Abs(preview.BallX-contactSample.X)<1e-9 && Math.Abs(preview.BallZ-contactSample.Z)<1e-9 && Math.Abs(preview.BallHeight-contactSample.Height)<1e-9,
                    "Shot/social: preview and actual fixed-step flight agree in weather "+weather,passed);
            }
            var invalid=Ready();
            Check(!invalid.PreviewFlight(0,0,0,0,.5).Valid && !invalid.PreviewFlight(0,.23,2,0,.5).Valid &&
                !invalid.PreviewFlight(0,.23,0,Double.NaN,.5).Valid,
                "Shot/social: invalid preview gestures cannot emit invalid coordinates",passed);

            var social=new ModernMatch();
            Check(social.CanPostSocial && social.Profile.lastSocialMatch==-1 && social.Profile.socialChoice==0,
                "Shot/social: a new career can make its first weekly post",passed);
            Check(social.PostSocial(true) && social.Profile.trust==52 && social.Profile.chemistry==57 && social.Profile.followers==145 && social.Profile.focus==50,
                "Shot/social: team post applies exactly the advertised rewards",passed);
            Check(!social.CanPostSocial && !social.PostSocial(false) && !social.PostSocial(true) && social.Profile.followers==145 && social.Profile.socialChoice==1,
                "Shot/social: repeated or changed post cannot farm the same week",passed);
            var restored=ModernMatch.Restore(social.Capture());
            Check(!restored.CanPostSocial && !restored.PostSocial(false) && restored.Profile.lastSocialMatch==0 && restored.Profile.socialChoice==1,
                "Shot/social: weekly lock and chosen post survive model restore",passed);
            Complete(restored);
            Check(restored.Profile.matches==1 && restored.CanPostSocial,
                "Shot/social: completing the match unlocks the next weekly post",passed);
            int followers=restored.Profile.followers,focus=restored.Profile.focus,trust=restored.Profile.trust,chemistry=restored.Profile.chemistry;
            Check(restored.PostSocial(false) && restored.Profile.followers==followers+60 && restored.Profile.focus==focus-3 && restored.Profile.trust==trust && restored.Profile.chemistry==chemistry && restored.Profile.socialChoice==2,
                "Shot/social: showcase post trades only focus for its advertised reach",passed);
            var capped=new ModernMatch(new ModernProfile {trust=99,chemistry=99,followers=999999990});
            capped.PostSocial(true);
            Check(capped.Profile.trust==100 && capped.Profile.chemistry==100 && capped.Profile.followers==1000000000,
                "Shot/social: team-post rewards respect profile limits",passed);
            var lowFocus=new ModernMatch(new ModernProfile {focus=1,followers=999999990});lowFocus.PostSocial(false);
            Check(lowFocus.Profile.focus==0 && lowFocus.Profile.followers==1000000000 && ModernMatch.Valid(lowFocus.Capture()),
                "Shot/social: showcase cost and reward cannot underflow or exceed save limits",passed);
            Complete(capped);capped.Message(false);
            Check(capped.Profile.followers==1000000000 && ModernMatch.Valid(capped.Capture()),
                "Shot/social: match and message rewards remain valid after social follower cap",passed);
            var paused=new ModernMatch();paused.Paused=true;
            Check(!paused.CanPostSocial && !paused.PostSocial(true) && paused.Profile.followers==120,
                "Shot/social: paused social actions cannot change progression",passed);
            paused.Paused=false;paused.Start();
            Check(!paused.CanPostSocial && !paused.PostSocial(false) && paused.Profile.socialChoice==0,
                "Shot/social: an in-match social action cannot change progression",passed);

            var legacy=new ModernMatch().Capture();legacy.profile.lastSocialMatch=0;legacy.profile.socialChoice=0;
            Check(ModernMatch.Valid(legacy) && legacy.profile.lastSocialMatch==0,
                "Shot/social: validation accepts old zero defaults without mutating the record",passed);
            var migrated=ModernMatch.Restore(legacy);
            Check(migrated.Profile.lastSocialMatch==-1 && migrated.CanPostSocial && migrated.Profile.version==2,
                "Shot/social: absent-field zero defaults normalize to first-week availability",passed);
            var corrupt=new ModernMatch().Capture();corrupt.profile.socialChoice=3;
            Check(!ModernMatch.Valid(corrupt),"Shot/social: unknown social choice is rejected",passed);
            corrupt.profile.socialChoice=1;corrupt.profile.lastSocialMatch=-1;
            Check(!ModernMatch.Valid(corrupt),"Shot/social: a claimed post without a posted week is rejected",passed);
            corrupt.profile.lastSocialMatch=1;
            Check(!ModernMatch.Valid(corrupt),"Shot/social: a post from a future week is rejected",passed);
            return passed.ToArray();
        }
        private static ModernMatch Ready(int matches=0)
        {var m=new ModernMatch(new ModernProfile {matches=matches});m.Start();m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);return m;}
        private static void Aim(ModernMatch m,double x)
        {double ratio=(m.BallX-x)*(1-m.BallZ)/(1.35*(m.AimDepth-m.BallZ));double y=.23/Math.Sqrt(1+ratio*ratio);if(!m.Fire(ratio*y,y))throw new Exception("Cannot aim shot/social fixture");}
        private static void Complete(ModernMatch m)
        {m.Start();m.Advance(20);m.Next();m.Advance(20);m.Next();m.Advance(1.65);m.Intercept();m.Next();if(!m.Finish())throw new Exception("Cannot complete social fixture");}
        private static bool Same(ShotPreviewPoint a,ShotPreviewPoint b)
        {return Math.Abs(a.X-b.X)<1e-9 && Math.Abs(a.Z-b.Z)<1e-9 && Math.Abs(a.Height-b.Height)<1e-9;}
        private static void Check(bool ok,string name,List<string> passed)
        {if(!ok)throw new Exception(name);passed.Add(name);}
    }
}
