using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S9. Root capture-name handlers supply actual side/front cameras.
    public static partial class MetroStreetChecks
    {
        static void PolishWallEntry(MetroGame game,int lane)
        {
            game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA motion acceptance",MetroMode.Career,
                0,0,150,0,new[]{Wall(lane)},Array.Empty<float>()));
            int guard=120*4;
            while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<20-game.Run.CurrentSpeed*.15f&&guard-->0)
            {FinalLane(game.Run,lane);SceneAdvance(game);}
            Require(guard>0&&game.Run.Jump(),"Polish real wall approach jump rejected");guard=360;
            while(game.Run.Phase==RunPhase.Running&&!game.Run.WallRiding&&guard-->0)SceneAdvance(game);
            Require(guard>0&&game.Run.WallRiding,"Polish actual descending catch missed");
        }
        static void PolishFloor(MetroGame game)
        {
            int guard=720;
            while(game.Run.Phase==RunPhase.Running&&(game.Run.WallRiding||!game.Run.Grounded)&&guard-->0)SceneAdvance(game);
            Require(guard>0&&game.Run.CleanWallRideLandings==1&&game.Run.ManualAvailable,"Polish actual wall landing did not grant manual");
        }
        public static IEnumerable<string> PolishScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;var view=game.presentation;float originalAspect=view.followCamera.aspect;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Polish-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");product.OpenHome();
                foreach(float aspect in new[]{9f/16,9f/19.5f,9f/22,3f/4})
                foreach(int lane in new[]{-1,1})
                {
                    view.followCamera.aspect=aspect;PolishWallEntry(game,lane);
                    Require(view.WallBankBlend>0&&view.WallBankBlend<1,"Wall entry jumped directly to full65-degree bank");
                    float entryTime=game.Run.Time;float blend=view.WallBankBlend;
                    game.Pause();Quaternion rotation=view.rider.rotation;
                    for(int i=0;i<60;i++)SceneAdvance(game);
                    Require(view.WallBankBlend==blend&&game.Run.Time==entryTime&&Quaternion.Angle(view.rider.rotation,rotation)<.1f,
                        "Actual paused pose consumed wall easing time");
                    game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)SceneAdvance(game);
                    int guard=120*4;
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Time<entryTime+.16f&&guard-->0)SceneAdvance(game);
                    Require(guard>0&&game.Run.WallRiding&&view.WallBankBlend>.999f&&view.MaxFootError()<.01f&&
                        Quaternion.Angle(view.rider.rotation,Quaternion.Euler(0,0,lane*65))<.2f,"Stable wall pose did not settle with planted deck contact");
                    StreetVisibleBounds(view);
                    while(game.Run.Phase==RunPhase.Running&&game.Run.WallRiding&&guard-->0)SceneAdvance(game);
                    Require(guard>0&&!game.Run.WallRiding&&view.WallBankBlend>0&&view.WallBankBlend<1,"Wall exit lost authored easing transition");
                    float exitTime=game.Run.Time;
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Time<exitTime+.17f&&guard-->0){SceneAdvance(game);StreetVisibleBounds(view);}
                    Require(guard>0&&view.WallBankBlend<.001f,"Wall exit did not finish its140ms recovery");
                    PolishFloor(game);game.EndProductRun();
                }
                checks.Add("Actual wall entry/stable/exit uses100/140ms easing, pause freezes blend, both walls remain fully framed across9:16/19.5/22 and3:4");

                foreach(float aspect in new[]{9f/16,9f/19.5f,9f/22,3f/4})
                {
                    view.followCamera.aspect=aspect;PolishWallEntry(game,1);PolishFloor(game);
                    var point=new Vector2(Screen.width*.5f,Screen.height*.4f);SceneHold(game,point,100);
                    Require(view.ManualBlend<.999f,"Manual intent instantaneously snapped the rendered deck");
                    float began=game.Run.Time;int guard=120*3;bool firstCaptured=false;
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Manualing&&game.Run.Time<began+1.3f&&guard-->0)
                    {
                        SceneAdvance(game);float elapsed=game.Run.Time-began;
                        if(elapsed>=.13f)
                        {
                            Require(view.ManualBlend>.999f&&view.MaxFootError()<.01f&&
                                Mathf.Abs(view.RearSupportWorld.y-(game.Run.Y*view.heightScale+.006f))<.003f,
                                "Actual manual rear contact/foot IK drifted after entry easing: support="+view.RearSupportWorld.y+" foot="+view.MaxFootError());
                            if(guard%12==0)StreetVisibleBounds(view);
                            game.SendMessage("UpdateUI");
                            Require(MetroCityChecks.ContextLabel(game,"MANUAL").gameObject.activeInHierarchy&&
                                product.LiveMissionLabels.All(label=>!label.gameObject.activeSelf),
                                "Polished active manual HUD did not retain exactly one contextual target/action surface");
                        }
                        if(!firstCaptured&&elapsed>=.7f&&Mathf.Abs(aspect-9f/19.5f)<.001f)
                        {capture("s9-manual-side-070.png");firstCaptured=true;}
                    }
                    Require(guard>0&&game.Run.Manualing&&view.RearSupportSourceVertexCount>1000&&view.RearSupportLocal.z<0,
                        "Actual1.3s manual did not retain visible PULSE C rear support source");
                    if(Mathf.Abs(aspect-9f/19.5f)<.001f)capture("s9-manual-side-130.png");
                    game.HoldManualEnd();SceneAdvance(game);float released=game.Run.Time;
                    Require(view.ManualBlend>0&&view.ManualBlend<1,"Manual release omitted rendered recovery");
                    while(game.Run.Phase==RunPhase.Running&&game.Run.Time<released+.2f&&guard-->0)SceneAdvance(game);
                    Require(view.ManualBlend<.001f&&game.Run.CleanManuals==1&&game.Run.ManualBonusScore==20&&view.MaxFootError()<.01f,
                        "Manual180ms release recovery or single real completion reward failed");
                    game.EndProductRun();
                    game.SendMessage("UpdateUI");
                    Require(product.LastSummary.CleanManuals==1&&product.LastSummary.CleanWallRideLandings==1&&
                        product.ResultDetails.text.IndexOf("MANUAL",StringComparison.OrdinalIgnoreCase)>=0&&
                        (product.ResultDetails.text.IndexOf("WALL",StringComparison.OrdinalIgnoreCase)>=0||product.ResultDetails.text.IndexOf("DUVAR",StringComparison.OrdinalIgnoreCase)>=0),
                        "Result omitted actual wallride/manual metrics from completed movements");
                }
                checks.Add("Actual hold manual at0.7/1.3s uses visible PULSE C rear contact at floor+6mm, planted feet and120/180ms entry/release across four aspects");

                foreach(string headId in new[]{"head-cap","head-helmet"})
                {
                    product.OpenHome();
                    if(product.Profile.EquippedHead!=headId)Require(product.BuyOrEquipWardrobe(headId),"Face probe actual headwear transaction failed");
                    game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA face actual pose",MetroMode.Career,
                        0,0,150,0,Array.Empty<RouteItem>(),Array.Empty<float>()));
                    for(int i=0;i<40;i++)SceneAdvance(game);
                    var skin=MetroGhostController.FindSkin(view);Require(skin&&skin.bones.Length==13,"Face probe lost actual approved articulated character");
                    var snapshot=skin.bones.Select(bone=>bone.localRotation).ToArray();float time=game.Run.Time;
                    string suffix=headId=="head-cap"?"cap":"helmet";
                    capture("s9-face-"+suffix+"-front.png");capture("s9-face-"+suffix+"-quarter.png");
                    Require(game.Run.Time==time&&skin.bones.Select((bone,index)=>Quaternion.Angle(bone.localRotation,snapshot[index])).All(angle=>angle<.1f),
                        "Front/quarter face captures did not show the SAME actual thirteen-bone pose");
                    game.EndProductRun();
                }
                checks.Add("Actual cap and purchased helmet are captured front/three-quarter on identical live13-bone poses; face clearance remains visual acceptance work");
                product.OpenMap();Canvas.ForceUpdateCanvases();
                var listBounds=RectTransformUtility.CalculateRelativeRectTransformBounds(product.MapScreen.transform,product.MapListButton.transform);
                foreach(int index in new[]{9,10,11})
                {
                    var finalBounds=RectTransformUtility.CalculateRelativeRectTransformBounds(product.MapScreen.transform,product.MapButtons[index].transform);
                    Require(finalBounds.min.y-listBounds.max.y>=8,"Map list action overlaps final node or lacks8 logical units of separation");
                }
                checks.Add("Map list action is separated from all final station targets by at least8 logical units");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Polish scene broke batch silence");
                checks.Add("Motion/camera/face acceptance fixtures retain silent background output; screenshots and simulation are not physical-device measurements");
            }
            finally{view.followCamera.aspect=originalAspect;product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
