using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace MetroDrift.Editor
{
 public static class MetroMotionChecks
 {
  static void Check(bool value,string name,List<string> results){if(!value)throw new Exception(name);results.Add(name);}
  public static List<string> Core(MetroRoute route)
  {
   var list=new List<string>();float a=MetroStationFlow.ModuleZ(2,11.99f,13,out _),b=MetroStationFlow.ModuleZ(2,12.01f,13,out _);
   Check(Mathf.Abs((b-a)+.02f)<.0001f,"Scenery remains continuous across former 12m reset",list);
   float before=MetroStationFlow.ModuleZ(0,29.99f,13,out _),after=MetroStationFlow.ModuleZ(0,30.01f,13,out _);Check(before< -29&&after>120,"Modules recycle only far behind the camera",list);
   var runs=new List<MetroRun>();foreach(PowerKind kind in Enum.GetValues(typeof(PowerKind))){var s=new MetroRun(route);s.Phase=RunPhase.Running;s.Items.Clear();s.Items.Add(new RouteItem{kind=ItemKind.Power,power=kind,z=1});s.Items.Add(new RouteItem{kind=ItemKind.Coin,lane=1,z=2});s.Items.Add(new RouteItem{kind=ItemKind.Coin,lane=0,z=3});s.Items.Add(new RouteItem{kind=ItemKind.Block,lane=0,z=6,height=2.5f});while(s.Distance<4)s.Step(1f/120);runs.Add(s);}
   Check(runs[0].Chips==2&&runs[0].MagnetCoins==1&&runs[0].BonusChips==0,"Magnet pulls adjacent chips without doubling value",list);
   Check(runs[1].Chips==2&&runs[1].MagnetCoins==0&&runs[1].BonusChips==1,"Double chips doubles value without attracting adjacent lane",list);
   Check(runs[2].Chips==1&&runs[2].Shield&&runs[2].BonusChips==0&&runs[2].MagnetCoins==0,"Shield changes neither collection radius nor chip value",list);
   foreach(var s in runs)while(s.Distance<10&&s.Phase==RunPhase.Running)s.Step(1f/120);
   Check(runs[2].Phase==RunPhase.Running&&runs[2].ShieldBlocks==1&&!runs[2].Shield&&runs[0].Phase==RunPhase.Result&&runs[1].Phase==RunPhase.Result,"Only shield absorbs collision and is consumed once",list);
   Check(route.stations.Length==4&&route.stations.Distinct().Count()==4,"Four distinct stations configured",list);return list;
  }
  public static List<string> Play(MetroGame game,Action<string> capture)
  {
   var results=new List<string>();game.StartRun();Vector3 bodyA=Vector3.zero,footA=Vector3.zero;float maxError=0;var foot=game.presentation.PushingFoot;
   for(int i=0;i<120;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);maxError=Mathf.Max(maxError,game.presentation.MaxFootError());if(i==48){bodyA=game.presentation.body.localPosition;footA=foot.position;capture("Motion02-push-A.png");}if(i==90){Check(Vector3.Distance(bodyA,game.presentation.body.localPosition)>.01f&&Vector3.Distance(footA,foot.position)>.04f,"Grounded body and pushing foot move together over time",results);capture("Motion02-push-B.png");}}
   Check(maxError<.012f,"Both feet remain reachable through full ground push cycle: "+maxError,results);
   game.Run.Distance=11.99f/game.presentation.distanceScale;game.presentation.Sync(game.Run);var module=game.presentation.stationModules[2];
   var visible = module.GetComponentsInChildren<MeshRenderer>().First(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
       (!game.presentation.neonTheme || renderer.sharedMaterials.Any(IsEmissive)));
   float z=visible.transform.position.z;
   var sign=module.Find("KADIKÖY");var text=game.presentation.neonTheme?null:sign.GetComponentsInChildren<TextMesh>().First(t=>t.name=="Label");
   string name=text?text.text:"";var exit=game.presentation.neonTheme?null:game.presentation.stationFlow.landmarks[0];float exitZ=exit?exit.position.z:0;
   float distance=game.Run.Distance;game.Advance(1f/120);game.presentation.Sync(game.Run);float dz=(game.Run.Distance-distance)*game.presentation.distanceScale;
   Check(Mathf.Abs(visible.transform.position.z-z+dz)<.001f&&visible.enabled&&visible.gameObject.activeInHierarchy&&
       (game.presentation.neonTheme||text.text==name&&text.color.a>.6f&&sign.gameObject.activeInHierarchy),
       game.presentation.neonTheme?"Active neon arch passes the 12m boundary without resets":"Sign approaches smoothly and does not blink at module boundary",results);
   if(exit)Check(Mathf.Abs(exit.position.z-exitZ+dz)<.001f,"Exit sign and staircase travel with same world speed",results);
   game.Pause();Vector3 paused=game.presentation.body.localPosition,scenery=visible.transform.position;Quaternion board=game.presentation.board.localRotation;game.Advance(1);game.presentation.Sync(game.Run);Check(game.presentation.body.localPosition==paused&&Quaternion.Angle(board,game.presentation.board.localRotation)<.001f&&visible.transform.position==scenery,"Pause freezes body, board and scenery animation",results);
   var flow=game.presentation.stationFlow;Check(flow.StationName(0)=="Kadıköy"&&flow.StationName(100)=="Ayrılık Çeşmesi"&&flow.StationName(200)=="Acıbadem"&&flow.StationName(300)=="Ünalan","Station route progresses through four stops",results);
   game.StartRun();return results;
  }
  internal static bool IsEmissive(Material material)
  {
   return material && material.IsKeywordEnabled("_EMISSION") && material.HasProperty("_EmissionColor") &&
          material.GetColor("_EmissionColor").maxColorComponent > .01f &&
          (material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0;
  }
 }
}
