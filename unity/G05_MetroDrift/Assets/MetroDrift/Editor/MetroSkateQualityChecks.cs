using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace MetroDrift.Editor
{
 public static class MetroSkateQualityChecks
 {
  static void Check(bool yes,string text,List<string> checks){if(!yes)throw new Exception(text);checks.Add(text);}
  static void SetAir(MetroRun s,float t){s.JumpElapsed=t;s.Y=s.Route.jumpSpeed*t-s.Route.gravity*.5f*t*t;s.VelocityY=s.Route.jumpSpeed-s.Route.gravity*t;s.Distance=t*s.Route.firstSpeed;}
  public static List<string> Core(MetroRoute route)
  {
   var checks=new List<string>();var s=new MetroRun(route){TrickActive=true,Grounded=false,JumpElapsed=.06f};SetAir(s,.06f);var pop=MetroSkateMotion.Sample(s);Check(pop.Pop>.9f&&pop.Turn==0,"Pop happens before board rotation",checks);
   SetAir(s,.55f);var turn=MetroSkateMotion.Sample(s);SetAir(s,.70f);var caught=MetroSkateMotion.Sample(s);Check(turn.Turn==1&&caught.Catch==1&&caught.FootLift<.001f,"Board spin finishes before feet catch and before nominal touchdown",checks);
   s.TrickActive=false;s.Grounded=true;s.Time=.90f;var planted=MetroSkateMotion.Sample(s);s.Time=1.30f;var recovery=MetroSkateMotion.Sample(s);Check(planted.PushOffset.y< -.015f&&planted.PushOffset.y>-.04f&&recovery.PushOffset.y>0,"Hover stance rocks on deck and recovers without a ground scrape",checks);
   for(int frame=0;frame<240;frame++){s.Time=frame*1.85f/240;var pose=MetroSkateMotion.Sample(s);if(pose.PushOffset.y<-.035f||pose.PushOffset.y>.04f)throw new Exception("Hover foot leaves its deck-height envelope");}checks.Add("Entire hover stance cycle remains inside a safe deck-height envelope");
   s.Landing=.13f;var absorb=MetroSkateMotion.Sample(s);Check(absorb.BodyLift< -.07f&&absorb.Push==0,"Touchdown absorbs through knees before another push",checks);
   s.X=0;s.Target=1;float start=MetroSkateMotion.Steering(s);s.X=.5f;float middle=MetroSkateMotion.Steering(s);s.X=1;float end=MetroSkateMotion.Steering(s);Check(Mathf.Abs(start)<.001f&&middle>.99f&&Mathf.Abs(end)<.001f,"Carving lean eases in and out instead of snapping",checks);
   foreach(int hz in new[]{30,60,120}){var ramp=new MetroRun(route){Phase=RunPhase.Running,Distance=24};ramp.Jump();int guard=0;while(!ramp.Grounded&&ramp.Phase==RunPhase.Running&&guard++<200)ramp.Step(1f/hz);Check(ramp.Grounded&&ramp.Surface==0&&ramp.Y>0&&ramp.Phase==RunPhase.Running,"Descending jump lands on rising ramp at "+hz+" Hz",checks);}
   var approaching=new MetroRun(route){TrickActive=true,Grounded=false};SetAir(approaching,.66f);approaching.Distance+=24;Check(MetroSkateMotion.Sample(approaching).Catch>.99f,"Catch adapts early to a raised ramp landing",checks);
   return checks;
  }
  public static List<string> Play(MetroGame game,Action<string> capture)
  {
   var checks=new List<string>();game.StartRun();float maxError=0;
   for(int i=0;i<102;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);}Vector3 before=game.presentation.rider.InverseTransformPoint(game.presentation.PushingFoot.position),bodyBefore=game.presentation.body.localPosition;
   game.Jump();game.Advance(1f/120);game.presentation.Sync(game.Run);Check(Vector3.Distance(before,game.presentation.rider.InverseTransformPoint(game.presentation.PushingFoot.position))<.05f&&Vector3.Distance(bodyBefore,game.presentation.body.localPosition)<.04f,"Jump during a planted push blends body and foot without a pose snap",checks);game.StartRun();
   for(int trick=0;trick<3;trick++){
    Check(game.Run.Jump(),"Trick "+trick+" accepts ground input",checks);bool rotated=false,caught=false,popShot=false,spinShot=false,catchShot=false;int guard=0;float maxCatch=0,minAngle=360;
    while(!game.Run.Grounded&&guard++<200){game.Advance(1f/120);game.presentation.Sync(game.Run);var m=game.presentation.Motion;float t=game.Run.JumpElapsed;maxCatch=Mathf.Max(maxCatch,m.Catch);if(m.Catch>.5f)minAngle=Mathf.Min(minAngle,Quaternion.Angle(game.presentation.board.localRotation,Quaternion.identity));maxError=Mathf.Max(maxError,game.presentation.MaxFootError());
     if(t>.18f&&t<.48f&&Quaternion.Angle(game.presentation.board.localRotation,Quaternion.identity)>30)rotated=true;
     if(!game.Run.Grounded&&m.Catch>.99f&&Quaternion.Angle(game.presentation.board.localRotation,Quaternion.identity)<1)caught=true;
     if(trick==0){if(t>=.06f&&!popShot){capture("Art03-pop.png");popShot=true;}if(t>=.28f&&!spinShot){capture("Art03-spin.png");spinShot=true;}if(t>=.70f&&!catchShot){capture("Art03-catch.png");catchShot=true;}}
    }
    if(!(rotated&&caught&&game.Run.Grounded))throw new Exception("Trick "+trick+" failed: rotated="+rotated+" caught="+caught+" phase="+game.Run.Phase+" time="+game.Run.JumpElapsed);checks.Add(new[]{"Kickflip","360 Shove-it","Heelflip"}[trick]+" spins, catches flat before contact and lands");
    for(int i=0;i<16;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);maxError=Mathf.Max(maxError,game.presentation.MaxFootError());}if(trick==0)capture("Art03-landing.png");
    while(game.Run.Landing>0){game.Advance(1f/120);game.presentation.Sync(game.Run);}
   }
   Check(maxError<.012f,"All three tricks keep leg targets reachable: "+maxError,checks);
   Check(game.presentation.contactShadow&&game.presentation.contactShadow.GetComponent<Renderer>(),"Ground contact shadow exists in real scene",checks);
   if (game.presentation.neonTheme)
       Check(game.presentation.stationModules.SelectMany(module => module.GetComponentsInChildren<MeshRenderer>())
             .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                              renderer.sharedMaterials.Any(MetroMotionChecks.IsEmissive)),
             "Active neon arch materials retain real emission after Unity import", checks);
   else
   {
       var lamp=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Materials/ART01 warm diffuser.mat");
       Check(MetroMotionChecks.IsEmissive(lamp),"Ceiling emission remains enabled after Unity import",checks);
   }
   game.StartRun();return checks;
  }
 }
}
