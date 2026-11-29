// OFF-ASSETS S6 FOLLOW-UP. Runtime equivalent of the visible-body merge, including current helmet.
// Pure geometry: does not change fingerprint, palette, rules, recordings, source meshes or source bones.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace MetroDrift
{
    public static class MetroGhostCosmeticMesh
    {
        public static Mesh Build(MetroPresentation view,SkinnedMeshRenderer reference) {
            if(!view||!view.body||!reference||!reference.sharedMesh||reference.bones.Length!=13)
                throw new InvalidOperationException("Cosmetic ghost requires the current thirteen-bone rider");
            var targetBinds=reference.sharedMesh.bindposes;
            if(targetBinds.Length!=reference.bones.Length)throw new InvalidOperationException("Ghost target bindpose count");
            var lookup=new Dictionary<string,int>(StringComparer.Ordinal);
            for(int i=0;i<reference.bones.Length;i++) {
                if(!reference.bones[i]||lookup.ContainsKey(reference.bones[i].name))throw new InvalidOperationException("Ghost bone name missing/ambiguous");
                lookup.Add(reference.bones[i].name,i);
            }
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();
            var weights=new List<BoneWeight>();var triangles=new List<int>();bool recalculateNormals=false;
            void Add(Mesh source,Matrix4x4 matrix,BoneWeight[] sourceWeights,int[] remap,int rigidBone) {
                if(!source||!source.isReadable)throw new InvalidOperationException("Visible cosmetic source must be readable");
                if(Mathf.Abs(matrix.determinant)<1e-12f)throw new InvalidOperationException("Ghost source transform is singular");
                var positions=source.vertices;var sourceNormals=source.normals;var sourceUv=source.uv;
                bool skinned=sourceWeights!=null;
                if(skinned&&sourceWeights.Length!=positions.Length)throw new InvalidOperationException("Ghost skin weights missing");
                bool hasNormals=sourceNormals.Length==positions.Length;if(!hasNormals)recalculateNormals=true;
                var normalMatrix=matrix.inverse.transpose;int offset=vertices.Count;
                for(int i=0;i<positions.Length;i++) {
                    vertices.Add(matrix.MultiplyPoint3x4(positions[i]));
                    normals.Add(hasNormals?normalMatrix.MultiplyVector(sourceNormals[i]).normalized:Vector3.up);
                    uv.Add(sourceUv.Length==positions.Length?sourceUv[i]:Vector2.zero);
                    if(skinned) {
                        var w=sourceWeights[i];
                        w.boneIndex0=Remap(w.boneIndex0,w.weight0,remap);w.boneIndex1=Remap(w.boneIndex1,w.weight1,remap);
                        w.boneIndex2=Remap(w.boneIndex2,w.weight2,remap);w.boneIndex3=Remap(w.boneIndex3,w.weight3,remap);
                        weights.Add(w);
                    } else weights.Add(new BoneWeight{boneIndex0=rigidBone,weight0=1});
                }
                bool mirrored=matrix.determinant<0;
                // One vertex buffer per visible source, then all actual non-empty submesh index lists.
                // Wardrobe's current cap-hidden clone therefore contributes no cap triangles.
                for(int sub=0;sub<source.subMeshCount;sub++) {
                    if(source.GetTopology(sub)!=MeshTopology.Triangles)throw new InvalidOperationException("Ghost source must use triangles");
                    var indices=source.GetTriangles(sub);
                    for(int i=0;i<indices.Length;i+=3) {
                        triangles.Add(offset+indices[i]);triangles.Add(offset+indices[i+(mirrored?2:1)]);
                        triangles.Add(offset+indices[i+(mirrored?1:2)]);
                    }
                }
            }
            foreach(var skin in view.body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                if(!MetroGhostController.VisibleSourceRenderer(skin,view.body))continue;
                var mesh=skin.sharedMesh;if(!mesh||!mesh.isReadable)throw new InvalidOperationException("Unreadable visible rider skin");
                var sourceBinds=mesh.bindposes;var remap=new int[skin.bones.Length];
                if(sourceBinds.Length!=skin.bones.Length||sourceBinds.Length==0)throw new InvalidOperationException("Source skin bindpose count");
                for(int i=0;i<remap.Length;i++) {
                    if(!skin.bones[i]||!lookup.TryGetValue(skin.bones[i].name,out remap[i])||skin.bones[i]!=reference.bones[remap[i]])
                        throw new InvalidOperationException("Cosmetic skin must use the same rider skeleton");
                }
                // B_target^-1 * B_source maps source rest coordinates into the reference rest space.
                // Validate a common map: differently authored per-bone bind spaces cannot be merged exactly
                // by changing a single vertex buffer; never silently approximate them.
                Matrix4x4 matrix=targetBinds[remap[0]].inverse*sourceBinds[0];
                for(int i=1;i<remap.Length;i++)
                    if(!Approximately(matrix,targetBinds[remap[i]].inverse*sourceBinds[i]))
                        throw new InvalidOperationException("Incompatible cosmetic bind spaces");
                Add(mesh,matrix,mesh.boneWeights,remap,0);
            }
            foreach(var filter in view.body.GetComponentsInChildren<MeshFilter>(true)) {
                if(!MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),view.body))continue;
                int rigid=-1;Transform sourceBone=null;
                for(var parent=filter.transform;parent;parent=parent.parent) {
                    if(lookup.TryGetValue(parent.name,out int found)&&parent==reference.bones[found]) {
                        rigid=found;sourceBone=parent;break;
                    }
                    if(parent==view.body)break;
                }
                if(rigid<0)throw new InvalidOperationException("Visible rigid rider accessory is not parented to a known bone");
                // Helmet is authored in Head local coordinates. Remove CURRENT Head world pose,
                // then place those coordinates in reference SKIN REST space using inverse bindpose.
                // At playback: Head_world * B_head * (B_head^-1 * helmet_local) == Head_world * helmet_local.
                Matrix4x4 matrix=targetBinds[rigid].inverse*sourceBone.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                Add(filter.sharedMesh,matrix,null,null,rigid);
            }
            if(vertices.Count==0||triangles.Count==0)throw new InvalidOperationException("Visible cosmetic body is empty");
            var result=new Mesh{name="Personal ghost current costume",indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            try {
                result.SetVertices(vertices);result.SetNormals(normals);result.SetUVs(0,uv);result.boneWeights=weights.ToArray();
                result.bindposes=targetBinds;result.SetTriangles(triangles,0);if(recalculateNormals)result.RecalculateNormals();result.RecalculateBounds();
                return result;
            } catch { Release(result);throw; }
        }
        static int Remap(int index,float weight,int[] remap) {
            if(weight==0)return 0;if(index<0||index>=remap.Length)throw new InvalidOperationException("Cosmetic bone index out of range");return remap[index];
        }
        static bool Approximately(Matrix4x4 a,Matrix4x4 b) {
            for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>1e-4f*Mathf.Max(1,Mathf.Abs(a[i]),Mathf.Abs(b[i])))return false;return true;
        }
        internal static void Release(UnityEngine.Object value) {if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
    }

    // Controller owns ONE cache, disposes it on destruction. No extra component or Renderer.
    // Key must describe the same visible geometry that the existing fingerprint honestly hashed.
    public sealed class MetroGhostCosmeticMeshCache:IDisposable {
        Mesh owned,originalTarget;SkinnedMeshRenderer target;Bounds originalBounds;
        string key;
        public Mesh OwnedMesh=>owned;
        public void Apply(MetroPresentation view,SkinnedMeshRenderer source,MetroGhostView ghost,string geometryKey) {
            if(!source||!ghost||!ghost.Skin||string.IsNullOrEmpty(geometryKey))throw new ArgumentException("Ghost cosmetic target/key missing");
            for(int i=0;i<source.bones.Length;i++)if(ghost.Bones.Length!=source.bones.Length||!ghost.Bones[i]||ghost.Bones[i].name!=source.bones[i].name)
                throw new InvalidOperationException("Ghost cosmetic skeleton order differs");
            if(!owned||key!=geometryKey) {
                // Complete the new mesh before dropping a valid previous one.
                var replacement=MetroGhostCosmeticMesh.Build(view,source);var old=owned;owned=replacement;key=geometryKey;
                if(target&&target.sharedMesh==old){target.sharedMesh=originalTarget;target.localBounds=originalBounds;}
                MetroGhostCosmeticMesh.Release(old);
            }
            if(target!=ghost.Skin) {
                if(target&&target.sharedMesh==owned){target.sharedMesh=originalTarget;target.localBounds=originalBounds;}
                target=ghost.Skin;originalTarget=target.sharedMesh;originalBounds=target.localBounds;
            }
            target.sharedMesh=owned;var bounds=owned.bounds;bounds.Encapsulate(originalBounds);target.localBounds=bounds;
        }
        public void Dispose() {
            if(target&&target.sharedMesh==owned){target.sharedMesh=originalTarget;target.localBounds=originalBounds;}
            MetroGhostCosmeticMesh.Release(owned);owned=null;target=null;originalTarget=null;key=null;
        }
    }
}
