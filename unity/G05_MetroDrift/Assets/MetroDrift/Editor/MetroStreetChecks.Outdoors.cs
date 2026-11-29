using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroStreetChecks
    {
        static MetroRun OutdoorFixture(MetroRoute route)=>new MetroRun(route,new MetroRunDefinition(
            MetroProductCatalog.LevelId(0),"QA outdoor presentation seek",MetroMode.Career,0,2,1500,0,
            Array.Empty<RouteItem>(),Array.Empty<float>())){Phase=RunPhase.Running};
        public static void OutdoorsRules(MetroRoute route)
        {
            var run=OutdoorFixture(route);var legacy=new MetroRun(route);
            for(int section=0;section<20;section++)
            {
                float start=section*120;
                Require((int)MetroOutdoorStation.EnvironmentAt(run,start)==section%4&&
                    (int)MetroOutdoorStation.EnvironmentAt(run,start+119.9f)==section%4,
                    "Outdoor120m boundary mapping changed within a section");
                Require(MetroOutdoorStation.EnvironmentAt(legacy,start)==MetroOutdoorStation.Environment.Station,
                    "Legacy route gained outdoor content");
            }
            Require(run.Definition.Family==2&&MetroOutdoorStation.EnvironmentAt(null,500)==MetroOutdoorStation.Environment.Station,
                "Environment selection changed family identity or null fallback");
            Check(true,"Outdoor environments follow independent120m absolute sections over five cycles; Legacy/null stay Station and family2 is preserved");
        }
        static string OutdoorAssets(MetroOutdoorStation outdoor)
            =>string.Join("|",outdoor.Rows.SelectMany(row=>row.OutdoorRoots)
                .SelectMany(root=>root.GetComponentsInChildren<MeshFilter>(true))
                .Select(filter=>filter.GetInstanceID()+":"+(filter.sharedMesh?filter.sharedMesh.GetInstanceID():0)+":"+
                    string.Join(",",filter.GetComponent<Renderer>().sharedMaterials.Select(material=>material?material.GetInstanceID():0))));
        static void OutdoorRows(MetroOutdoorStation outdoor,MetroRun run,float scale)
        {
            foreach(var row in outdoor.Rows)
            {
                float absolute=row.AbsoluteModule*MetroStationFlow.ModuleLength/scale;
                var expected=MetroOutdoorStation.EnvironmentAt(run,absolute);
                Require(row.Active==expected,"Outdoor row is bound to camera section instead of absolute module identity");
                for(int i=0;i<3;i++)Require(row.OutdoorRoots[i].activeSelf==((int)expected==i+1),"Wrong outdoor geometry root active");
                for(int i=0;i<row.InteriorSurfaces.Length;i++)
                    Require(!row.InteriorSurfaces[i]||row.InteriorSurfaces[i].enabled==(expected==MetroOutdoorStation.Environment.Station&&row.InteriorEnabled[i]),
                        "Outdoor interior mask lost original renderer enabled state");
            }
        }
        public static IEnumerable<string> S4Scene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var view=game.presentation;var product=game.Product;
            var outdoor=view.GetComponent<MetroOutdoorStation>();var living=view.GetComponent<MetroLivingStation>();
            float aspect=view.followCamera.aspect;bool reduced=view.ReducedCameraMotion;
            string directory=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"MetroDrift-Outdoors-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                Require(!UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Any(root=>root.name=="Cube"||root.name=="S4 temporary mesh source"),"Authoring helper primitive was saved into the playable scene");
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                game.StartProductRun(OutdoorFixture(game.route).Definition);var run=game.Run;
                Require(outdoor&&outdoor.Horizon&&outdoor.Rows.Length==view.stationModules.Length,"Saved outdoor rows/horizon do not match existing station modules");
                foreach(var row in outdoor.Rows)
                {
                    Require(row.Module&&row.OutdoorRoots.Length==3&&row.OutdoorRoots.All(root=>root)&&row.RainLayers.Length>=1,
                        "Outdoor module lacks one of its three actual geometry families/rain");
                    foreach(var root in row.OutdoorRoots)
                        Require(root.transform.IsChildOf(row.Module)&&root.GetComponentsInChildren<MeshFilter>(true).Any(filter=>filter.sharedMesh&&filter.sharedMesh.vertexCount>0)&&
                            root.GetComponentsInChildren<Collider>(true).Length==0,"Outdoor geometry is empty, detached or has gameplay colliders");
                    var geometry=row.OutdoorRoots.Select(root=>string.Join(",",root.GetComponentsInChildren<MeshFilter>(true)
                        .Where(filter=>filter.name.StartsWith("Shared outdoor geometry")).Select(filter=>filter.sharedMesh.GetInstanceID()))).ToArray();
                    Require(geometry.Distinct().Count()==3,"Outdoor families share identical geometry rather than distinct environments");
                }
                view.Sync(run);int transforms=outdoor.Rows.Sum(row=>row.Module.GetComponentsInChildren<Transform>(true).Length);
                string assets=OutdoorAssets(outdoor);Vector3 horizon=outdoor.Horizon.position;Quaternion horizonRotation=outdoor.Horizon.rotation;
                long[] absoluteBefore=new long[outdoor.Rows.Length];var environmentBefore=new MetroOutdoorStation.Environment[outdoor.Rows.Length];
                float loopSpan=outdoor.Rows.Length*MetroStationFlow.ModuleLength/view.distanceScale;
                for(int wrap=0;wrap<400;wrap++)
                {
                    // Presentation-only seek: deliberately no simulation, collision or FPS claim.
                    run.Distance=wrap*loopSpan+.25f;view.Sync(run);OutdoorRows(outdoor,run,view.distanceScale);
                    Require(outdoor.Horizon.position==horizon&&Quaternion.Angle(outdoor.Horizon.rotation,horizonRotation)<.001f,
                        "Distant horizon jumped/reseeded during module reuse");
                    for(int i=0;i<outdoor.Rows.Length;i++)
                    {
                        var row=outdoor.Rows[i];absoluteBefore[i]=row.AbsoluteModule;environmentBefore[i]=row.Active;
                    }
                    run.Distance+=.02f;view.Sync(run);
                    for(int i=0;i<outdoor.Rows.Length;i++)if(outdoor.Rows[i].AbsoluteModule==absoluteBefore[i])
                        Require(outdoor.Rows[i].Active==environmentBefore[i],"Environment flickered without world module wrapping");
                }
                Require(outdoor.Rows.Sum(row=>row.Module.GetComponentsInChildren<Transform>(true).Length)==transforms&&OutdoorAssets(outdoor)==assets,
                    "400 module wraps grew geometry or changed shared mesh/material instances");
                checks.Add("Saved distinct street/viaduct/pier meshes stay bound to world modules;400 presentation wraps reuse fixed geometry/assets and stable horizon");

                var seen=new HashSet<MetroOutdoorStation.Environment>();
                foreach(var entry in new[]{(distance:150f,kind:MetroOutdoorStation.Environment.RainStreet,name:"s4-street.png"),
                    (distance:270f,kind:MetroOutdoorStation.Environment.Viaduct,name:"s4-viaduct.png"),
                    (distance:390f,kind:MetroOutdoorStation.Environment.Pier,name:"s4-pier.png")})
                {
                    run.Distance=entry.distance;run.Time=entry.distance/12;view.ReducedCameraMotion=false;view.followCamera.aspect=9f/19.5f;view.Sync(run);game.SyncGhostAfterPresentation();
                    Require(MetroOutdoorStation.EnvironmentAt(run,run.Distance)==entry.kind&&outdoor.Rows.Any(row=>row.Active==entry.kind),"Requested outdoor scene not represented by physical modules");
                    seen.Add(entry.kind);OutdoorRows(outdoor,run,view.distanceScale);
                    foreach(var passenger in living.Passengers)if(outdoor.IsOutdoorModule(passenger.ModuleIndex))Require(!passenger.Root.gameObject.activeSelf,"Station passenger appears in outdoor world module");
                    foreach(var train in living.Trains)if(outdoor.IsOutdoorModule(train.ModuleIndex))Require(!train.Root.gameObject.activeSelf,"Metro train appears in outdoor world module");
                    Require(!living.AnnouncementSource.isPlaying&&!living.TrainSource.isPlaying,"Station announcement/train audio leaked into current outdoor section");
                    foreach(float frameAspect in new[]{9f/16,9f/19.5f,9f/22})
                    {
                        view.followCamera.aspect=frameAspect;view.Sync(run);game.SyncGhostAfterPresentation();StreetVisibleBounds(view);
                        run.Distance+=.1f;run.Time+=.1f/12;view.Sync(run);game.SyncGhostAfterPresentation();StreetVisibleBounds(view);
                    }
                    capture(entry.name);
                }
                Require(seen.Count==3,"Three outdoor captures did not visit three distinct environments");
                checks.Add("Three actual outdoor captures preserve portrait rider/deck framing; corresponding station passengers/trains and station audio are absent");
                run.Distance=150;view.ReducedCameraMotion=false;view.Sync(run);
                var sign=outdoor.Rows.SelectMany(row=>row.OutdoorRoots).SelectMany(root=>root.GetComponentsInChildren<TextMesh>())
                    .FirstOrDefault(text=>text.name=="Physical outdoor sign");
                Require(sign&&outdoor.Rows.Any(row=>sign.transform.IsChildOf(row.Module)),"Outdoor label is not a physical world-module child");
                float z=sign.transform.position.z;run.Distance+=.1f;view.Sync(run);
                Require(Mathf.Abs(sign.transform.position.z-z+.1f*view.distanceScale)<.001f,"Physical outdoor sign did not flow with world travel");
                Require(outdoor.Rows.Any(row=>row.Active==MetroOutdoorStation.Environment.RainStreet&&row.RainLayers.Any(rain=>rain.gameObject.activeInHierarchy)),"Street rain missing in normal motion setting");
                view.ReducedCameraMotion=true;view.Sync(run);
                Require(outdoor.Rows.All(row=>row.RainLayers.All(rain=>!rain.gameObject.activeSelf)),"Reduced motion did not hide rain");
                checks.Add("Physical outdoor signs move with world distance; sparse street rain is present normally and removed by reduced motion");

                game.EndProductRun();game.StartRun();view.Sync(game.Run);OutdoorRows(outdoor,game.Run,view.distanceScale);
                Require(outdoor.ActiveOutdoorModules==0&&!outdoor.Horizon.gameObject.activeSelf&&outdoor.Rows.All(row=>row.OutdoorRoots.All(root=>!root.activeSelf)),
                    "Legacy scene failed to restore original interiors/hide outdoors");
                Require(new MetroProfileStore(directory).Load().Wallet==19,"Presentation-only outdoor seeks changed currency");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Outdoor scene broke batch silence");
                checks.Add("Legacy restores original interior flags; isolated presentation seeks award no currency and preserve silent batch output");
            }
            finally{view.followCamera.aspect=aspect;view.ReducedCameraMotion=reduced;product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
