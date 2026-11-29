using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroStreetChecks
    {
        public static IEnumerable<string> PursuitScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;var view=game.presentation;
            float aspect=view.followCamera.aspect;bool reduced=view.ReducedCameraMotion;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Pursuit-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                var drone=view.GetComponent<MetroPursuitView>();
                Require(drone&&drone.Drone&&drone.Rotors.Length>=2&&drone.Rotors.All(rotor=>rotor),"Saved 3D pursuit drone/rotors missing");
                Require(drone.Drone.GetComponentsInChildren<MeshRenderer>(true).Length>=3&&drone.Drone.GetComponentsInChildren<Collider>(true).Length==0,
                    "Drone lacks real mesh parts or introduced gameplay collision geometry");
                int blockTemplate=game.route.items.FindIndex(item=>item.kind==ItemKind.Block);
                Require(blockTemplate>=0,"Pursuit shield fixture needs original visible block template");
                var block=new RouteItem{kind=ItemKind.Block,lane=1,z=4,height=3,instanceId=928101,templateIndex=blockTemplate};
                game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"QA drone scene",MetroMode.Career,
                    0,0,140,0,new[]{block},new[]{1f}));
                game.Run.X=game.Run.Target=1;view.followCamera.aspect=9f/19.5f;view.Sync(game.Run);game.SyncGhostAfterPresentation();
                Require(drone.ActiveDroneCount==1&&drone.Drone.gameObject.activeInHierarchy,"Modern scene did not show exactly one drone");
                int children=drone.Drone.GetComponentsInChildren<Transform>(true).Length;
                Quaternion rotor=drone.Rotors[0].localRotation;
                SceneAdvance(game);
                Require(Quaternion.Angle(rotor,drone.Rotors[0].localRotation)>1,"Actual active time did not rotate drone rotor mesh");
                float distantZ=drone.Drone.position.z;
                capture("s3-drone-distant.png");
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<1.1f)SceneAdvance(game);
                Require(game.Run.Phase==RunPhase.PowerChoice,"Actual drone fixture did not reach shield-card checkpoint");
                game.powerButtons[(int)PowerKind.Shield].onClick.Invoke();
                int guard=360;
                while(game.Run.Phase==RunPhase.Running&&game.Run.ShieldBlocks==0&&guard-->0)SceneAdvance(game);
                Require(guard>0&&game.Run.ShieldBlocks==1&&game.Run.PursuitShieldAlerts==1&&game.Run.PursuitWarningStage==3&&
                    drone.ActiveDroneCount==1&&drone.Drone.position.z>distantZ,
                    "Real shield impact did not move the physical drone closer into stage3");
                game.SendMessage("UpdateUI");
                Require(MetroCityChecks.ContextLabel(game,"DRONE").text.Contains("■■■"),
                    "Closest drone warning lacks actual contextual icon/stage feedback");
                capture("s3-drone-alert.png");
                checks.Add("Actual saved mesh drone/rotors animate; real card/shield collision moves one physical drone closer with stage3 contextual icon");

                Vector3 alertPosition=drone.Drone.position;Quaternion alertRotation=drone.Drone.rotation;
                rotor=drone.Rotors[0].localRotation;
                for(int i=0;i<240;i++)view.Sync(game.Run);
                Require(drone.Drone.position==alertPosition&&Quaternion.Angle(drone.Drone.rotation,alertRotation)<.001f&&
                    Quaternion.Angle(drone.Rotors[0].localRotation,rotor)<.001f&&drone.Drone.GetComponentsInChildren<Transform>(true).Length==children&&
                    view.GetComponentsInChildren<MetroPursuitView>(true).Length==1,
                    "Repeated presentation Sync accumulated drone movement, rotor spin or scene objects");
                game.Pause();float time=game.Run.Time,pressure=game.Run.PursuitPressure;
                for(int i=0;i<120;i++)SceneAdvance(game);
                Require(game.Run.Time==time&&game.Run.PursuitPressure==pressure&&drone.ActiveDroneCount==0&&drone.Drone.position==alertPosition,
                    "Actual pause changed pursuit clock/pose or kept active drone over pause UI");
                game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)SceneAdvance(game);
                Require(game.Run.Phase==RunPhase.Running&&drone.ActiveDroneCount==1,"Resume countdown did not restore one drone");
                checks.Add("Repeated Sync reuses fixed geometry; actual pause freezes and hides drone, resume restores one instance");

                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<60)SceneAdvance(game);
                Require(game.Run.Phase==RunPhase.Running&&game.Run.PursuitPressure<pressure&&drone.Drone.position.z<alertPosition.z,
                    "Real clean driving did not move drone away after alert");
                capture("s3-drone-recovery.png");
                foreach(float frameAspect in new[]{9f/16,9f/19.5f,9f/22})
                {
                    view.followCamera.aspect=frameAspect;view.Sync(game.Run);game.SyncGhostAfterPresentation();StreetVisibleBounds(view);
                    var projected=view.followCamera.WorldToViewportPoint(drone.Drone.position);
                    Require(projected.z>0&&projected.x>0&&projected.x<1&&projected.y>0&&projected.y<1,"Actual drone center is outside portrait framing");
                }
                float beforeReduced=game.Run.PursuitPressure,beforeReducedTime=game.Run.Time;
                view.ReducedCameraMotion=true;view.Sync(game.Run);
                Require(Quaternion.Angle(drone.Drone.rotation,Quaternion.identity)<.001f&&game.Run.PursuitPressure==beforeReduced&&game.Run.Time==beforeReducedTime,
                    "Reduced-motion drone retained sway or changed simulation");
                game.EndProductRun();view.Sync(game.Run);Require(drone.ActiveDroneCount==0,"Drone covered result UI");
                checks.Add("Clean driving separates physical drone; three portrait aspects frame rider/deck and drone; reduced motion removes sway; result hides drone");

                SceneManualLanding(game);
                Require(game.Run.PursuitSkillRecoveries==1&&drone.ActiveDroneCount==1&&game.Run.CleanWallRideLandings==1,
                    "Actual clean wall landing failed genuine pursuit skill recovery");
                game.EndProductRun();game.StartRun();view.Sync(game.Run);
                Require(game.Run.Mode==MetroMode.Legacy&&drone.ActiveDroneCount==0,"Legacy run unexpectedly shows pursuit drone");
                Require(new MetroProfileStore(directory).Load().Wallet==19,"Drone scene changed player currency");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Drone scene broke batch silence");
                checks.Add("Actual safe wall landing commits one skill recovery; Legacy hides drone, isolated currency stays unchanged and batch remains silent");
            }
            finally{view.followCamera.aspect=aspect;view.ReducedCameraMotion=reduced;product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
