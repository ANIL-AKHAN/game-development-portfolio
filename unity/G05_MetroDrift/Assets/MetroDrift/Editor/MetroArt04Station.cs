using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroArt04Station
    {
        const string Folder = "Assets/MetroDrift/Art/Art04Station/";
        const string Details = "ART04 warm station details";

        public static void Apply(MetroPresentation view)
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var floor = Surface("Satin station stone", "ffffff", .51f, .08f);
            floor.mainTexture = Texture("Stone tiles", 256, 256, StoneTile, TextureWrapMode.Repeat);
            floor.mainTextureScale = new Vector2(6, 120);
            floor.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MetroDrift/Art/Art03/StoneTileNormal.png"));
            floor.SetFloat("_BumpScale", .26f);
            floor.EnableKeyword("_NORMALMAP");

            var ceramic = Surface("Cream glazed tiles", "ffffff", .42f);
            ceramic.mainTexture = Texture("Cream ceramic", 128, 128, (x, y) => CeramicTile(x, y, C("e0c9ad"), C("a89684")), TextureWrapMode.Repeat);
            ceramic.mainTextureScale = new Vector2(38, 4);
            var tealTile = Surface("Teal glazed tiles", "ffffff", .43f, .08f);
            tealTile.mainTexture = Texture("Teal ceramic", 128, 128, (x, y) => CeramicTile(x, y, C("14717a"), C("16414a")), TextureWrapMode.Repeat);
            tealTile.mainTextureScale = new Vector2(38, 1);
            var warmConcrete = Surface("Warm vault concrete", "c9afa0", .22f);
            warmConcrete.mainTexture = Texture("Vault panel grain", 128, 128, VaultPanel, TextureWrapMode.Repeat);
            var stoneRib = Surface("Carved stone ribs", "c3a28e", .24f);
            var creamEnamel = Surface("Ivory train enamel", "e4d4bc", .52f, .17f);
            var tealEnamel = Surface("Turquoise train enamel", "0d7684", .51f, .22f);
            var chrome = Surface("Brushed warm steel", "a99c91", .58f, .67f);
            var darkMetal = Surface("Station dark steel", "484752", .39f, .42f);
            var safetyGold = Surface("Warm safety paint", "e2a720", .38f, .17f);
            var magenta = Surface("Magenta guide light", "e65b9c", .36f, emission: 1.32f);
            var amber = Surface("Amber station diffuser", "ffe7bc", .35f, emission: 3.5f);
            var amberRecess = Surface("Amber recess lens", "ffb14c", .43f, emission: 1.85f);
            var cyan = Surface("Turquoise chip", "47e9ee", .57f, .24f, 1.36f);
            var window = Surface("Warm carriage glazing", "ffffff", .68f, .10f);
            window.mainTexture = Texture("Train cabin", 128, 256, TrainCabin, TextureWrapMode.Clamp);
            window.SetTexture("_EmissionMap", window.mainTexture);
            Emission(window, new Color(.54f, .43f, .30f));
            var reflection = FloorGlow();

            Transform station = view.stationModules[0].parent;
            Assign(station.Find("Tiled platform"), floor);
            Assign(station.Find("Ceramic wall"), ceramic);
            Assign(station.Find("Teal skirting"), tealTile);
            Assign(station.Find("Vaulted ceiling"), warmConcrete);
            Assign(station.Find("Tactile edge"), safetyGold);
            if (view.stationFlow && view.stationFlow.floor) view.stationFlow.floor.sharedMaterial = floor;
            if (view.stationFlow && view.stationFlow.wall) view.stationFlow.wall.sharedMaterial = ceramic;

            for (int i = 0; i < view.stationModules.Length; i++)
            {
                Transform module = view.stationModules[i];
                var details = RebuildDetails(module);
                foreach (var renderer in module.GetComponentsInChildren<Renderer>(true))
                {
                    switch (renderer.name)
                    {
                        case "Lamp":
                            renderer.sharedMaterial = amber;
                            break;
                        case "Lamp housing":
                            renderer.sharedMaterial = darkMetal;
                            break;
                        case "Train carriage":
                            renderer.sharedMaterial = creamEnamel;
                            break;
                        case "Train teal skirt":
                        case "Train roof teal trim":
                        case "Door":
                            renderer.sharedMaterial = tealEnamel;
                            break;
                        case "Door handle":
                        case "Door lower trim":
                        case "Bench seat":
                        case "Bench outer frame":
                            renderer.sharedMaterial = chrome;
                            break;
                        case "Window trim":
                            renderer.sharedMaterial = darkMetal;
                            break;
                        case "Train window":
                        case "Door glass":
                            renderer.sharedMaterial = window;
                            break;
                        case "Column":
                        case "Arch segment":
                            renderer.sharedMaterial = stoneRib;
                            if (renderer.name == "Arch segment")
                                renderer.transform.localScale = new Vector3(1.45f, 1, 1.55f);
                            break;
                        case "Column base":
                            renderer.sharedMaterial = tealTile;
                            break;
                        case "Ceiling side neon":
                            renderer.sharedMaterial = magenta;
                            break;
                    }
                }
                foreach (var light in module.GetComponentsInChildren<Light>(true))
                {
                    if (light.name == "Warm ceiling pool")
                    {
                        light.color = C("ffbf82");
                        light.intensity = 2.6f;
                        light.range = 12.5f;
                        light.spotAngle = 107f;
                    }
                    if (light.name == "Warm station fill")
                    {
                        light.color = C("ffc894");
                        light.intensity = 1.05f;
                    }
                }
                Box(details, "Train brushed waist trim", new Vector3(-3.537f, 1.48f, 0), new Vector3(.035f, .045f, 11.48f), chrome);
                Box(details, "Train lower rocker seam", new Vector3(-3.582f, .29f, 0), new Vector3(.045f, .045f, 11.48f), darkMetal);
                Box(details, "Train upper drip trim", new Vector3(-3.556f, 2.76f, 0), new Vector3(.037f, .06f, 11.43f), chrome);
                foreach (float z in new[] { -5.62f, 5.62f })
                    Box(details, "Carriage panel seam", new Vector3(-3.61f, 1.83f, z), new Vector3(.046f, 2.72f, .045f), darkMetal);
                Box(details, "Ceiling left light channel", new Vector3(-3.72f, 5.16f, 0), new Vector3(.145f, .11f, 11.88f), darkMetal);
                Box(details, "Ceiling side neon", new Vector3(-3.71f, 5.08f, 0), new Vector3(.082f, .062f, 11.68f), magenta);
                Box(details, "Column stone capital", new Vector3(3.6f, 4.95f, 1), new Vector3(.53f, .14f, .68f), stoneRib);
                Box(details, "Column toe molding", new Vector3(3.6f, .15f, 1), new Vector3(.54f, .17f, .66f), darkMetal);

                AddFloorGlow(details, reflection);
            }

            foreach (var item in view.courseObjects)
            {
                foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name == "Chip") renderer.sharedMaterial = cyan;
                var entrance = item.Find("Low opening entrance marker");
                if (!entrance) continue;
                foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.name.StartsWith("Tunnel roof panel", StringComparison.Ordinal) ||
                        renderer.name == "Service gate fascia" || renderer.name == "Tunnel side cladding" ||
                        renderer.name == "Jamb") renderer.sharedMaterial = darkMetal;
                    if (renderer.name == "Jamb foot" || renderer.name == "Opening edge") renderer.sharedMaterial = safetyGold;
                    if (renderer.name == "Recessed guide lamp") renderer.sharedMaterial = amberRecess;
                }
                var details = RebuildDetails(entrance);
                var label = entrance.GetComponentInChildren<TextMesh>(true);
                if (!label) continue;
                label.fontStyle = FontStyle.Bold;
                label.color = C("ffecd0");
                label.text = item.name.StartsWith("Tunnel", StringComparison.Ordinal) ? "ALT TÜNEL" : "EĞİL";
                label.characterSize = .051f;
                label.transform.localPosition = new Vector3(.08f, 0, -.057f);
                var sign = label.transform.parent;
                Assign(sign.Find("Sign case"), darkMetal);
                for (int side = -1; side <= 1; side += 2)
                    Box(details, "Amber down arrow", sign.localPosition + new Vector3(-.44f + side * .035f, 0, -.065f),
                        new Vector3(.095f, .023f, .012f), safetyGold).localRotation = Quaternion.Euler(0, 0, 35 * side);
                foreach (float x in new[] { -.82f, .82f })
                    Box(details, "Portal recessed marker", new Vector3(x, sign.localPosition.y - .29f, -.051f), new Vector3(.06f, .09f, .035f), amberRecess);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C("b4a2a5");
            RenderSettings.ambientEquatorColor = C("a6938a");
            RenderSettings.ambientGroundColor = C("756473");
            RenderSettings.ambientIntensity = .92f;
            RenderSettings.fogColor = C("9a8690");
            RenderSettings.fogStartDistance = 46;
            RenderSettings.fogEndDistance = 138;
            var stationKey = GameObject.Find("Station daylight");
            if (stationKey && stationKey.TryGetComponent<Light>(out var sun))
            {
                sun.intensity = .60f;
                sun.color = C("ffe3c0");
                sun.shadowStrength = .54f;
            }
            AssetDatabase.SaveAssets();
        }

        static Color StoneTile(int x, int y)
        {
            int tileX = x / 128, tileY = y / 128;
            int u = x % 128, v = y % 128;
            float edge = Mathf.Min(Mathf.Min(u, 127 - u), Mathf.Min(v, 127 - v));
            float grain = Mathf.PerlinNoise(x * .055f, y * .055f) - .5f;
            float veins = Mathf.PerlinNoise(x * .021f + y * .011f, y * .073f) - .5f;
            var shade = C((tileX + tileY) % 2 == 0 ? "baa49d" : "c1aca4");
            if (edge == 0) return C("8b787b");
            float detail = grain * .035f + veins * .029f + (edge < 3 ? .018f : 0);
            return shade + new Color(detail, detail, detail, 0);
        }

        static Color CeramicTile(int x, int y, Color main, Color grout)
        {
            int u = x % 64, v = y % 64;
            int edge = Mathf.Min(Mathf.Min(u, 63 - u), Mathf.Min(v, 63 - v));
            if (edge == 0) return grout;
            float gain = .96f + Mathf.PerlinNoise(x * .074f, y * .073f) * .07f + (edge == 1 ? .06f : 0);
            return new Color(main.r * gain, main.g * gain, main.b * gain, 1);
        }

        static Color VaultPanel(int x, int y)
        {
            float value = .94f + (Mathf.PerlinNoise(x * .036f, y * .043f) - .5f) * .043f;
            if (x % 64 < 2 || y % 64 < 2) value *= .78f;
            return new Color(value, value, value, 1);
        }

        static Color TrainCabin(int x, int y)
        {
            // The +X face of the rounded window maps U from bottom to top.
            float h = x / 127f, across = y / 255f;
            var warm = Color.Lerp(C("4c403b"), C("e7a759"), Mathf.SmoothStep(.14f, .96f, h));
            if (h < .36f)
            {
                float seat = Mathf.Repeat(across * 3, 1);
                warm = Color.Lerp(C("236b71"), C("44817d"), Mathf.Sin(seat * Mathf.PI) * .68f);
                if (seat < .04f) warm *= .70f;
            }
            if (h > .84f && h < .90f) warm = C("ffdd96");
            float pole = Mathf.Min(Mathf.Abs(across - .24f), Mathf.Abs(across - .77f));
            if (pole < .013f && h > .20f && h < .93f)
                warm = Color.Lerp(C("a36837"), C("ffd59c"), 1 - pole / .013f);
            float border = Mathf.Min(Mathf.Min(h, 1 - h), Mathf.Min(across, 1 - across));
            warm = Color.Lerp(C("283341"), warm, Mathf.SmoothStep(0, 1, border / .065f));
            float glare = Mathf.Clamp01(1 - Mathf.Abs(across - .13f - h * .13f) / .066f) * .18f;
            warm = Color.Lerp(warm, C("c1cac7"), glare);
            warm.a = 1;
            return warm;
        }

        static Material FloorGlow()
        {
            var glow = Texture("Warm floor light and reflection", 128, 128, (x, y) =>
            {
                float u = (x + .5f) / 64 - 1, v = (y + .5f) / 64 - 1;
                float falloff = Mathf.Pow(Mathf.Clamp01(1 - u * u - v * v), 2);
                float core = Mathf.Pow(Mathf.Clamp01(1 - u * u * 8 - v * v * 2), 3);
                float grain = .76f + .24f * Mathf.PerlinNoise(x * .45f, y * .11f);
                return new Color(1, .63f + core * .14f, .37f + core * .15f, (falloff * .16f + core * .20f) * grain);
            }, TextureWrapMode.Clamp);
            const string file = Folder + "Warm floor light.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!material)
            {
                material = new Material(Shader.Find("Unlit/Transparent"));
                AssetDatabase.CreateAsset(material, file);
            }
            material.mainTexture = glow;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void AddFloorGlow(Transform parent, Material material)
        {
            var patch = GameObject.CreatePrimitive(PrimitiveType.Quad);
            patch.name = "Soft lamp reflection on floor";
            patch.transform.SetParent(parent, false);
            patch.transform.localPosition = new Vector3(.10f, .005f, .12f);
            patch.transform.localRotation = Quaternion.Euler(90, 0, 0);
            patch.transform.localScale = new Vector3(6.45f, 10.6f, 1);
            var renderer = patch.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Object.DestroyImmediate(patch.GetComponent<Collider>());
        }

        static Transform RebuildDetails(Transform parent)
        {
            var previous = parent.Find(Details);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var detail = new GameObject(Details).transform;
            detail.SetParent(parent, false);
            return detail;
        }

        static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.name = name;
            var transform = shape.transform;
            transform.SetParent(parent, false);
            transform.localPosition = position;
            transform.localScale = size;
            var renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            return transform;
        }

        static void Assign(Transform target, Material material)
        {
            if (target && target.TryGetComponent<Renderer>(out var renderer))
                renderer.sharedMaterial = material;
        }

        static Material Surface(string name, string hex, float smoothness, float metallic = 0, float emission = 0)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = C(hex);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (emission > 0) Emission(material, C(hex).linear * emission);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Emission(Material material, Color light)
        {
            material.SetColor("_EmissionColor", light);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }

        static Texture2D Texture(string name, int width, int height, Func<int, int, Color> pixel, TextureWrapMode wrap)
        {
            string path = Folder + name + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture) return texture;
            var generated = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel(x, y);
            generated.SetPixels(pixels);
            generated.Apply();
            File.WriteAllBytes(path, generated.EncodeToPNG());
            Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = wrap;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = wrap == TextureWrapMode.Repeat ? 8 : 2;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }
    }
}
