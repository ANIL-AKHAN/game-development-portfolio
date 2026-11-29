using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MetroDrift.Editor
{
    public static class MetroNeonRider
    {
        const string Folder = MetroProjectSetup.Root + "Art/NeonRider/";

        public static void Apply(MetroPresentation view)
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "NeonRider.shader");
            if (!shader) throw new InvalidOperationException("Neon rider shader is missing.");
            var pattern = CreateSeamPattern();

            foreach (var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is SkinnedMeshRenderer) && !renderer.transform.IsChildOf(view.board)) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (!source) continue;
                    string name = source.name.Replace(" (Instance)", "").Replace("NEON rider ", "");
                    if (name.StartsWith("PULSE_", StringComparison.Ordinal)) continue;
                    string path = Folder + name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!material)
                    {
                        material = new Material(source) { name = "NEON rider " + name };
                        AssetDatabase.CreateAsset(material, path);
                    }
                    else if (source != material) material.CopyPropertiesFromMaterial(source);

                    material.shader = shader;
                    bool skin = name == "Skin_Warm";
                    bool hair = name == "Hair_Chestnut";
                    bool luminous = name == "Accent_Cyan" || name == "Board_Mark";
                    bool cloth = name.StartsWith("Jacket_") || name == "Cargo_Indigo";
                    material.SetTexture("_PatternTex", pattern);
                    material.SetFloat("_PatternStrength", cloth ? (name == "Cargo_Indigo" ? .45f : 1.15f) : 0);
                    material.SetColor("_RimCyan", new Color(.04f, .86f, 1));
                    material.SetColor("_RimMagenta", new Color(1, .035f, .58f));
                    material.SetFloat("_RimStrength", skin ? .13f : hair ? .20f : .68f);
                    material.SetFloat("_RimPower", skin ? 5 : 3.6f);
                    material.SetFloat("_Metallic", name == "Truck_Metal" ? .68f : 0);
                    material.SetFloat("_Glossiness", skin ? .27f : name == "Board_Grip" ? .14f : .28f);
                    if (skin)
                    {
                        material.SetColor("_Color", new Color(1f, .86f, .76f));
                        material.SetColor("_EmissionColor", new Color(.10f, .065f, .042f));
                    }
                    else if (luminous)
                    {
                        Color accent = name == "Board_Mark" ? new Color(1, .025f, .52f) : new Color(.015f, .92f, 1);
                        material.SetColor("_Color", accent);
                        material.SetColor("_EmissionColor", accent * 1.5f);
                        material.EnableKeyword("_EMISSION");
                    }
                    else if (name == "Stitch_Thread")
                    {
                        material.SetColor("_Color", new Color(.44f, .80f, .86f));
                        material.SetColor("_EmissionColor", new Color(.015f, .15f, .20f));
                    }
                    else material.SetColor("_EmissionColor", Color.black);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    EditorUtility.SetDirty(material);
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                EditorUtility.SetDirty(renderer);
            }
            EditorUtility.SetDirty(view);
        }

        static Texture2D CreateSeamPattern()
        {
            string path = Folder + "LuminousSeamsFine.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            const int size = 1024;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Narrow garment traces stay subtle across the packed UV islands.
                    float u = x / 4f, v = y / 4f;
                    bool cyan = (Math.Abs(u - 37) <= .25f && v > 23 && v < 165) ||
                                (Math.Abs(v - 164) <= .25f && u >= 37 && u < 86) ||
                                (Math.Abs(u - 85) <= .25f && v >= 164 && v < 210);
                    bool magenta = (Math.Abs(u - 213) <= .25f && v > 69 && v < 231) ||
                                   (Math.Abs(v - 70) <= .25f && u > 168 && u <= 213);
                    for (int stripe = 0; stripe < 3; stripe++)
                        cyan |= u >= 110 + stripe * 10 && u <= 110.5f + stripe * 10 &&
                                v >= 111 + stripe * 3 && v <= 135 + stripe * 3;
                    texture.SetPixel(x, y, cyan ? new Color(.015f, .92f, 1) :
                                          magenta ? new Color(1, .02f, .56f) : Color.black);
                }
            }
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
