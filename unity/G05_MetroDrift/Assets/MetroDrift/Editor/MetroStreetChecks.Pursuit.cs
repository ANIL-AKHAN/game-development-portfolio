using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S3 independent acceptance; root promotes after S2 gate.
    public static partial class MetroStreetChecks
    {
        static bool Near(float actual,float expected)=>Mathf.Abs(actual-expected)<.0002f;
        static void PursuitShield(MetroRoute route,int hz)
        {
            var block=new RouteItem{kind=ItemKind.Block,lane=1,z=20,height=3,instanceId=928001};
            var second=new RouteItem{kind=ItemKind.Block,lane=1,z=20.8f,height=3,instanceId=928002};
            var run=WallRun(route,new[]{block,second},new[]{10f});
            Travel(run,11,hz);Require(run.SelectPower(PowerKind.Shield),"Pursuit shield selection failed");
            int guard=hz*5;bool actualBlock=false;
            while(run.Phase==RunPhase.Running&&run.PursuitShieldAlerts==0&&guard-->0)
            {
                float pressure=run.PursuitPressure,clean=run.PursuitCleanDistance;
                run.Step(1f/hz);
                if(run.PursuitShieldAlerts==1)
                {
                    actualBlock=true;
                    Require(run.ShieldBlocks==1&&Near(run.PursuitPressure,Mathf.Clamp01(pressure+.30f))&&run.PursuitCleanDistance==clean,
                        "A shield event was duplicated or recovered clean distance in its own impact Step: "+hz);
                }
            }
            Require(actualBlock&&run.Phase==RunPhase.Running,"Actual shield impact was not exercised");
            Travel(run,24,hz);
            Require(run.PursuitShieldAlerts==1&&run.ShieldBlocks==1&&run.Phase==RunPhase.Running&&run.PursuitSkillRecoveries==0,
                "Invulnerable follow-up hit generated an extra drone shield alert or changed failure outcome");
        }
        public static void PursuitRules(MetroRoute source)
        {
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        string context=speed+"m/s "+hz+"Hz";
                        var run=WallRun(route,Array.Empty<RouteItem>());
                        Require(Near(run.PursuitPressure,.45f)&&run.PursuitWarningStage==2&&run.PursuitShieldAlerts==0,"Modern drone initial state incorrect");
                        Travel(run,30,hz);
                        Require(Near(run.PursuitPressure,.45f-run.Distance*.0035f)&&Near(run.PursuitCleanDistance,run.Distance)&&run.PursuitWarningStage==1,
                            "Clean-distance pursuit recovery diverged from real canonical travel: "+context);
                        foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
                        {
                            run.Phase=phase;float pressure=run.PursuitPressure,distance=run.PursuitCleanDistance,time=run.Time;run.Step(5);
                            Require(run.PursuitPressure==pressure&&run.PursuitCleanDistance==distance&&run.Time==time,"Stopped phase advanced drone pressure: "+phase);
                        }
                        run.Phase=RunPhase.Running;Travel(run,139,hz);
                        Require(run.PursuitPressure==0&&run.PursuitWarningStage==1&&run.PursuitSkillRecoveries==0,
                            "Long clean driving failed pressure floor or invented skill events: "+context);

                        var empty=WallRun(route,Array.Empty<RouteItem>());
                        for(int i=0;i<3;i++){Require(empty.Jump(),"Pursuit empty jump rejected");WallLand(empty,hz,"empty pursuit jump");}
                        Require(empty.PursuitSkillRecoveries==0&&Near(empty.PursuitPressure,Mathf.Max(0,.45f-empty.Distance*.0035f)),
                            "Empty flat jump recovered pursuit as a fake skill: "+context);

                        var wall=WallRun(route);CatchWall(wall,hz,"pursuit wall");
                        Require(wall.PursuitSkillRecoveries==0,"Wall catch paid skill recovery before real landing");
                        WallLand(wall,hz,"pursuit wall");
                        Require(wall.PursuitSkillRecoveries==1&&Near(wall.PursuitPressure,Mathf.Max(0,.45f-wall.Distance*.0035f-.12f)),
                            "Actual clean wall landing did not recover exactly .12 pursuit pressure: "+context);
                        Require(wall.BeginManual(),"Pursuit manual fixture rejected");Travel(wall,wall.Distance+3.2f,hz);wall.EndManual();wall.Step(1f/hz);
                        Require(wall.PursuitSkillRecoveries==2&&wall.CleanManuals==1&&Near(wall.PursuitPressure,Mathf.Max(0,.45f-wall.Distance*.0035f-.24f)),
                            "Actual completed manual did not supply one committed pursuit recovery: "+context);
                        PursuitShield(route,hz);
                        var fatal=WallRun(route,new[]{new RouteItem{kind=ItemKind.Block,lane=1,z=20,height=3,instanceId=928003}});
                        Travel(fatal,25,hz);
                        Require(fatal.Phase==RunPhase.Result&&fatal.EndReason==MetroEndReason.Collision&&!fatal.Won&&fatal.ShieldBlocks==0&&fatal.PursuitShieldAlerts==0,
                            "Drone changed an unshielded fatal collision or invented an alert: "+context);
                        Check(true,"Pursuit exact clean-distance/real skill recovery, no empty-jump credit, phase freeze, once-only shield/no same-Step recovery and unchanged fatal collision at "+context);
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }
            var legacy=new MetroRun(source){Phase=RunPhase.Running};legacy.Items.Clear();Travel(legacy,100,120);
            Check(legacy.PursuitPressure==0&&legacy.PursuitClosestPressure==0&&legacy.PursuitWarningStage==0&&legacy.PursuitCleanDistance==0&&legacy.PursuitSkillRecoveries==0,
                "Legacy run has zero pursuit pressure, stage and counters after actual travel");
            var cappedRoute=Object.Instantiate(source);cappedRoute.firstSpeed=cappedRoute.secondSpeed=12;
            try
            {
                float[] gates={1,25,49,73};var blocks=new RouteItem[4];
                for(int i=0;i<blocks.Length;i++)blocks[i]=new RouteItem{kind=ItemKind.Block,lane=1,z=4+i*24,height=3,instanceId=928010+i};
                var capped=WallRun(cappedRoute,blocks,gates);
                for(int i=0;i<gates.Length;i++)
                {
                    Travel(capped,gates[i]+1,120);Require(capped.SelectPower(PowerKind.Shield),"Pressure cap real card fixture rejected");
                    int guard=360;
                    while(capped.Phase==RunPhase.Running&&capped.PursuitShieldAlerts<i+1&&guard-->0)capped.Step(1f/120);
                    Require(guard>0&&capped.PursuitShieldAlerts==i+1&&capped.PursuitPressure>=0&&capped.PursuitPressure<=1,
                        "Repeated real shield blocks exceeded pursuit clamp or duplicated alert");
                    if(i==0)Require(capped.PursuitWarningStage==3,"Early real shield impact failed closest warning stage");
                }
                Require(capped.Phase==RunPhase.Running&&capped.PursuitPressure==1&&capped.PursuitClosestPressure==1,
                    "Maximum drone pressure added a new death rule or failed clamp");
            }
            finally{Object.DestroyImmediate(cappedRoute);}
            Check(true,"Four real card/shield cycles reach pressure clamp1 and stage3 without adding a death rule");
            var gated=WallRun(source,Array.Empty<RouteItem>(),new[]{30f});Travel(gated,31,120);
            Require(gated.Phase==RunPhase.PowerChoice,"Pursuit real gate fixture did not reach card selection");
            float p=gated.PursuitPressure,d=gated.PursuitCleanDistance;gated.Step(10);
            Require(gated.PursuitPressure==p&&gated.PursuitCleanDistance==d&&gated.SelectPower(PowerKind.Magnet),"Actual card pause changed pursuit state");
            gated.Step(1f/120);
            Check(gated.PursuitPressure<p&&gated.PursuitCleanDistance>d,"Actual power-card selection resumes clean pursuit recovery without time jump");
        }
    }
}
