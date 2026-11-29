using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // U5 acceptance. Real scene assertions, never a device/FPS claim.
    public static class MetroLivingChecks
    {
        static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("U5: "+message);}
        static MetroRunDefinition Definition(int family,float[] powers=null)=>new MetroRunDefinition(
            "u5-scene","QA living station",MetroMode.Career,0,family,600,0,Array.Empty<RouteItem>(),powers??Array.Empty<float>());
        static void Sync(MetroGame game,MetroLivingStation living){game.presentation.Sync(game.Run);living.Sync(game.Run);}
        static bool Close(float a,float b)=>Mathf.Abs(a-b)<.0001f;
        public static IEnumerable<string> U5Scene(MetroGame game,Action<string> capture)
        {
            var results=new List<string>();var living=game.presentation.GetComponent<MetroLivingStation>();
            Check(living&&living.Game==game&&living.Families,"Scene has no correctly bound living controller");
            Check(living.Passengers.Length==6&&living.Trains.Length==2&&living.SourceCount==2,"Fixed actor/audio budgets differ from6/2/2");
            Check(living.GetComponentsInChildren<AudioSource>(true).Length==2,"Living subtree audio pool grew");
            var originalBones=new HashSet<Transform>(game.presentation.body.GetComponentsInChildren<Transform>(true));
            var materials=new HashSet<Material>();var skins=new HashSet<Mesh>();
            foreach(var p in living.Passengers)
            {
                Check(p.Root&&p.Joints.Length>=12,"Passenger is missing cloned articulated bones");
                Check(p.MeasuredHeight>=1.4f&&p.MeasuredHeight<=1.7f&&p.FootprintRadius<=.3001f,"Passenger human scale/footprint budget is wrong");
                Check(p.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length>0,"Passenger has no independently skinned visible body");
                Check(p.Root.GetComponentsInChildren<Collider>(true).Length==0,"Passenger has a collision component");
                Check(!p.Root.IsChildOf(game.presentation.body)&&!game.presentation.body.IsChildOf(p.Root),"Passenger aliases player hierarchy");
                foreach(var j in p.Joints)Check(j.Bone&&!originalBones.Contains(j.Bone)&&j.Bone.IsChildOf(p.Root),"Passenger bone is shared with player or another rig");
                foreach(var skin in p.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Check(skin.sharedMesh&&skin.sharedMesh.subMeshCount==1&&skin.sharedMaterials.Length==1,"Passenger skin is not one submesh/material");
                    Check(skin.sharedMesh.bindposes.Length==skin.bones.Length&&skin.sharedMesh.boneWeights.Length==skin.sharedMesh.vertexCount,"Skin lost bindposes/weights");
                    foreach(var bone in skin.bones)Check(bone&&bone.IsChildOf(p.Root),"Skinned mesh retained a source bone reference");
                    materials.Add(skin.sharedMaterial);skins.Add(skin.sharedMesh);
                }
            }
            Check(materials.Count==1&&skins.Count>0,"Passengers do not share one neutral material/valid skins");
            foreach(var t in living.Trains)Check(t.Root&&t.Root.GetComponentsInChildren<Collider>(true).Length==0,"Train collider found");
            Check(living.Announcements.Length==3,"Announcement budget is not exactly three imported clips");
            foreach(var clip in living.Announcements)
            {
                Check(clip&&clip.samples>22050&&clip.channels==1&&clip.frequency==22050,"Imported announcement format/content missing");
                var pcm=new float[clip.samples];Check(clip.GetData(pcm,0)&&pcm.Any(s=>Mathf.Abs(s)>.00001f),"Imported announcement PCM is silent/unreadable");
            }
            results.Add("Real scene has6 independent skinned passengers,2 separate trains,2 sources; shared neutral single-submesh skins preserve bone binding;3 imported mono announcements have actual nonzero PCM");
            VerifyFamilyZeroDerivatives(living);
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));
            var audio=game.GetComponent<MetroAudioFeedback>();var accessibility=game.GetComponent<MetroAccessibility>();
            var lifecycleFlags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            bool originalFocus=(bool)typeof(MetroLivingStation).GetField("focused",lifecycleFlags).GetValue(living);
            bool originalAppPaused=(bool)typeof(MetroLivingStation).GetField("applicationPaused",lifecycleFlags).GetValue(living);
            float oldMusic=audio.MusicVolume,oldSfx=audio.SfxVolume;bool oldMotion=game.Product.Profile.ReducedMotion;float oldListener=AudioListener.volume;
            try
            {
                game.Product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                // Explicit callback fixtures start in a known foreground state;
                // batch host focus is restored only after the complete scene suite.
                living.SendMessage("OnApplicationFocus",true);living.SendMessage("OnApplicationPause",false);
                game.Product.Profile.ReducedMotion=false;accessibility.Apply(game,game.Product.Profile);
                VerifyElapsedPoses(game,living);VerifyLifecycle(game,living);
                results.Add("30/60/120 actual elapsed-time simulation produces equivalent living poses; focus and app-background callback fixtures freeze gameplay/actors/audio and resume without duplicate speech (Editor callbacks, not OS/device)");
                int actorObjects=living.Passengers.Sum(p=>p.Root.GetComponentsInChildren<Transform>(true).Length)+living.Trains.Sum(t=>t.Root.GetComponentsInChildren<Transform>(true).Length);
                for(int family=0;family<3;family++)
                {
                    game.StartProductRun(Definition(family));Sync(game,living);
                    Check(living.VisiblePassengers==6&&living.VisibleTrains==(family==0?2:0),"Wrong family actor visibility");
                    foreach(float time in new[]{0f,.7f,1.3f,6f})
                    {
                        // Geometry fixtures explicitly seek presentation time; clock semantics are tested separately below.
                        game.Run.Time=time;Sync(game,living);
                        if(family==0&&time==0&&capture!=null)CapturePassengerCloseup(game,living,capture);
                        foreach(var p in living.Passengers)
                        {
                            Check(family==0?p.Root.localPosition.x< -4.15f:p.Root.localPosition.x>4.15f,"Passenger used the wrong family's authored side bay");
                            CheckActorGeometry(p.Root,p.Root.parent.parent,true);
                        }
                        foreach(var t in living.Trains)if(t.Root.gameObject.activeInHierarchy)CheckActorGeometry(t.Root,t.Root.parent.parent,false);
                        CheckAdjacentActors(living);
                    }
                    capture?.Invoke("u5-family-"+family+".png");
                }
                game.StartProductRun(Definition(0,new[]{22f}));Sync(game,living);
                var joint=living.Passengers[0].Joints.First(j=>j.Role=="ThighL");var first=joint.Bone.localRotation;
                while(game.Run.Distance<8&&game.Run.Phase==RunPhase.Running){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Time>0&&Quaternion.Angle(first,joint.Bone.localRotation)>.1f,"Real active simulation never animated passenger bones");
                game.Pause();float frozen=game.Run.Time;var poses=Snapshot(living);var frozenPositions=ActorRoots(living);
                for(int i=0;i<120;i++){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Time==frozen&&poses.SequenceEqual(Snapshot(living))&&frozenPositions.SequenceEqual(ActorRoots(living))&&living.AudioPaused,"Pause advanced living scene or failed to pause sources");
                game.Action();for(int i=0;i<365;i++)game.Advance(1f/120);
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<22.1f){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Phase==RunPhase.PowerChoice,"Real card checkpoint was missed");frozen=game.Run.Time;Sync(game,living);poses=Snapshot(living);
                for(int i=0;i<120;i++){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Time==frozen&&poses.SequenceEqual(Snapshot(living))&&living.AudioPaused,"Cards advanced living scene");
                game.Run.SelectPower(PowerKind.Magnet);Sync(game,living);
                audio.SetVolumes(.3f,.6f,false);Sync(game,living);
                Check(Close(living.AnnouncementSource.volume,.6f*.45f)&&Close(living.TrainSource.volume,.3f*.12f),"Anons/SFX and train/Music gains are misrouted");
                audio.SetVolumes(0,0,false);Sync(game,living);Check(living.AnnouncementSource.volume==0&&living.TrainSource.volume==0,"User mute did not reach living sources");
                audio.SetVolumes(oldMusic,oldSfx,false);Sync(game,living);
                Check(Close(audio.MusicVolume,oldMusic)&&Close(audio.SfxVolume,oldSfx),"Living observer changed player gain preferences");
                if(Application.isBatchMode)Check(AudioListener.volume==0,"Living sources escaped batch silence");
                else Check(AudioListener.volume==oldListener,"Living observer changed interactive listener volume");
                game.Product.Profile.ReducedMotion=true;accessibility.Apply(game,game.Product.Profile);
                game.Run.Time=4;Sync(game,living);var reducedPositions=ActorRoots(living);game.Run.Time=8;Sync(game,living);
                Check(reducedPositions.SequenceEqual(ActorRoots(living)),"Reduced motion still translates decorative passengers/trains");
                game.Product.Profile.ReducedMotion=false;accessibility.Apply(game,game.Product.Profile);
                int request=living.AnnouncementRequests;game.StartProductRun(Definition(0));Sync(game,living);
                Check(living.AnnouncementRequests==request+1&&living.LastAnnouncementFamily==0,"First station entry did not request exactly one correct announcement");
                for(int i=0;i<200;i++)Sync(game,living);
                Check(living.AnnouncementRequests==request+1,"Same-family observation spammed announcements");
                // An Endless family transition fixture tests routing without pretending to traverse600m of gameplay.
                game.StartProductRun(MetroProductCatalog.Endless(game.route,42));game.Run.Distance=590;game.Run.Time=11;Sync(game,living);request=living.AnnouncementRequests;
                game.Run.Distance=601;game.Run.Time=22;Sync(game,living);
                Check(living.AnnouncementRequests==request,"Outdoor street incorrectly requested a station announcement");
                game.Run.Distance=961;game.Run.Time=33;Sync(game,living);
                Check(living.AnnouncementRequests==request+1&&living.LastAnnouncementFamily==1,"Family transition did not route Ayrilik exactly once");
                for(int i=0;i<200;i++)Sync(game,living);Check(living.AnnouncementRequests==request+1,"Transition observation replayed speech");
                Check(living.SourceCount==2&&actorObjects==living.Passengers.Sum(p=>p.Root.GetComponentsInChildren<Transform>(true).Length)+living.Trains.Sum(t=>t.Root.GetComponentsInChildren<Transform>(true).Length),"Living sync grew scene/source pool");
                results.Add("Actual family/time mesh bounds clear corridor/nearby architecture; real Step pause/cards freeze poses; reduced motion stops travel; gain/batch rules and once-per-entry announcement routing pass (Editor, not device)");
            }
            finally
            {
                audio.SetVolumes(oldMusic,oldSfx,false);game.Product.RestoreDefaultStore();game.Product.Profile.ReducedMotion=oldMotion;accessibility.Apply(game,game.Product.Profile);game.StartRun();
                living.SendMessage("OnApplicationFocus",originalFocus);living.SendMessage("OnApplicationPause",originalAppPaused);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            return results;
        }
        static Quaternion[] Snapshot(MetroLivingStation living)=>living.Passengers.SelectMany(p=>p.Joints).Select(j=>j.Bone.localRotation).Concat(living.Passengers.Select(p=>p.Root.localRotation)).ToArray();
        static Vector3[] ActorRoots(MetroLivingStation living)=>living.Passengers.Select(p=>p.Root.localPosition).Concat(living.Trains.Select(t=>t.Root.localPosition)).ToArray();
        static void CapturePassengerCloseup(MetroGame game,MetroLivingStation living,Action<string> capture)
        {
            // Root's capture callback frames this closeup after its final Sync.
            capture("u5-passenger-closeup.png");
        }
        static void CheckAdjacentActors(MetroLivingStation living)
        {
            var baked=new Mesh();
            try
            {
                foreach(var passenger in living.Passengers)
                {
                    bool first=true;var person=new Bounds();
                    foreach(var skin in passenger.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        foreach(var point in MetroChecks.SkinnedWorldVertices(skin))
                        {if(first){person=new Bounds(point,Vector3.zero);first=false;}else person.Encapsulate(point);}
                    }
                    foreach(var train in living.Trains.Where(train=>train.Root.gameObject.activeInHierarchy))
                    {
                        bool firstTrain=true;var trainBounds=new Bounds();
                        foreach(var filter in train.Root.GetComponentsInChildren<MeshFilter>(true))foreach(var vertex in filter.sharedMesh.vertices)
                        {var point=filter.transform.TransformPoint(vertex);if(firstTrain){trainBounds=new Bounds(point,Vector3.zero);firstTrain=false;}else trainBounds.Encapsulate(point);}
                        Check(first||firstTrain||!person.Intersects(trainBounds),"Actual passenger geometry overlaps a decorative train in its own or adjacent station module");
                    }
                }
            }
            finally{Object.DestroyImmediate(baked);}
        }
        static void VerifyElapsedPoses(MetroGame game,MetroLivingStation living)
        {
            Quaternion[] reference=null;Vector3[] positions=null;
            foreach(int hz in new[]{30,60,120})
            {
                game.StartProductRun(Definition(0));Sync(game,living);
                for(int i=0;i<hz;i++){game.Advance(1f/hz);Sync(game,living);}
                Check(Mathf.Abs(game.Run.Time-1)<.0001f,"Pose comparison did not simulate one actual second");
                var current=Snapshot(living);var roots=ActorRoots(living);
                if(reference==null){reference=current;positions=roots;}
                else
                {
                    Check(reference.Length==current.Length&&positions.Length==roots.Length,"Elapsed-time observer changed actor budget");
                    for(int i=0;i<current.Length;i++)Check(Quaternion.Angle(reference[i],current[i])<.06f,"Living bone pose depends on render/test tick rate: "+hz);
                    for(int i=0;i<roots.Length;i++)Check(Vector3.Distance(positions[i],roots[i])<.0001f,"Living actor translation depends on tick rate: "+hz);
                }
            }
        }
        static void VerifyLifecycle(MetroGame game,MetroLivingStation living)
        {
            foreach(bool focus in new[]{true,false})
            {
                living.SendMessage("OnApplicationFocus",true);living.SendMessage("OnApplicationPause",false);
                int beforeEntry=living.AnnouncementRequests;
                game.StartProductRun(Definition(0));for(int i=0;i<30;i++){game.Advance(1f/120);Sync(game,living);}
                Check(living.AnnouncementRequests==beforeEntry+1,"Known foreground station entry did not request exactly one initial announcement");
                string callback=focus?"OnApplicationFocus":"OnApplicationPause";
                game.SendMessage(callback,!focus);living.SendMessage(callback,!focus);Sync(game,living);
                float time=game.Run.Time,distance=game.Run.Distance;var poses=Snapshot(living);var positions=ActorRoots(living);int requests=living.AnnouncementRequests;
                for(int i=0;i<120;i++){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Phase==RunPhase.Paused&&game.Run.Time==time&&game.Run.Distance==distance&&living.AudioPaused&&
                    poses.SequenceEqual(Snapshot(living))&&positions.SequenceEqual(ActorRoots(living)),"Application interruption advanced scene/audio: "+callback);
                game.SendMessage(callback,focus);living.SendMessage(callback,focus);Sync(game,living);
                Check(game.Run.Phase==RunPhase.Paused&&living.AudioPaused,"Focus restoration bypassed deliberate resume");
                game.Action();for(int i=0;i<365;i++){game.Advance(1f/120);Sync(game,living);}
                Check(game.Run.Phase==RunPhase.Running&&game.Run.Time>time&&!living.AudioPaused&&living.AnnouncementRequests==requests,
                    "Interruption resume lost audio or replayed station entry: "+callback+" phase="+game.Run.Phase+" timeBefore="+time+" timeAfter="+game.Run.Time+
                    " audioPaused="+living.AudioPaused+" requestsExpected="+requests+" requestsActual="+living.AnnouncementRequests+
                    " focused="+typeof(MetroLivingStation).GetField("focused",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)?.GetValue(living)+
                    " applicationPaused="+typeof(MetroLivingStation).GetField("applicationPaused",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)?.GetValue(living));
                if(Application.isBatchMode)Check(AudioListener.volume==0,"Interruption escaped batch silence");
            }
        }
        static void CheckActorGeometry(Transform actor,Transform module,bool passenger)
        {
            var points=new List<Vector3>();var baked=new Mesh();
            try
            {
                foreach(var renderer in actor.GetComponentsInChildren<Renderer>(true))
                {
                    IEnumerable<Vector3> worldVertices;
                    if(renderer is SkinnedMeshRenderer skin)worldVertices=MetroChecks.SkinnedWorldVertices(skin);
                    else {var filter=renderer.GetComponent<MeshFilter>();if(!filter)continue;worldVertices=filter.sharedMesh.vertices.Select(vertex=>filter.transform.TransformPoint(vertex));}
                    foreach(var world in worldVertices)
                    {
                        if(renderer is SkinnedMeshRenderer boundedSkin)Check(!boundedSkin.updateWhenOffscreen&&boundedSkin.localBounds.Contains(boundedSkin.transform.InverseTransformPoint(world)),"Animated passenger vertex escaped cached localBounds");
                        var p=module.InverseTransformPoint(world);Check(Mathf.Abs(p.x)>=4.15f-.001f,"Actual posed vertex entered corridor: "+actor.name);points.Add(p);
                    }
                }
                Check(points.Count>0,"Actor has no rendered mesh vertices");var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
                if(passenger&&(bounds.size.y<1.4f||bounds.size.y>1.7f))
                {
                    var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
                    if(skin)
                    {
                        var scaled=new Mesh();
                        try
                        {
                            skin.BakeMesh(baked,false);skin.BakeMesh(scaled,true);
                            var vertices=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;var bindposes=skin.sharedMesh.bindposes;var world=new Bounds();var canonical=new Bounds();
                            for(int i=0;i<vertices.Length;i++)
                            {
                                var weight=weights[i];var vertex=vertices[i];
                                Vector3 point=(skin.bones[weight.boneIndex0].localToWorldMatrix*bindposes[weight.boneIndex0]).MultiplyPoint3x4(vertex)*weight.weight0+
                                    (skin.bones[weight.boneIndex1].localToWorldMatrix*bindposes[weight.boneIndex1]).MultiplyPoint3x4(vertex)*weight.weight1+
                                    (skin.bones[weight.boneIndex2].localToWorldMatrix*bindposes[weight.boneIndex2]).MultiplyPoint3x4(vertex)*weight.weight2+
                                    (skin.bones[weight.boneIndex3].localToWorldMatrix*bindposes[weight.boneIndex3]).MultiplyPoint3x4(vertex)*weight.weight3;
                                var local=module.InverseTransformPoint(point);if(i==0){world=new Bounds(point,Vector3.zero);canonical=new Bounds(local,Vector3.zero);}else{world.Encapsulate(point);canonical.Encapsulate(local);}
                            }
                            Debug.Log("U5_SCALE_DIAGNOSTIC actor="+actor.name+" worldPos="+actor.position+" actorLossy="+actor.lossyScale+
                                " renderer="+skin.name+" rendererBoundsHeight="+skin.bounds.size.y+" rendererLossy="+skin.transform.lossyScale+
                                " bakeFalseHeight="+baked.bounds.size.y+" bakeTrueHeight="+scaled.bounds.size.y+" cachedLocalBounds="+skin.localBounds.size+
                                " rootBone="+(skin.rootBone?skin.rootBone.name:"null")+" rootBoneParent="+(skin.rootBone&&skin.rootBone.parent?skin.rootBone.parent.name:"null")+
                                " rootBoneLossy="+(skin.rootBone?skin.rootBone.lossyScale:Vector3.zero)+" manualWeightedWorldHeight="+world.size.y+" manualWeightedModuleHeight="+canonical.size.y);
                        }
                        finally{Object.DestroyImmediate(scaled);}
                    }
                    Check(false,"Actual posed passenger geometry is not human scale: "+bounds.size.y);
                }
                foreach(var filter in module.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(!filter.gameObject.activeInHierarchy||filter.transform.IsChildOf(actor)||filter.transform.parent.name=="U5 — living station")continue;
                    var vertices=filter.sharedMesh.vertices;var tris=filter.sharedMesh.triangles;
                    for(int i=0;i<tris.Length;i+=3)
                    {
                        var a=module.InverseTransformPoint(filter.transform.TransformPoint(vertices[tris[i]]));
                        var b=module.InverseTransformPoint(filter.transform.TransformPoint(vertices[tris[i+1]]));
                        var c=module.InverseTransformPoint(filter.transform.TransformPoint(vertices[tris[i+2]]));
                        var triangle=new Bounds(a,Vector3.zero);triangle.Encapsulate(b);triangle.Encapsulate(c);
                        if(triangle.max.y<=.1f)continue; // Authored platform/portal floors intentionally support feet.
                        Check(!bounds.Intersects(triangle),"Actor bounds overlap architecture triangle: "+actor.name+" / "+filter.name);
                    }
                }
            }
            finally{Object.DestroyImmediate(baked);}
        }
        static void VerifyFamilyZeroDerivatives(MetroLivingStation living)
        {
            for(int group=0;group<4;group++)
            {
                var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/MetroDrift/Art/Production/Stations/Family-0-"+group+".asset");
                var derived=living.Families.Rows[0].Roots[0].transform.Find("Shared side architecture "+group).GetComponent<MeshFilter>().sharedMesh;
                Check(source&&derived&&source!=derived,"Original family0 asset was replaced instead of deriving it");
                var v=source.vertices;var tris=source.triangles;var expected=new List<int>();int removed=0;
                for(int i=0;i<tris.Length;i+=3)
                {if(v[tris[i]].x< -4.15f&&v[tris[i+1]].x< -4.15f&&v[tris[i+2]].x< -4.15f){removed++;continue;}expected.Add(tris[i]);expected.Add(tris[i+1]);expected.Add(tris[i+2]);}
                Check(removed>0&&derived.triangles.SequenceEqual(expected)&&derived.vertices.SequenceEqual(v),"Family0 derivative altered right furnishings or lost source static-train evidence");
            }
        }
    }
}
