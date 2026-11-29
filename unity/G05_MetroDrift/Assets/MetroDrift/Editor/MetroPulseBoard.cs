using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroPulseBoard
    {
        public const string Marker = "C — PULSE RUNNER";
        const string Folder = MetroProjectSetup.Root + "Art/PulseRunner/";

        [MenuItem("Metro Drift/Art/Apply C Pulse Runner board")]
        public static void ApplyScene()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            Apply(Object.FindAnyObjectByType<MetroPresentation>());
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Apply(MetroPresentation view)
        {
            string modelPath = Folder + "PulseRunner.fbx";
            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (!importer) throw new InvalidOperationException("Generate PulseRunner.fbx with build_pulse_runner.py first.");
            if (importer.importAnimation || importer.importLights || importer.importCameras || !importer.bakeAxisConversion || importer.importNormals != ModelImporterNormals.Import)
            {
                importer.importAnimation = false;
                importer.importLights = false;
                importer.importCameras = false;
                importer.bakeAxisConversion = true;
                importer.importNormals = ModelImporterNormals.Import;
                importer.addCollider = false;
                importer.SaveAndReimport();
            }
            string texturePath = Folder + "CarbonWeave.png";
            var textureImporter = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (textureImporter)
            {
                textureImporter.wrapMode = TextureWrapMode.Repeat;
                textureImporter.mipmapEnabled = true;
                textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.SaveAndReimport();
            }
            var previous = view.board.Find(Marker);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            // Recreate our owned visual from the current FBX. Unpacked instances retain
            // old material slot order when Blender's joined submeshes are re-exported.
            Transform model;
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                model = new GameObject(Marker).transform;
                model.SetParent(view.board, false);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // Keep the FBX root's unit and axis correction on the child. The outer
                // design pivot is ours; resetting the imported root would turn it upright.
                instance.transform.SetParent(model, false);
            }
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            // FBX unit conversion stays on the imported model. Normalize the known design length
            // rather than touching the live board pivot or the rig's stored foot targets.
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (first || bounds.size.z < .0001f || bounds.size.z < bounds.size.y)
                throw new InvalidOperationException("Pulse Runner FBX axis or bounds are invalid: size=" + bounds.size.ToString("F6") + ", rotation=" + model.rotation.eulerAngles);
            model.localScale = Vector3.one * (1.236f / bounds.size.z);

            foreach (var renderer in view.board.GetComponentsInChildren<Renderer>(true))
            {
                bool pulse = renderer.transform.IsChildOf(model);
                renderer.enabled = pulse;
                if (!pulse) continue; // Preserve old wheel transforms for the existing motion cache.
                renderer.gameObject.SetActive(true);
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i]) throw new InvalidOperationException("Pulse Runner has an unnamed imported material slot.");
                    string name = materials[i].name.Replace(" (Instance)", "");
                    materials[i] = MaterialFor(name);
                }
                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
            }
            EditorUtility.SetDirty(model);
            EditorUtility.SetDirty(view);
            WriteAudit(model, modelPath);
        }

        [Serializable] sealed class MeshAudit
        {
            public string name, assetPath, guid;
            public long localId;
            public int vertices, subMeshes;
            public long triangles;
            public string[] materials;
        }
        [Serializable] sealed class Audit { public string utc, source; public MeshAudit[] meshes; }
        static void WriteAudit(Transform model, string source)
        {
            var records = new List<MeshAudit>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<Renderer>();
                var names = new List<string>();
                if (renderer) foreach (var material in renderer.sharedMaterials) names.Add(material ? material.name : "NULL");
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long localId);
                long triangles = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) triangles += (long)mesh.GetIndexCount(i) / 3;
                records.Add(new MeshAudit { name=mesh.name, assetPath=AssetDatabase.GetAssetPath(mesh), guid=guid, localId=localId,
                    vertices=mesh.vertexCount, subMeshes=mesh.subMeshCount, triangles=triangles, materials=names.ToArray() });
            }
            string qa = Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));
            Directory.CreateDirectory(qa);
            File.WriteAllText(Path.Combine(qa,"pulse-board-scene-mesh.json"), JsonUtility.ToJson(new Audit {
                utc=DateTime.UtcNow.ToString("o"),source=source,meshes=records.ToArray() },true));
        }

        static Material MaterialFor(string name)
        {
            if (!name.StartsWith("PULSE_")) throw new InvalidOperationException("Unexpected Pulse Runner material: " + name);
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            Color tint;
            float metal, gloss;
            switch (name)
            {
                case "PULSE_Carbon": tint = Hex("9399a3"); metal = .26f; gloss = .38f; break;
                case "PULSE_Graphite": tint = Hex("151b25"); metal = .68f; gloss = .56f; break;
                case "PULSE_Ivory": tint = Hex("f0eadc"); metal = .06f; gloss = .40f; break;
                case "PULSE_Cyan": tint = Hex("07e8ff"); metal = .1f; gloss = .5f; break;
                case "PULSE_Magenta": tint = Hex("ff159c"); metal = .1f; gloss = .46f; break;
                case "PULSE_Titanium": tint = Hex("626f81"); metal = .85f; gloss = .68f; break;
                case "PULSE_Gold": tint = Hex("e8a832"); metal = .65f; gloss = .48f; break;
                default: throw new InvalidOperationException("Unexpected Pulse Runner material: " + name);
            }
            material.shader = Shader.Find("Standard");
            material.color = tint;
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Glossiness", gloss);
            material.mainTexture = name == "PULSE_Carbon" ? AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "CarbonWeave.png") : null;
            bool carbon = name == "PULSE_Carbon";
            material.mainTextureScale = carbon ? new Vector2(.30f,.30f) : Vector2.one;
            material.SetTexture("_BumpMap", carbon ? CarbonNormal() : null);
            material.SetTextureScale("_BumpMap", carbon ? new Vector2(.30f,.30f) : Vector2.one);
            material.SetFloat("_BumpScale", carbon ? .34f : 0);
            if (carbon) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");
            bool glow = name == "PULSE_Cyan" || name == "PULSE_Magenta";
            // A restrained baked ambient contribution keeps pale ceramic and carbon readable
            // in the dark station; neon cores keep a visible housing rather than blowing out.
            Color ambient = name == "PULSE_Ivory" ? tint * .14f : Color.black;
            material.SetColor("_EmissionColor", glow ? tint * (name == "PULSE_Cyan" ? 1.45f : 1.25f) : ambient);
            bool emissive = glow || ambient.maxColorComponent > 0;
            if (emissive) material.EnableKeyword("_EMISSION"); else material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D CarbonNormal()
        {
            string path = Folder + "CarbonWeaveNormal.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture) return texture;
            const int size=256;
            var generated = new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=(WeaveHeight(x+1,y)-WeaveHeight(x-1,y))*.7f;
                float dy=(WeaveHeight(x,y+1)-WeaveHeight(x,y-1))*.7f;
                var normal=new Vector3(-dx,-dy,1).normalized;
                generated.SetPixel(x,y,new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1));
            }
            generated.Apply();
            File.WriteAllBytes(path,generated.EncodeToPNG());
            Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.NormalMap;
            importer.convertToNormalmap=false;
            importer.sRGBTexture=false;
            importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Repeat;
            importer.filterMode=FilterMode.Trilinear;
            importer.anisoLevel=4;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float WeaveHeight(int x,int y)
        {
            x=(x+256)%256;y=(y+256)%256;
            bool vertical=(x/6+y/6)%2==0;
            float strand=((vertical?x:y)%6+.5f)/6;
            float height=.2f+.65f*Mathf.Sin(strand*Mathf.PI);
            if(x%6==0||y%6==0)height*=.45f;
            return height;
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}
