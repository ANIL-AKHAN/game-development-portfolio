using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS draft, dependent on agreed HoldManual* timestamp overloads.
    public static partial class MetroStreetChecks
    {
        public static void ManualHoldRules()
        {
            var hold=new MetroHoldGesture();Vector2 point=new Vector2(200,400);
            hold.Begin(point,100,false);
            Require(!hold.Update(point,100.219f,12),"Hold triggered before 220ms");
            Require(hold.Update(point,100.221f,12)&&!hold.Update(point,101,12),"Hold was not a one-shot after 220ms");
            hold.Cancel();Require(!hold.Update(point,110,12),"Cancelled pointer continued hold");
            hold.Begin(point,200,true);Require(!hold.Update(point,201,12),"UI-blocked pointer triggered manual intent");
            hold.Begin(point,300,false);Require(!hold.Update(point+Vector2.right*13,300.1f,12)&&!hold.Update(point,301,12),"Moved pointer resumed hold without fresh press");
            Check(true,"Manual hold adapter uses 220ms one-shot intent and permanently cancels on UI/movement/pointer cancellation until new press");
        }
        static void SceneManualLanding(MetroGame game)
        {
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA manual scene",MetroMode.Career,
                0,0,140,0,new[]{Wall()},Array.Empty<float>()));
            game.Run.X=game.Run.Target=1;
            while(game.Run.Distance<20-game.Run.CurrentSpeed*.15f&&game.Run.Phase==RunPhase.Running)SceneAdvance(game);
            Require(game.Run.Jump(),"Manual scene approach jump rejected");
            bool caught=false;int guard=720;
            do{SceneAdvance(game);caught|=game.Run.WallRiding;}
            while(game.Run.Phase==RunPhase.Running&&(game.Run.WallRiding||!game.Run.Grounded)&&guard-->0);
            Require(caught&&game.Run.CleanWallRideLandings==1&&game.Run.ManualAvailable,"Scene manual fixture did not produce genuine eligible landing");
        }
        static void SceneHold(MetroGame game,Vector2 point,float clock)
        {game.HoldManualBegin(point,false,clock);game.HoldManualUpdate(point,clock+.221f);Require(game.Run.Manualing,"Actual hold wrapper failed to start eligible manual");}
        public static IEnumerable<string> ManualScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;var view=game.presentation;float aspect=view.followCamera.aspect;
            var point=new Vector2(Screen.width*.5f,Screen.height*.4f);
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Manual-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                foreach(float frameAspect in new[]{9f/16,9f/19.5f,9f/22})
                {
                    view.followCamera.aspect=frameAspect;SceneManualLanding(game);
                    game.HoldManualBegin(point,false,100);game.HoldManualUpdate(point,100.219f);
                    Require(!game.Run.Manualing,"Actual hold wrapper entered before 220ms");
                    game.HoldManualUpdate(point,100.221f);Require(game.Run.Manualing&&game.Run.ManualEntries==1,"Actual eligible hold did not enter manual once");
                    if(Mathf.Abs(frameAspect-9f/19.5f)<.001f)capture("s2-manual-entry.png");
                    float start=game.Run.Distance;int frames=0;
                    while(game.Run.Distance<start+3.3f&&game.Run.Phase==RunPhase.Running)
                    {
                        SceneAdvance(game);frames++;
                        Require(game.Run.Manualing&&view.MaxFootError()<.01f,"Manual motion lost planted deck contact");
                        if(frames%8==0)StreetVisibleBounds(view);
                    }
                    float pitch=Mathf.Abs(Mathf.DeltaAngle(0,view.board.localEulerAngles.x));
                    Require(pitch>=8&&pitch<=12,"Manual deck did not reach authored 8–12 degree stance: "+pitch);
                    if(Mathf.Abs(frameAspect-9f/19.5f)<.001f)capture("s2-manual-active.png");
                    game.HoldManualEnd();SceneAdvance(game);
                    Require(!game.Run.Manualing&&game.Run.CleanManuals==1&&game.Run.ManualBonusScore==20,"Actual release wrapper failed one deferred manual reward");
                    for(int frame=0;frame<30;frame++){SceneAdvance(game);Require(view.MaxFootError()<.01f,"Manual recovery lost foot contact");}
                    StreetVisibleBounds(view);
                    if(Mathf.Abs(frameAspect-9f/19.5f)<.001f)capture("s2-manual-recovery.png");
                    game.EndProductRun();
                    checks.Add("Actual timestamped hold/release, banked deck/IK motion, recovery and complete camera framing at aspect "+frameAspect);
                }
                SceneManualLanding(game);game.HoldManualBegin(point,true,200);game.HoldManualUpdate(point,201);
                Require(!game.Run.Manualing,"Actual UI-blocked hold entered manual");game.HoldManualEnd(true);game.EndProductRun();
                SceneManualLanding(game);SceneHold(game,point,300);game.HoldManualUpdate(point+Vector2.left*Screen.width*.25f,300.3f);
                Require(!game.Run.Manualing&&game.Run.Target==0&&game.Run.ManualBonusScore==0,"Swipe did not immediately take precedence over held manual");
                game.EndProductRun();
                SceneManualLanding(game);SceneHold(game,point,400);float target=game.Run.Distance+4;
                while(game.Run.Distance<target)SceneAdvance(game);game.HoldManualEnd(true);SceneAdvance(game);
                Require(!game.Run.Manualing&&game.Run.ManualBonusScore==0,"Pointer cancellation paid qualified manual");game.EndProductRun();
                SceneManualLanding(game);SceneHold(game,point,500);game.Pause();float distance=game.Run.Distance;
                for(int i=0;i<60;i++)SceneAdvance(game);
                Require(!game.Run.Manualing&&game.Run.Distance==distance&&game.Run.ManualBonusScore==0,"Actual pause failed manual cancellation/freeze");game.EndProductRun();
                SceneManualLanding(game);SceneHold(game,point,600);game.SendMessage("OnApplicationFocus",false,SendMessageOptions.RequireReceiver);
                Require(!game.Run.Manualing&&game.Run.ManualBonusScore==0,"Actual focus loss retained manual");
                game.SendMessage("OnApplicationFocus",true,SendMessageOptions.RequireReceiver);game.EndProductRun();
                Require(new MetroProfileStore(directory).Load().Wallet==19,"Manual scene paid score as currency");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Manual test broke batch silence");
                checks.Add("Actual wrapper UI exclusion, swipe precedence, pointer cancel, pause and focus loss cancel manual without currency or batch audio leakage");
            }
            finally{view.followCamera.aspect=aspect;product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
