using System;

namespace G03.Modern
{
    public struct ShotPreviewPoint
    {
        public readonly double X, Z, Height;
        public readonly bool Valid;
        public ShotPreviewPoint(double x, double z, double height)
        { X = x; Z = z; Height = height; Valid = true; }
    }

    public sealed partial class ModernMatch
    {
        // Preview uses this same launch and fixed-step integrator as the live ball.
        // It illustrates free flight, not a prediction of defender/keeper outcomes.
        private void LaunchVelocity(double x, double z, double targetX, double targetZ, double power,
            double contactX, double contactY, bool pass, out double velocityX, out double velocityZ,
            out double velocityY, out double accelerationX, out double duration)
        {
            double dx = targetX - x, dz = targetZ - z;
            double speed = (.48 + .67 * power) * MatchWeather.Speed(Weather);
            duration = Math.Max(.18, Math.Sqrt(dx * dx + dz * dz) / speed);
            velocityX = dx / duration; velocityZ = dz / duration;
            double lift = Math.Pow(Math.Max(0, -contactY), 1.8);
            velocityY = pass ? .025 + lift * (.72 + .35 * power) :
                (.32 + .08 * power) * (1 - .9 * Math.Max(0, contactY)) + lift * (.70 + .35 * power);
            accelerationX = -contactX * (pass ? .72 : .95) * (.4 + .6 * power);
            ApplyDepthTrajectory(x,z,targetZ,contactY,pass,ref velocityX,ref velocityZ,ref velocityY,ref accelerationX);
        }
        private bool IntegrateFlight(ref double x, ref double z, ref double height, ref double velocityX,
            ref double velocityZ, ref double velocityY, double accelerationX)
        {
            double oldX = x, oldZ = z, oldHeight = height;
            x += velocityX * Step + .5 * accelerationX * Step * Step; velocityX += accelerationX * Step;
            z += velocityZ * Step;
            bool bounced = false;
            if (height > 0 || velocityY > 0)
            {
                height += velocityY * Step - .55 * Step * Step; velocityY -= 1.1 * Step;
                if (height < 0)
                {
                    bounced = true; height = 0;
                    velocityY = Math.Abs(velocityY) * (Weather == WeatherKind.Rain ? .42 : Weather == WeatherKind.Snow ? .27 : .34);
                    if (velocityY < .085) velocityY = 0;
                    velocityX *= .985; velocityZ *= .985;
                }
            }
            if (z >= 1 && oldZ < 1)
            {
                double f = (1 - oldZ) / (z - oldZ);
                x = oldX + (x - oldX) * f; height = oldHeight + (height - oldHeight) * f; z = 1;
            }
            return bounced;
        }
        public ShotPreviewPoint PreviewFlight(double pullX, double pullY, double contactX, double contactY, double normalizedTime)
        {
            double length = Math.Sqrt(pullX * pullX + pullY * pullY);
            if (!Finite(length) || length < .035 || pullY < .018 || !Finite(pullX) || !Finite(pullY)) return new ShotPreviewPoint();
            return SampleFlight(BallX, BallZ, PreviewTargetX(pullX, pullY), AimDepth, Clamp(length / .23, 0, 1),
                contactX, contactY, normalizedTime, PassSelected);
        }
        public ShotPreviewPoint PreviewFlight(double contactX, double contactY, double normalizedTime)
        {
            if (Phase != ModernPhase.Contact && Phase != ModernPhase.Kick && Phase != ModernPhase.Flight) return new ShotPreviewPoint();
            return SampleFlight(LaunchX, LaunchZ, TargetX, TargetZ, Power, contactX, contactY, normalizedTime, PassSelected);
        }
        private ShotPreviewPoint SampleFlight(double x, double z, double targetX, double targetZ, double power,
            double contactX, double contactY, double normalizedTime, bool pass)
        {
            if (!Finite(contactX) || !Finite(contactY) || !Finite(normalizedTime) ||
                contactX * contactX + contactY * contactY > 1.000001) return new ShotPreviewPoint();
            double velocityX, velocityZ, velocityY, accelerationX, duration;
            LaunchVelocity(x,z,targetX,targetZ,power,contactX,contactY,pass,
                out velocityX,out velocityZ,out velocityY,out accelerationX,out duration);
            double height = IsFootballDepth && (firstTimeStrike || Phase==ModernPhase.Receive) ?
                (Phase==ModernPhase.Receive || Phase==ModernPhase.Contact ? BallHeight : launchHeight) : 0;
            int steps = (int)Math.Floor(Math.Min(5, duration * Clamp(normalizedTime,0,1)) / Step + 1e-10);
            for (int i = 0; i < steps; i++)
            {
                IntegrateFlight(ref x,ref z,ref height,ref velocityX,ref velocityZ,ref velocityY,accelerationX);
                if (z >= 1 || Math.Abs(x) > 1.35) break;
            }
            return new ShotPreviewPoint(x,z,height);
        }
        private void MoveActors()
        {
            double px = PlayerX, pz = PlayerZ, tx = TeammateX, tz = TeammateZ;
            oldDefender1X = Defender1X; oldDefender1Z = Defender1Z;
            oldDefender2X = Defender2X; oldDefender2Z = Defender2Z;
            double playerTargetX = Phase == ModernPhase.Receive ? ReceiveX : BallX;
            double playerTargetZ = Phase == ModernPhase.Receive ? ReceiveZ - .06 : BallZ - .055;
            if (Phase == ModernPhase.Kick || Phase == ModernPhase.Flight || Phase == ModernPhase.Contact)
            { playerTargetX = LaunchX; playerTargetZ = LaunchZ - .055; }
            if ((Phase == ModernPhase.Flight && launchedPass) || Phase == ModernPhase.ReturnPass)
            { playerTargetX = returnX; playerTargetZ = returnZ - .055; }
            if(Phase==ModernPhase.Rebound)
            {
                // Approach the loose ball from the striking-foot side as it descends.
                // .025 model height is roughly ankle height; .11 was still waist height.
                // Only the runner target changes, never the ball or the recovery window.
                double waitingGap=IsFootballDepth?Clamp((BallHeight-.025)*1.4,0,.10):0;
                playerTargetX=BallX-(Profile.strongFoot==1?-1:1)*waitingGap*.6;
                playerTargetZ=BallZ-(.055+waitingGap);
            }
            if (Phase == ModernPhase.Defend) { playerTargetX = .07; playerTargetZ = .43; }
            ExpansionPlayerTarget(ref playerTargetX,ref playerTargetZ);
            RolePlayerTarget(ref playerTargetX,ref playerTargetZ);
            // The short approach step must reach the striking foot before the fixed .30s contact.
            // Keep it speed-limited: never move the ball or teleport the player to hide a late pose.
            double playerSpeed = Dribbling?.95:Phase==ModernPhase.Rebound?.78:Phase == ModernPhase.Aim || Phase == ModernPhase.Contact || Phase == ModernPhase.Kick ? .70 : .38;
            MovePoint(ref px, ref pz, playerTargetX, playerTargetZ, playerSpeed);
            PlayerVelocityX = (px - PlayerX) / Step; PlayerVelocityZ = (pz - PlayerZ) / Step;
            PlayerX = px; PlayerZ = pz;

            // A real supporting run. During a pass Efe reads the travelling ball, not the stored target.
            double mateX = teammateBaseX + Math.Sin(MotionTime * .7) * .075;
            double mateZ = teammateBaseZ + Math.Sin(MotionTime * .45) * .035;
            if(Phase==ModernPhase.Receive || Phase==ModernPhase.Aim)
            {
                double a=RunClearance(mateX-.07,mateZ+.025),b=RunClearance(mateX+.07,mateZ+.025);
                mateX+=a>=b?-.055:.055;mateZ+=.025;
            }
            if (Phase == ModernPhase.Flight && launchedPass && Time >= .12 && vz > .001)
            {
                double eta = Math.Max(0, (TeammateZ - BallZ) / vz);
                mateX = Clamp(BallX + vx * eta, teammateBaseX - .18, teammateBaseX + .18);
                mateZ = teammateBaseZ;
            }
            DepthMateTarget(ref mateX,ref mateZ);
            RoleMateTarget(ref mateX,ref mateZ);
            MovePoint(ref tx, ref tz, mateX, mateZ, Duo ? .32 : .24);
            TeammateVelocityX = (tx - TeammateX) / Step; TeammateVelocityZ = (tz - TeammateZ) / Step;
            TeammateX = tx; TeammateZ = tz;

            double d1x = Defender1X, d1z = Defender1Z, d2x = Defender2X, d2z = Defender2Z;
            MoveDefender(ref d1x, ref d1z, defenderBase1X, defenderBase1Z, Defender1Active, .20);
            MoveDefender(ref d2x, ref d2z, defenderBase2X, defenderBase2Z, Defender2Active, .28);
            Defender1VelocityX = (d1x - Defender1X) / Step; Defender1VelocityZ = (d1z - Defender1Z) / Step;
            Defender2VelocityX = (d2x - Defender2X) / Step; Defender2VelocityZ = (d2z - Defender2Z) / Step;
            Defender1X = d1x; Defender1Z = d1z; Defender2X = d2x; Defender2Z = d2z;
        }
        private void MoveDefender(ref double x, ref double z, double baseX, double baseZ, bool active, double delay)
        {
            if (!active) return;
            // Free-kick wall holds its line; other defenders close the observed route with bounded speed.
            double targetX = baseX + Clamp(PlayerX - baseX, -.22, .22) * .16;
            double targetZ = baseZ;
            double reactionDelay=OpponentStyle==RivalStyle.Presser?delay*.6:delay;
            if ((Phase == ModernPhase.Flight || Phase == ModernPhase.ReturnPass || Phase==ModernPhase.Rebound) && Time >= reactionDelay && !scenario.IsWall)
            {
                double eta = Math.Abs(vz) > .001 ? Math.Max(0, (z - BallZ) / vz) : 0;
                double reach=OpponentStyle==RivalStyle.Presser?.30:.21;
                targetX = Clamp(BallX + vx * Math.Min(.7, eta), baseX - reach, baseX + reach);
                targetZ = Clamp(BallZ, baseZ - (OpponentStyle==RivalStyle.Presser?.14:.05), baseZ + .04);
            }
            DepthDefenderTarget(ref targetX,ref targetZ,baseX,baseZ,reactionDelay);
            ExpansionDefenderTarget(ref targetX,ref targetZ,baseX,baseZ);
            MovePoint(ref x, ref z, targetX, targetZ, Math.Min(IsFootballDepth?.24:.20, .105 + OpponentExperience * .004));
        }
        private static void MovePoint(ref double x, ref double z, double targetX, double targetZ, double speed)
        {
            double dx = targetX - x, dz = targetZ - z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d < 1e-10) return;
            double fraction = Math.Min(1, speed * Step / d);
            x += dx * fraction; z += dz * fraction;
        }
        private void MoveKeeper()
        {
            double setFactor=OpponentStyle==RivalStyle.AngleCloser?.42:OpponentStyle==RivalStyle.Presser?.25:.12;
            double setLimit=OpponentStyle==RivalStyle.AngleCloser?.28:.16;
            double target = Clamp(BallX * setFactor, -setLimit, setLimit);
            // A penalty has visible lateral footwork before commitment. This reads only the clock,
            // not TargetX, contact, power or the player's preview. After release the usual delayed
            // observations below decide the save, with the same acceleration and goal-mouth bounds.
            if(ScenarioId=="set-penalty"&&(Phase==ModernPhase.Receive||Phase==ModernPhase.Aim))target=Math.Sin(MotionTime*2.2)*.10;
            if (Phase == ModernPhase.Contact || Phase == ModernPhase.Kick ||
                (Phase == ModernPhase.Flight && flightElapsed < Reaction)) target = Clamp(LaunchX * setFactor, -setLimit, setLimit);
            if (Phase == ModernPhase.Flight && !launchedPass && flightElapsed >= Reaction)
            {
                observeIn -= Step;
                if (observeIn <= 0)
                {
                    // Finite observation intervals prevent perfect continuous trajectory knowledge.
                    observedX = BallX; observedZ = BallZ; observedVx = vx; observedVz = vz;
                    observedHeight = BallHeight; observedVy = vy; observeIn = OpponentStyle==RivalStyle.Presser?.075:OpponentStyle==RivalStyle.LineKeeper?.12:.10;
                }
                double eta = observedVz > .001 ? Clamp(((IsFootballDepth?KeeperZ:1) - observedZ) / observedVz, 0, 3) : 0;
                target = Clamp(observedX + observedVx * eta + keeperError, -GoalHalfWidth + .06, GoalHalfWidth - .06);
                KeeperDiving = Math.Abs(target - KeeperX) > .07 || KeeperDiving;
                double predictedHeight = Math.Max(0, observedHeight + observedVy * eta - .55 * eta * eta);
                if (eta < .34 && predictedHeight > .12 && KeeperHeight <= .001 && keeperVerticalVelocity <= 0)
                    keeperVerticalVelocity = .49;
            }
            // Before reaction the keeper may set his feet but cannot read the shot vector.
            double speed = Phase == ModernPhase.Flight && !launchedPass && flightElapsed >= Reaction ? KeeperSpeed : .14;
            double desired = Clamp((target - KeeperX) * 5, -speed, speed);
            KeeperVelocity += Clamp(desired - KeeperVelocity, -KeeperAcceleration * Step, KeeperAcceleration * Step);
            KeeperX = Clamp(KeeperX + KeeperVelocity * Step, -GoalHalfWidth + .06, GoalHalfWidth - .06);
            if(Phase==ModernPhase.Rebound && Time>.45)KeeperDiving=false;
            if (KeeperHeight > 0 || keeperVerticalVelocity > 0)
            {
                KeeperHeight = Math.Max(0, KeeperHeight + keeperVerticalVelocity * Step - .65 * Step * Step);
                keeperVerticalVelocity -= 1.3 * Step;
                if (KeeperHeight == 0) keeperVerticalVelocity = 0;
            }
        }
    }
}
