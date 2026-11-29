using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Selected B: an authored material pass on the approved Art04 rig, never a model reset.
    public static class MetroCityLookSetup
    {
        public const string Folder = "Assets/MetroDrift/Art/CityLook/";
        const string Art = "Assets/MetroDrift/Art/";
        static readonly Dictionary<string, Material> Copies = new Dictionary<string, Material>();
        static readonly List<string> Audit = new List<string>();

        [MenuItem("Metro Drift/Art/Apply selected B city materials")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var view = Object.FindAnyObjectByType<MetroPresentation>();
            if (!view) throw new InvalidOperationException("Existing MetroPresentation is required");
            Apply(view);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Apply(MetroPresentation view)
        {
            if (!view || !view.rider || !view.board) throw new InvalidOperationException("Approved rider and PULSE board required");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh(); Copies.Clear(); Audit.Clear();
            foreach (var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
                Replace(renderer, true);
            // Board may be a sibling of the body in future scene versions; deduplicated by copy path.
            foreach (var renderer in view.board.GetComponentsInChildren<Renderer>(true))
                Replace(renderer, true);
            if (view.stationModules != null)
                foreach (var module in view.stationModules)
                    if (module) foreach (var renderer in module.GetComponentsInChildren<Renderer>(true))
                        Replace(renderer, false);
            EditorUtility.SetDirty(view);
            AssetDatabase.SaveAssets();
            string qa = Path.GetFullPath(Path.Combine(Application.dataPath, "../QA"));
            Directory.CreateDirectory(qa);
            File.WriteAllText(Path.Combine(qa, "p1-city-look-setup.json"), JsonUtility.ToJson(new SetupAudit
            {
                utc = DateTime.UtcNow.ToString("O"), direction = "B", materials = Audit.ToArray(),
                count = Copies.Count,
                scope = "CityLook material copies and technical textures; approved FBX, skin, hair, rig and collision unchanged"
            }, true));
        }

        [Serializable] sealed class SetupAudit { public string utc, direction, scope; public int count; public string[] materials; }
        static string Canonical(string name) => name.Replace(" (Instance)", "").Replace("NEON rider ", "");

        static void Replace(Renderer renderer, bool rider)
        {
            if (!renderer) return;
            var materials = renderer.sharedMaterials; bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i]; if (!material) continue;
                string name = Canonical(material.name);
                bool cloth = name.StartsWith("Jacket_", StringComparison.Ordinal) || name == "Cargo_Indigo" || name == "Cap_Sand";
                bool thread = name == "Stitch_Thread";
                bool pulse = name.StartsWith("PULSE_", StringComparison.Ordinal);
                bool station = name == "Violet grid floor" || name == "Arch blue alloy" || name == "Rail violet alloy";
                if (rider ? (!cloth && !thread && !pulse) : !station) continue;
                string path = Folder + name + ".mat";
                if (!Copies.TryGetValue(path, out var copy))
                {
                    // Always start from the original asset, making repeat application non-accumulative.
                    string sourcePath = pulse ? Art + "PulseRunner/" + name + ".mat" :
                        station ? Art + "NeonStation/" + name + ".mat" : Art + "NeonRider/" + name + ".mat";
                    var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
                    if (!source) throw new InvalidOperationException("City look source material missing: " + sourcePath);
                    copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!copy) { copy = new Material(source); AssetDatabase.CreateAsset(copy, path); }
                    else { copy.shader = source.shader; copy.CopyPropertiesFromMaterial(source); }
                    // Existing wardrobe and board checks identify materials by their original names.
                    copy.name = source.name;
                    if (cloth) TuneCloth(copy, source, name);
                    else if (thread)
                    {
                        copy.SetFloat("_Glossiness", .16f);
                        copy.SetFloat("_RimStrength", .38f);
                        copy.SetColor("_Color", new Color(.57f, .79f, .83f));
                        copy.SetColor("_EmissionColor", new Color(.008f, .035f, .045f));
                    }
                    else if (pulse) TunePulse(copy, name);
                    else TuneStation(copy, name);
                    EditorUtility.SetDirty(copy); Copies.Add(path, copy); Audit.Add(sourcePath + " -> " + path);
                }
                materials[i] = copy; changed = true;
            }
            if (changed) { renderer.sharedMaterials = materials; EditorUtility.SetDirty(renderer); }
        }

        static void TuneCloth(Material copy, Material source, string name)
        {
            copy.SetFloat("_Metallic", 0);
            // B preview used broad smooth fabric and a stronger rounded edge highlight.
            copy.SetFloat("_Glossiness", name == "Cap_Sand" ? .32f : .38f);
            copy.SetFloat("_BumpScale", .06f);
            copy.SetFloat("_RimStrength", name == "Cargo_Indigo" ? .78f : 1.02f);
            copy.SetFloat("_RimPower", 2.6f);
            if (name.StartsWith("Jacket_", StringComparison.Ordinal)) copy.SetFloat("_PatternStrength", .90f);
            // Wardrobe recolor, luminous seam map, and original hue remain intact.
            var sourceTexture = source.GetTexture("_MainTex") as Texture2D;
            if (!sourceTexture) throw new InvalidOperationException("Expected original garment albedo: " + name);
            copy.SetTexture("_MainTex", FabricTexture(sourceTexture, name));
            copy.SetTextureScale("_MainTex", source.GetTextureScale("_MainTex"));
            copy.SetTextureOffset("_MainTex", source.GetTextureOffset("_MainTex"));
        }

        static Texture2D FabricTexture(Texture2D source, string name)
        {
            string path = Folder + name + "_PanelFabric.png";
            string originalPath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(originalPath) || !File.Exists(originalPath))
                throw new InvalidOperationException("Readable source file required for garment texture: " + name);
            // Load a private CPU copy: never change Read/Write/import settings on the source texture.
            var original = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var texture = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            try
            {
                if (!original.LoadImage(File.ReadAllBytes(originalPath))) throw new InvalidOperationException("Invalid garment texture " + originalPath);
                for (int y = 0; y < 512; y++) for (int x = 0; x < 512; x++)
                {
                    float u = (x + .5f) / 512, v = (y + .5f) / 512;
                    var color = original.GetPixelBilinear(u, v);
                    // Subtle technical weave and a broad vertical panel, not glowing fake geometry.
                    float weave = ((x / 2 + y / 2) % 2 == 0 ? 1 : -1) * .009f;
                    float panel = .011f * Mathf.Cos(u * Mathf.PI * 4);
                    // Twin lockstitch in albedo only; packed UV luminous pattern remains separate.
                    float edge = Mathf.Min(Mathf.Abs(u - .19f), Mathf.Abs(u - .81f));
                    float seam = edge < .0028f ? -.055f : edge < .0065f && y % 12 < 6 ? .038f : 0;
                    color.r *= 1 + weave + panel + seam;
                    color.g *= 1 + weave + panel + seam;
                    color.b *= 1 + weave + panel + seam;
                    texture.SetPixel(x, y, color);
                }
                texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(original); Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true;
            importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 2;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 512; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void TunePulse(Material material, string name)
        {
            if (name == "PULSE_Carbon") { material.SetFloat("_Metallic", .22f); material.SetFloat("_Glossiness", .32f); material.SetFloat("_BumpScale", .24f); }
            else if (name == "PULSE_Graphite") { material.SetFloat("_Metallic", .58f); material.SetFloat("_Glossiness", .44f); }
            else if (name == "PULSE_Titanium") { material.SetFloat("_Metallic", .80f); material.SetFloat("_Glossiness", .61f); }
            else if (name == "PULSE_Ivory") { material.SetFloat("_Metallic", .04f); material.SetFloat("_Glossiness", .34f); }
            else if (name == "PULSE_Cyan" || name == "PULSE_Magenta")
            {
                material.SetFloat("_Glossiness", .40f);
                material.SetColor("_EmissionColor", material.color * (name == "PULSE_Cyan" ? 1.25f : 1.10f));
                material.EnableKeyword("_EMISSION");
            }
        }

        static void TuneStation(Material material, string name)
        {
            if (name == "Violet grid floor") { material.SetFloat("_Glossiness", .61f); material.SetFloat("_Metallic", .24f); }
            else if (name == "Arch blue alloy") { material.SetFloat("_Glossiness", .31f); material.SetFloat("_Metallic", .26f); }
            else { material.SetFloat("_Glossiness", .49f); material.SetFloat("_Metallic", .62f); }
        }
    }
}
