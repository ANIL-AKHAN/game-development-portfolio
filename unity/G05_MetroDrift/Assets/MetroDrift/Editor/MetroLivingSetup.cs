using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Shared prebuilt presentation assets; leaves the original player and station meshes intact.
    public static class MetroLivingSetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/Living/";
        const string RootName="U5 — living station";
        static Transform Child(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        [MenuItem("Metro Drift/Expansion/Build living station")]
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();if(!game||!game.presentation)throw new InvalidOperationException("Metro Drift scene is required");
            var view=game.presentation;var families=view.stationFlow.GetComponent<MetroStationFamilies>();
            if(!families||families.Rows.Length<11)throw new InvalidOperationException("Station families must be authored first");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            // Idempotent scene objects; original character and M4 asset files are untouched.
            foreach(var module in view.stationModules){var old=module.Find(RootName);if(old)Object.DestroyImmediate(old.gameObject);}
            foreach(string name in new[]{"Station announcement","Side train electric bed"}){var old=view.transform.Find(name);if(old)Object.DestroyImmediate(old.gameObject);}
            var living=view.GetComponent<MetroLivingStation>();if(living)Object.DestroyImmediate(living);
            living=view.gameObject.AddComponent<MetroLivingStation>();living.Game=game;living.Families=families;
            var material=Neutral();var derived=new Dictionary<Mesh,Mesh>();var people=new List<MetroLivingStation.Passenger>();
            for(int i=0;i<6;i++)
            {
                int index=i*2;var group=Child(RootName,view.stationModules[index]);
                var pivot=Child("Passenger "+i,group);
                var body=Object.Instantiate(view.body,pivot,false);body.name="Approved character derivative — no board";
                body.localPosition=Vector3.zero;body.localRotation=Quaternion.identity;
                foreach(var collider in body.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
                foreach(var behaviour in body.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(behaviour);
                foreach(var renderer in body.GetComponentsInChildren<Renderer>(true))
                {
                    if(renderer is SkinnedMeshRenderer skin)
                    {
                        if(!derived.TryGetValue(skin.sharedMesh,out var mesh))
                        {
                            mesh=Object.Instantiate(skin.sharedMesh);mesh.name="Passenger shared skin "+derived.Count;
                            var indices=new List<int>();for(int sub=0;sub<mesh.subMeshCount;sub++)indices.AddRange(mesh.GetTriangles(sub));
                            mesh.subMeshCount=1;mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
                            mesh=Save(mesh,"PassengerSkin-"+derived.Count+".asset");derived.Add(skin.sharedMesh,mesh);
                        }
                        skin.sharedMesh=mesh;skin.sharedMaterials=new[]{material};skin.updateWhenOffscreen=true;skin.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    else {var filter=renderer.GetComponent<MeshFilter>();if(filter)Object.DestroyImmediate(filter);Object.DestroyImmediate(renderer);}
                }
                Straighten(body);
                var joints=new List<MetroLivingStation.Joint>();
                foreach(var t in body.GetComponentsInChildren<Transform>(true))if(IsBone(t.name))joints.Add(new MetroLivingStation.Joint{Bone=t,Rest=t.localRotation,Role=t.name});
                var passenger=new MetroLivingStation.Passenger{Root=pivot,ModuleIndex=index,Joints=joints.ToArray(),RestRotation=Quaternion.identity,Phase=i*.37f};
                if(people.Count==0)Fit(passenger);else ReuseFit(people[0],passenger);
                people.Add(passenger);
                // A solid, shared side walkway underneath the passengers, no collider.
                var path=Child("Side walkway",group);path.localPosition=new Vector3(4.5f,-.05f,0);
                Surface(path,BoxMesh(new Vector3(.7f,.08f,12)),material,"SideWalkway.asset");
                passenger.Walkway=path;MetroLivingStation.PlacePassenger(passenger,0,0,false);
            }
            living.Passengers=people.ToArray();
            ClearOnlyFamilyZeroStaticTrains(families);
            var trainMeshes=TrainMeshes();var trains=new List<MetroLivingStation.Train>();
            foreach(int index in new[]{1,7})
            {
                var parent=Child(RootName,view.stationModules[index]);var car=Child("Separate three dimensional train carriage",parent);
                car.localPosition=new Vector3(-5.2f,0,0);
                for(int g=0;g<trainMeshes.Length;g++)
                {
                    var part=Child("Car group "+g,car);part.gameObject.AddComponent<MeshFilter>().sharedMesh=trainMeshes[g];
                    var r=part.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/Stations/"+new[]{"Station brushed alloy","Station inset panels","Station window glass"}[g]+".mat");r.shadowCastingMode=ShadowCastingMode.Off;
                }
                trains.Add(new MetroLivingStation.Train{Root=car,ModuleIndex=index});
            }
            living.Trains=trains.ToArray();
            living.AnnouncementSource=Audio(living.transform,"Station announcement",false);
            living.TrainSource=Audio(living.transform,"Side train electric bed",true);
            living.TrainSource.clip=Resources.Load<AudioClip>("MetroAudio/Hover");
            for(int i=0;i<3;i++)living.Announcements[i]=ImportAnnouncement(new[]{"Kadikoy","Ayrilik","Unalan"}[i]);
            foreach(var clip in living.Announcements)if(!clip)throw new InvalidOperationException("Import the three OFF-ASSETS WAV files into Resources/MetroLiving before applying");
            EditorUtility.SetDirty(living);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("METRO_U5_LIVING_AUTHORED — 6 shared-skin passengers / 2 separate full-volume trains / 2 audio sources; device performance unmeasured");
        }
        static AudioSource Audio(Transform parent,string name,bool loop)
        {
            var source=Child(name,parent).gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;source.dopplerLevel=0;source.volume=0;return source;
        }
        static AudioClip ImportAnnouncement(string name)
        {
            string path="Assets/MetroDrift/Resources/MetroLiving/"+name+".wav";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer=AssetImporter.GetAtPath(path) as AudioImporter;
            if(!importer)throw new InvalidOperationException("Missing announcement importer: "+path);
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;settings.sampleRateOverride=22050;settings.preloadAudioData=true;
            importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Material Neutral()
        {
            string path=Folder+"Passenger neutral.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat"));AssetDatabase.CreateAsset(m,path);}
            m.SetFloat("_Metallic",0);m.SetFloat("_Glossiness",.18f);m.DisableKeyword("_EMISSION");EditorUtility.SetDirty(m);return m;
        }
        static bool IsBone(string name)=>name=="Spine"||name=="Head"||name.StartsWith("Thigh",StringComparison.Ordinal)||name.StartsWith("Shin",StringComparison.Ordinal)||name.StartsWith("Foot",StringComparison.Ordinal)||name.StartsWith("UpperArm",StringComparison.Ordinal)||name.StartsWith("Forearm",StringComparison.Ordinal);
        sealed class SkinGeometry
        {
            public readonly SkinnedMeshRenderer Skin;
            public readonly Vector3[] Vertices;
            public readonly BoneWeight[] Weights;
            readonly Matrix4x4[] bindposes,world;
            public SkinGeometry(SkinnedMeshRenderer skin)
            {
                Skin=skin;Vertices=skin.sharedMesh.vertices;Weights=skin.sharedMesh.boneWeights;bindposes=skin.sharedMesh.bindposes;world=new Matrix4x4[bindposes.Length];
                if(Weights.Length!=Vertices.Length||skin.bones.Length!=bindposes.Length)throw new InvalidOperationException("Invalid approved skin binding");
                Refresh();
            }
            public void Refresh()
            {for(int i=0;i<world.Length;i++){if(!Skin.bones[i])throw new InvalidOperationException("Missing approved bone");world[i]=Skin.bones[i].localToWorldMatrix*bindposes[i];}}
            public Vector3 World(int index)
            {
                var v=Vertices[index];var w=Weights[index];Vector3 point=Vector3.zero;
                if(w.weight0>0)point+=world[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0;
                if(w.weight1>0)point+=world[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1;
                if(w.weight2>0)point+=world[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2;
                if(w.weight3>0)point+=world[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;
                return point;
            }
        }
        static Transform Named(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;throw new InvalidOperationException("Approved rig bone missing: "+name);}
        static void Aim(Transform from,Transform to,Vector3 direction){from.rotation=Quaternion.FromToRotation(to.position-from.position,direction)*from.rotation;}
        static void Straighten(Transform body)
        {
            foreach(string side in new[]{"L","R"})
            {
                Aim(Named(body,"Thigh"+side),Named(body,"Shin"+side),Vector3.down);
                Aim(Named(body,"Shin"+side),Named(body,"Foot"+side),Vector3.down);
                Aim(Named(body,"UpperArm"+side),Named(body,"Forearm"+side),Vector3.down+Vector3.forward*.03f);
            }
            foreach(string side in new[]{"L","R"})AimWeightedForearm(body,Named(body,"Forearm"+side));
        }
        static void AimWeightedForearm(Transform body,Transform forearm)
        {
            Vector3 centroid=Vector3.zero;float mass=0;
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int bone=Array.IndexOf(skin.bones,forearm);if(bone<0)continue;
                var geometry=new SkinGeometry(skin);
                for(int i=0;i<geometry.Vertices.Length;i++)
                {
                    var w=geometry.Weights[i];float weight=(w.boneIndex0==bone?w.weight0:0)+(w.boneIndex1==bone?w.weight1:0)+(w.boneIndex2==bone?w.weight2:0)+(w.boneIndex3==bone?w.weight3:0);
                    if(weight<.25f)continue;centroid+=geometry.World(i)*weight;mass+=weight;
                }
            }
            if(mass<=0)throw new InvalidOperationException("Forearm has no weighted geometry: "+forearm.name);
            Vector3 direction=centroid/mass-forearm.position;
            if(direction.sqrMagnitude<.00001f)throw new InvalidOperationException("Forearm geometry has no usable hand direction: "+forearm.name);
            forearm.rotation=Quaternion.FromToRotation(direction,Vector3.down+Vector3.forward*.03f)*forearm.rotation;
        }
        static void ReuseFit(MetroLivingStation.Passenger prototype,MetroLivingStation.Passenger target)
        {
            var from=prototype.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);var to=target.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(from.Length!=to.Length)throw new InvalidOperationException("Passenger prototype geometry differs");
            for(int i=0;i<from.Length;i++)
            {
                if(from[i].sharedMesh!=to[i].sharedMesh)throw new InvalidOperationException("Passenger prototype mesh differs");
                to[i].localBounds=from[i].localBounds;to[i].updateWhenOffscreen=false;
            }
            target.Root.localScale=prototype.Root.localScale;target.FootOffset=prototype.FootOffset;
            target.FootprintRadius=prototype.FootprintRadius;target.MeasuredHeight=prototype.MeasuredHeight;
            MetroLivingStation.PlacePassenger(target,0,0,false);
        }
        static void Fit(MetroLivingStation.Passenger p)
        {
            var renderers=p.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var geometries=new List<SkinGeometry>();foreach(var renderer in renderers)geometries.Add(new SkinGeometry(renderer));
            var animatedLocalBounds=new Dictionary<SkinnedMeshRenderer,Bounds>();
            var bounds=new Bounds();bool first=true;float radiusSquared=0;
            {
                // Full common cycle, one prototype only. Horizontal radius is yaw-invariant.
                p.Root.localRotation=Quaternion.identity;
                for(int frame=0;frame<182;frame++)
                {
                    MetroLivingStation.Pose(p,frame*.05f,false);
                    foreach(var geometry in geometries)
                    {
                        var r=geometry.Skin;geometry.Refresh();
                        bool localFirst=!animatedLocalBounds.TryGetValue(r,out var local);
                        var toRoot=p.Root.parent.worldToLocalMatrix;var toLocal=r.transform.worldToLocalMatrix;
                        for(int i=0;i<geometry.Vertices.Length;i++)
                        {
                            // GPU skinning reference: bone.localToWorld * bindpose * vertex.
                            // FBX renderer ancestry has centimetre conversion; BakeMesh(false)
                            // followed by TransformPoint would apply that conversion twice.
                            var world=geometry.World(i);var v=toLocal.MultiplyPoint3x4(world);
                            if(localFirst){local=new Bounds(v,Vector3.zero);localFirst=false;}else local.Encapsulate(v);
                            Vector3 q=toRoot.MultiplyPoint3x4(world);radiusSquared=Mathf.Max(radiusSquared,q.x*q.x+q.z*q.z);
                            if(first){bounds=new Bounds(q,Vector3.zero);first=false;}else bounds.Encapsulate(q);
                        }
                        animatedLocalBounds[r]=local;
                    }
                }
                if(first||bounds.size.y<=0)throw new InvalidOperationException("Passenger has no skin geometry");
                float radius=Mathf.Sqrt(radiusSquared)+.01f;
                float scaleXZ=.30f/Mathf.Max(.001f,radius),scaleY=1.6f/bounds.size.y;
                Debug.Log("U5_NPC_RAW bounds="+bounds+" radius="+radius+" scaleXZ="+scaleXZ+" scaleY="+scaleY+" ratio="+(scaleXZ/scaleY));
                if(scaleXZ/scaleY<.65f)throw new InvalidOperationException("Standing passenger still needs excessive horizontal compression; rawBounds="+bounds+" radius="+radius);
                p.Root.localScale=new Vector3(scaleXZ,scaleY,scaleXZ);p.FootOffset=-bounds.min.y*scaleY;
                p.FootprintRadius=radius*scaleXZ;p.MeasuredHeight=bounds.size.y*scaleY;
                p.Root.localRotation=Quaternion.identity;MetroLivingStation.PlacePassenger(p,0,0,false);
                foreach(var renderer in renderers)
                {
                    var local=animatedLocalBounds[renderer];local.Expand(.10f);renderer.localBounds=local;renderer.updateWhenOffscreen=false;
                }
                if(4.5f-radius*scaleXZ<4.15f||4.5f+radius*scaleXZ>4.85f)throw new InvalidOperationException("Passenger exceeds safe side bay");
                Debug.Log("U5_NPC_FOOTPRINT radius="+p.FootprintRadius+" height="+p.MeasuredHeight+" joints="+p.Joints.Length);
                var actual=new Bounds();bool actualFirst=true;
                foreach(var geometry in geometries)
                {
                    geometry.Refresh();for(int i=0;i<geometry.Vertices.Length;i++)
                    {var world=geometry.World(i);if(actualFirst){actual=new Bounds(world,Vector3.zero);actualFirst=false;}else actual.Encapsulate(world);}
                }
                Debug.Log("U5_NPC_ACTUAL_GPU_WORLD bounds="+actual+" height="+actual.size.y+" actorScale="+p.Root.lossyScale);
            }
        }
        public static void ClearOnlyFamilyZeroStaticTrains(MetroStationFamilies families)
        {
            for(int group=0;group<4;group++)
            {
                string sourcePath="Assets/MetroDrift/Art/Production/Stations/Family-0-"+group+".asset";
                var source=AssetDatabase.LoadAssetAtPath<Mesh>(sourcePath);if(!source)throw new InvalidOperationException(sourcePath);
                var mesh=Object.Instantiate(source);var vertices=mesh.vertices;
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    var input=source.GetTriangles(sub);var kept=new List<int>();
                    for(int t=0;t<input.Length;t+=3)
                        if(!(vertices[input[t]].x< -4.15f&&vertices[input[t+1]].x< -4.15f&&vertices[input[t+2]].x< -4.15f))
                        {kept.Add(input[t]);kept.Add(input[t+1]);kept.Add(input[t+2]);}
                    mesh.SetTriangles(kept,sub);
                }
                mesh.RecalculateBounds();mesh=Save(mesh,"Family0-without-static-train-"+group+".asset");
                foreach(var row in families.Rows)
                {
                    var part=row.Roots[0].transform.Find("Shared side architecture "+group);
                    if(!part)throw new InvalidOperationException("Unexpected family0 geometry hierarchy");
                    part.GetComponent<MeshFilter>().sharedMesh=mesh;
                }
            }
        }
        static Mesh BoxMesh(Vector3 size)
        {
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{var mesh=Object.Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=Vector3.Scale(vertices[i],size);mesh.vertices=vertices;mesh.RecalculateBounds();return mesh;}
            finally{Object.DestroyImmediate(primitive);}
        }
        static void Surface(Transform t,Mesh mesh,Material material,string path){mesh=Save(mesh,path);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;}
        static T Save<T>(T asset,string name) where T:Object
        {
            string path=Folder+name;var existing=AssetDatabase.LoadAssetAtPath<Object>(path);
            if(existing){EditorUtility.CopySerialized(asset,existing);Object.DestroyImmediate(asset);EditorUtility.SetDirty(existing);return (T)existing;}
            AssetDatabase.CreateAsset(asset,path);return asset;
        }
        static Mesh[] TrainMeshes()
        {
            var groups=new[]{new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>()};
            var cube=BoxMesh(Vector3.one);
            void Box(int g,Vector3 p,Vector3 s)=>groups[g].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.identity,s)});
            Box(0,new Vector3(0,1.38f,0),new Vector3(1.1f,2.6f,8));
            Box(1,new Vector3(.556f,.45f,0),new Vector3(.012f,.35f,7.9f));
            for(int i=0;i<5;i++)Box(2,new Vector3(.558f,1.85f,-3+i*1.5f),new Vector3(.016f,.85f,1.03f));
            foreach(float z in new[]{-2.25f,2.25f})
            {
                Box(1,new Vector3(.56f,1.30f,z),new Vector3(.02f,2.14f,.94f));
                Box(2,new Vector3(.574f,1.8f,z),new Vector3(.012f,.78f,.70f));
                Box(1,new Vector3(0,.12f,z),new Vector3(.72f,.24f,.8f));
            }
            var result=new Mesh[3];
            for(int g=0;g<3;g++){var mesh=new Mesh{name="Independent train "+g};mesh.CombineMeshes(groups[g].ToArray(),true,true);mesh.RecalculateBounds();Save(mesh,"SeparateTrain-"+g+".asset");result[g]=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"SeparateTrain-"+g+".asset");}
            Object.DestroyImmediate(cube);return result;
        }
    }
}
