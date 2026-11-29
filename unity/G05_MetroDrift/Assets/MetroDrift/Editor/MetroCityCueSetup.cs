using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Author once on existing route templates; pooled copies share the same meshes.
    public static class MetroCityCueSetup
    {
        public const string Folder = "Assets/MetroDrift/Art/CityCues/";
        public const string CueName = "Route action cue";

        [MenuItem("Metro Drift/Art/Apply geometric route action cues")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game = Object.FindAnyObjectByType<MetroGame>();
            if (!game || !game.presentation || !game.route)
                throw new InvalidOperationException("Existing MetroStation scene and saved route are required");
            Apply(game.presentation, game.route);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Apply(MetroPresentation view, MetroRoute route)
        {
            if (!view || !route || view.courseObjects == null || view.courseObjects.Length != route.items.Count)
                throw new InvalidOperationException("Action cues require the saved route/template one-to-one mapping");
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            Mesh jump = SaveMesh(BuildGlyph(false), "City jump chevrons");
            Mesh duck = SaveMesh(BuildGlyph(true), "City duck arch");
            var backing = new Geometry(); backing.Box(Vector3.zero, new Vector3(.92f, .72f, .035f));
            Mesh plate = SaveMesh(backing.Finish("City cue contrast plate"), "City cue contrast plate");
            Material glow = CopyMaterial("Cyan tube", "City action cyan");
            Material dark = CopyMaterial("Warning black", "City action backing");
            if (dark.HasProperty("_EmissionColor")) dark.SetColor("_EmissionColor", Color.black);
            dark.DisableKeyword("_EMISSION"); EditorUtility.SetDirty(dark);
            for (int i = 0; i < route.items.Count; i++)
            {
                var root = view.courseObjects[i];
                if (!root) throw new InvalidOperationException("Missing saved route template " + i);
                var previous = root.Find(CueName);
                if (previous) Object.DestroyImmediate(previous.gameObject);
                ItemKind kind = route.items[i].kind;
                bool isJump = kind == ItemKind.Barrier || kind == ItemKind.LuggageCart;
                bool isDuck = kind == ItemKind.Tunnel || kind == ItemKind.Overhead;
                if (!isJump && !isDuck) continue;
                Bounds bounds = VisibleLocalBounds(root);
                var cue = new GameObject(CueName).transform; cue.SetParent(root, false);
                // A narrow sign immediately above the actual obstacle and in front of
                // its nearest visible surface. No hardcoded collision height is inferred.
                cue.localPosition = new Vector3(bounds.center.x, bounds.max.y + .40f, bounds.min.z - .065f);
                Part(cue, "Contrast plate", plate, dark, Vector3.forward * .045f);
                Part(cue, "Action silhouette", isDuck ? duck : jump, glow, Vector3.zero);
            }
        }

        static Bounds VisibleLocalBounds(Transform root)
        {
            bool found = false; Bounds bounds = default;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.GetComponent<TextMesh>()) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var source = filter.sharedMesh.bounds;
                Matrix4x4 matrix = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 p = matrix.MultiplyPoint3x4(source.center + Vector3.Scale(source.extents, new Vector3(x, y, z)));
                            if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; }
                            else bounds.Encapsulate(p);
                        }
            }
            if (!found) throw new InvalidOperationException("No visible source mesh for cue on " + root.name);
            return bounds;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false); part.transform.localPosition = position;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Mesh BuildGlyph(bool duck)
        {
            var geometry = new Geometry();
            float sign = duck ? -1 : 1;
            for (int row = 0; row < 2; row++)
            {
                float at = .10f - row * .22f;
                geometry.Beam(new Vector3(-.27f, sign * (at - .10f), 0), new Vector3(0, sign * (at + .10f), 0), .065f);
                geometry.Beam(new Vector3(0, sign * (at + .10f), 0), new Vector3(.27f, sign * (at - .10f), 0), .065f);
            }
            if (duck)
            {
                var points = new[] { new Vector3(-.37f,-.24f,0), new Vector3(-.37f,.16f,0),
                    new Vector3(-.23f,.29f,0), new Vector3(.23f,.29f,0),
                    new Vector3(.37f,.16f,0), new Vector3(.37f,-.24f,0) };
                for (int i = 0; i < points.Length - 1; i++) geometry.Beam(points[i], points[i + 1], .045f);
            }
            return geometry.Finish(duck ? "City duck arch" : "City jump chevrons");
        }

        static Material CopyMaterial(string sourceName, string name)
        {
            string path = Folder + name + ".mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/NeonStation/" + sourceName + ".mat");
            if (!source) throw new InvalidOperationException("Approved neon material missing: " + sourceName);
            Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!result) { result = new Material(source) { name = name }; AssetDatabase.CreateAsset(result, path); }
            else { EditorUtility.CopySerialized(source, result); result.name = name; EditorUtility.SetDirty(result); }
            return result;
        }
        static Mesh SaveMesh(Mesh generated, string name)
        {
            string path = Folder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            { EditorUtility.CopySerialized(generated, existing); Object.DestroyImmediate(generated); EditorUtility.SetDirty(existing); return existing; }
            AssetDatabase.CreateAsset(generated, path); return generated;
        }

        sealed class Geometry
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> triangles = new List<int>();
            static readonly int[] Faces = { 0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,
                3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5 };
            public void Beam(Vector3 from, Vector3 to, float width)
            {
                Vector3 delta = to - from;
                AddBox((from + to) * .5f, new Vector3(width, width, delta.magnitude), Quaternion.LookRotation(delta));
            }
            public void Box(Vector3 center, Vector3 size) => AddBox(center, size, Quaternion.identity);
            void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
            {
                int index = vertices.Count; Vector3 h = size * .5f;
                var corners = new[] { new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),
                    new Vector3(h.x,h.y,-h.z),new Vector3(-h.x,h.y,-h.z),
                    new Vector3(-h.x,-h.y,h.z),new Vector3(h.x,-h.y,h.z),
                    new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z) };
                foreach (var corner in corners) vertices.Add(center + rotation * corner);
                foreach (int vertex in Faces) triangles.Add(index + vertex);
            }
            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            }
        }
    }
}
