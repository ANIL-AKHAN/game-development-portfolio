using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Expansion acceptance uses real rule steps and isolated files. No device claims.
    public static partial class MetroExpansionChecks
    {
        static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        static RouteItem Rail()=>new RouteItem{kind=ItemKind.GrindRail,lane=0,z=20,height=.55f,length=24,instanceId=71001,templateIndex=-1};
        static MetroRunDefinition GrindDefinition(RouteItem[] items,float[] powers=null)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"QA ray sürüşü",MetroMode.Career,0,0,90,0,items,powers??Array.Empty<float>());
        static MetroRun GrindRun(MetroRoute route,params RouteItem[] items)=>new MetroRun(route,GrindDefinition(items.Length==0?new[]{Rail()}:items)){Phase=RunPhase.Running};
        static void StepTo(MetroRun run,float distance,int hz)
        {
            int guard=hz*30;
            while(run.Phase==RunPhase.Running&&run.Distance<distance&&guard-->0)run.Step(1f/hz);
            Require(guard>0,"Expansion driver exhausted: "+run.Distance+" / "+distance);
        }
        static void CatchRail(MetroRun run,int hz,string context)
        {
            StepTo(run,20-run.CurrentSpeed*.15f,hz);
            Require(run.Jump(),"Grind approach jump rejected: "+context);
            int guard=hz*3;
            while(run.Phase==RunPhase.Running&&!run.Grinding&&guard-->0)run.Step(1f/hz);
            Require(run.Grinding&&run.GrindEntries==1&&run.GrindRailId==71001,
                "Descending jump did not catch the rail: "+context+" z="+run.Distance+" y="+run.Y+" phase="+run.Phase+" "+run.Reason);
        }
        static void FinishLanding(MetroRun run,int hz,string context)
        {
            int guard=hz*5;
            while(run.Phase==RunPhase.Running&&(run.Grinding||!run.Grounded)&&guard-->0)run.Step(1f/hz);
            Require(run.Phase==RunPhase.Running&&run.Grounded&&!run.Grinding,
                "Rail exit did not land cleanly: "+context+" z="+run.Distance+" "+run.Reason);
        }
        static void CleanupExpansionProfile(string directory)
        {
            string full=Path.GetFullPath(directory),temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!full.StartsWith(temp,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(full).StartsWith("MetroDrift-QA-",StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected expansion profile cleanup path");
            if(Directory.Exists(full))Directory.Delete(full,true);
        }
        public static IEnumerable<string> U1Rules(MetroRoute source)
        {
            var checks=new List<string>();
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        string context=speed+"m/s "+hz+"Hz";
                        var run=GrindRun(route);CatchRail(run,hz,context);
                        Require(Mathf.Abs(run.Y-.55f)<.001f&&run.Grounded&&!run.TrickActive&&run.GrindBonusScore==0,
                            "Rail contact height/stance or immediate reward is wrong: "+context);
                        Require(!run.Duck()&&run.Grinding,"Crouch changed live rail contact: "+context);
                        Require(run.Items.Single(item=>item.kind==ItemKind.GrindRail).grindUsed,"Rail contact did not consume this rail instance");
                        while(run.Grinding&&run.Phase==RunPhase.Running)run.Step(1f/hz);
                        Require(run.GrindBonusScore==0&&run.CleanGrindLandings==0,"Rail end paid before a real landing: "+context);
                        FinishLanding(run,hz,context);
                        Require(run.CleanGrindLandings==1&&run.GrindBonusScore==25&&run.GrindDistance>=3&&run.Chips==0,
                            "Qualified rail landing did not pay exactly25 score-only points: "+context);
                        int bonus=run.GrindBonusScore;StepTo(run,70,hz);
                        Require(run.GrindBonusScore==bonus&&run.CleanGrindLandings==1&&run.GrindEntries==1,
                            "Rail landing reward repeated: "+context);

                        var floor=GrindRun(route);StepTo(floor,60,hz);
                        Require(floor.Phase==RunPhase.Running&&floor.GrindEntries==0&&floor.GrindBonusScore==0&&floor.HazardClears==0,
                            "A grounded rail miss became a collision or a reward: "+context);
                        var wrongLane=GrindRun(route);wrongLane.X=wrongLane.Target=1;StepTo(wrongLane,18,hz);wrongLane.Jump();StepTo(wrongLane,60,hz);
                        Require(wrongLane.Phase==RunPhase.Running&&wrongLane.GrindEntries==0,"Wrong-lane jump caught a rail: "+context);
                        var rising=GrindRun(route);StepTo(rising,22,hz);rising.Jump();
                        for(int i=0;i<Math.Max(1,hz/10);i++)rising.Step(1f/hz);
                        Require(rising.VelocityY>0&&!rising.Grinding,"Ascending contact caught the underside of a rail: "+context);

                        var early=GrindRun(route);CatchRail(early,hz,context);Require(early.Move(1),"Early rail lane exit rejected");FinishLanding(early,hz,context);
                        Require(early.CleanGrindLandings==0&&early.GrindBonusScore==0,"A ride shorter than3m earned a clean landing bonus: "+context);
                        var recatchRail=Rail();recatchRail.length=36;
                        var jumpExit=GrindRun(route,recatchRail);CatchRail(jumpExit,hz,context);StepTo(jumpExit,jumpExit.Distance+4,hz);
                        Require(jumpExit.Jump()&&!jumpExit.Grinding,"Manual rail jump did not release contact: "+context);FinishLanding(jumpExit,hz,context);
                        Require(jumpExit.GrindEntries==1&&jumpExit.CleanGrindLandings==1&&jumpExit.GrindBonusScore==25,
                            "Jump exit recaught the same used rail or paid incorrectly: "+context);

                        var roof=GrindRun(route,Rail(),new RouteItem{kind=ItemKind.Tunnel,lane=0,z=36,y=.84f,height=.24f,length=5,instanceId=71002});
                        CatchRail(roof,hz,context);StepTo(roof,43,hz);
                        Require(roof.Phase==RunPhase.Result&&roof.EndReason==MetroEndReason.Collision&&roof.GrindBonusScore==0,
                            "Grinding granted invulnerability under a low roof: "+context);
                        var raised=GrindRun(route,Rail(),new RouteItem{kind=ItemKind.Platform,lane=0,z=36,height=1.2f,length=10,ramp=.01f,instanceId=71004});
                        CatchRail(raised,hz,context);StepTo(raised,43,hz);
                        Require(raised.Phase==RunPhase.Result&&raised.EndReason==MetroEndReason.Collision&&raised.GrindBonusScore==0,
                            "Grinding passed through a raised platform above the rail: "+context);
                        var platformLanding=GrindRun(route,Rail(),new RouteItem{kind=ItemKind.Platform,lane=0,z=44,height=.3f,length=15,ramp=.01f,instanceId=71005});
                        CatchRail(platformLanding,hz,context);FinishLanding(platformLanding,hz,context);
                        Require(platformLanding.Surface>=0&&platformLanding.PlatformLandings==1&&platformLanding.CleanGrindLandings==1&&platformLanding.GrindBonusScore==25,
                            "A real rail-to-platform landing failed its one clean bonus: "+context);
                        checks.Add("Actual rail catch/clean landing, misses, manual exits, consumed IDs and fatal low roof pass at "+context);
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }
            var phases=GrindRun(source);CatchRail(phases,120,"phase freeze");
            foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
            {
                phases.Phase=phase;float distance=phases.Distance,time=phases.Time,grind=phases.GrindDistance;
                phases.Step(2);
                Require(phases.Distance==distance&&phases.Time==time&&phases.GrindDistance==grind&&phases.Grinding,
                    "Stopped phase advanced rail state: "+phase);
            }
            phases.Phase=RunPhase.Running;phases.Abort();phases.Step(2);
            Require(phases.Phase==RunPhase.Result&&!phases.Grinding&&phases.GrindBonusScore==0,"Aborted rail run retained contact or paid a later landing");
            checks.Add("Pause/countdown/card phases freeze rail motion and abort discards unfinished landing reward");

            var finishDefinition=new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA rail finish",MetroMode.Career,0,0,36,0,new[]{Rail()},Array.Empty<float>());
            var finishRun=new MetroRun(source,finishDefinition){Phase=RunPhase.Running};CatchRail(finishRun,120,"finish while riding");StepTo(finishRun,37,120);
            Require(finishRun.Won&&!finishRun.Grinding&&!finishRun.GrindLandingPending&&finishRun.GrindBonusScore==0,
                "Finishing on a rail invented a clean landing or retained a pending contact");
            checks.Add("Arrival during a rail ride closes contact without inventing a landing bonus");

            var gateRun=new MetroRun(source,GrindDefinition(new[]{Rail()},new[]{35f})){Phase=RunPhase.Running};
            CatchRail(gateRun,120,"actual card gate");StepTo(gateRun,36,120);
            Require(gateRun.Phase==RunPhase.PowerChoice&&Mathf.Abs(gateRun.Distance-35)<.001f&&gateRun.Grinding,"Real rail card checkpoint did not stop safely");
            float frozen=gateRun.GrindDistance;gateRun.Step(3);
            Require(gateRun.GrindDistance==frozen&&gateRun.SelectPower(PowerKind.Magnet),"Card selection did not preserve/resume the rail");
            FinishLanding(gateRun,120,"card resume");Require(gateRun.GrindBonusScore==25,"Card resume lost or duplicated the rail landing reward");
            checks.Add("A real power checkpoint stops a live grind and resumes it without losing or duplicating the landing bonus");

            var impacted=new MetroRun(source,GrindDefinition(new[]{Rail(),new RouteItem{kind=ItemKind.Block,lane=0,z=45.5f,height=2.5f,instanceId=71003}},new[]{10f})){Phase=RunPhase.Running};
            StepTo(impacted,11,120);Require(impacted.Phase==RunPhase.PowerChoice&&impacted.SelectPower(PowerKind.Shield),"Shield setup gate failed");
            CatchRail(impacted,120,"shield impact after exit");StepTo(impacted,65,120);
            Require(impacted.Phase==RunPhase.Running&&impacted.ShieldBlocks==1&&impacted.GrindBonusScore==0&&impacted.CleanGrindLandings==0,
                "A shield-blocked landing retained the clean rail reward");
            checks.Add("A real shield-blocked impact between rail exit and landing cancels the pending clean-landing reward");

            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new MetroProfileStore(directory);var profile=store.Load("{\"best\":11,\"wallet\":19}");
                var run=GrindRun(source);CatchRail(run,120,"disk summary");FinishLanding(run,120,"disk summary");run.Abort();
                var summary=run.CreateSummary();long ticket=profile.BeginRun(summary.RunId);
                Require(profile.Settle(summary,ticket).Applied,"Actual grind summary did not settle");store.Save(profile);
                var restored=new MetroProfileStore(directory).Load();
                Require(restored.Wallet==19&&restored.Level(0).BestScore==summary.Score&&!restored.Settle(summary,ticket).Applied,
                    "Score-only rail reward changed currency, lost its score or settled twice after disk reload");
                var copied=JsonUtility.FromJson<MetroRunSummary>(JsonUtility.ToJson(summary));
                Require(copied.CleanGrindLandings==1&&copied.GrindBonusScore==25&&copied.GrindDistance>=3,
                    "Typed grind summary failed serialization");
            }
            finally{CleanupExpansionProfile(directory);}
            checks.Add("Real isolated disk settlement preserves rail score/statistics, never converts them to chips, and rejects duplicate payment");
            return checks;
        }

        static void UpwardSoftwareSwipe(MetroGame game)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(MetroGame).GetField("pointerStart",flags).SetValue(game,Vector2.zero);
            typeof(MetroGame).GetField("consumed",flags).SetValue(game,false);
            game.SendMessage("Swipe",new Vector2(0,Mathf.Max(100,Screen.width*.2f)),SendMessageOptions.RequireReceiver);
        }
        public static IEnumerable<string> U1Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                product.OpenHome();game.StartProductRun(GrindDefinition(new[]{Rail()},new[]{35f}));
                while(game.Run.Distance<18&&game.Run.Phase==RunPhase.Running)game.Advance(1f/120);
                UpwardSoftwareSwipe(game);int guard=360;
                while(!game.Run.Grinding&&game.Run.Phase==RunPhase.Running&&guard-->0){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.Grinding&&game.Run.GrindEntries==1,"Software upward swipe failed to enter a real scene grind");
                var expansion=game.presentation.GetComponent<MetroExpansionViews>();
                Require(expansion&&expansion.RailTemplate,"Saved/runtime rail presentation template is missing");
                var meshIds=expansion.RailTemplate.GetComponentsInChildren<MeshFilter>(true).Where(filter=>filter.sharedMesh).Select(filter=>filter.sharedMesh.GetInstanceID()).ToArray();
                var pooled=game.presentation.transform.Find("Pooled route views");
                Require(game.presentation.RoutePool.ActiveCount==1&&pooled&&pooled.GetComponentsInChildren<MeshFilter>().Any(filter=>filter.sharedMesh&&meshIds.Contains(filter.sharedMesh.GetInstanceID())&&filter.GetComponent<Renderer>()&&filter.GetComponent<Renderer>().enabled),
                    "A real active pooled rail mesh was not rendered");
                Require(game.presentation.MaxFootError()<.012f,"Rail pose moved feet outside IK reach");
                game.SendMessage("UpdateUI");
                Require(MetroCityChecks.ContextLabel(game,"GRIND").text.Contains("GRIND"),
                    "Actual grind HUD feedback is missing during rail contact");
                capture("u1-grind-contact.png");
                game.Pause();float distance=game.Run.Distance,time=game.Run.Time,grind=game.Run.GrindDistance;
                for(int i=0;i<120;i++)game.Advance(1f/120);
                Require(game.Run.Grinding&&game.Run.Distance==distance&&game.Run.Time==time&&game.Run.GrindDistance==grind,"Actual scene pause advanced grinding");
                game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)game.Advance(1f/120);
                Require(game.Run.Phase==RunPhase.Running&&game.Run.Grinding,"Actual resume countdown lost rail contact");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<35.1f)game.Advance(1f/120);
                Require(game.Run.Phase==RunPhase.PowerChoice&&game.Run.Grinding,"Actual rail scene did not reach its card gate");
                game.powerButtons[0].onClick.Invoke();guard=600;
                while((game.Run.Grinding||!game.Run.Grounded)&&game.Run.Phase==RunPhase.Running&&guard-->0){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.CleanGrindLandings==1&&game.Run.GrindBonusScore==25&&game.presentation.MaxFootError()<.012f,
                    "Actual scene card callback/clean landing did not retain its score and planted feet");
                game.SendMessage("UpdateUI");
                Require(MetroCityChecks.ContextLabel(game,"25").text.Contains("25"),
                    "Actual clean-landing score feedback is missing");
                capture("u1-grind-landing.png");game.EndProductRun();
                Require(new MetroProfileStore(directory).Load().Wallet==19,"Scene grind score was incorrectly paid as currency");
                checks.Add("Actual software swipe, pooled rail mesh, IK pose, pause/resume, power-card callback and landing score pass in Unity scene");
            }
            finally{product.RestoreDefaultStore();game.StartRun();CleanupExpansionProfile(directory);}
            return checks;
        }
    }
}
