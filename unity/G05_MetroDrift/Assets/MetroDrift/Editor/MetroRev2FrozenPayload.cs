using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
namespace MetroDrift.Editor
{
    internal static class MetroRev2FrozenPayload
    {
        public const string ContentRevision="metro-city-1.4.0-r1";
        public static byte[] Build(MetroRun run,MetroPresentation view,SkinnedMeshRenderer skin)=>Payload(run,view,skin,true);
        public static byte[] BuildCompatibility(MetroRun run,MetroPresentation view,SkinnedMeshRenderer skin)=>Payload(run,view,skin,false);
        static byte[] Payload(MetroRun run,MetroPresentation view,SkinnedMeshRenderer skin,bool includeSeed)
        {
            using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
            {
                var d=run.Definition;var route=run.Route;
                writer.Write(ContentRevision);writer.Write(d.Id);writer.Write((int)d.Mode);writer.Write(includeSeed);if(includeSeed)writer.Write(d.Seed);
                writer.Write(d.RouteRevision);writer.Write(d.CareerIndex);writer.Write(d.Length);writer.Write(d.SpeedCap);writer.Write(d.FirstPowerDistance);writer.Write(d.PowerInterval);
                writer.Write(d.PowerDistances.Length);foreach(float value in d.PowerDistances)writer.Write(value);
                foreach(float value in new[]{route.firstSpeed,route.secondSpeed,route.accelerationAt,route.jumpSpeed,route.gravity,route.laneSeconds,route.magnetSeconds,route.doubleSeconds,route.shieldSeconds,view.laneWidth,view.heightScale,view.distanceScale,MetroRun.DuckDuration,MetroRun.GrindCatchTolerance,MetroRun.MinimumCleanGrindDistance,MetroRun.PulseWindowSeconds})writer.Write(value);
                writer.Write(route.items.Count);foreach(var item in route.items)WriteItem(writer,item);
                writer.Write(d.Items.Length);foreach(var item in d.Items)WriteItem(writer,item);
                writer.Write(skin.bones.Length);foreach(var bone in skin.bones){writer.Write(bone.name);writer.Write(bone.parent?bone.parent.name:"");}
                foreach(var transform in new[]{view.rider,view.body,view.board})WriteVector(writer,transform.localScale);
                // Geometry is stable across animation; no live bone pose, lighting,
                // cosmetic material property block or Unity instance ID is hashed.
                foreach(var root in new[]{view.body,view.board})
                {
                    var skins=new List<SkinnedMeshRenderer>();foreach(var candidate in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(MetroGhostController.VisibleSourceRenderer(candidate,root))skins.Add(candidate);writer.Write(skins.Count);
                    foreach(var renderer in skins){writer.Write(RelativePath(renderer.transform,root));WriteMesh(writer,renderer.sharedMesh);writer.Write(renderer.bones.Length);foreach(var bone in renderer.bones)writer.Write(bone.name);}
                    var filters=new List<MeshFilter>();foreach(var candidate in root.GetComponentsInChildren<MeshFilter>(true))if(MetroGhostController.VisibleSourceRenderer(candidate.GetComponent<Renderer>(),root))filters.Add(candidate);writer.Write(filters.Count);
                    foreach(var filter in filters){writer.Write(RelativePath(filter.transform,root));WriteMesh(writer,filter.sharedMesh);}
                }
                writer.Flush();stream.Position=0;
                return stream.ToArray();
            }
        }
        static string RelativePath(Transform value,Transform root)
        {string path=value.name;while(value!=root&&value.parent){value=value.parent;path=value.name+"/"+path;}return path;}
        static void WriteVector(BinaryWriter writer,Vector3 value){writer.Write(value.x);writer.Write(value.y);writer.Write(value.z);}
        static void WriteItem(BinaryWriter writer,RouteItem item)
        {writer.Write((int)item.kind);writer.Write((int)item.power);writer.Write(item.lane);writer.Write(item.z);writer.Write(item.y);writer.Write(item.height);writer.Write(item.length);writer.Write(item.ramp);}
        static void WriteMesh(BinaryWriter writer,Mesh mesh)
        {
            writer.Write(mesh!=null);if(!mesh)return;
            var vertices=mesh.vertices;writer.Write(vertices.Length);foreach(var vertex in vertices)WriteVector(writer,vertex);
            writer.Write(mesh.subMeshCount);for(int sub=0;sub<mesh.subMeshCount;sub++){var triangles=mesh.GetTriangles(sub);writer.Write(triangles.Length);foreach(int index in triangles)writer.Write(index);}
            var bindposes=mesh.bindposes;writer.Write(bindposes.Length);foreach(var matrix in bindposes)for(int n=0;n<16;n++)writer.Write(matrix[n]);
            var weights=mesh.boneWeights;writer.Write(weights.Length);foreach(var weight in weights){writer.Write(weight.boneIndex0);writer.Write(weight.boneIndex1);writer.Write(weight.boneIndex2);writer.Write(weight.boneIndex3);writer.Write(weight.weight0);writer.Write(weight.weight1);writer.Write(weight.weight2);writer.Write(weight.weight3);}
        }
    }
}

