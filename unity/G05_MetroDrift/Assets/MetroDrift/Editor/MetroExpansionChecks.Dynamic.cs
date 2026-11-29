using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroExpansionChecks
    {
        static RouteItem DynamicItem(ItemKind kind,float z,long id=91001)=>new RouteItem{
            kind=kind,lane=0,z=z,height=kind==ItemKind.MovingTrain?2.8f:kind==ItemKind.TimedGate?1.8f:.6f,
            length=kind==ItemKind.MovingTrain?50:kind==ItemKind.TimedGate?1.2f:1.4f,instanceId=id,templateIndex=-1};
        static MetroRunDefinition DynamicDefinition(RouteItem[] items,float[] powers=null)=>new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"QA hareketli istasyon",MetroMode.Career,0,0,150,0,items,powers??Array.Empty<float>());
        static MetroRun DynamicRun(MetroRoute route,params RouteItem[] items)=>new MetroRun(route,DynamicDefinition(items)){Phase=RunPhase.Running};
        // Choose an authored identity whose deterministic animation is open/closed at
        // real arrival time; never move the player or rewrite the animation clock.
        static RouteItem GateAt(MetroRoute route,float z,bool open)
        {
            for(long id=92000;id<93000;id++)
            {
                var gate=DynamicItem(ItemKind.TimedGate,z,id);var run=DynamicRun(route,gate);
                float time=MetroDynamicCatalog.ArrivalTime(run,z);
                var first=MetroDynamicCatalog.Pose(run,gate,time-.2f);var last=MetroDynamicCatalog.Pose(run,gate,time+.3f);
                if(open?first.Bottom>2.35f&&last.Bottom>2.35f:first.Bottom<.01f&&last.Bottom<.01f)return gate;
            }
            throw new Exception("No deterministic gate phase fixture found");
        }
        static RouteItem CartAt(MetroRoute route,float z,float height=.6f)
        {
            for(long id=93000;id<94000;id++)
            {
                var cart=DynamicItem(ItemKind.MovingCart,z,id);cart.height=height;
                var run=DynamicRun(route,cart);float time=MetroDynamicCatalog.ArrivalTime(run,z);
                if(MetroDynamicCatalog.Pose(run,cart,time).X>-.08f)return cart;
            }
            throw new Exception("No deterministic cart crossing fixture found");
        }
        static void DynamicPoseEqual(MetroDynamicPose a,MetroDynamicPose b,string context)
        {Require(a.X==b.X&&a.Z==b.Z&&a.Bottom==b.Bottom&&a.Phase==b.Phase,"Dynamic phase advanced while frozen: "+context);}

        public static IEnumerable<string> U3Rules(MetroRoute source)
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
                        foreach(var kind in new[]{ItemKind.MovingTrain,ItemKind.TimedGate,ItemKind.MovingCart})
                        {
                            var item=kind==ItemKind.TimedGate?GateAt(route,40,false):kind==ItemKind.MovingCart?CartAt(route,40):DynamicItem(kind,40);
                            var run=DynamicRun(route,item);StepTo(run,100,hz);
                            Require(run.Phase==RunPhase.Result&&!run.Won&&run.Items.Single().hit,
                                "Real moving body did not collide: "+kind+" "+context+" "+run.Reason);
                            Require(run.PulseBonusScore==0&&run.GrindBonusScore==0,"Dynamic impact awarded clean-action score: "+kind+" "+context);
                            var escaped=DynamicRun(route,item);var escapedItem=escaped.Items.Single();Require(escaped.Move(1),"Safe-lane move rejected");StepTo(escaped,115,hz);
                            Require(escaped.Phase==RunPhase.Running&&!escapedItem.hit&&escaped.ShieldBlocks==0,
                                "Authored safe lane was obstructed: "+kind+" "+context);
                        }
                        var opened=DynamicRun(route,GateAt(route,40,true));StepTo(opened,45,hz);
                        Require(opened.Phase==RunPhase.Running&&opened.DynamicHazardsCleared==1&&opened.PulseBonusScore==10,
                            "Open physical gate did not allow exactly one clean passage: "+context);
                        var cart=CartAt(route,40);var jumped=DynamicRun(route,cart);var jumpedCart=jumped.Items.Single();
                        StepTo(jumped,40-speed*.28f,hz);Require(jumped.Jump(),"Cart jump rejected");StepTo(jumped,50,hz);
                        Require(jumped.Phase==RunPhase.Running&&!jumpedCart.hit&&jumped.DynamicHazardsCleared==1&&jumped.PulseChain==2,
                            "Actual moving-cart jump/qualified landing failed: "+context+" "+jumped.Reason);
                        checks.Add("Actual moving train/gate/cart hits, safe-lane escapes, open gate and cart jump agree at "+context);
                    }
                    var moving=DynamicItem(ItemKind.MovingTrain,140);var warning=DynamicRun(route,moving);
                    bool seen=false;int guard=120*15;
                    while(warning.Phase==RunPhase.Running&&warning.Distance<115&&guard-->0)
                    {
                        if(MetroDynamicCatalog.WarningVisible(warning,moving,warning.Time))
                        {
                            Require(MetroDynamicCatalog.ConservativeWarningSeconds(warning,moving,warning.Time)>=2.2f,
                                "First actual train warning leaves less than 2.2 seconds at "+speed);
                            seen=true;break;
                        }
                        warning.Step(1f/120);
                    }
                    Require(seen,"Approaching moving train never displayed its warning");
                }
                finally{Object.DestroyImmediate(route);}
            }
            checks.Add("First train warning has at least 2.2 seconds of relative closing-time lead through the 18m/s cap");
            var freezing=DynamicRun(source,new[]{DynamicItem(ItemKind.MovingTrain,40),GateAt(source,60,false),CartAt(source,80)});
            freezing.Move(1);StepTo(freezing,20,120);
            foreach(var phase in new[]{RunPhase.Paused,RunPhase.Countdown,RunPhase.PowerChoice})
            {
                freezing.Phase=phase;float time=freezing.Time,distance=freezing.Distance;
                var poses=freezing.Items.Select(item=>MetroDynamicCatalog.Pose(freezing,item,time)).ToArray();
                for(int i=0;i<120;i++)freezing.Step(1f/120);
                Require(freezing.Time==time&&freezing.Distance==distance,"Frozen dynamic phase consumed active time");
                for(int i=0;i<poses.Length;i++)DynamicPoseEqual(poses[i],MetroDynamicCatalog.Pose(freezing,freezing.Items[i],freezing.Time),phase.ToString());
            }
            checks.Add("Train, cart and gate clocks freeze in pause, countdown and power choice");
            CheckDynamicInterruptedLanding(source,false);CheckDynamicInterruptedLanding(source,true);
            checks.Add("Real moving-cart impact, including a consumed shield, cancels the airborne clean-landing Pulse reward");
            var control=GrindRun(source);CatchRail(control,120,"dynamic landing control");FinishLanding(control,120,"dynamic landing control");
            var grindCrash=GrindRun(source,Rail(),CartAt(source,control.Distance,.02f));CatchRail(grindCrash,120,"dynamic landing obstruction");
            StepTo(grindCrash,60,120);
            Require(grindCrash.Phase==RunPhase.Result&&grindCrash.Grounded&&grindCrash.GrindBonusScore==0&&grindCrash.CleanGrindLandings==0&&grindCrash.PulseBonusScore==0,
                "Same-Step moving-cart collision paid a queued clean rail landing");
            checks.Add("A genuine qualified rail ride and same-Step floor/cart collision cannot pay its queued clean grind or Pulse landing");
            return checks;
        }
        static void CheckDynamicInterruptedLanding(MetroRoute source,bool shield)
        {
            // The collision solver adds .02 to the feet: an equally low body
            // can only be touched at true floor contact, after Land was emitted.
            var barrier=PulseBarrier(20,95001);var cart=CartAt(source,25.6f,.02f);
            var run=new MetroRun(source,DynamicDefinition(new[]{barrier,cart},shield?new[]{10f}:null)){Phase=RunPhase.Running};
            if(shield){StepTo(run,11,120);Require(run.Phase==RunPhase.PowerChoice,"Shield fixture missed actual card gate");Require(run.SelectPower(PowerKind.Shield),"Actual shield card rejected");}
            StepTo(run,20-run.CurrentSpeed*.28f,120);Require(run.Jump(),"Interrupted landing jump rejected");
            int guard=360;while(run.Phase==RunPhase.Running&&run.ShieldBlocks==0&&guard-->0)run.Step(1f/120);
            Require(run.Items.Single(item=>item.kind==ItemKind.MovingCart).hit,"Landing fixture never contacted actual moving cart");
            Require(run.Grounded&&run.Tricks==1&&run.PulseBonusScore==10&&run.PulseChain==0&&run.GrindBonusScore==0,
                "Dynamic impact credited a queued clean landing: shield="+shield+" score="+run.PulseBonusScore);
            Require(shield?run.Phase==RunPhase.Running&&run.DynamicShieldBlocks==1:run.Phase==RunPhase.Result,
                "Dynamic cart shield/failure outcome is wrong");
        }

        public static IEnumerable<string> U3Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();
            var items=new[]{DynamicItem(ItemKind.MovingTrain,40),GateAt(game.route,58,false),CartAt(game.route,76)};
            items[0].lane=-1; // Authored station layout: approaching train beside the gate.
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                game.Product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                game.StartProductRun(DynamicDefinition(items,new[]{22f}));Require(game.Run.Move(1),"Actual scene safe-lane move rejected");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<20)game.Advance(1f/120);
                game.presentation.Sync(game.Run);
                var pooled=game.presentation.transform.Find("Pooled route views");Require(pooled,"Actual pooled dynamic views are missing");
                var views=pooled.GetComponentsInChildren<MetroDynamicView>();Require(views.Length==3,"Not all three actual dynamic meshes are active");
                AssertDynamicViews(game,views);capture("u3-dynamic-station.png");
                game.Pause();float time=game.Run.Time;var positions=views.Select(view=>view.transform.position).ToArray();
                for(int i=0;i<120;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.Time==time,"Actual scene pause advanced dynamic time");
                for(int i=0;i<views.Length;i++)Require(views[i].transform.position==positions[i],"Paused dynamic scene body drifted");
                game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)game.Advance(1f/120);
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<22.1f)game.Advance(1f/120);
                Require(game.Run.Phase==RunPhase.PowerChoice,"Actual dynamic scene did not reach power-card checkpoint");
                time=game.Run.Time;for(int i=0;i<120;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);}
                Require(game.Run.Time==time,"Actual cards advanced dynamic time");AssertDynamicViews(game,views);
                var gateView=views.Single(view=>view.Panel);var trainView=views.Single(view=>view.BaseHeight>2);
                var cartView=views.Single(view=>!view.Panel&&view.BaseHeight<1);
                float minPanel=gateView.Panel.localPosition.y,maxPanel=minPanel,cartX=cartView.transform.position.x;
                float cartTravel=0,trainZ=trainView.transform.position.z;Quaternion wheelStart=cartView.Wheels[0].localRotation;
                bool trainCaptured=false,cartCaptured=false;
                game.powerButtons[0].onClick.Invoke();
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<115)
                {
                    game.Advance(1f/120);game.presentation.Sync(game.Run);
                    minPanel=Mathf.Min(minPanel,gateView.Panel.localPosition.y);maxPanel=Mathf.Max(maxPanel,gateView.Panel.localPosition.y);
                    cartTravel=Mathf.Max(cartTravel,Mathf.Abs(cartView.transform.position.x-cartX));
                    if(!trainCaptured&&game.Run.Distance>=35){capture("u3-train-gate-approach.png");trainCaptured=true;}
                    if(!cartCaptured&&game.Run.Distance>=70){capture("u3-cart-approach.png");cartCaptured=true;}
                }
                Require(game.Run.Phase==RunPhase.Running&&game.Run.Distance>=115,"Actual scene safe lane failed through moving station: "+game.Run.Reason);
                Require(maxPanel-minPanel>game.presentation.heightScale&&cartTravel>game.presentation.laneWidth*.3f&&trainView.transform.position.z<trainZ&&
                    Quaternion.Angle(wheelStart,cartView.Wheels[0].localRotation)>1,"One of the actual gate/cart/wheel/train scene motions remained static");
                Require(game.presentation.RoutePool.ActiveCount<=96,"Dynamic views escaped the active content bound");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Dynamic station broke batch audio silence");
                checks.Add("Actual pooled train/cart/gate geometry follows collision poses; pause/cards freeze and safe-lane travel remain playable (Editor scene, not device)");
            }
            finally{game.Product.RestoreDefaultStore();game.StartRun();CleanupExpansionProfile(directory);}
            return checks;
        }
        static void AssertDynamicViews(MetroGame game,MetroDynamicView[] views)
        {
            foreach(var item in game.Run.Items.Where(item=>MetroDynamicCatalog.IsDynamic(item.kind)))
            {
                var view=views.Single(candidate=>item.kind==ItemKind.TimedGate?candidate.Panel!=null:
                    !candidate.Panel&&Mathf.Abs(candidate.BaseHeight-item.height)<.001f);
                var pose=MetroDynamicCatalog.Pose(game.Run,item,game.Run.Time);
                Vector3 expected=new Vector3(pose.X*game.presentation.laneWidth,0,(pose.Z-game.Run.Distance)*game.presentation.distanceScale);
                Require(Vector3.Distance(view.transform.position,expected)<.001f,"Visible moving body disagrees with canonical collision pose: "+item.kind);
                if(view.Panel)Require(Mathf.Abs(view.Panel.localPosition.y-pose.Bottom*game.presentation.heightScale)<.001f,"Visible shutter height disagrees with moving collision panel");
                Require(view.WarningMarker&&view.WarningMarker.gameObject.activeSelf==MetroDynamicCatalog.WarningVisible(game.Run,item,game.Run.Time),"Visible warning disagrees with approach state");
                Require(view.GetComponentsInChildren<MeshFilter>().Any(filter=>filter.sharedMesh),"Dynamic body has no actual rendered shared mesh");
            }
        }
    }
}
