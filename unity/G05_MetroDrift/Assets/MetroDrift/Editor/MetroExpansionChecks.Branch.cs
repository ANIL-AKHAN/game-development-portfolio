using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // U4 acceptance uses real movement, authored content and actual scene views.
    public static partial class MetroExpansionChecks
    {
        static int BranchSeed(){for(int seed=1;seed<10000;seed++)if(MetroChunkCatalog.PatternAt(seed,0,1)==9)return seed;throw new Exception("Missing branch seed");}
        static MetroRunDefinition BranchDefinition(MetroRoute route)=>new MetroRunDefinition("qa-branch","QA aktarma",MetroMode.Endless,-1,0,
            float.PositiveInfinity,0,Array.Empty<RouteItem>(),Array.Empty<float>(),BranchSeed(),200,240,route.firstSpeed,routeRevision:1);
        static void BranchStepTo(MetroRun run,float distance,int hz)
        {
            int guard=hz*60;
            while(run.Phase==RunPhase.Running&&run.Distance<distance-.00001f&&guard-->0)
                run.Step(Mathf.Min(1f/hz,(distance-run.Distance)/run.CurrentSpeed));
            Require(guard>0&&run.Phase==RunPhase.Running,"Branch approach failed: "+run.Distance+" "+run.Reason);
        }
        static MetroRun EnterBranch(MetroRoute route,int hz,bool technical)
        {
            var run=new MetroRun(route,BranchDefinition(route)){Phase=RunPhase.Running};
            Require(run.Move(1),"Initial right-lane approach rejected");
            if(technical){BranchStepTo(run,35,hz);Require(run.Move(-1),"Post-block middle-lane setup rejected");}
            BranchStepTo(run,39.9f,hz);Require(run.Move(technical?1:-1),"Boundary lane input rejected at 39.9m");
            BranchStepTo(run,MetroBranchCatalog.DividerStart(route)+.01f,hz);
            Require(run.ActiveBranchPath==(technical?2:1)&&run.ActiveBranchChunk==0,"Decision plane ignored actual pre-crossing target");
            Require(Mathf.Abs(run.X-run.Target)<.001f,"Late legal boundary move did not settle before divider");
            return run;
        }
        public static IEnumerable<string> U4Rules(MetroRoute source)
        {
            var checks=new List<string>();
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        foreach(bool technical in new[]{false,true})
                        {
                            var run=EnterBranch(route,hz,technical);int chosen=run.ActiveBranchPath;
                            Require(run.Items.Any(item=>item.kind==ItemKind.Platform&&item.templateIndex==MetroBranchCatalog.PlatformTemplateKey)&&
                                run.Items.Any(item=>item.kind==ItemKind.GrindRail&&item.lane==-1),"Unchosen branch physics/content was filtered on selection");
                            Require(!run.Move(technical?-1:1),"Input crossed the physical branch separator during isolation");
                            if(!technical){Require(run.Move(-1),"Safe path cannot move between its two lanes");}
                            BranchStepTo(run,55,hz);
                            if(technical)Require(run.Y>.79f&&run.Grounded&&run.RoofDistance>0,"Technical branch did not climb the actual ramp/roof");
                            foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
                            {
                                run.Phase=phase;float distance=run.Distance,time=run.Time;for(int i=0;i<hz;i++)run.Step(1f/hz);
                                Require(run.Time==time&&run.Distance==distance&&run.ActiveBranchPath==chosen&&run.ActiveBranchChunk==0,"Frozen branch changed identity/progress");
                            }
                            run.Phase=RunPhase.Running;BranchStepTo(run,96.1f,hz);
                            Require(run.ActiveBranchPath==0&&run.ActiveBranchChunk==-1&&run.LastBranchPath==chosen&&run.LastBranchChunk==0&&
                                (technical?run.TechnicalBranchesCompleted==1:run.SafeBranchesCompleted==1),"Real branch merge did not commit exactly once");
                            Require(run.Move(technical?-1:1),"Merged branch kept a hidden lane lock");
                            BranchStepTo(run,100,hz);
                        }
                        checks.Add("Both actual branch paths accept 39.9m intent, climb/isolate/freeze and merge at96m at "+speed+"m/s "+hz+"Hz");
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }
            var optional=EnterBranch(source,120,true);BranchStepTo(optional,50,120);Require(optional.Jump(),"Technical optional rail jump rejected");
            int railGuard=360;while(optional.Phase==RunPhase.Running&&!optional.Grinding&&railGuard-->0)optional.Step(1f/120);
            Require(optional.Grinding&&optional.GrindLane==1&&Mathf.Abs(optional.GrindHeight-1.25f)<.001f,"Technical roof jump never caught its actual raised rail");
            FinishLanding(optional,120,"technical upper rail");Require(optional.CleanGrindLandings==1&&optional.GrindBonusScore==25,"Optional technical rail did not land cleanly back on the physical roof");
            checks.Add("Technical ramp permits an optional genuine raised-rail catch and clean landing; it is not required to survive the path");
            var probe=EnterBranch(source,120,true);BranchStepTo(probe,55,120);Require(probe.Jump(),"Divider airborne probe jump rejected");
            for(int i=0;i<20;i++)probe.Step(1f/120);
            var dividerCheck=typeof(MetroRun).GetMethod("CheckBranchDivider",BindingFlags.NonPublic|BindingFlags.Instance);
            Require(dividerCheck!=null,"Physical divider collision routine is missing");
            // An isolated geometry probe bypasses the input guard deliberately. The
            // starting body height is taken from the real airborne run above.
            bool passed=(bool)dividerCheck.Invoke(probe,new object[]{new Vector3(probe.X,probe.Y+.5f,probe.Distance),new Vector3(0,probe.Y+.5f,probe.Distance+.1f)});
            Require(!passed&&probe.Phase==RunPhase.Result&&probe.EndReason==MetroEndReason.Collision,
                "Airborne crossing bypassed the physical divider when the lane-input guard was bypassed");
            checks.Add("Isolated swept geometry probe from a real jump proves the visible divider has a fatal physical boundary independently of the lane-input guard");
            // Reuse the established career input driver, including real card choices;
            // override only the fourth chunk fork to cover the new technical option.
            var drive=typeof(MetroStationChecks).GetMethod("Drive",BindingFlags.NonPublic|BindingFlags.Static);
            Require(drive!=null,"Established career input driver is missing");
            foreach(bool technical in new[]{false,true})
            {
                var run=new MetroRun(source,MetroProductCatalog.Career(source,5)){Phase=RunPhase.Running};int guard=120*120;
                while(run.Phase!=RunPhase.Result&&guard-->0)
                {
                    if(run.Phase==RunPhase.PowerChoice)run.SelectPower(PowerKind.Double);
                    float local=run.Distance-4*MetroChunkCatalog.Length;
                    if(technical&&local>=25&&local<96)
                    {if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target<1)run.Move(1);}
                    else drive.Invoke(null,new object[]{run,5,source.finish,"branch career"});
                    run.Step(1f/120);
                }
                Require(run.Won&&run.GoalCompleted&&(technical?run.TechnicalBranchesCompleted:run.SafeBranchesCompleted)==1,
                    "Actual career5 branch/coin goal failed: technical="+technical+" "+run.Distance+" "+run.Reason+" goal="+run.GoalProgress);
            }
            checks.Add("Career5 safe and technical forks both complete through real authored physics and preserve the coin objective");
            return checks;
        }
        public static IEnumerable<string> U4Scene(MetroGame game,Action<string> capture)
        {
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));var checks=new List<string>();
            try
            {
                game.Product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                game.StartProductRun(BranchDefinition(game.route));
                while(game.Run.Distance<30)game.Advance(1f/120);
                game.presentation.Sync(game.Run);
                var pool=game.presentation.transform.Find("Pooled route views");var branches=pool.GetComponentsInChildren<MetroBranchView>();
                Require(branches.Length==1&&branches[0].DecisionMarker&&branches[0].DecisionMarker.gameObject.activeInHierarchy,"Both-path preview cue is missing before the decision");
                var platform=game.Run.Items.Single(item=>item.kind==ItemKind.Platform&&item.templateIndex==MetroBranchCatalog.PlatformTemplateKey);
                Require(platform.lane==1&&game.Run.Items.Any(item=>item.kind==ItemKind.GrindRail&&item.lane==-1),"Scene preview omitted one path");
                var fence=branches[0].transform.Find("Transparent security fence");Require(fence,"Visible physical branch separator is missing");
                Require(Mathf.Abs(fence.localPosition.x-MetroBranchCatalog.DividerX*game.presentation.laneWidth)<.001f&&
                    Mathf.Abs(fence.localScale.y-MetroBranchCatalog.DividerHeight*game.presentation.heightScale)<.001f,
                    "Visible branch separator disagrees with canonical collision plane/height");
                var material=fence.GetComponent<Renderer>().sharedMaterial;
                Require(material&&material.color.a>0&&material.color.a<.4f&&material.renderQueue>=3000,"Branch fence is not visibly translucent");
                capture("u4-both-paths-preview.png");
                Require(game.Run.Move(1),"Scene technical path input rejected");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<56){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.ActiveBranchPath==2&&game.Run.Y>.79f&&game.presentation.MaxFootError()<.012f,"Actual technical ramp pose/IK failed");
                game.SendMessage("UpdateUI");Require(MetroCityChecks.ContextLabel(game,"TEKNİK").text.Contains("TEKNİK"),"Technical branch context feedback is missing");
                capture("u4-technical-roof.png");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<96.1f)game.Advance(1f/120);
                Require(game.Run.Phase==RunPhase.Running&&game.Run.TechnicalBranchesCompleted==1&&game.Run.ActiveBranchPath==0,"Actual scene merge failed");
                game.StartProductRun(BranchDefinition(game.route));
                Require(game.Run.Move(-1),"Actual safe-path approach rejected");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<56){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.ActiveBranchPath==1&&game.Run.Target==-1,"Actual safe-path traversal failed");
                game.SendMessage("UpdateUI");Require(MetroCityChecks.ContextLabel(game,"GÜVENLİ").text.Contains("GÜVENLİ"),"Safe branch context feedback is missing");
                capture("u4-safe-transfer.png");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Branch scene broke batch silence");
                checks.Add("Actual pooled branch cue previews both paths; technical ramp, planted feet and merge pass in Editor scene (not device)");
            }
            finally{game.Product.RestoreDefaultStore();game.StartRun();CleanupExpansionProfile(directory);}
            return checks;
        }
    }
}
