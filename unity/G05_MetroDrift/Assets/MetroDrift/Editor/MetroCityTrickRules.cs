using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroCityTrickRules
    {
        [Serializable] sealed class Report {public string utc,error;public bool success;public string[] checks;}
        public sealed class Outcome {public MetroRun Run;public float LandingDistance,LandingY;public bool LandingInvulnerable,LandingHazardHit,PendingBeforeLanding,InvulnerableBeforeLanding,ShieldBeforeCatch;public readonly List<Vector3> Trajectory=new List<Vector3>();}
        static readonly List<string> checks=new List<string>();
        public static RouteItem Platform(MetroRoute route,int lane=0)
        {
            int index=route.items.FindIndex(item=>item.kind==ItemKind.Platform);
            var platform=route.items[index].Copy();platform.lane=lane;platform.templateIndex=index;platform.instanceId=1440001;
            return platform;
        }
        public static RouteItem Rail()=>new RouteItem{kind=ItemKind.GrindRail,lane=0,z=32,height=.55f,length=24,instanceId=1440002,templateIndex=-1};
        public static MetroRunDefinition Definition(RouteItem[] items,bool shield=false)
        {return new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P4 actual contextual motion",MetroMode.Career,0,0,120,0,items,shield?new[]{10f}:Array.Empty<float>());}
        public static Outcome High(MetroRoute route,int hz,bool city,RouteItem[] extra=null,bool shield=false)
        {
            var platform=Platform(route);var items=new List<RouteItem>{platform};if(extra!=null)items.AddRange(extra);items.Sort((a,b)=>a.z.CompareTo(b.z));
            var run=new MetroRun(route,Definition(items.ToArray(),shield)){Phase=RunPhase.Running};var result=new Outcome{Run=run};
            bool jumped=false,requested=false,landed=false;int guard=hz*20;
            while(run.Phase!=RunPhase.Result&&guard-->0)
            {
                if(run.Phase==RunPhase.PowerChoice)Require(run.SelectPower(PowerKind.Shield),"P4 real shield gate failed");
                if(!jumped&&run.Distance>=platform.z+platform.length-4){Require(run.Jump(),"P4 high-platform jump failed");jumped=true;}
                if(city&&jumped&&!requested&&run.JumpElapsed>=.14f)
                {
                    float y=run.Y,velocity=run.VelocityY;int jumps=run.Jumps;
                    Require(run.TryCity180(),"P4 explicit second high-platform upward intent failed at"+hz+"Hz");
                    Require(run.Y==y&&run.VelocityY==velocity&&run.Jumps==jumps,"P4 180 added a second jump/height");requested=true;
                    Require(!run.TryCity180()&&!run.TryCity180(),"P4 upward spam entered180 twice");
                }
                bool airborne=!run.Grounded;run.Step(1f/hz);result.Trajectory.Add(new Vector3(run.Distance,run.Y,run.VelocityY));
                if(jumped&&!landed&&airborne&&run.Grounded)
                {
                    landed=true;result.LandingDistance=run.Distance;result.LandingY=run.Y;
                    result.LandingInvulnerable=run.Invulnerable>0;
                    result.LandingHazardHit=run.Items.Any(item=>item.kind==ItemKind.Block&&item.height==0&&item.hit);
                }
            }
            Require(guard>0,"P4 high route timed out");return result;
        }
        public static MetroRun Grind(MetroRoute route,int hz,bool slide,string cancel=null,float[] powers=null)
        { return GrindTrace(route,hz,slide,cancel,powers).Run; }
        static Outcome GrindTrace(MetroRoute route,int hz,bool slide,string cancel=null,float[] powers=null,RouteItem[] extra=null,float railLength=24,PowerKind selectedPower=PowerKind.Magnet)
        {
            var rail=Rail();rail.length=railLength;var items=new List<RouteItem>{rail};if(extra!=null)items.AddRange(extra);items.Sort((a,b)=>a.z.CompareTo(b.z));
            var definition=new MetroRunDefinition(MetroProductCatalog.LevelId(0),"P4 held boardslide",MetroMode.Career,0,0,120,0,items.ToArray(),powers??Array.Empty<float>());
            var run=new MetroRun(route,definition){Phase=RunPhase.Running};var hold=new MetroHoldGesture();var point=new Vector2(200,400);
            var outcome=new Outcome{Run=run};bool landed=false;
            bool jumped=false,began=false,cancelled=false;float clock=0;int guard=hz*20;
            while(run.Phase!=RunPhase.Result&&guard-->0)
            {
                if(run.Phase==RunPhase.PowerChoice){Require(run.SelectPower(selectedPower),"P4 card fixture failed for "+selectedPower);}
                if(!jumped&&run.Distance>=27.2f){Require(run.Jump(),"P4 grind catch approach failed");jumped=true;}
                if(slide&&!began&&run.Grinding){began=true;clock=run.Time;hold.Begin(point,clock,false);}
                if(began&&!cancelled&&hold.Update(point,run.Time,12))Require(run.BeginBoardslide(),"P4 actual220ms hold did not enter boardslide");
                if(cancel!=null&&!cancelled&&run.Boardsliding&&run.CurrentBoardslideDistance>=3.2f)
                {
                    cancelled=true;
                    if(cancel=="jump"){run.CancelBoardslide();Require(run.Jump(),"P4 held slide blocked escape jump");}
                    else if(cancel=="lane"){run.CancelBoardslide();Require(run.Move(1),"P4 held slide blocked lane escape");}
                    else run.CancelBoardslide();
                }
                bool falling=!run.Grounded&&!run.Grinding;
                bool pending=(run.Boardsliding||run.GrindLandingPending)&&run.CurrentBoardslideDistance>=3&&
                    (long)typeof(MetroRun).GetField("citySlideRail",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(run)!=0;
                bool protectedBefore=run.Invulnerable>0;
                run.Step(1f/hz);
                if(run.ShieldBlocks>0&&run.GrindEntries==0)outcome.ShieldBeforeCatch=true;
                if(jumped&&!landed&&falling&&run.Grounded&&!run.Grinding)
                {
                    landed=true;outcome.LandingDistance=run.Distance;outcome.LandingY=run.Y;
                    outcome.LandingInvulnerable=run.Invulnerable>0;
                    outcome.LandingHazardHit=run.Items.Any(item=>item.kind==ItemKind.Block&&item.height==0&&item.hit);
                    outcome.PendingBeforeLanding=pending;outcome.InvulnerableBeforeLanding=protectedBefore;
                }
            }
            Require(guard>0,"P4 grind fixture timed out");return outcome;
        }
        public static void Run()
        {
            var report=new Report{utc=DateTime.UtcNow.ToString("O")};checks.Clear();MetroRoute route=null;
            try
            {
                var source=AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root+"Settings/StationRoute.asset");
                Require(source,"P4 exact StationRoute is missing");route=Object.Instantiate(source);
                foreach(int hz in new[]{30,60,120})
                {
                    var normal=High(route,hz,false);var city=High(route,hz,true);
                    Require(city.Run.Won&&city.Run.CleanCity180s==1&&city.Run.City180Entries==1&&city.Run.CitySwitchStance&&
                        city.Run.CityTrickBonusScore==35&&city.Run.Jumps==1&&city.Run.Tricks==normal.Run.Tricks&&
                        city.Run.PulseBonusScore==normal.Run.PulseBonusScore&&city.Run.Score-normal.Run.Score==35&&
                        city.Trajectory.Count==normal.Trajectory.Count&&city.Trajectory.SequenceEqual(normal.Trajectory),
                        "P4 genuine180 changed trajectory/double-paid original trick/Pulse at"+hz+"Hz");
                    var collision=new RouteItem{kind=ItemKind.Block,lane=0,z=city.LandingDistance,y=city.LandingY,height=0,instanceId=1440003,
                        templateIndex=route.items.FindIndex(item=>item.kind==ItemKind.Block)};
                    foreach(bool shield in new[]{false,true})
                    {
                        var hit=High(route,hz,true,new[]{collision},shield).Run;
                        Require(hit.CleanCity180s==0&&hit.CityTrickBonusScore==0&&!hit.CitySwitchStance&&
                            (shield?hit.ShieldBlocks==1&&hit.EndReason==MetroEndReason.Completed:hit.EndReason==MetroEndReason.Collision),
                            "P4 same actual landing-step collision paid180 shield="+shield+" hz="+hz);
                    }
                    var prehit=collision.Copy();prehit.z=Platform(route).z+Platform(route).length-3.6f;prehit.y=0;prehit.height=2.5f;prehit.instanceId=1440004;
                    var maskedOutcome=High(route,hz,true,new[]{prehit,collision},true);var masked=maskedOutcome.Run;
                    Require(maskedOutcome.LandingInvulnerable&&maskedOutcome.LandingHazardHit&&masked.ShieldBlocks==1&&masked.Won&&masked.City180Entries==1&&masked.CleanCity180s==0&&masked.CityTrickBonusScore==0,
                        "P4 true earlier shield/invulnerability failed to cancel landing-step180 bonus at"+hz+"Hz");
                    checks.Add("Real high-ramp180, identical flight, single35/no duplicate Pulse, fatal/shield/invulnerability landing cancellation at"+hz+"Hz");
                    var grind=Grind(route,hz,false);var boardslide=Grind(route,hz,true);
                    Require(boardslide.Won&&boardslide.CleanBoardslides==1&&boardslide.BoardslideEntries==1&&
                        boardslide.CleanGrindLandings==1&&boardslide.CityTrickBonusScore==30&&boardslide.CurrentBoardslideDistance>=3&&
                        boardslide.PulseBonusScore==grind.PulseBonusScore&&boardslide.Score-grind.Score==30,
                        "P4 held boardslide duplicated original grind/Pulse or failed actual landing at"+hz+"Hz");
                    foreach(string cancel in new[]{"release","jump","lane"})
                    {
                        var aborted=Grind(route,hz,true,cancel);
                        Require(aborted.BoardslideEntries==1&&aborted.CleanBoardslides==0&&aborted.CityTrickBonusScore==0,
                            "P4 cancelled or escaped boardslide paid at"+hz+"Hz "+cancel);
                    }
                    var flat=new MetroRun(route,Definition(Array.Empty<RouteItem>())){Phase=RunPhase.Running};flat.Jump();
                    for(int i=0;i<hz/5;i++)flat.Step(1f/hz);
                    Require(!flat.TryCity180()&&!flat.BeginBoardslide()&&flat.City180Entries==0&&flat.BoardslideEntries==0,
                        "P4 empty jump/ground hold fabricated contextual move");
                    checks.Add("Real220ms rail hold, natural end/landing single30, no duplicate grind/Pulse, release/jump/lane rejection and flat-jump exclusion at"+hz+"Hz");
                    BoardslideLandingCollisions(route,hz);
                }
                report.success=true;
            }
            catch(Exception exception){report.error=exception.ToString();Debug.LogException(exception);}
            finally
            {
                if(route)Object.DestroyImmediate(route);report.checks=checks.ToArray();
                string output=Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output,"p4-city-trick-rule-results.json"),JsonUtility.ToJson(report,true));
                if(Application.isBatchMode)EditorApplication.Exit(report.success?0:1);
            }
        }
        static void BoardslideLandingCollisions(MetroRoute route,int hz)
        {
            // A10m rail still provides >3m after the genuine220ms hold, while a
            // real earlier airborne shield impact remains invulnerable at floor landing.
            var clean=GrindTrace(route,hz,true,railLength:10);
            Require(clean.Run.CleanBoardslides==1&&clean.Run.CleanGrindLandings==1&&clean.LandingDistance>42,
                "P4 short rail did not produce genuine qualified boardslide/floor landing at"+hz+"Hz");
            var collision=new RouteItem{kind=ItemKind.Block,lane=0,z=clean.LandingDistance,y=clean.LandingY,height=0,
                instanceId=1440011,templateIndex=route.items.FindIndex(item=>item.kind==ItemKind.Block)};
            foreach(bool shield in new[]{false,true})
            {
                var hit=GrindTrace(route,hz,true,powers:shield?new[]{10f}:null,extra:new[]{collision},railLength:10,selectedPower:PowerKind.Shield);
                Require(hit.PendingBeforeLanding&&hit.LandingHazardHit&&hit.Run.BoardslideEntries==1&&hit.Run.CleanBoardslides==0&&
                    hit.Run.CleanGrindLandings==0&&hit.Run.CityTrickBonusScore==0&&
                    (shield?hit.Run.ShieldBlocks==1&&hit.Run.Won:hit.Run.EndReason==MetroEndReason.Collision),
                    "P4 boardslide landing collision did not satisfy expected cancellation/outcome shield="+shield+" hz="+hz+" "+LandingDetails(hit));
            }
            var earlier=collision.Copy();earlier.z=34.8f;earlier.y=0;earlier.height=2.5f;earlier.instanceId=1440012;
            var masked=GrindTrace(route,hz,true,powers:new[]{10f},extra:new[]{earlier,collision},railLength:10,selectedPower:PowerKind.Shield);
            Require(masked.ShieldBeforeCatch&&masked.PendingBeforeLanding&&masked.InvulnerableBeforeLanding&&masked.LandingInvulnerable&&masked.LandingHazardHit&&masked.Run.ShieldBlocks==1&&masked.Run.Won&&
                masked.Run.GrindEntries==1&&masked.Run.BoardslideEntries==1&&masked.Run.CleanBoardslides==0&&
                masked.Run.CleanGrindLandings==0&&masked.Run.CityTrickBonusScore==0,
                "P4 airborne shield/catch/hold/invulnerable landing cancellation mismatch at"+hz+"Hz "+LandingDetails(masked));
            checks.Add("Boardslide same actual floor-landing step rejects fatal/shield/invulnerability hits after genuine catch,220ms hold and3m qualification at"+hz+"Hz");
        }
        static string LandingDetails(Outcome value)
        {
            var run=value.Run;
            return "pendingBefore="+value.PendingBeforeLanding+" floorItemHit="+value.LandingHazardHit+
                " invulnerableBefore="+value.InvulnerableBeforeLanding+" invulnerableAtLanding="+value.LandingInvulnerable+
                " shieldBeforeCatch="+value.ShieldBeforeCatch+" shieldBlocks="+run.ShieldBlocks+
                " slideEntries="+run.BoardslideEntries+" cleanSlide="+run.CleanBoardslides+" cleanGrind="+run.CleanGrindLandings+
                " cityBonus="+run.CityTrickBonusScore+" end="+run.EndReason+" won="+run.Won+" reason="+run.Reason;
        }
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
