using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroGhostSetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/Ghost/";
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            if(EnsureReadableSources(view))
            {
                // Model reimport can invalidate scene references. Reacquire the
                // serialized player hierarchy before cloning or reading geometry.
                scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);game=Object.FindAnyObjectByType<MetroGame>();view=game.presentation;
            }
            foreach(var distinctSourceMesh in VisibleSourceMeshes(view))if(!distinctSourceMesh.isReadable)throw new System.InvalidOperationException("Ghost fingerprint source must be readable in game builds: "+AssetDatabase.GetAssetPath(distinctSourceMesh));
            var source=MetroGhostController.FindSkin(view);if(!source)throw new System.InvalidOperationException("A real thirteen-bone player skin is required.");
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"MetroDrift/Art/Production/Ghost"));AssetDatabase.Refresh();
            var shader=Shader.Find("MetroDrift/PersonalGhost");if(!shader)throw new System.InvalidOperationException("Import the PersonalGhost shader before setup.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Personal ghost.mat");
            if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,Folder+"Personal ghost.mat");}
            material.shader=shader;var approved=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            if(!approved)throw new System.InvalidOperationException("Approved neon material missing.");
            Color tint=approved.HasProperty("_Color")?approved.color:Color.white;tint.a=.28f;material.SetColor("_Color",tint);EditorUtility.SetDirty(material);
            var old=view.transform.Find("Personal ghost template");if(old)Object.DestroyImmediate(old.gameObject);
            var root=new GameObject("Personal ghost template").transform;root.SetParent(view.transform,false);
            var rider=new GameObject("Ghost rider").transform;rider.SetParent(root,false);CopyPose(view.rider,rider);
            var body=Object.Instantiate(view.body.gameObject,rider).transform;body.name=view.body.name;CopyPose(view.body,body);
            string skinPath=AnimationUtility.CalculateTransformPath(source.transform,view.body);var skinTransform=string.IsNullOrEmpty(skinPath)?body:body.Find(skinPath);
            var skin=skinTransform.GetComponent<SkinnedMeshRenderer>();
            // Instantiate remaps every renderer.bones/rootBone reference into this private hierarchy.
            foreach(var renderer in body.GetComponentsInChildren<Renderer>(true))if(renderer!=skin)Object.DestroyImmediate(renderer);
            foreach(var filter in body.GetComponentsInChildren<MeshFilter>(true))Object.DestroyImmediate(filter);
            Strip(body);
            var skinMesh=MergeSkin(view.body,source);
            skin.sharedMesh=SaveMesh(skinMesh,"Personal ghost skin.asset");skin.localBounds=skin.sharedMesh.bounds;skin.sharedMaterials=new[]{material};skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;skin.updateWhenOffscreen=true;
            foreach(var bone in skin.bones)if(!bone.IsChildOf(body))throw new System.InvalidOperationException("Ghost bone leaked into live player.");
            if(skin.rootBone&&!skin.rootBone.IsChildOf(body))throw new System.InvalidOperationException("Ghost rootBone leaked into live player.");
            var board=new GameObject("Ghost board").transform;board.SetParent(rider,false);CopyPose(view.board,board);
            var mesh=MergeBoard(view.board);
            board.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,"Personal ghost board.asset");var boardRenderer=board.gameObject.AddComponent<MeshRenderer>();boardRenderer.sharedMaterial=material;boardRenderer.shadowCastingMode=ShadowCastingMode.Off;boardRenderer.receiveShadows=false;
            var ghost=root.gameObject.AddComponent<MetroGhostView>();ghost.Rider=rider;ghost.Body=body;ghost.Board=board;ghost.Bones=skin.bones;ghost.Skin=skin;ghost.BoardRenderer=boardRenderer;
            var controller=game.GetComponent<MetroGhostController>();if(!controller)controller=game.gameObject.AddComponent<MetroGhostController>();controller.Template=ghost;
            var session=game.GetComponent<MetroProductSession>();if(session)session.BuildGhostUI(game);
            root.gameObject.SetActive(false);EditorUtility.SetDirty(controller);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void CopyPose(Transform from,Transform to){to.localPosition=from.localPosition;to.localRotation=from.localRotation;to.localScale=from.localScale;}
        static IEnumerable<Mesh> VisibleSourceMeshes(MetroPresentation view)
        {
            foreach(var scope in new[]{view.body,view.board})
            {
                foreach(var skin in scope.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(skin.sharedMesh&&MetroGhostController.VisibleSourceRenderer(skin,scope))yield return skin.sharedMesh;
                foreach(var filter in scope.GetComponentsInChildren<MeshFilter>(true))
                    if(filter.sharedMesh&&MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),scope))yield return filter.sharedMesh;
            }
        }
        static bool EnsureReadableSources(MetroPresentation view)
        {
            // Only imported models actually hashed by the live visible player are
            // eligible. Hidden legacy parts and unrelated assets are untouched.
            var paths=new SortedSet<string>(System.StringComparer.Ordinal);
            foreach(var mesh in VisibleSourceMeshes(view))
            {
                string path=AssetDatabase.GetAssetPath(mesh);
                if(!string.IsNullOrEmpty(path)&&AssetImporter.GetAtPath(path) is ModelImporter)paths.Add(path);
            }
            bool changed=false;
            foreach(string path in paths)
            {
                var importer=AssetImporter.GetAtPath(path) as ModelImporter;
                if(importer&&!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();changed=true;Debug.Log("METRO_GHOST_SOURCE_READABLE path="+path);}
            }
            return changed;
        }
        static Mesh MergeBoard(Transform board)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            int visibleFilters=0,sourceVertices=0,sourceIndices=0;
            foreach(var filter in board.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),board))continue;
                var source=filter.sharedMesh;if(!source)continue;
                var matrix=board.worldToLocalMatrix*filter.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
                var positions=source.vertices;var sourceNormals=source.normals;var sourceUv=source.uv;int offset=vertices.Count;
                visibleFilters++;sourceVertices+=positions.Length;
                // Each visible MeshFilter contributes its vertex buffer once, even
                // when the approved model has many material submeshes.
                for(int v=0;v<positions.Length;v++)
                {
                    vertices.Add(matrix.MultiplyPoint3x4(positions[v]));
                    normals.Add(sourceNormals.Length==positions.Length?normalMatrix.MultiplyVector(sourceNormals[v]).normalized:Vector3.up);
                    uv.Add(sourceUv.Length==positions.Length?sourceUv[v]:Vector2.zero);
                }
                bool mirrored=matrix.determinant<0;
                for(int sub=0;sub<source.subMeshCount;sub++)
                {
                    var indices=source.GetTriangles(sub);sourceIndices+=indices.Length;
                    for(int index=0;index<indices.Length;index+=3)
                    {
                        triangles.Add(offset+indices[index]);triangles.Add(offset+indices[index+(mirrored?2:1)]);triangles.Add(offset+indices[index+(mirrored?1:2)]);
                    }
                }
            }
            if(vertices.Count==0||triangles.Count==0)throw new System.InvalidOperationException("Visible approved board geometry is empty.");
            var mesh=new Mesh{name="Personal ghost board",indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            Debug.Log("METRO_GHOST_BOARD_GEOMETRY visibleFilters="+visibleFilters+" sourceVertices="+sourceVertices+" sourceTriangles="+(sourceIndices/3)+" mergedVertices="+mesh.vertexCount+" mergedTriangles="+(triangles.Count/3)+" indexFormat="+mesh.indexFormat);
            if(mesh.vertexCount!=sourceVertices||triangles.Count!=sourceIndices)throw new System.InvalidOperationException("Ghost board geometry count mismatch.");
            return mesh;
        }
        static Mesh MergeSkin(Transform body,SkinnedMeshRenderer reference)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();var triangles=new List<int>();
            var lookup=new Dictionary<string,int>();for(int n=0;n<reference.bones.Length;n++)lookup.Add(reference.bones[n].name,n);
            void Add(Mesh source,Transform transform,BoneWeight[] sourceWeights,int[] remap,int rigidBone)
            {
                var matrix=reference.transform.worldToLocalMatrix*transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
                var positions=source.vertices;var sourceNormals=source.normals;var sourceUv=source.uv;int offset=vertices.Count;
                for(int v=0;v<positions.Length;v++)
                {
                    vertices.Add(matrix.MultiplyPoint3x4(positions[v]));normals.Add(sourceNormals.Length==positions.Length?normalMatrix.MultiplyVector(sourceNormals[v]).normalized:Vector3.up);uv.Add(sourceUv.Length==positions.Length?sourceUv[v]:Vector2.zero);
                    BoneWeight weight;if(sourceWeights.Length==positions.Length){weight=sourceWeights[v];weight.boneIndex0=remap[weight.boneIndex0];weight.boneIndex1=remap[weight.boneIndex1];weight.boneIndex2=remap[weight.boneIndex2];weight.boneIndex3=remap[weight.boneIndex3];}
                    else weight=new BoneWeight{boneIndex0=rigidBone,weight0=1};weights.Add(weight);
                }
                foreach(int index in source.triangles)triangles.Add(index+offset);
            }
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(skin,body))continue;
                int[] remap=new int[skin.bones.Length];for(int n=0;n<remap.Length;n++)if(!lookup.TryGetValue(skin.bones[n].name,out remap[n]))throw new System.InvalidOperationException("Incompatible source skin bone: "+skin.bones[n].name);
                Add(skin.sharedMesh,skin.transform,skin.sharedMesh.boneWeights,remap,0);
            }
            foreach(var filter in body.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),body))continue;
                int rigid=0;for(var parent=filter.transform;parent;parent=parent.parent)if(lookup.TryGetValue(parent.name,out rigid))break;
                Add(filter.sharedMesh,filter.transform,System.Array.Empty<BoneWeight>(),System.Array.Empty<int>(),rigid);
            }
            var mesh=new Mesh{name="Personal ghost skin",indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.boneWeights=weights.ToArray();mesh.bindposes=reference.sharedMesh.bindposes;mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;
        }
        static void Strip(Transform body)
        {
            foreach(var collider in body.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
            foreach(var joint in body.GetComponentsInChildren<Joint>(true))Object.DestroyImmediate(joint);
            foreach(var rigidbody in body.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(rigidbody);
            foreach(var audio in body.GetComponentsInChildren<AudioSource>(true))Object.DestroyImmediate(audio);
            foreach(var listener in body.GetComponentsInChildren<AudioListener>(true))Object.DestroyImmediate(listener);
            foreach(var behaviour in body.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(behaviour);
            foreach(var animator in body.GetComponentsInChildren<Animator>(true))Object.DestroyImmediate(animator);
            foreach(var animation in body.GetComponentsInChildren<Animation>(true))Object.DestroyImmediate(animation);
            foreach(var light in body.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(light);
        }
        static Mesh SaveMesh(Mesh generated,string name)
        {
            string path=Folder+name;var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){EditorUtility.CopySerialized(generated,existing);Object.DestroyImmediate(generated);EditorUtility.SetDirty(existing);return existing;}
            AssetDatabase.CreateAsset(generated,path);return generated;
        }
    }
}
