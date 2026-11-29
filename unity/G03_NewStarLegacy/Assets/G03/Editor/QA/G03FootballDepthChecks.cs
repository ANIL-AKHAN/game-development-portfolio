using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    // Rule-only checks. Caller owns Editor lifecycle, visibility and evidence files.
    public static class G03FootballDepthChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool value,string description)
        {if(!value)throw new Exception("Football depth: "+description);checks.Add(description);}
        private static ModernMatch Fixture(string id,WeatherKind weather=WeatherKind.Sunny)
        {
            var m=new ModernMatch(new ModernProfile());
            Check(m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=weather}),"Fixture starts: "+id+"/"+weather);
            return m;
        }
        public static string[] Run()
        {
            checks.Clear();
            Check(ModernScenarioCatalog.All.Length==12,"Twelve immutable legacy scenarios retained");
            Check(ModernScenarioCatalog.DepthScenarios.Length==6,"Six additive depth opportunities available");
            foreach(var s in ModernScenarioCatalog.DepthScenarios)
            {
                Check(ModernScenarioCatalog.Find(s.Id,1)==s,"ID/version lookup is stable: "+s.Id);
                Check(ModernMatch.Valid(Fixture(s.Id).Capture()),"New fixture is save-valid: "+s.Id);
            }
            var legacy=Fixture("open-play");legacy.Advance(1.6);
            Check(!legacy.FirstTimeAvailable&&!legacy.Fire(0,.2)&&!legacy.SelectFinish(FootballFinish.Chip),"Legacy receive/action contract unchanged");
            foreach(string id in new[]{"first-time-volley","high-cross-header"})
            foreach(WeatherKind weather in new[]{WeatherKind.Sunny,WeatherKind.Rain,WeatherKind.Snow,WeatherKind.Sunset})
                Aerial(id,weather);
            var control=Fixture("high-cross-header");control.Advance(1.6);
            Check(control.FirstTouch(-.12),"Aerial safe-control alternative accepted");control.Advance(.16);
            Check(control.SelectedFinish==FootballFinish.Ground&&control.BallHeight==0,"Aerial control lands before normal shot");
            var late=Fixture("high-cross-header");late.Advance(1.96);
            Check(!late.FirstTimeAvailable&&!late.Fire(0,.23),"Late aerial release rejected without consuming opportunity");
            late.Advance(.55);
            Check(late.Phase==ModernPhase.Aim&&late.SelectedFinish==FootballFinish.Ground,"Expired aerial window falls back to safe control");
            var rush=Fixture("keeper-rush");rush.Advance(1.6);rush.FirstTouch(0);rush.Advance(2);
            Check(rush.KeeperZ<.85&&rush.KeeperZ>=.67,"Keeper physically advances with bounded depth");
            Check(rush.Fire(0,.23)&&rush.Strike(0,1),"Low shot against advancing keeper accepted");
            // A saved hard shot may legitimately return to Aim after the player recovers the rebound.
            // Drive that real second-shot input rather than treating an interactive phase as a dead end.
            CompleteOpportunity(rush,"Advancing keeper encounter",true);
            var runner=Fixture("through-run");double z=runner.TeammateZ;runner.Advance(2.2);
            Check(runner.TeammateZ>z+.06,"Through runner moves forward before pass release");
            var screen=Fixture("screened-pass");double x=screen.Defender1X;screen.Advance(2);
            Check(Math.Abs(screen.Defender1X-x)>.015&&screen.PassLaneRisk>=0&&screen.PassLaneRisk<=1,"Defender shades visible passing lane");
            var a=Fixture("keeper-rush");var b=Fixture("keeper-rush");
            for(int i=0;i<60;i++)a.Advance(1.0/30);for(int i=0;i<240;i++)b.Advance(1.0/120);
            Check(Math.Abs(a.KeeperZ-b.KeeperZ)<1e-10&&Math.Abs(a.PlayerX-b.PlayerX)<1e-10&&Math.Abs(a.BallHeight-b.BallHeight)<1e-10,"Depth policy is render-rate independent");
            a.Paused=true;double before=a.KeeperZ;a.Advance(3);
            Check(a.KeeperZ==before&&!a.FirstTimeAvailable,"Pause freezes depth policy and input");
            FootSelection();CareerDevelopment();
            var career=WithIdentity(0);career.Start();
            Check(career.IsFootballDepth,"Chosen identity opens depth in career, not only fixtures");
            var oldCareer=new ModernMatch();oldCareer.Start();
            Check(oldCareer.ScenarioId=="open-play","Unchosen legacy career preserves opening");
            return checks.ToArray();
        }
        private static ModernMatch WithIdentity(int dominant,int match=0)
        {
            // Construct/migrate first, then choose through the actual career API.
            // A depthVersion=0 record intentionally discards unversioned identity fields.
            var m=new ModernMatch(new ModernProfile{matches=match});
            Check(ModernPlayerDevelopment.ChooseIdentity(m.Profile,dominant,0)&&m.Profile.identityChosen&&m.Profile.strongFoot==dominant,
                "Real identity-selection flow retains dominant foot: "+dominant);
            return m;
        }
        private static ModernMatch FootShot(int side,int dominant,string id="keeper-rush")
        {
            var m=WithIdentity(dominant);
            m.StartFixture(new ScenarioFixture{Id=id,Seed=7});m.Advance(1.6);m.FirstTouch(side*.23);m.Advance(.16);
            Check(m.Fire(0,.23),"Foot selection shot committed: "+side+"/"+dominant+"/"+id);
            Check(m.Strike(.2,.2),"Foot selection contact accepted: "+side+"/"+dominant+"/"+id);
            return m;
        }
        private static ModernMatch CareerReady(int match,int dominant,bool upgraded,double swipe=0,double receiveTime=1.35)
        {
            var m=WithIdentity(dominant,match);
            if(upgraded)
            {
                m.Profile.developmentPoints=9;
                for(int skill=0;skill<3;skill++)for(int level=0;level<3;level++)
                    Check(ModernPlayerDevelopment.Upgrade(m.Profile,skill),"Real development purchase accepted: "+match+"/"+skill+"/"+level);
            }
            Check(m.Start(),"Development career starts: "+match);
            Check(!m.IsFootballDepth&&m.UsesDevelopment&&m.ScenarioId==ModernScenarioCatalog.AttackForMatch(match,0).Id,
                "Original career geometry retains active development: "+match);
            m.Advance(receiveTime);Check(m.FirstTouch(swipe),"Development career control accepted: "+match);m.Advance(.16);
            return m;
        }
        private static void CareerDevelopment()
        {
            foreach(int match in new[]{1,2})
            {
                var basic=CareerReady(match,0,false);var trained=CareerReady(match,0,true);
                Check(trained.TouchQuality>basic.TouchQuality+.04,"Purchased control improves old-geometry career first touch: "+match);
                Check(basic.Fire(0,.23)&&basic.Strike(0,.2)&&trained.Fire(0,.23)&&trained.Strike(0,.2),"Career finishing comparison uses real input: "+match);
                Check(trained.BallVelocityZ>basic.BallVelocityZ*1.05,"Purchased finishing improves old-geometry career shot speed: "+match);
                var basicPass=CareerReady(match,0,false);var trainedPass=CareerReady(match,0,true);
                Check(basicPass.SelectPass(true)&&trainedPass.SelectPass(true)&&basicPass.Fire(0,.23)&&trainedPass.Fire(0,.23),"Career pass comparison uses real pass selection: "+match);
                double basicCurve=Math.Abs(basicPass.PreviewFlight(.6,.1,.3).X-basicPass.PreviewFlight(0,.1,.3).X);
                double trainedCurve=Math.Abs(trainedPass.PreviewFlight(.6,.1,.3).X-trainedPass.PreviewFlight(0,.1,.3).X);
                Check(basicCurve>1e-5&&trainedCurve<basicCurve*.97,"Purchased passing damps off-center error in old-geometry career: "+match);
                var left=CareerReady(match,1,false,-.23,1.6);var right=CareerReady(match,0,false,-.23,1.6);
                Check(left.Fire(0,.23)&&left.Strike(0,.2)&&right.Fire(0,.23)&&right.Strike(0,.2),"Career foot comparison committed: "+match);
                Check(left.StrikingLeftFoot&&right.StrikingLeftFoot&&!left.UsingWeakFoot&&right.UsingWeakFoot&&Math.Abs(right.BallVelocityZ/left.BallVelocityZ-.90)<1e-10,
                    "Old-geometry real career uses actual dominant-foot mechanics: "+match);
                Check(left.KeeperZ==1&&!left.FirstTimeAvailable&&!left.CanSelectFinish(FootballFinish.Chip),"Development preserves old opportunity and keeper policy: "+match);
            }
            var plain=WithIdentity(0);var upgraded=WithIdentity(0);
            upgraded.Profile.developmentPoints=9;
            for(int skill=0;skill<3;skill++)for(int level=0;level<3;level++)ModernPlayerDevelopment.Upgrade(upgraded.Profile,skill);
            foreach(var m in new[]{plain,upgraded}){m.StartFixture(new ScenarioFixture{Id="open-play"});m.Advance(1.35);m.FirstTouch(0);m.Advance(.16);m.Fire(0,.23);m.Strike(.3,.2);}
            Check(!upgraded.UsesDevelopment&&plain.TouchQuality==upgraded.TouchQuality&&plain.BallVelocityX==upgraded.BallVelocityX&&plain.BallVelocityZ==upgraded.BallVelocityZ&&plain.BallVelocityY==upgraded.BallVelocityY,
                "Version-one old fixtures retain exact outcome contract even with purchased skills");
        }
        private static void FootSelection()
        {
            foreach(int side in new[]{-1,1})
            {
                int dominant=side<0?1:0;
                var strong=FootShot(side,dominant);var weak=FootShot(side,1-dominant);
                Check(strong.StrikingLeftFoot==(side<0)&&weak.StrikingLeftFoot==(side<0),"Ball side commits actual left/right striking foot: "+side);
                Check(!strong.UsingWeakFoot&&weak.UsingWeakFoot,"Dominant foot has mechanical identity: "+side);
                Check(Math.Abs(weak.BallVelocityZ/strong.BallVelocityZ-.90)<1e-10,"Weak-foot launch has bounded ten-percent pace cost: "+side);
                bool selected=weak.StrikingLeftFoot;weak.Advance(.22);
                Check(weak.StrikingLeftFoot==selected&&weak.UsingWeakFoot,"Committed foot retained while approach closes side gap: "+side);
                var oldStrong=FootShot(side,dominant,"open-play");var oldWeak=FootShot(side,1-dominant,"open-play");
                Check(!oldStrong.UsingWeakFoot&&!oldWeak.UsingWeakFoot&&Math.Abs(oldStrong.BallVelocityZ-oldWeak.BallVelocityZ)<1e-12&&Math.Abs(oldStrong.BallVelocityY-oldWeak.BallVelocityY)<1e-12,"Legacy fixture trajectories unaffected by dominant-foot identity: "+side);
            }
            var head=WithIdentity(1);
            head.StartFixture(new ScenarioFixture{Id="high-cross-header"});head.Advance(1.6);head.Fire(0,.23);head.Strike(0,0);
            Check(!head.UsingWeakFoot,"Header exempt from weak-foot penalty");
        }
        private static void CompleteOpportunity(ModernMatch m,string description,bool requireKeeperEncounter=false)
        {
            // First shot: six seconds covers the .30s animation and five-second flight timeout.
            // Stop as soon as a real rebound is collected so QA can supply the player's final shot.
            bool sawRebound=false,checkedKeeper=false;
            for(int i=0;i<720&&m.Phase!=ModernPhase.Result;i++)
            {
                m.Advance(ModernMatch.Step);
                if(requireKeeperEncounter&&!checkedKeeper&&(m.Phase==ModernPhase.Rebound||m.Phase==ModernPhase.Result))
                {
                    bool keeper=m.Phase==ModernPhase.Rebound?m.ReboundSource=="KALECİDEN SEKTİ":m.Result.StartsWith("KURTARIŞ!");
                    Check(keeper&&m.BallZ<.98&&Math.Abs(m.BallZ-m.KeeperZ)<=.14,description+": actual save occurs at advancing keeper depth");
                    checkedKeeper=true;
                }
                sawRebound|=m.Phase==ModernPhase.Rebound;
                if(m.Phase==ModernPhase.Aim)break;
            }
            if(m.Phase==ModernPhase.Rebound)m.Advance(1.81);
            if(m.Phase==ModernPhase.Aim)
            {
                Check(m.ReboundUsed&&m.WonBalls>0&&sawRebound,description+": second shot follows an actually recovered rebound");
                m.Advance(.16);
                Check(m.Fire(0,.23)&&m.Strike(0,.7),description+": recovered ball accepts final drag/contact input");
                for(int i=0;i<720&&m.Phase!=ModernPhase.Result;i++)m.Advance(ModernMatch.Step);
            }
            Check(m.Phase==ModernPhase.Result,description+": complete playable opportunity reaches Result (phase="+m.Phase+", time="+m.Time+", rebound="+m.ReboundUsed+")");
        }
        private static void Aerial(string id,WeatherKind weather)
        {
            var m=Fixture(id,weather);
            Check(!m.FirstTimeAvailable&&!m.Fire(0,.23),"Early first-time input rejected: "+id+weather);
            m.Advance(1.6);double height=m.BallHeight;
            Check(m.FirstTimeAvailable&&m.Fire(.015,.23)&&m.Strike(0,.1),"First-time drag/contact accepted: "+id+weather);
            Check(m.Phase==ModernPhase.Kick&&Math.Abs(m.LaunchBallHeight-height)<1e-12&&m.BallHeight==height,"Actual service height preserved: "+id+weather);
            Check(m.SelectedFinish==(id=="high-cross-header"?FootballFinish.Header:FootballFinish.Volley),"Correct anatomical action selected: "+id+weather);
            var selected=m.SelectedFinish;
            Check(!m.SelectFinish(FootballFinish.Chip)&&!m.SelectFinish(FootballFinish.Ground)&&m.SelectedFinish==selected,"Committed shot rejects stale finish callbacks: "+id+weather);
            var preview=m.PreviewFlight(0,.1,.1);
            double duration=Math.Sqrt(Math.Pow(m.TargetX-m.LaunchX,2)+Math.Pow(m.TargetZ-m.LaunchZ,2))/((.48+.67*m.Power)*MatchWeather.Speed(weather));
            int steps=(int)Math.Floor(Math.Max(.18,duration)*.1/ModernMatch.Step+1e-10);
            m.Advance(.30);m.Advance(steps*ModernMatch.Step);
            Check(m.Phase==ModernPhase.Flight&&Math.Abs(m.BallX-preview.X)<1e-9&&Math.Abs(m.BallHeight-preview.Height)<1e-9,"Preview and elevated live trajectory agree: "+id+weather);
            CompleteOpportunity(m,"Aerial "+id+weather);
        }
    }
}
