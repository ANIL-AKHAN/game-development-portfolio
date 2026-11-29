using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroStreetChecks
    {
        static RouteItem Wall(int lane=1,float length=24)=>new RouteItem
        {kind=ItemKind.WallRide,lane=lane,z=20,height=.8f,length=length,instanceId=926001,templateIndex=-1};
        static MetroRun WallRun(MetroRoute route,RouteItem[] items=null,float[] powers=null,int lane=1)
        {
            var definition=new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA wallride",MetroMode.Career,
                0,0,140,0,items??new[]{Wall(lane)},powers??Array.Empty<float>());
            return new MetroRun(route,definition){Phase=RunPhase.Running,X=lane,Target=lane};
        }
        static void Travel(MetroRun run,float distance,int hz)
        {
            int guard=hz*30;
            while(run.Phase==RunPhase.Running&&run.Distance<distance&&guard-->0)run.Step(1f/hz);
            Require(guard>0,"Street driver timed out at "+run.Distance);
        }
        static void CatchWall(MetroRun run,int hz,string context)
        {
            Travel(run,20-run.CurrentSpeed*.15f,hz);
            Require(run.Jump(),"Wall approach jump failed: "+context);
            int guard=hz*3;
            while(run.Phase==RunPhase.Running&&!run.WallRiding&&guard-->0)run.Step(1f/hz);
            Require(run.WallRiding&&run.WallRideEntries==1&&run.WallRideId==926001,
                "Descending outer-lane jump failed to catch wall: "+context+" z="+run.Distance+" y="+run.Y+" "+run.Reason);
        }
        static void WallLand(MetroRun run,int hz,string context)
        {
            int guard=hz*6;
            while(run.Phase==RunPhase.Running&&(run.WallRiding||!run.Grounded)&&guard-->0)run.Step(1f/hz);
            Require(run.Phase==RunPhase.Running&&run.Grounded&&!run.WallRiding,
                "Wall exit failed to reach real floor: "+context+" "+run.Reason);
        }
        static void WallCollision(MetroRoute route,int hz,bool shield,float contactDistance)
        {
            // At height zero the swept body box touches only in the actual landing
            // Step; a separately simulated run supplied that distance, not a forced Y.
            var obstacle=new RouteItem{kind=ItemKind.Block,lane=1,z=contactDistance,height=0,instanceId=926002};
            var run=WallRun(route,new[]{Wall(),obstacle},shield?new[]{10f}:null);
            if(shield)
            {
                Travel(run,11,hz);Require(run.Phase==RunPhase.PowerChoice,"Shield gate was not exercised");
                Require(run.SelectPower(PowerKind.Shield),"Shield selection failed");
            }
            CatchWall(run,hz,"landing collision");
            int guard=hz*6;
            while(run.Phase==RunPhase.Running&&run.ShieldBlocks==0&&guard-->0)run.Step(1f/hz);
            Require(guard>0&&run.Grounded&&(shield?run.ShieldBlocks==1:run.EndReason==MetroEndReason.Collision),
                "Fixture did not exercise a real landing-step collision: shield="+shield+" Hz="+hz+" z="+run.Distance);
            Require(run.CleanWallRideLandings==0&&run.WallRideBonusScore==0&&!run.WallRideLandingPending,
                "Collided landing paid a wallride reward: shield="+shield+" Hz="+hz);
            Require(shield?run.Phase==RunPhase.Running:run.Phase==RunPhase.Result,"Collision outcome changed");
        }
        public static void WallrideRules(MetroRoute source)
        {
            foreach(float speed in new[]{12f,15f,18f})
            {
                var route=Object.Instantiate(source);route.firstSpeed=route.secondSpeed=speed;
                try
                {
                    foreach(int hz in new[]{30,60,120})
                    {
                        string context=speed+" m/s "+hz+" Hz";
                        var run=WallRun(route);CatchWall(run,hz,context);
                        Require(!run.Grounded&&!run.Grinding&&!run.TrickActive&&Mathf.Abs(run.Y-.8f)<.001f&&run.WallRideBonusScore==0,
                            "Wall contact invented ground/grind/bonus state: "+context);
                        Require(!run.Duck()&&run.WallRiding,"Duck changed airborne wall contact: "+context);
                        Require(run.Items.Single(item=>item.kind==ItemKind.WallRide).wallRideUsed,"Wall did not consume its stable instance");
                        while(run.WallRiding&&run.Phase==RunPhase.Running)run.Step(1f/hz);
                        Require(!run.Grounded&&run.WallRideBonusScore==0&&run.WallRideLandingPending,
                            "Wall end paid before real landing: "+context);
                        WallLand(run,hz,context);float contactDistance=run.Distance;
                        Require(run.CleanWallRideLandings==1&&run.WallRideBonusScore==30&&run.WallRideDistance>=3&&run.Chips==0,
                            "Qualified wall landing failed one score-only reward: "+context);
                        Require(run.PulseChain==1&&run.PulseBonusScore==10,"Wall landing failed its single Pulse link: "+context);
                        int score=run.Score;Travel(run,70,hz);
                        Require(run.WallRideBonusScore==30&&run.CleanWallRideLandings==1&&run.WallRideEntries==1&&run.Score>=score,
                            "Wall reward repeated or score regressed: "+context);

                        var grounded=WallRun(route);Travel(grounded,65,hz);
                        Require(grounded.WallRideEntries==0&&grounded.WallRideBonusScore==0&&grounded.Phase==RunPhase.Running,
                            "Ground riding attached to wall: "+context);
                        var wrong=WallRun(route);wrong.X=wrong.Target=0;CatchlessJump(wrong,hz,context);
                        var rising=WallRun(route);Travel(rising,22,hz);rising.Jump();
                        for(int i=0;i<Math.Max(1,hz/10);i++)rising.Step(1f/hz);
                        Require(rising.VelocityY>0&&!rising.WallRiding,"Ascending jump caught wall: "+context);

                        var early=WallRun(route);CatchWall(early,hz,context);Require(early.Move(-1),"Inward wall exit rejected");
                        WallLand(early,hz,context);
                        Require(early.LastWallRideExit==MetroWallrideExit.LaneExit&&early.CleanWallRideLandings==0&&early.WallRideBonusScore==0,
                            "Too-short wall entry earned a reward: "+context);
                        var jump=WallRun(route,new[]{Wall(1,70)});CatchWall(jump,hz,context);Travel(jump,jump.Distance+4,hz);
                        Require(jump.Jump()&&!jump.WallRiding&&jump.LastWallRideExit==MetroWallrideExit.Jump,"Jump failed to exit wall: "+context);
                        WallLand(jump,hz,context);
                        Require(jump.WallRideEntries==1&&jump.CleanWallRideLandings==1&&jump.WallRideBonusScore==30,
                            "Jump exit recaught consumed wall or paid incorrectly: "+context);
                        WallCollision(route,hz,false,contactDistance);WallCollision(route,hz,true,contactDistance);
                        Check(true,"Wall catch/real landing, misses, consumed ID, exits, score/Pulse and fatal/shield landing collision at "+context);
                    }
                }
                finally{Object.DestroyImmediate(route);}
            }
            foreach(int lane in new[]{-1,1})
            {
                var run=WallRun(source,lane:lane);CatchWall(run,120,"symmetry "+lane);
                foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
                {
                    run.Phase=phase;float d=run.Distance,t=run.Time,r=run.WallRideDistance;run.Step(3);
                    Require(run.WallRiding&&run.Distance==d&&run.Time==t&&run.WallRideDistance==r,"Stopped phase advanced wall: "+phase);
                }
                run.Phase=RunPhase.Running;run.Abort();
                Require(!run.WallRiding&&!run.WallRideLandingPending&&run.WallRideBonusScore==0,"Abort retained wall reward");
            }
            Check(true,"Both outer walls preserve contact while stopped; abort clears attachment/pending reward");
            var gate=WallRun(source,powers:new[]{30f});CatchWall(gate,120,"real power gate");Travel(gate,31,120);
            Require(gate.Phase==RunPhase.PowerChoice&&gate.WallRiding,"Real card checkpoint lost wall contact");
            float clock=gate.Time;gate.Step(10);Require(gate.Time==clock&&gate.SelectPower(PowerKind.Magnet),"Card pause or selection broke wall state");
            WallLand(gate,120,"card resume");Check(gate.CleanWallRideLandings==1,"Real power gate freezes then resumes wallride into one landing");
            var large=WallRun(source);CatchWall(large,120,"large dt");Travel(large,43.9f,120);large.Step(.4f);
            Check(large.Phase==RunPhase.Running&&large.Grounded&&!large.WallRiding&&large.CleanWallRideLandings==1&&large.WallRideBonusScore==30,
                "Large dt crosses wall end and confirms only one actual ground landing");
            var legacy=new MetroRun(source){Phase=RunPhase.Running,X=1,Target=1};legacy.Items.Clear();legacy.Items.Add(Wall());CatchlessJump(legacy,120,"Legacy");
            Check(!source.items.Any(item=>item.kind==ItemKind.WallRide)&&
                !MetroProductCatalog.Career(source,0).Items.Any(item=>item.kind==ItemKind.WallRide)&&
                !MetroProductCatalog.Career(source,1).Items.Any(item=>item.kind==ItemKind.WallRide),
                "Legacy route and first two career definitions remain free of new walls");
            foreach(int pattern in new[]{6,8})
            {
                var wall=MetroChunkCatalog.Create(source,pattern,0).Single(item=>item.kind==ItemKind.WallRide);
                Require(Math.Abs(wall.lane)==1&&wall.length>=12&&wall.instanceId>0,"Authored wall is missing/invalid");
            }
            Check(true,"Modern patterns 6/8 contain authored outer-wall opportunities with stable positive IDs");
        }
        static void CatchlessJump(MetroRun run,int hz,string context)
        {
            Travel(run,20-run.CurrentSpeed*.15f,hz);Require(run.Jump(),"No-catch jump rejected: "+context);Travel(run,65,hz);
            Require(run.Phase==RunPhase.Running&&run.WallRideEntries==0&&run.WallRideBonusScore==0,"Ineligible jump caught wall: "+context);
        }
        public static IEnumerable<string> WallrideScene(MetroGame game,Action<string> capture)
        {
            var results=new List<string>();var product=game.Product;var view=game.presentation;
            float originalAspect=view.followCamera.aspect;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Street-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                var expansion=view.GetComponent<MetroExpansionViews>();
                Require(expansion&&expansion.WallRideTemplate,"Saved wallride template is missing");
                int created=view.RoutePool.CreatedCount;
                var meshIds=expansion.WallRideTemplate.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter=>filter.sharedMesh).Select(filter=>filter.sharedMesh.GetInstanceID()).ToArray();
                foreach(float aspect in new[]{9f/16,9f/19.5f,9f/22})
                foreach(int lane in new[]{-1,1})
                {
                    view.followCamera.aspect=aspect;
                    game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA wall scene",MetroMode.Career,
                        0,0,140,0,new[]{Wall(lane)},Array.Empty<float>()));
                    game.Run.X=game.Run.Target=lane;
                    while(game.Run.Distance<20-game.Run.CurrentSpeed*.15f&&game.Run.Phase==RunPhase.Running)SceneAdvance(game);
                    var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                    typeof(MetroGame).GetField("pointerStart",flags).SetValue(game,Vector2.zero);
                    typeof(MetroGame).GetField("consumed",flags).SetValue(game,false);
                    game.SendMessage("Swipe",new Vector2(0,Mathf.Max(100,Screen.width*.2f)),SendMessageOptions.RequireReceiver);
                    Require(!game.Run.Grounded&&game.Run.TrickActive,"Actual upward software swipe failed in wall scene");
                    if(lane==1&&Mathf.Abs(aspect-9f/19.5f)<.001f)capture("s1-wall-entry.png");
                    int guard=360;
                    while(!game.Run.WallRiding&&game.Run.Phase==RunPhase.Running&&guard-->0)SceneAdvance(game);
                    Require(game.Run.WallRiding&&game.Run.WallRideEntries==1,"Actual scene did not enter wallride");
                    var pooled=view.transform.Find("Pooled route views");
                    Require(view.RoutePool.ActiveCount==1&&pooled&&pooled.GetComponentsInChildren<MeshFilter>()
                        .Any(filter=>filter.sharedMesh&&meshIds.Contains(filter.sharedMesh.GetInstanceID())&&
                            filter.GetComponent<Renderer>()&&filter.GetComponent<Renderer>().enabled),"Visible wall mesh absent from actual route pool");
                    for(int frame=0;frame<30;frame++)
                    {
                        SceneAdvance(game);
                        Require(game.Run.WallRiding&&view.MaxFootError()<.01f,"Wall motion lost deck foot contact: "+view.MaxFootError());
                        Require(Quaternion.Angle(view.rider.rotation,Quaternion.Euler(0,0,lane*65*view.WallBankBlend))<.1f&&
                            view.WallStyleActive&&view.WallStyleVariant>=0&&view.WallStyleVariant<=2&&
                            view.WallStyleSupportError<.001f&&Quaternion.Angle(view.board.localRotation,Quaternion.identity)<15,
                            "Wall root bank, bounded artistic deck pose or measured support contact diverged");
                        if(frame%10==0)StreetVisibleBounds(view);
                    }
                    if(lane==1&&Mathf.Abs(aspect-9f/19.5f)<.001f)capture("s1-wall-active.png");
                    guard=720;
                    while(game.Run.Phase==RunPhase.Running&&(game.Run.WallRiding||!game.Run.Grounded)&&guard-->0)
                    {
                        SceneAdvance(game);
                        if(guard%15==0)StreetVisibleBounds(view);
                    }
                    Require(game.Run.Grounded&&game.Run.CleanWallRideLandings==1&&game.Run.WallRideBonusScore==30&&view.MaxFootError()<.01f,
                        "Actual scene failed planted clean wall landing");
                    StreetVisibleBounds(view);
                    if(lane==1&&Mathf.Abs(aspect-9f/19.5f)<.001f)capture("s1-wall-landing.png");
                    Require(view.RoutePool.ActiveCount<=game.Run.Items.Count,"Wall pool exceeded current route binding budget");
                    game.EndProductRun();
                    results.Add("Actual scene upward swipe, visible pooled wall, banked deck/IK motion and real landing fully framed: lane "+lane+" aspect "+aspect);
                }
                Require(view.RoutePool.CreatedCount-created<=1,"Repeated wall fixtures grew the reusable view pool");
                Require(new MetroProfileStore(directory).Load().Wallet==19,"Scene wall bonus inflated wallet");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Street scene broke batch silence");
                results.Add("Six scene fixtures reuse one wall binding, retain currency and preserve silent batch output; QA profiles retained in isolated Temp folder");
            }
            finally{view.followCamera.aspect=originalAspect;product.RestoreDefaultStore();game.StartRun();}
            return results;
        }
        static void SceneAdvance(MetroGame game)
        {game.Advance(1f/120);game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
        static void StreetVisibleBounds(MetroPresentation view)
        {
            foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(renderer,view.rider)||renderer.transform==view.shield)continue;
                if(renderer is SkinnedMeshRenderer skin)
                {foreach(var point in MetroChecks.SkinnedWorldVertices(skin))StreetPoint(view.followCamera,point,renderer.name);}
                else
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    foreach(var vertex in filter.sharedMesh.vertices)StreetPoint(view.followCamera,filter.transform.TransformPoint(vertex),renderer.name);
                }
            }
        }
        static void StreetPoint(Camera camera,Vector3 point,string name)
        {
            var p=camera.WorldToViewportPoint(point);
            Require(p.z>0&&p.x>=.01f&&p.x<=.99f&&p.y>=.01f&&p.y<=.99f,
                "Visible wallride geometry clipped: "+name+" viewport="+p+" aspect="+camera.aspect);
        }
    }
}
