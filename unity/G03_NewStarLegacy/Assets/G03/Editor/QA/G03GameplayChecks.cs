using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    // Pure C# acceptance checks. Called by the existing Unity QA/build entry point;
    // also runnable without Unity so a rule result is never misreported as a device test.
    public static class G03GameplayChecks
    {
        public static string[] Run()
        {
            var passed = new List<string>();
            Check((int)ModernPhase.Home == 0 && (int)ModernPhase.Summary == 7 &&
                (int)ModernPhase.Contact == 8 && (int)ModernPhase.ReturnPass == 9,
                "Gameplay: v2 persisted phase numbers remain stable", passed);

            var setups = new HashSet<int>();
            for (int n = 0; n < 5; n++) setups.Add(Ready(n).Scenario);
            Check(setups.Count == 5, "Gameplay: all five legacy saved arrangements retain distinct starting geometry", passed);
            var tutorial = Ready();
            Check(!tutorial.Defender1Active && !tutorial.Defender2Active,
                "Gameplay: first-match opening has a clear teaching corridor", passed);

            var receive = new ModernMatch(); receive.Start(); receive.Advance(.5);
            double rx = receive.BallX, rz = receive.BallZ;
            Check(!receive.FirstTouch(.2) && receive.BallX == rx && receive.BallZ == rz,
                "Gameplay: early touch cannot teleport the incoming ball", passed);
            receive.Advance(1.1); rx = receive.BallX;
            Check(receive.FirstTouch(.2) && receive.Controlling && receive.BallX == rx && !receive.Fire(0,.23),
                "Gameplay: first touch glides before another strike is allowed", passed);
            receive.Advance(.075); double halfway = receive.BallX; receive.Advance(.085);
            Check(halfway > rx && halfway < receive.BallX && !receive.Controlling && receive.BallX > .19,
                "Gameplay: controlled first touch reaches the intended side continuously", passed);

            var contact = Ready();
            Check(!contact.Fire(Double.NaN,.2) && !contact.Fire(0,-.2) && !contact.Fire(0,0),
                "Gameplay: non-finite and invalid aim cannot change phase", passed);
            Aim(contact,.34); double bx = contact.BallX, bz = contact.BallZ;
            contact.Advance(.6);
            Check(contact.Phase == ModernPhase.Contact && contact.BallX == bx && contact.BallZ == bz,
                "Gameplay: release selects aim and power without launching", passed);
            Check(!contact.Strike(1,1) && !contact.Strike(Double.NaN,0) && contact.Phase == ModernPhase.Contact,
                "Gameplay: contact outside the ball and invalid contact are rejected", passed);
            Check(contact.Strike(0,0) && contact.Phase == ModernPhase.Kick && !contact.Strike(0,0),
                "Gameplay: one valid contact starts one kick", passed);
            contact.Advance(.29);
            Check(contact.BallX == bx && contact.BallZ == bz,
                "Gameplay: ball waits for the visible foot-contact instant", passed);
            contact.Advance(.04);
            Check(contact.Phase == ModernPhase.Flight && contact.BallZ > bz,
                "Gameplay: ball leaves at the end of the 0.30-second kick", passed);

            bool footReaches=true, approachContinuous=true;
            for(int setup=0;setup<5;setup++)
                for(int side=-1;side<=1;side+=2)
                {
                    var fastKick=new ModernMatch(new ModernProfile {matches=setup});
                    fastKick.Start();fastKick.Advance(1.6);fastKick.FirstTouch(side*.23);fastKick.Advance(.15);
                    Aim(fastKick,.3);fastKick.Strike(0,0);
                    for(int step=0;step<36;step++)
                    {
                        double oldPlayerX=fastKick.PlayerX,oldPlayerZ=fastKick.PlayerZ;
                        fastKick.Advance(ModernMatch.Step);
                        double dx=fastKick.PlayerX-oldPlayerX,dz=fastKick.PlayerZ-oldPlayerZ;
                        approachContinuous &= Math.Sqrt(dx*dx+dz*dz)<=.70*ModernMatch.Step+1e-9;
                    }
                    double footX=fastKick.BallX-fastKick.PlayerX,footZ=fastKick.BallZ-fastKick.PlayerZ;
                    footReaches &= fastKick.Phase==ModernPhase.Flight && Math.Sqrt(footX*footX+footZ*footZ)<=.075;
                }
            Check(footReaches,"Gameplay: immediate strike after either maximal touch reaches the ball in all five setups",passed);
            Check(approachContinuous,"Gameplay: short kicking approach stays speed-limited without a position snap",passed);

            var auto = Ready(); Aim(auto,.3); auto.Advance(8.1);
            Check(auto.Phase == ModernPhase.Kick && auto.ContactX == 0 && auto.ContactY == 0,
                "Gameplay: missed contact times out to a safe centre strike", passed);

            var flat = Shot(0,0,0,0); var lifted = Shot(0,0,0,-.6);
            flat.Advance(.6); lifted.Advance(.6);
            Check(lifted.BallHeight > flat.BallHeight + .12,
                "Gameplay: lower contact physically raises the ball", passed);
            var left = Shot(0,0,.55,0); var right = Shot(0,0,-.55,0);
            left.Advance(.65); right.Advance(.65);
            Check(left.BallX < -.015 && right.BallX > .015 && left.Spin < 0 && right.Spin > 0,
                "Gameplay: opposite side contacts produce opposite curvature", passed);
            var bounce = Shot(0,.32,0,0); bounce.Advance(5);
            Check(bounce.BounceCount > 0 && bounce.BallHeight >= 0,
                "Gameplay: centre-contact shot bounces without penetrating the ground", passed);
            var high = Shot(0,0,0,-1); high.Advance(5);
            Check(high.Result.StartsWith("ÜSTTEN AUT") && high.Goals == 0 && high.BallHeight > ModernMatch.GoalHeight,
                "Gameplay: a ball above the crossbar cannot score", passed);
            var wide = Shot(0,.85,0,0); wide.Advance(5);
            Check(wide.Result.StartsWith("AUT") && wide.Goals == 0,
                "Gameplay: a ball outside the posts cannot score", passed);
            var corner = Shot(0,.35,0,0); corner.Advance(5); int goals = corner.Goals;
            corner.Advance(20);
            Check(goals == 1 && corner.Goals == goals && corner.Result.StartsWith("GOOOL"),
                "Gameplay: an open physical goal is awarded exactly once", passed);

            var wall = Shot(1,.14,0,0); wall.Advance(5);
            Check(wall.Result.StartsWith("BLOK") && wall.BallZ < 1 && wall.Goals == 0,
                "Gameplay: a low ball is intercepted before reaching the goal", passed);
            var overWall = Shot(1,.14,0,-.70); overWall.Advance(5);
            Check(!overWall.Result.StartsWith("BLOK") && overWall.BallZ >= 1,
                "Gameplay: a lifted ball can physically clear the same defensive wall", passed);

            var pass = Ready(); double passStartZ = pass.BallZ;
            Check(pass.CanPass && pass.SelectPass(true) && pass.PassSelected,
                "Gameplay: pass selection is an explicit player decision", passed);
            Aim(pass,pass.TeammateX); pass.Strike(0,0);
            bool sawReturn = RunUntilReturnAim(pass);
            Check(sawReturn && pass.Phase == ModernPhase.Aim && pass.PassCompleted && pass.BallZ > passStartZ + .15,
                "Gameplay: aimed pass reaches Efe and a real return creates a second shot", passed);
            Check(!pass.CanPass && !pass.SelectPass(true) && !pass.PassSelected,
                "Gameplay: a one-two cannot be chained into an endless same-opportunity loop", passed);
            Aim(pass,.38); pass.Strike(0,0); pass.Advance(5);
            Check(pass.Phase == ModernPhase.Result && pass.Position == 0,
                "Gameplay: the post-pass shot resolves within the original opportunity", passed);
            var missPass = Ready(); missPass.SelectPass(true); Aim(missPass,.7); missPass.Strike(0,0); missPass.Advance(5);
            Check(missPass.Result.StartsWith("PAS KAÇTI") && !missPass.PassCompleted && missPass.Goals == 0,
                "Gameplay: a pass missing the runner does not become an automatic success", passed);
            var latePass = Ready(3); latePass.SelectPass(true); Aim(latePass,latePass.TeammateX); latePass.Strike(0,0);
            Check(RunUntilReturnAim(latePass),
                "Gameplay: a later active-defence arrangement still permits a well-aimed one-two", passed);

            var unseenLeft = Shot(0,-.35,0,0); var unseenRight = Shot(0,.35,0,0);
            unseenLeft.Advance(.30 + .15); unseenRight.Advance(.30 + .15);
            Check(Math.Abs(unseenLeft.KeeperX-unseenRight.KeeperX) < 1e-10,
                "Gameplay: keeper movement before reaction is independent of selected aim", passed);
            var keeper = Shot(0,.42,0,-.55); double previousVelocity = keeper.KeeperVelocity;
            bool acceleratedFairly = true, speedFair = true;
            for (int i=0; i<600 && keeper.Phase != ModernPhase.Result; i++)
            {
                keeper.Advance(ModernMatch.Step);
                acceleratedFairly &= Math.Abs(keeper.KeeperVelocity-previousVelocity) <= ModernMatch.KeeperAcceleration*ModernMatch.Step+1e-9;
                speedFair &= Math.Abs(keeper.KeeperVelocity) <= keeper.KeeperSpeed+1e-9;
                previousVelocity = keeper.KeeperVelocity;
            }
            Check(acceleratedFairly && speedFair, "Gameplay: keeper acceleration and speed are bounded on every simulation tick", passed);

            for (int weather=0; weather<4; weather++)
            {
                var slow = Shot(weather,.36,-.3,-.45); var fast = Shot(weather,.36,-.3,-.45);
                for (int i=0;i<180;i++) slow.Advance(1.0/30);
                for (int i=0;i<720;i++) fast.Advance(1.0/120);
                Check(SameResult(slow,fast), "Gameplay: curved/lifted shot outcome agrees at 30/120 FPS in weather " + weather, passed);
            }
            var p30=Ready(); var p120=Ready(); p30.SelectPass(true); p120.SelectPass(true);
            Aim(p30,p30.TeammateX); Aim(p120,p120.TeammateX); p30.Strike(0,0); p120.Strike(0,0);
            for (int i=0;i<90;i++)p30.Advance(1.0/30);
            for (int i=0;i<360;i++)p120.Advance(1.0/120);
            Check(SameResult(p30,p120) && p30.PassCompleted,
                "Gameplay: pass and return agree at 30/120 FPS", passed);

            var paused=Ready(); Aim(paused,.3); paused.Paused=true;
            double pausedTime=paused.Time, pausedMotion=paused.MotionTime;
            paused.Advance(4);
            Check(paused.Time==pausedTime && paused.MotionTime==pausedMotion && !paused.Strike(0,0),
                "Gameplay: pause freezes actors and blocks ball contact", passed);
            paused.Paused=false; paused.Strike(0,0); paused.Advance(.45);
            var restored=ModernMatch.Restore(paused.Capture());
            Check(restored.Phase==ModernPhase.Receive && restored.Weather==paused.Weather && restored.Profile.version==2,
                "Gameplay: unfinished new shot restores through the existing v2 replay contract", passed);
            var contactSave=Ready(2); Aim(contactSave,.3);
            Check(ModernMatch.Restore(contactSave.Capture()).Phase==ModernPhase.Receive,
                "Gameplay: the new Contact phase safely resumes as a fresh opportunity", passed);
            var returnSave=Ready(); returnSave.SelectPass(true); Aim(returnSave,returnSave.TeammateX); returnSave.Strike(0,0);
            for(int i=0;i<500 && returnSave.Phase!=ModernPhase.ReturnPass;i++)returnSave.Advance(ModernMatch.Step);
            Check(returnSave.Phase==ModernPhase.ReturnPass && ModernMatch.Restore(returnSave.Capture()).Phase==ModernPhase.Receive,
                "Gameplay: return-pass interruption cannot duplicate a completed goal", passed);
            var legacy=Ready().Capture(); bool legacyValid=true;
            for(int phase=0;phase<=7;phase++)
            {
                legacy.phase=phase; legacy.position=phase==7?3:phase==6?2:0;
                legacyValid &= ModernMatch.Valid(legacy) && ModernMatch.Restore(legacy).Profile.version==2;
            }
            Check(legacyValid,"Gameplay: all eight original v2 phase values remain readable",passed);
            return passed.ToArray();
        }
        private static ModernMatch Ready(int matches=0)
        {
            // These pre-expansion regressions intentionally exercise legacy v2 geometry.
            // The twelve current scenarios and rebound behavior live in G03ModulesCoreChecks.
            var record=new ModernRecord{schemaVersion=0,phase=(int)ModernPhase.Receive,position=0,
                homeGoals=0,awayGoals=1,matchId=Guid.NewGuid().ToString("N"),weather=(int)MatchWeather.ForMatch(matches),
                profile=new ModernProfile{matches=matches}};
            var m=ModernMatch.Restore(record);m.Advance(1.6);
            if(!m.FirstTouch(0))throw new Exception("Gameplay fixture could not receive");
            m.Advance(.16); return m;
        }
        private static void Aim(ModernMatch m,double targetX)
        {
            double ratio=(m.BallX-targetX)*(1-m.BallZ)/(1.35*(m.AimDepth-m.BallZ));
            double y=.23/Math.Sqrt(1+ratio*ratio);
            if(!m.Fire(ratio*y,y))throw new Exception("Gameplay fixture could not aim: "+m.Result);
        }
        private static ModernMatch Shot(int matches,double targetX,double contactX,double contactY)
        {
            var m=Ready(matches); Aim(m,targetX);
            if(!m.Strike(contactX,contactY))throw new Exception("Gameplay fixture could not strike");
            return m;
        }
        private static bool RunUntilReturnAim(ModernMatch m)
        {
            bool sawReturn=false;
            for(int i=0;i<1200;i++)
            {
                m.Advance(ModernMatch.Step);
                sawReturn |= m.Phase==ModernPhase.ReturnPass;
                if(m.Phase==ModernPhase.Result)return false;
                if(sawReturn && m.Phase==ModernPhase.Aim)return true;
            }
            return false;
        }
        private static bool SameResult(ModernMatch a,ModernMatch b)
        {
            return a.Phase==b.Phase && a.Result==b.Result && a.Goals==b.Goals &&
                Math.Abs(a.BallX-b.BallX)<1e-9 && Math.Abs(a.BallZ-b.BallZ)<1e-9 &&
                Math.Abs(a.BallHeight-b.BallHeight)<1e-9 && Math.Abs(a.KeeperX-b.KeeperX)<1e-9;
        }
        private static void Check(bool ok,string name,List<string> passed)
        {if(!ok)throw new Exception(name);passed.Add(name);}
    }
}
