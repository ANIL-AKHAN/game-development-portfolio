using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroNeonStation
    {
        const string Folder = "Assets/MetroDrift/Art/NeonStation/";
        const string ModuleArt = "NEON — tunnel module";
        const string RouteArt = "NEON — route edges";

        public static void Apply(MetroPresentation view)
        {
            EnsureFolder();
            Transform station = view.stationModules[0].parent;
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            foreach (var light in station.GetComponentsInChildren<Light>(true))
                light.enabled = false;
            foreach (var probe in station.GetComponentsInChildren<ReflectionProbe>(true))
                probe.enabled = false;
            foreach (var module in view.stationModules)
                BuildModule(module);
            StyleRoute(view);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ColorOf("514176");
            RenderSettings.ambientEquatorColor = ColorOf("3f315c");
            RenderSettings.ambientGroundColor = ColorOf("27203b");
            RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ColorOf("08051b");
            RenderSettings.fogStartDistance = 45;
            RenderSettings.fogEndDistance = 145;
            var daylight = GameObject.Find("Station daylight");
            if (daylight && daylight.TryGetComponent<Light>(out var key))
            {
                key.color = ColorOf("c6d8ff");
                key.intensity = .83f;
                key.shadowStrength = .65f;
            }
            AssetDatabase.SaveAssets();
        }

        public static void StyleRoute(MetroPresentation view)
        {
            EnsureFolder();
            var route = AssetDatabase.LoadAssetAtPath<MetroRoute>("Assets/MetroDrift/Settings/StationRoute.asset");
            var dark = Surface("Obstacle graphite", "28223e", .46f, .35f);
            var gold = Surface("Warning gold", "ffbe37", .42f, .15f, .25f);
            var black = Surface("Warning black", "15101f", .28f, 0);
            var magenta = Surface("Magenta tube", "ff21c9", .48f, .15f, 2.1f);
            var cyan = Surface("Cyan tube", "22eafa", .48f, .15f, 2.1f);
            var ramp = Surface("Ramp purple alloy", "3f2b5d", .62f, .40f);
            for (int i = 0; i < view.courseObjects.Length && i < route.items.Count; i++)
            {
                var root = view.courseObjects[i];
                var item = route.items[i];
                var descendants = root.GetComponentsInChildren<Transform>(true);
                for (int child = descendants.Length - 1; child >= 0; child--)
                    if (descendants[child].name == RouteArt)
                        Object.DestroyImmediate(descendants[child].gameObject);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    string name = renderer.name;
                    if (item.kind == ItemKind.Coin) renderer.sharedMaterial = cyan;
                    else if (name.Contains("Warning") || name.Contains("warning") || name == "Safety marking")
                    {
                        bool yellow = renderer.sharedMaterial && renderer.sharedMaterial.color.r > .5f;
                        renderer.sharedMaterial = yellow ? gold : black;
                    }
                    else if (name == "Opening edge" || name == "Barrier bar" || name == "Diagonal warning")
                        renderer.sharedMaterial = gold;
                    else if (item.kind == ItemKind.Platform) renderer.sharedMaterial = ramp;
                    else if (!renderer.GetComponent<TextMesh>()) renderer.sharedMaterial = dark;
                }
                if (item.kind == ItemKind.Coin || item.kind == ItemKind.Power) continue;
                var art = Group(RouteArt, root);
                var lines = new Geometry();
                if (item.kind == ItemKind.Platform)
                {
                    float height = item.height * view.heightScale;
                    float slopeLength = item.ramp * view.distanceScale;
                    float end = item.length * view.distanceScale;
                    foreach (float x in new[] { -.79f, .79f })
                    {
                        lines.Beam(new Vector3(x, .028f, 0), new Vector3(x, height + .028f, slopeLength), .035f);
                        lines.Beam(new Vector3(x, height + .028f, slopeLength), new Vector3(x, height + .028f, end), .035f);
                    }
                    // Raised chevrons indicate an ascending surface from the approaching camera.
                    float z = Mathf.Min(slopeLength * .68f, 6);
                    for (int arrow = 0; arrow < 2; arrow++)
                    {
                        float at = z + arrow * .40f;
                        float y = height * at / slopeLength + .040f;
                        lines.Beam(new Vector3(-.28f, y - .12f * height / slopeLength, at - .12f),
                                   new Vector3(0, y + .12f * height / slopeLength, at + .12f), .035f);
                        lines.Beam(new Vector3(0, y + .12f * height / slopeLength, at + .12f),
                                   new Vector3(.28f, y - .12f * height / slopeLength, at - .12f), .035f);
                    }
                    lines.Save(art, "Neon ramp edge", cyan, "Ramp-" + i);
                }
                else if (item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead)
                {
                    float top = item.y * view.heightScale + item.height * view.heightScale;
                    foreach (float x in new[] { -.86f, .86f })
                    {
                        lines.Beam(new Vector3(x, .06f, -.07f), new Vector3(x, top - .07f, -.07f), .034f);
                        lines.Beam(new Vector3(x, top - .07f, -.07f), new Vector3(x * .82f, top + .15f, -.07f), .034f);
                    }
                    lines.Beam(new Vector3(-.705f, top + .15f, -.07f), new Vector3(.705f, top + .15f, -.07f), .034f);
                    lines.Save(art, "Neon low opening frame", magenta, "Tunnel-" + i);
                    var entrance = root.Find("Low opening entrance marker");
                    if (entrance)
                    {
                        art.SetParent(entrance, false);
                        foreach (var label in entrance.GetComponentsInChildren<TextMesh>(true))
                        {
                            label.text = "EĞİL";
                            label.color = Color.white;
                        }
                    }
                }
                else if (item.kind == ItemKind.Block)
                {
                    float h = item.height * view.heightScale;
                    lines.Rectangle(-.67f, .67f, .02f, h, -.36f, .034f);
                    lines.Beam(new Vector3(-.65f, .03f, -.36f), new Vector3(.65f, h, -.36f), .016f);
                    lines.Beam(new Vector3(.65f, .03f, -.36f), new Vector3(-.65f, h, -.36f), .016f);
                    lines.Save(art, "Neon tall obstacle frame", magenta, "Block-" + i);
                }
                else
                {
                    lines.Beam(new Vector3(-.69f, .055f, -.20f), new Vector3(.69f, .055f, -.20f), .026f);
                    lines.Save(art, "Neon obstacle base", magenta, "Obstacle-" + i);
                }
            }
            AssetDatabase.SaveAssets();
        }

        static void BuildModule(Transform module)
        {
            var old = module.Find(ModuleArt);
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = Group(ModuleArt, module);
            var floor = Surface("Violet grid floor", "ffffff", .72f, .42f);
            floor.mainTexture = GridTexture();
            floor.mainTextureScale = new Vector2(12, 8);
            floor.SetTexture("_EmissionMap", floor.mainTexture);
            floor.SetColor("_EmissionColor", new Color(.17f, .16f, .34f));
            floor.EnableKeyword("_EMISSION");
            var body = Surface("Arch blue alloy", "221b63", .45f, .40f);
            var cyan = Surface("Cyan tube", "22eafa", .48f, .15f, 2.1f);
            var magenta = Surface("Magenta tube", "ff21c9", .48f, .15f, 2.1f);
            var rail = Surface("Rail violet alloy", "49456c", .58f, .57f);
            var purple = Surface("Grid purple tube", "825ee3", .42f, .1f, .7f);
            var geometry = new Geometry();
            geometry.Box(new Vector3(0, -.045f, 0), new Vector3(8.5f, .08f, 12));
            geometry.Save(root, "Neon grid platform", floor, "Floor");
            var archBody = new Geometry();
            var cyanEdges = new Geometry();
            var pinkEdges = new Geometry();
            var railMesh = new Geometry();
            var gridEdges = new Geometry();
            var points = new[] {
                new Vector3(-4.45f, .08f, 0), new Vector3(-4.45f, 4.3f, 0),
                new Vector3(-3.48f, 5.72f, 0), new Vector3(-2.05f, 6.61f, 0),
                new Vector3(0, 6.98f, 0), new Vector3(2.05f, 6.61f, 0),
                new Vector3(3.48f, 5.72f, 0), new Vector3(4.45f, 4.3f, 0),
                new Vector3(4.45f, .08f, 0)
            };
            for (int arch = 0; arch < 2; arch++)
            {
                float z = arch * 6 - 3;
                var neon = arch == 0 ? pinkEdges : cyanEdges;
                for (int i = 0; i < points.Length - 1; i++)
                {
                    Vector3 a = points[i] + Vector3.forward * z, b = points[i + 1] + Vector3.forward * z;
                    archBody.Beam(a, b, .22f);
                    neon.Beam(a + Vector3.back * .14f, b + Vector3.back * .14f, .04f);
                }
            }
            foreach (float x in new[] { -3.67f, -.936f, .936f, 3.67f })
            {
                var neon = x < 0 ? cyanEdges : pinkEdges;
                neon.Beam(new Vector3(x, .025f, -6), new Vector3(x, .025f, 6), .031f);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 3.91f;
                for (int y = 0; y < 3; y++)
                    railMesh.Beam(new Vector3(x, .43f + y * .33f, -6), new Vector3(x, .43f + y * .33f, 6), .025f);
                foreach (float z in new[] { -5.8f, 0, 5.8f })
                {
                    railMesh.Beam(new Vector3(x, .02f, z), new Vector3(x, 1.22f, z), .035f);
                    var neon = side < 0 ? cyanEdges : pinkEdges;
                    neon.Beam(new Vector3(side * 4.08f, .05f, z), new Vector3(side * 4.08f, 3.9f, z), .026f);
                }
                gridEdges.Beam(new Vector3(side * 4.2f, .017f, -6), new Vector3(side * 4.2f, .017f, 6), .013f);
            }
            archBody.Save(root, "Neon arch alloy", body, "ArchBody");
            cyanEdges.Save(root, "Neon arch cyan", cyan, "Cyan");
            pinkEdges.Save(root, "Neon arch magenta", magenta, "Magenta");
            railMesh.Save(root, "Neon guardrail", rail, "Rail");
            gridEdges.Save(root, "Neon shoulder grid", purple, "Shoulder");
            AddReflection(root, -2.5f, "Cyan floor reflection", "1ed6ef");
            AddReflection(root, 2.5f, "Magenta floor reflection", "e521b7");
        }

        static void AddReflection(Transform parent, float x, string name, string color)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Unlit/Transparent"));
                material.mainTexture = ReflectionTexture(name, ColorOf(color));
                AssetDatabase.CreateAsset(material, path);
            }
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(x, .004f, 0);
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
            quad.transform.localScale = new Vector3(1.95f, 11.9f, 1);
            quad.GetComponent<Renderer>().sharedMaterial = material;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
        }

        static Texture2D GridTexture()
        {
            return Texture("Violet wire grid", 256, (x, y) =>
            {
                float edge = Mathf.Min(Mathf.Min(x, 255 - x), Mathf.Min(y, 255 - y));
                float grain = (Mathf.PerlinNoise(x * .055f, y * .045f) - .5f) * .025f;
                var color = ColorOf("17102f") + new Color(grain, grain, grain, 0);
                if (edge < 1) color = ColorOf("584795");
                if (x < 3 && y < 3) color = ColorOf("8c8cdb");
                return color;
            }, TextureWrapMode.Repeat);
        }

        static Texture2D ReflectionTexture(string name, Color tint)
        {
            return Texture(name, 128, (x, y) =>
            {
                float u = (x + .5f) / 64f - 1, v = (y + .5f) / 64f - 1;
                float alpha = Mathf.Pow(Mathf.Clamp01(1 - u * u), 3) *
                              Mathf.Pow(Mathf.Clamp01(1 - v * v), .7f) * .20f;
                tint.a = alpha * (.68f + .32f * Mathf.PerlinNoise(x * .12f, y * .32f));
                return tint;
            }, TextureWrapMode.Clamp);
        }

        static Texture2D Texture(string name, int resolution, Func<int, int, Color> pixel, TextureWrapMode wrap)
        {
            string path = Folder + name + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture) return texture;
            texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            var pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++)
                for (int x = 0; x < resolution; x++)
                    pixels[y * resolution + x] = pixel(x, y);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = wrap;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Surface(string name, string hex, float smooth, float metal, float emission = 0)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = ColorOf(hex);
            material.SetFloat("_Glossiness", smooth);
            material.SetFloat("_Metallic", metal);
            if (emission > 0)
            {
                material.SetColor("_EmissionColor", ColorOf(hex).linear * emission);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Transform Group(string name, Transform parent)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        static void EnsureFolder()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }

        sealed class Geometry
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> triangles = new List<int>();
            readonly List<Vector2> uv = new List<Vector2>();

            public void Beam(Vector3 start, Vector3 end, float width)
            {
                Vector3 delta = end - start;
                Box((start + end) * .5f, new Vector3(width, width, delta.magnitude),
                    Quaternion.LookRotation(delta));
            }

            public void Rectangle(float left, float right, float bottom, float top, float z, float width)
            {
                Beam(new Vector3(left, bottom, z), new Vector3(left, top, z), width);
                Beam(new Vector3(right, bottom, z), new Vector3(right, top, z), width);
                Beam(new Vector3(left, top, z), new Vector3(right, top, z), width);
                Beam(new Vector3(left, bottom, z), new Vector3(right, bottom, z), width);
            }

            public void Box(Vector3 center, Vector3 size)
            {
                Box(center, size, Quaternion.identity);
            }

            void Box(Vector3 center, Vector3 size, Quaternion rotation)
            {
                Vector3 half = size * .5f;
                Vector3[] corners = {
                    new Vector3(-half.x, -half.y, -half.z), new Vector3(half.x, -half.y, -half.z),
                    new Vector3(half.x, half.y, -half.z), new Vector3(-half.x, half.y, -half.z),
                    new Vector3(-half.x, -half.y, half.z), new Vector3(half.x, -half.y, half.z),
                    new Vector3(half.x, half.y, half.z), new Vector3(-half.x, half.y, half.z)
                };
                int[] faces = { 0,3,2,1, 5,6,7,4, 4,7,3,0, 1,2,6,5, 3,7,6,2, 4,0,1,5 };
                for (int face = 0; face < 6; face++)
                {
                    int first = vertices.Count;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        vertices.Add(center + rotation * corners[faces[face * 4 + corner]]);
                        uv.Add(new Vector2(corner == 1 || corner == 2 ? 1 : 0, corner >= 2 ? 1 : 0));
                    }
                    triangles.AddRange(new[] { first, first+1, first+2, first, first+2, first+3 });
                }
            }

            public void Save(Transform parent, string name, Material material, string key)
            {
                if (vertices.Count == 0) return;
                string path = Folder + key + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh)
                {
                    mesh = new Mesh { name = name };
                    AssetDatabase.CreateAsset(mesh, path);
                }
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var target = Group(name, parent);
                target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = target.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
