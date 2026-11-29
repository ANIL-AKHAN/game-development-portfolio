using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace G03.Editor
{
    public sealed class G03FootballerImporter : AssetPostprocessor
    {
        private const string ModelDirectory="Assets/G03/Resources/G03ProModel";
        private const string SourcePath=ModelDirectory+"/Footballer.fbx";
        private const string PrefabPath=ModelDirectory+"/FootballerRig.prefab";
        private static string FilePath(string relative){return Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath,"..")),relative);}
        private void OnPreprocessModel()
        {
            if(assetPath!=SourcePath)return;
            var m=(ModelImporter)assetImporter;m.animationType=ModelImporterAnimationType.Legacy;m.importAnimation=true;
            m.optimizeGameObjects=false;m.addCollider=false;m.importBlendShapes=false;m.isReadable=true;
            m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
            m.animationCompression=ModelImporterAnimationCompression.Off;m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        }
        [MenuItem("G03/Modern Pro/Prepare real human footballer")]
        public static void Prepare()
        {
            if(!File.Exists(FilePath(SourcePath)))throw new FileNotFoundException("Export the real footballer FBX before creating the Unity prefab.",SourcePath);
            AssetDatabase.Refresh();var importer=AssetImporter.GetAtPath(SourcePath) as ModelImporter;
            if(!importer)throw new InvalidOperationException("Footballer.fbx has no model importer.");
            if(importer.animationType!=ModelImporterAnimationType.Legacy||!importer.importAnimation||!importer.isReadable){importer.animationType=ModelImporterAnimationType.Legacy;importer.importAnimation=true;importer.isReadable=true;importer.SaveAndReimport();}
            var clips=importer.defaultClipAnimations;
            for(int i=0;i<clips.Length;i++){string n=clips[i].name;int p=n.LastIndexOf('|');if(p>=0)n=n.Substring(p+1);clips[i].name=n;string lower=n.ToLowerInvariant();clips[i].loopTime=lower.Contains("walk")||lower.Contains("run")||lower.Contains("idle");}
            if(clips.Length>0){importer.clipAnimations=clips;importer.SaveAndReimport();}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);if(!source)throw new InvalidOperationException("Footballer.fbx import failed.");
            Directory.CreateDirectory(FilePath(ModelDirectory+"/Materials"));var container=new GameObject("FootballerRig");
            EnsurePackedSurface();
            try
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(source);instance.transform.SetParent(container.transform,false);
                foreach(var animation in instance.GetComponentsInChildren<Animation>(true)){animation.playAutomatically=false;animation.enabled=false;}
                foreach(var animator in instance.GetComponentsInChildren<Animator>(true))animator.enabled=false;
                var renderers=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(renderers.Length==0)throw new InvalidOperationException("Footballer FBX has no skinned mesh.");
                var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                if(bounds.size.y<.01f)throw new InvalidOperationException("Invalid footballer dimensions.");
                instance.transform.localScale*=1.80f/bounds.size.y;
                bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                instance.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                var cache=new Dictionary<string,Material>();int triangles=0,boneCount=0;
                foreach(var renderer in renderers)
                {
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        string name=materials[i]?materials[i].name:"Skin";Material material;
                        if(!cache.TryGetValue(name,out material)){material=CreateMaterial(name);cache.Add(name,material);}materials[i]=material;
                    }
                    renderer.sharedMaterials=materials;renderer.updateWhenOffscreen=true;renderer.quality=SkinQuality.Bone4;
                    triangles+=renderer.sharedMesh.triangles.Length/3;boneCount=Math.Max(boneCount,renderer.bones.Length);
                }
                PrefabUtility.SaveAsPrefabAsset(container,PrefabPath);
                var names=new List<string>();foreach(var item in AssetDatabase.LoadAllAssetsAtPath(SourcePath))if(item is AnimationClip&&!item.name.StartsWith("__preview__"))names.Add(item.name);
                if(!names.Exists(n=>n.ToLowerInvariant().Contains("walk"))||!names.Exists(n=>n.ToLowerInvariant().Contains("run")))throw new InvalidOperationException("Imported human is missing walk/run takes.");
                File.WriteAllText(FilePath("Tools/real-rig-import-results.json"),JsonUtility.ToJson(new Result{success=true,editorVersion=Application.unityVersion,prefab=PrefabPath,triangles=triangles,skinnedRenderers=renderers.Length,bones=boneCount,clips=names.ToArray(),materialNames=new List<string>(cache.Keys).ToArray()},true));
                AssetDatabase.SaveAssets();
            }
            finally{UnityEngine.Object.DestroyImmediate(container);}
        }
        private static Material CreateMaterial(string sourceName)
        {
            string safe=sourceName.Replace(".","_").Replace("/","_");string path=ModelDirectory+"/Materials/"+safe+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Standard")){name="G03 Real "+safe};AssetDatabase.CreateAsset(material,path);}
            material.color=Color.white;material.SetFloat("_Metallic",0);material.SetFloat("_Glossiness",.22f);
            if(sourceName.StartsWith("HairLocks",StringComparison.Ordinal))
            {
                material.color=new Color(.035f,.02f,.015f);material.SetFloat("_Glossiness",.12f);
                material.mainTexture=null;material.SetTexture("_BumpMap",null);material.SetTexture("_MetallicGlossMap",null);
                material.DisableKeyword("_NORMALMAP");material.DisableKeyword("_METALLICGLOSSMAP");return material;
            }
            // Fitted football boots are new 3D geometry, not part of the source UV atlas.
            if(sourceName.StartsWith("BootShell",StringComparison.Ordinal)||sourceName.StartsWith("BootStuds",StringComparison.Ordinal)||sourceName.StartsWith("BootLaces",StringComparison.Ordinal))
            {
                bool shell=sourceName.StartsWith("BootShell",StringComparison.Ordinal),studs=sourceName.StartsWith("BootStuds",StringComparison.Ordinal);
                material.color=shell?new Color(.026f,.04f,.032f):studs?new Color(.17f,.21f,.13f):new Color(.76f,.84f,.65f);
                material.SetFloat("_Glossiness",shell?.45f:studs?.40f:.20f);
                material.mainTexture=null;material.SetTexture("_BumpMap",null);material.SetTexture("_MetallicGlossMap",null);
                material.DisableKeyword("_NORMALMAP");material.DisableKeyword("_METALLICGLOSSMAP");return material;
            }
            // Preserve the photographed skin/hair and the original clean shorts UV islands.
            // The football-kit bake is restricted to garment regions that actually need repainting.
            bool originalAlbedo=sourceName.StartsWith("Skin",StringComparison.Ordinal)||sourceName.StartsWith("Hair",StringComparison.Ordinal);
            var albedo=LoadTexture(ModelDirectory+(originalAlbedo?"/BaseColor.png":"/FootballerKit.png"),true,false)??Texture(sourceName,"basecolor",true,false);
            var normal=LoadTexture(ModelDirectory+"/Normal.png",false,true)??Texture(sourceName,"normal",false,true);
            if(albedo)material.mainTexture=albedo;
            if(normal){material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.65f);material.EnableKeyword("_NORMALMAP");}
            var surface=AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDirectory+"/PackedSurface.asset")??Texture(sourceName,"surface",false,false);
            if(surface){material.SetTexture("_MetallicGlossMap",surface);material.EnableKeyword("_METALLICGLOSSMAP");}
            if(sourceName.StartsWith("NeckSkin",StringComparison.Ordinal)||sourceName.StartsWith("Collar",StringComparison.Ordinal))
            {
                // Existing skinned body faces; remove the old photographed garment normal
                // at the repaired neckline, while face Skin retains its original UV albedo.
                material.SetFloat("_Glossiness",.18f);material.SetTexture("_BumpMap",null);material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_NORMALMAP");material.DisableKeyword("_METALLICGLOSSMAP");
            }
            if(sourceName.StartsWith("Hair",StringComparison.Ordinal)){material.color=new Color(.18f,.12f,.085f);material.SetFloat("_Glossiness",.10f);material.SetTexture("_BumpMap",null);material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_NORMALMAP");material.DisableKeyword("_METALLICGLOSSMAP");}
            return material;
        }
        private static Texture2D Texture(string name,string suffix,bool srgb,bool normal)
        {
            string[] candidates={ModelDirectory+"/Textures/"+name+"_"+suffix+".png",ModelDirectory+"/"+name+"_"+suffix+".png",ModelDirectory+"/Textures/"+suffix+".png",ModelDirectory+"/"+suffix+".png"};
            foreach(string path in candidates)
            {
                var texture=LoadTexture(path,srgb,normal);if(texture)return texture;
            }
            return null;
        }
        private static Texture2D LoadTexture(string path,bool srgb,bool normal)
        {
            if(!File.Exists(FilePath(path)))return null;var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer)
            {
                var expected=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(importer.textureType!=expected||importer.sRGBTexture!=srgb||importer.maxTextureSize!=2048){importer.textureType=expected;importer.sRGBTexture=srgb;importer.maxTextureSize=2048;importer.SaveAndReimport();}
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        private static void EnsurePackedSurface()
        {
            const string source=ModelDirectory+"/MetalRough.png",target=ModelDirectory+"/PackedSurface.asset",stamp="Tools/real-rig-surface.stamp";
            if(!File.Exists(FilePath(source)))return;
            string hash=AssetDatabase.GetAssetDependencyHash(source).ToString();
            if(AssetDatabase.LoadAssetAtPath<Texture2D>(target)&&File.Exists(FilePath(stamp))&&File.ReadAllText(FilePath(stamp))==hash)return;
            var importer=AssetImporter.GetAtPath(source) as TextureImporter;
            if(importer&&(!importer.isReadable||importer.sRGBTexture||importer.maxTextureSize!=2048))
            {importer.isReadable=true;importer.sRGBTexture=false;importer.maxTextureSize=2048;importer.SaveAndReimport();}
            var input=AssetDatabase.LoadAssetAtPath<Texture2D>(source);if(!input)return;
            var packed=AssetDatabase.LoadAssetAtPath<Texture2D>(target);
            if(!packed){packed=new Texture2D(input.width,input.height,TextureFormat.RGBA32,true,true){name="G03 human metallic smoothness"};AssetDatabase.CreateAsset(packed,target);}
            else if(packed.width!=input.width||packed.height!=input.height)packed.Reinitialize(input.width,input.height,TextureFormat.RGBA32,true);
            Color32[] pixels=input.GetPixels32();for(int i=0;i<pixels.Length;i++){Color32 c=pixels[i];pixels[i]=new Color32(c.b,0,0,(byte)(255-c.g));}
            packed.SetPixels32(pixels);packed.Apply(true,false);EditorUtility.SetDirty(packed);
            File.WriteAllText(FilePath(stamp),AssetDatabase.GetAssetDependencyHash(source).ToString());
        }
        [Serializable]private sealed class Result{public bool success;public string editorVersion,prefab;public int triangles,skinnedRenderers,bones;public string[] clips,materialNames;}
    }
}

