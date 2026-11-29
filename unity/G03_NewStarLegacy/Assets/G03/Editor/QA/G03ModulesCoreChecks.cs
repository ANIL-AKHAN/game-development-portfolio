using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    public static class G03ModulesCoreChecks
    {
        public static string[] Run()
        {
            var passed=new List<string>();
            Check((int)ModernPhase.Home==0&&(int)ModernPhase.ReturnPass==9&&(int)ModernPhase.Rebound==10,
                "Modules core: existing phase IDs are unchanged and rebound is appended",passed);
            var low=Receive("open-play",25);var normal=Receive("open-play",50);var high=Receive("open-play",75);
            Check(low.TouchWindow<normal.TouchWindow&&normal.TouchWindow<high.TouchWindow&&Math.Abs(high.TouchWindow-low.TouchWindow-.10)<1e-9,
                "Modules core: focus 25/50/75 changes the actual control window by a small amount",passed);
            low.Advance(1.35);normal.Advance(1.35);high.Advance(1.35);low.FirstTouch(-.2);normal.FirstTouch(-.2);high.FirstTouch(-.2);
            Check(low.TouchQuality<normal.TouchQuality&&normal.TouchQuality<high.TouchQuality,
                "Modules core: low focus really reduces an equally timed first touch",passed);
            var space=Receive("close-pressure");space.Advance(1.6);
            Check(space.TouchLeftClearance>space.TouchRightClearance+.15&&space.PreferredTouchSide==-1,
                "Modules core: two control spaces expose the actual nearby defender pressure",passed);
            var good=Receive("close-pressure");var bad=Receive("close-pressure");good.Advance(1.6);bad.Advance(1.6);
            good.FirstTouch(-.23);bad.FirstTouch(.23);good.Advance(.16);bad.Advance(.16);
            Check(good.TouchEscapeQuality>bad.TouchEscapeQuality&&good.TouchQuality>bad.TouchQuality&&bad.BallZ>good.BallZ,
                "Modules core: wrong first-touch space has a physical disadvantage at identical timing",passed);

            var defense=Receive("intercept-lane");defense.Advance(1.65);
            Check(!defense.Intercept()&&defense.Phase==ModernPhase.Defend,
                "Modules core: arbitrary tap cannot defend outside the career teaching match",passed);
            Check(defense.DefendDirectional(defense.DefenseDirectionX*.12,defense.DefenseDirectionY*.12)&&defense.Defended&&defense.WonBalls==1,
                "Modules core: a correctly timed directional intercept wins the ball",passed);
            Check(!defense.DefendDirectional(.1,-.1)&&defense.WonBalls==1,
                "Modules core: repeated directional input cannot win another ball",passed);
            var angle=Receive("intercept-lane");angle.Advance(1.65);angle.DefendDirectional(-angle.DefenseDirectionX*.12,-angle.DefenseDirectionY*.12);
            Check(!angle.Defended&&angle.OpponentGoals==2&&angle.Result.StartsWith("AÇI"),
                "Modules core: perfect timing with the wrong angle fails honestly",passed);
            var early=Receive("cutback-clearance");early.Advance(.8);early.DefendDirectional(early.DefenseDirectionX*.12,early.DefenseDirectionY*.12);
            Check(!early.Defended&&early.Result.StartsWith("ZAMANLAMA"),
                "Modules core: correct direction does not compensate for wrong timing",passed);
            var invalid=Receive("intercept-lane");invalid.Advance(1.6);
            Check(!invalid.DefendDirectional(0,0)&&!invalid.DefendDirectional(Double.NaN,0)&&invalid.Phase==ModernPhase.Defend,
                "Modules core: invalid defensive gestures do not consume the opportunity",passed);

            var ids=new HashSet<string>();var layouts=new HashSet<string>();var styles=new HashSet<RivalStyle>();
            foreach(var definition in ModernScenarioCatalog.All)
            {
                ids.Add(definition.Id);styles.Add(definition.Style);
                layouts.Add(definition.ReceiveX+":"+definition.ReceiveZ+":"+definition.IncomingX+":"+definition.IncomingZ+":"+definition.Defender1X+":"+definition.Defender1Z);
                var m=Receive(definition.Id);
                Check(m.ScenarioId==definition.Id&&m.ScenarioVersion==1&&m.ScenarioObjective.Length>10&&m.ScenarioMinute>0&&
                    m.Phase==(definition.IsDefense?ModernPhase.Defend:ModernPhase.Receive),
                    "Modules core: scenario enters its declared phase and objective "+definition.Id,passed);
                m.Advance(definition.IsDefense?4:20);
                Check(m.Phase==ModernPhase.Result&&m.Next()&&m.Phase==ModernPhase.Summary,
                    "Modules core: no-input scenario exits without a soft lock "+definition.Id,passed);
                int coins=m.Profile.coins,matches=m.Profile.matches,goals=m.Profile.goals;
                Check(m.Finish()&&!m.Finish()&&m.Profile.coins==coins&&m.Profile.matches==matches&&m.Profile.goals==goals,
                    "Modules core: standalone completion is isolated from career "+definition.Id,passed);
            }
            Check(ids.Count==12&&layouts.Count==12&&styles.Count==3,
                "Modules core: catalogue has twelve distinct layouts and three opponent archetypes",passed);
            bool noRepeat=true;
            for(int match=0;match<40;match++)for(int ago=1;ago<=3&&match>=ago;ago++)
                noRepeat &= ModernScenarioCatalog.AttackForMatch(match,0).Id!=ModernScenarioCatalog.AttackForMatch(match-ago,0).Id;
            Check(noRepeat,"Modules core: opening scenarios never repeat within the last three matches",passed);
            var initial=new ModernMatch();initial.Start();
            Check(initial.Goals==0&&initial.OpponentGoals==1&&!initial.Defender1Active,
                "Modules core: original teaching score and clear first corridor remain",passed);

            var pinned=Receive("aerial-control",50,3);pinned.Advance(1.6);pinned.FirstTouch(-.2);pinned.Advance(.16);
            var saved=pinned.Capture();var resumed=ModernMatch.Restore(saved);
            Check(saved.schemaVersion==1&&resumed.ScenarioId==pinned.ScenarioId&&resumed.ScenarioVersion==1&&resumed.Weather==pinned.Weather&&resumed.Phase==ModernPhase.Receive,
                "Modules core: a saved new opportunity keeps its exact scenario ID version and weather",passed);
            saved.scenarioId="unknown-scenario";
            Check(!ModernMatch.Valid(saved),"Modules core: unknown scenario IDs are rejected instead of silently remapped",passed);
            var legacy=new ModernRecord {profile=new ModernProfile {matches=7},phase=(int)ModernPhase.Flight,position=0,weather=2,matchId="old-v2",schemaVersion=0};
            var old=ModernMatch.Restore(legacy);
            Check(old.ScenarioId=="legacy-4"&&old.ScenarioVersion==0&&Math.Abs(old.ReceiveX+.32)<1e-9&&old.Weather==WeatherKind.Snow,
                "Modules core: old v2 in-flight geometry stays on its legacy five-scenario selection",passed);
            var oldAgain=ModernMatch.Restore(old.Capture());
            Check(oldAgain.ScenarioId==old.ScenarioId&&oldAgain.ScenarioVersion==0,
                "Modules core: saving migrated legacy play does not switch it to the new catalogue",passed);

            var blocked=Shot("free-kick",.14);bool sawBlock=WaitForRebound(blocked);
            Check(sawBlock&&blocked.ReboundSource.StartsWith("SAVUNMADAN")&&blocked.BallZ<1,
                "Modules core: a hard defensive block creates a real live second ball",passed);
            double reboundX=blocked.BallX,reboundZ=blocked.BallZ;blocked.Advance(.10);
            Check(blocked.Phase==ModernPhase.Rebound&&blocked.BallZ<reboundZ&&Math.Abs(blocked.BallX-reboundX)<.05,
                "Modules core: the block rebound travels continuously away from its impact",passed);
            blocked.Advance(1.71);
            Check(blocked.Phase==ModernPhase.Aim&&blocked.ReboundUsed&&blocked.WonBalls==1,
                "Modules core: player reaches the physical second ball within 1.8 seconds",passed);
            blocked.Advance(.16);Aim(blocked,.55);blocked.Strike(0,0);blocked.Advance(5);
            Check(blocked.Phase==ModernPhase.Result&&blocked.Goals<=1&&blocked.WonBalls==1,
                "Modules core: the continuation ends once without another rebound or another goal",passed);
            var parried=Shot("free-kick",0);Check(WaitForRebound(parried)&&parried.ReboundSource.StartsWith("KALECİDEN"),
                "Modules core: a hard off-centre save can be parried rather than caught",passed);
            var held=Shot("free-kick",0,.55);held.Advance(5);
            Check(held.Phase==ModernPhase.Result&&!held.ReboundUsed&&held.Result.StartsWith("KURTARIŞ"),
                "Modules core: a softer central shot is held and does not force a rebound",passed);
            var savedRebound=parried.Capture();var replay=ModernMatch.Restore(savedRebound);
            Check(replay.Phase==ModernPhase.Receive&&replay.ReboundUsed&&replay.Goals==parried.Goals,
                "Modules core: interrupted rebound retains the single-continuation limit",passed);
            parried.Paused=true;double frozenX=parried.BallX,frozenTime=parried.Time;parried.Advance(2);
            Check(parried.BallX==frozenX&&parried.Time==frozenTime&&!parried.Fire(0,.23),
                "Modules core: pausing freezes the live rebound and rejects premature shots",passed);

            foreach(string id in new[]{"free-kick","close-pressure","wall-one-two"})
            {
                var a=Shot(id,id=="free-kick"?.14:0);var b=Shot(id,id=="free-kick"?.14:0);var c=Shot(id,id=="free-kick"?.14:0);
                for(int i=0;i<90;i++)a.Advance(1.0/30);
                for(int i=0;i<180;i++)b.Advance(1.0/60);
                for(int i=0;i<360;i++)c.Advance(1.0/120);
                Check(Same(a,b)&&Same(b,c),"Modules core: live opportunity agrees at 30/60/120 FPS "+id,passed);
            }
            foreach(string id in new[]{"free-kick","narrow-angle","close-pressure"})
            {
                var left=Shot(id,-.35);var right=Shot(id,.35);
                left.Advance(.30+.10);right.Advance(.30+.10);
                Check(Math.Abs(left.KeeperX-right.KeeperX)<1e-9,
                    "Modules core: opponent never reads the selected aim before reaction "+id,passed);
                bool bounded=true;double velocity=left.KeeperVelocity;
                for(int i=0;i<360&&left.Phase!=ModernPhase.Result;i++)
                {
                    left.Advance(ModernMatch.Step);
                    bounded &= Math.Abs(left.KeeperVelocity)<=left.KeeperSpeed+1e-9 && Math.Abs(left.KeeperVelocity-velocity)<=ModernMatch.KeeperAcceleration*ModernMatch.Step+1e-9;
                    velocity=left.KeeperVelocity;
                }
                Check(bounded,"Modules core: archetype respects finite keeper speed and acceleration "+id,passed);
            }
            var pass=Ready("open-play");pass.SelectPass(true);Aim(pass,pass.TeammateX);pass.Strike(0,0);
            for(int i=0;i<600&&!pass.PassCompleted;i++)pass.Advance(ModernMatch.Step);
            Check(pass.PassCompleted&&pass.CompletedPasses==1,"Modules core: completed pass contributes one actual match statistic",passed);
            var passResume=ModernMatch.Restore(pass.Capture());passResume.Advance(3);
            Check(passResume.CompletedPasses==1&&passResume.PassCompleted&&!passResume.CanPass,
                "Modules core: replay after a saved pass cannot farm another pass statistic",passed);
            var cap=new ModernMatch(new ModernProfile {coins=1000000000});cap.Start();cap.Advance(20);cap.Next();cap.Advance(20);cap.Next();cap.Advance(1.65);cap.Intercept();cap.Next();cap.Finish();
            Check(cap.Profile.coins==1000000000&&ModernMatch.Valid(cap.Capture()),
                "Modules core: a career reward at the coin limit remains a valid save",passed);
            return passed.ToArray();
        }
        private static ModernMatch Receive(string id,int focus=50,int weather=0)
        {
            var m=new ModernMatch(new ModernProfile {focus=focus});
            if(!m.StartFixture(new ScenarioFixture {Id=id,Version=1,Weather=(WeatherKind)weather,AwayGoals=1,SingleOpportunity=true}))throw new Exception("Cannot start "+id);
            return m;
        }
        private static ModernMatch Ready(string id)
        {var m=Receive(id);m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);return m;}
        private static void Aim(ModernMatch m,double x,double power=1)
        {
            double ratio=(m.BallX-x)*(1-m.BallZ)/(1.35*(m.AimDepth-m.BallZ));double y=.23*power/Math.Sqrt(1+ratio*ratio);
            if(!m.Fire(ratio*y,y))throw new Exception("Cannot aim "+m.ScenarioId+" "+m.Phase);
        }
        private static ModernMatch Shot(string id,double x,double power=1)
        {var m=Ready(id);Aim(m,x,power);if(!m.Strike(0,0))throw new Exception("Cannot strike");return m;}
        private static bool WaitForRebound(ModernMatch m)
        {for(int i=0;i<600;i++){m.Advance(ModernMatch.Step);if(m.Phase==ModernPhase.Rebound)return true;if(m.Phase==ModernPhase.Result)return false;}return false;}
        private static bool Same(ModernMatch a,ModernMatch b)
        {return a.Phase==b.Phase&&a.Result==b.Result&&a.Goals==b.Goals&&a.WonBalls==b.WonBalls&&Math.Abs(a.BallX-b.BallX)<1e-9&&Math.Abs(a.BallZ-b.BallZ)<1e-9&&Math.Abs(a.KeeperX-b.KeeperX)<1e-9;}
        private static void Check(bool ok,string name,List<string> passed)
        {if(!ok)throw new Exception(name);passed.Add(name);}
    }
}
