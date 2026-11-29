using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    public static class G03ExpansionFootballChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool ok,string message){if(!ok)throw new Exception("Expansion football: "+message);checks.Add(message);}
        private static ModernMatch Fixture(string id,WeatherKind weather=WeatherKind.Sunny)
        {
            var m=new ModernMatch();Check(m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=weather}),"Starts "+id+" / "+weather);return m;
        }
        private static void Control(ModernMatch m,double swipe=0)
        {m.Advance(1.6);Check(m.FirstTouch(swipe),"First touch accepted: "+m.ScenarioId);m.Advance(.16);}
        private static double PullTo(ModernMatch m,double targetX,double targetZ,double pullY)
        {return (m.BallX-targetX)*pullY*(1-m.BallZ)/(1.35*Math.Max(.1,targetZ-m.BallZ));}
        private static void Shot(ModernMatch m,double x=0,double contactY=.30)
        {Check(m.Fire(PullTo(m,x,1,.22),.22),"Aimed shot enters Contact: "+m.ScenarioId);Check(m.Strike(0,contactY),"Actual contact accepted: "+m.ScenarioId);}
        private static void FinishOpportunity(ModernMatch m)
        {
            for(int i=0;i<2200&&m.Phase!=ModernPhase.Result&&m.Phase!=ModernPhase.Summary;i++)
            {
                if(m.Phase==ModernPhase.Aim&&!m.Controlling&&!m.Dribbling)Shot(m,.36,.35);
                m.Advance(1.0/120);
            }
            Check(m.Phase==ModernPhase.Result,"Opportunity reaches result without dead phase: "+m.ScenarioId);
        }
        public static string[] Run()
        {
            checks.Clear();Check(ModernScenarioCatalog.All.Length==12&&ModernScenarioCatalog.DepthScenarios.Length==6,"Original catalogs retain their exact lengths");
            Check(ModernScenarioCatalog.ExpansionScenarios.Length==5,"Five additive expansion fixtures available");
            foreach(var s in ModernScenarioCatalog.ExpansionScenarios)
            foreach(WeatherKind weather in Enum.GetValues(typeof(WeatherKind)))
            {
                Check(ModernScenarioCatalog.Find(s.Id,1)==s,"Stable expansion ID resolves "+s.Id);
                var m=Fixture(s.Id,weather);Check(ModernMatch.Valid(m.Capture()),"New fixture captured valid before input "+s.Id);
                Control(m);Shot(m,.35,.3);
                Check(m.LastAttempt!=null&&m.LastAttempt.scenarioId==s.Id&&m.LastAttempt.contactY==.3,"Coach samples the actual first committed contact");
                FinishOpportunity(m);
                Check(m.LastAttempt!=null&&m.LastAttempt.resolved&&ModernCoachAttempt.Valid(m.LastAttempt),"Real contact yields finite resolved coach metrics "+s.Id+"/"+weather);
                var attempts=m.CoachAttempts;
                for(int i=0;i<attempts.Length;i++)Check(attempts[i].scenarioId==s.Id&&attempts[i].contactY==(i==0?.3:.35)&&attempts[i].resolved&&ModernCoachAttempt.Valid(attempts[i]),"Every real contact including rebound has its own measured input "+i);
                var detached=m.LastAttempt;detached.feedback="tamper";Check(m.LastAttempt.feedback!="tamper","LastAttempt is a detached snapshot");
                Check(m.Next()&&m.Phase==ModernPhase.Summary,"Fixture can reach summary");
                Check(m.Finish()&&m.Phase==ModernPhase.Home&&m.Profile.matches==0&&m.Profile.coins==250,"Practice finish cannot advance career or award money");
            }
            Dribbles();Chain();SetPieces();StationaryBalls();SignatureTrajectories();Persistence();Cadence();Career();
            return checks.ToArray();
        }
        private static void Dribbles()
        {
            var left=Fixture("duel-dribble");Control(left);
            Check(left.CanDribble,"One-on-one offers dribble only after control");
            double x=left.BallX,z=left.BallZ,px=left.PlayerX;
            Check(!left.Dribble(0)&&left.Dribble(-1),"Dribble accepts only signed direction");
            Check(!left.Fire(0,.23)&&!left.SelectPass(true)&&!left.Dribble(1),"Ongoing dribble rejects competing inputs");
            left.Advance(.25);
            Check(left.Dribbling&&left.BallX<x-.04&&left.BallZ>z+.02&&left.PlayerX<px,"Dribble physically carries ball and player during motion");
            left.Paused=true;double frozen=left.BallX;left.Advance(2);Check(left.BallX==frozen,"Paused dribble freezes simulation");left.Paused=false;
            left.Advance(.4);
            Check(left.DribbleSuccess&&left.Phase==ModernPhase.Aim&&!left.CanDribble,"Open-side dribble reaches a new controllable position once");
            Shot(left,.3);FinishOpportunity(left);
            var right=Fixture("duel-dribble");Control(right);Check(right.Dribble(1),"Occupied-side input still starts visible movement");right.Advance(.6);
            Check(!right.DribbleSuccess&&right.Phase==ModernPhase.Result&&right.Result.Contains("TOP KAYBI"),"Occupied exit leads to actual loss instead of guaranteed success");
            var legacy=Fixture("open-play");Control(legacy);Check(!legacy.CanDribble&&!legacy.Dribble(-1),"Legacy fixture action contract unchanged");
        }
        private static void Pass(ModernMatch m)
        {
            Check(m.SelectPass(true),"Fresh chain decision permits pass");
            double target=m.TeammateX;
            Check(m.Fire(PullTo(m,target,m.TeammateZ,.22),.22)&&m.Strike(0,.9),"Chain pass uses real aim/contact");
            for(int i=0;i<1000&&m.Phase!=ModernPhase.Result&&m.Phase!=ModernPhase.Aim;i++)m.Advance(1.0/120);
            Check(m.Phase==ModernPhase.Aim&&m.PassCompleted,"Real ball arrives at Efe and returns to player control");
        }
        private static void Chain()
        {
            var m=Fixture("chain-attack");Control(m);Pass(m);
            Check(m.ChainPasses==1&&m.CompletedPasses==1&&m.CanPass,"First pass preserves same attack and exposes second decision");
            string id=m.MatchId;int pos=m.Position;double firstZ=m.BallZ;m.Advance(.40);Pass(m);
            Check(m.MatchId==id&&m.Position==pos&&m.ChainPasses==2&&m.CompletedPasses==2&&m.BallZ>firstZ+.10,"Second pass progresses physically without resetting position or match");
            Check(!m.CanPass&&!m.SelectPass(true),"Chain is bounded to two passes per opportunity");
            Shot(m,.35);FinishOpportunity(m);var actions=m.CoachAttempts;
            Check(actions.Length>=3&&actions.Length<=4&&actions[0].pass&&actions[1].pass&&!actions[2].pass,"Two real pass attempts and finishing contact recorded separately, including a possible rebound");
        }
        private static void SetPieces()
        {
            var wall=Fixture("set-free-kick");double x=wall.Defender1X;wall.Advance(.6);
            Check(Math.Abs(wall.Defender1X-x)>.008,"Free-kick wall physically shifts before release");
            ControlAfterReceive(wall);Shot(wall,.34,-.4);wall.Advance(.2);
            Check(wall.WallJumpHeight>.02,"Wall jump exposes same height used by collision");
            var p=Fixture("set-penalty");Check(!p.Defender1Active&&!p.Defender2Active,"Penalty has no outfield blocker");
            double minimum=p.KeeperX,maximum=p.KeeperX;
            for(int i=0;i<72;i++){p.Advance(1.0/60);minimum=Math.Min(minimum,p.KeeperX);maximum=Math.Max(maximum,p.KeeperX);}
            Check(maximum-minimum>.06&&minimum>=-.11&&maximum<=.11,"Penalty keeper makes bounded visible pre-shot travel, including possible center crossing");ControlAfterReceive(p);
            Check(!p.CanPass&&!p.SelectPass(true)&&!p.CanDribble,"Penalty offers only relevant shot actions");Shot(p,-.35);FinishOpportunity(p);
            var left=Fixture("set-penalty");var right=Fixture("set-penalty");Control(left);Control(right);
            Check(left.Fire(-.12,.22)&&right.Fire(.12,.22)&&Math.Abs(left.TargetX-right.TargetX)>.3,"Opposite penalty targets really differ");
            left.Advance(.20);right.Advance(.20);
            Check(Math.Abs(left.KeeperX-right.KeeperX)<1e-10&&Math.Abs(left.KeeperVelocity-right.KeeperVelocity)<1e-10,"Unreleased aim cannot influence penalty keeper footwork");
            Check(left.Strike(0,.3)&&right.Strike(0,.3),"Both penalty contacts accepted");left.Advance(.35);right.Advance(.35);
            Check(Math.Abs(left.KeeperX-right.KeeperX)<1e-10&&left.Time<left.Reaction,"Penalty keeper waits for observed flight reaction before choosing a side");
            var c=Fixture("set-corner");c.Advance(1.6);
            Check(c.FirstTimeAvailable&&c.SelectedFinish==FootballFinish.Header&&c.BallHeight>.18,"Corner has a genuine high service and timed header window");
            Check(c.Fire(0,.23)&&c.Strike(0,.4),"Corner heading uses normal contact controls");
            Check(c.LaunchBallHeight>.18,"Header does not relocate elevated ball to ground");FinishOpportunity(c);
            var early=Fixture("set-corner");early.Advance(1.1);Check(!early.Fire(0,.23),"Early corner finish rejected without losing possession");early.Advance(1.5);
            Check(early.Phase==ModernPhase.Aim&&early.SelectedFinish==FootballFinish.Ground,"Unplayed corner falls back to safe control");
        }
        private static void ControlAfterReceive(ModernMatch m)
        {if(m.Phase==ModernPhase.Receive){m.Advance(Math.Max(0,1.6-m.Time));Check(m.FirstTouch(0),"Set-piece first touch");m.Advance(.16);}}
        private static void StationaryBalls()
        {
            foreach(string id in new[]{"set-free-kick","set-penalty"})
            {
                var still=Fixture(id);double x=still.BallX,z=still.BallZ;
                Check(still.IsStationarySetPiece&&still.BallHeight==0,"Awarded dead ball starts on the ground "+id);
                foreach(double step in new[]{.4,.4,.4,.4})
                {still.Advance(step);Check(still.BallX==x&&still.BallZ==z&&still.BallHeight==0,"Dead ball remains fixed throughout preparation "+id);}
                foreach(double swipe in new[]{-.23,0,.23})
                {
                    var m=Fixture(id);m.Advance(1.6);Check(m.FirstTouch(swipe),"Stationary setup accepts preparation input "+id+"/"+swipe);m.Advance(.16);
                    Check(m.BallX==x&&m.BallZ==z&&m.BallHeight==0&&m.TouchQuality==1&&m.TouchEscapeQuality==1,"Setup swipe cannot relocate or downgrade a dead ball "+id+"/"+swipe);
                    Shot(m,.3);Check(m.LaunchX==x&&m.LaunchZ==z&&m.LaunchBallHeight==0,"Real strike launches from awarded location "+id+"/"+swipe);
                }
                var automatic=Fixture(id);automatic.Advance(2.6);
                Check(automatic.Phase==ModernPhase.Aim&&automatic.BallX==x&&automatic.BallZ==z&&automatic.BallHeight==0&&automatic.TouchQuality==1,"Automatic preparation preserves the same awarded dead ball "+id);
                foreach(int foot in new[]{0,1})
                {
                    var stance=new ModernMatch();Check(ModernPlayerDevelopment.ChooseIdentity(stance.Profile,foot,0),"Stationary stance uses actual chosen foot "+foot);
                    Check(stance.StartFixture(new ScenarioFixture{Id=id,Seed=7}),"Stationary chosen-foot fixture starts "+id);
                    double side=foot==1?.10:-.10;
                    Check(Math.Abs(stance.PlayerX-stance.ReceiveX-side)<1e-10&&stance.BallX==x&&stance.BallZ==z,"Initial body offset respects chosen foot without moving awarded ball "+id+"/"+foot);
                    Control(stance);
                    Check(Math.Abs(stance.PlayerX-stance.ReceiveX-side)<1e-10&&Math.Abs(stance.PlayerZ-(stance.ReceiveZ-.11))<1e-10&&stance.BallX==x&&stance.BallZ==z,"Preparation keeps actual player beside the fixed ball "+id+"/"+foot);
                    Shot(stance,.30);Check(stance.StrikingLeftFoot==(foot==1),"Ball side commits the chosen striking foot "+id+"/"+foot);
                    stance.Advance(.30);
                    Check(Math.Abs(stance.PlayerX-stance.LaunchX)<1e-10&&Math.Abs(stance.PlayerZ-(stance.LaunchZ-.055))<1e-10&&stance.BallX==x&&stance.BallZ==z,"Normal bounded contact approach reaches striking location while ball remains fixed "+id+"/"+foot);
                }
            }
            var running=Fixture("open-play");double incomingX=running.BallX;running.Advance(.4);
            Check(!running.IsStationarySetPiece&&Math.Abs(running.BallX-incomingX)>.05,"Existing receiving-pass scenario still moves normally");
        }
        private sealed class TrajectoryEvidence
        {
            public ShotPreviewPoint preview;
            public double vx,vz,liveX,liveZ;
        }
        private static TrajectoryEvidence SignatureFlight(SignatureSkill skill,bool pass,bool legacy)
        {
            // A valid earned-career snapshot, then real Equip + real fixture input. Acquisition rules
            // are tested separately; this verifies the ability reaches both the preview and live ball.
            var m=new ModernMatch(new ModernProfile{matches=5,goals=5});ModernExpansionCareer.Activate(m.Profile);
            m.Profile.expansionStartMatch=0;m.Profile.expansionMatches=5;m.Profile.expansionGoals=5;m.Profile.expansionGoodShots=5;m.Profile.expansionPasses=4;
            ModernSignatureSkills.Refresh(m.Profile);
            if(skill!=SignatureSkill.None)Check(ModernSignatureSkills.Equip(m.Profile,0,skill),"Earned skill actually equipped for trajectory comparison "+skill);
            Check(ModernExpansionCareer.Valid(m.Profile),"Ability comparison uses a valid earned profile "+skill);
            string id=legacy?"open-play":pass?"chain-attack":"set-free-kick";
            Check(m.StartFixture(new ScenarioFixture{Id=id,Seed=7}),"Ability comparison starts actual fixture "+id);
            Control(m);if(pass)Check(m.SelectPass(true),"Ability comparison selects a genuine pass");
            var preview=m.PreviewFlight(.045,.21,.6,.15,.55);
            Check(preview.Valid&&m.Fire(.045,.21)&&m.Strike(.6,.15),"Ability comparison uses valid preview, launch and contact");
            var e=new TrajectoryEvidence{preview=preview,vx=m.BallVelocityX,vz=m.BallVelocityZ};
            m.Advance(.40);Check(m.Phase==ModernPhase.Flight,"Comparison samples real travelling ball before any wall or receiver impact");
            e.liveX=m.BallX;e.liveZ=m.BallZ;return e;
        }
        private static void SignatureTrajectories()
        {
            var shot=SignatureFlight(SignatureSkill.None,false,false);
            var outside=SignatureFlight(SignatureSkill.OutsideFoot,false,false);
            Check(Math.Abs(outside.preview.X-shot.preview.X)>1e-5&&Math.Abs(outside.liveX-shot.liveX)>1e-5,"Earned outside-foot skill changes actual predicted and live curved trajectory");
            var placed=SignatureFlight(SignatureSkill.PlacedShot,false,false);
            Check(placed.vz<shot.vz&&Math.Abs(placed.preview.X-shot.preview.X)>1e-5&&placed.liveZ<shot.liveZ,"Earned placed shot changes actual release speed and predicted/live ball path");
            var pass=SignatureFlight(SignatureSkill.None,true,false);var oneTouch=SignatureFlight(SignatureSkill.OneTouch,true,false);
            Check(oneTouch.vz>pass.vz&&Math.Abs(oneTouch.vx)>Math.Abs(pass.vx)&&oneTouch.preview.Z>pass.preview.Z&&oneTouch.liveZ>pass.liveZ,"Earned one-touch skill accelerates actual pass in preview and live flight");
            foreach(bool isPass in new[]{false,true})
            {
                var unchanged=SignatureFlight(SignatureSkill.None,isPass,true);
                foreach(SignatureSkill skill in new[]{SignatureSkill.OutsideFoot,SignatureSkill.PlacedShot,SignatureSkill.OneTouch})
                {
                    var equipped=SignatureFlight(skill,isPass,true);
                    Check(Math.Abs(equipped.vx-unchanged.vx)<1e-10&&Math.Abs(equipped.vz-unchanged.vz)<1e-10&&
                        Math.Abs(equipped.preview.X-unchanged.preview.X)<1e-10&&Math.Abs(equipped.preview.Z-unchanged.preview.Z)<1e-10&&
                        Math.Abs(equipped.liveX-unchanged.liveX)<1e-10&&Math.Abs(equipped.liveZ-unchanged.liveZ)<1e-10,
                        "Legacy v1 fixture retains its actual trajectory despite equipment "+skill+"/pass="+isPass);
                }
            }
        }
        private static void Persistence()
        {
            var m=Fixture("duel-dribble");Control(m);m.Dribble(-1);m.Advance(.2);
            var record=m.Capture();Check(ModernMatch.Valid(record),"Transient dribble capture valid");var restored=ModernMatch.Restore(record);
            Check(restored.Phase==ModernPhase.Receive&&!restored.Dribbling&&restored.CoachAttempts.Length==0,"Restore restarts transient action without stale input or measurements");
            var shot=Fixture("set-penalty");Control(shot);Shot(shot,.35);FinishOpportunity(shot);
            var result=shot.Capture();Check(ModernMatch.Valid(result),"Result coach record valid");var replay=ModernMatch.Restore(result);
            Check(replay.CoachAttempts.Length==1&&replay.LastAttempt.outcome==shot.Result,"Completed measurements survive result restore");
            result.coachAttempts[0].contactX=Double.NaN;Check(!ModernMatch.Valid(result),"Nonfinite action save rejected");
            result=shot.Capture();result.contextHomeGoals=1;Check(!ModernMatch.Valid(result),"Practice cannot smuggle team lead into career record");
            ChainStoreRestore();
        }
        private static void ChainStoreRestore()
        {
            var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);m.Start();Control(m);Pass(m);m.Advance(.4);Pass(m);
            Check(m.ChainPasses==2&&m.CompletedPasses==2,"Real career chain counted two passes before disk save");
            string directory=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Tools/ExpansionQA/ChainStore-"+Guid.NewGuid().ToString("N")));
            var store=new ModernStore(directory);Check(store.Save(m),"Transient career chain writes through real save wrapper");
            var loaded=store.Load();Check(loaded.Phase==ModernPhase.Receive&&loaded.ChainPasses==0&&loaded.CompletedPasses==0&&!loaded.PassCompleted,"Disk reload rolls back only restarted chain passes");
            Control(loaded);Pass(loaded);loaded.Advance(.4);Pass(loaded);
            Check(loaded.CompletedPasses==2&&ModernMatch.Valid(loaded.Capture()),"Replayed chain cannot inflate passes beyond two");
            Shot(loaded,.35);FinishOpportunity(loaded);Check(loaded.Next()&&loaded.Position==1,"Completed first opportunity advances normally");
            Check(store.Save(loaded),"Second opportunity captured through real career store");
            var second=store.Load();Check(second.Position==1&&second.CompletedPasses==2&&ModernMatch.Valid(second.Capture()),"Restart of next opportunity retains previous genuine passes");
        }
        private static void Cadence()
        {
            var a=Fixture("duel-dribble");var b=Fixture("duel-dribble");Control(a);Control(b);a.Dribble(-1);b.Dribble(-1);
            for(int i=0;i<18;i++)a.Advance(1.0/30);for(int i=0;i<72;i++)b.Advance(1.0/120);
            Check(Math.Abs(a.BallX-b.BallX)<1e-10&&Math.Abs(a.PlayerX-b.PlayerX)<1e-10&&a.Phase==b.Phase,"Dribble is render-rate independent");
        }
        private static void Career()
        {
            var old=new ModernMatch();old.Start();Check(old.ScenarioId=="open-play"&&old.TeamHomeScore==old.Goals,"Unactivated legacy career remains unchanged");
            for(int i=0;i<4;i++)
            {
                var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);m.Profile.matches=i;m.Start();
                Check(m.IsExpansion,"Activated career schedules new opportunities "+i);
                Check(m.TeamHomeScore==m.Goals+m.ContextHomeGoals&&m.ContextHomeGoals==(i==1?1:0),"Team lead never invents personal goals "+i);
                Check(m.OpponentGoals==(i==0||i==3?1:0),"Context changes actual initial away score "+i);
                Check(m.ScenarioMinute==new[]{86,82,71,77}[i],"Career context exposes correct match minute "+i);
                if(i==2)Check(!m.Defender2Active,"Ten-man opponent has one fewer physical defender");
                Check(ModernMatch.Valid(m.Capture()),"Context state saves valid "+i);
            }
        }
    }
}
