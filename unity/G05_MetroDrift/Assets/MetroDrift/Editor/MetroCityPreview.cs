using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Material direction preview only. It does not implement P1 or save the scene.
    [InitializeOnLoad]
    public static class MetroCityPreview
    {
        const string Key = "MetroDrift.QA.CityMaterialPreview";
        static double began;
        static bool capturing;
        static readonly List<string> Checks = new List<string>();
        static readonly List<string> Images = new List<string>();
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "QA"));

        [Serializable] sealed class Report
        {
            public string utc, unityVersion, scope;
            public bool success;
            public string[] checks, images, errors;
        }

        static MetroCityPreview()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.delayCall += Attach;
        }

        public static void Run()
        {
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            EditorApplication.EnterPlaymode();
            Attach();
        }

        static void Attach()
        {
            began = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (capturing) return;
            if (EditorApplication.timeSinceStartup - began > 90)
            { Finish(new TimeoutException("City material preview Play Mode startup timed out")); return; }
            if (!EditorApplication.isPlaying) return;
            var game = Object.FindAnyObjectByType<MetroGame>();
            if (!game || !game.presentation || !game.presentation.followCamera) return;
            capturing = true;
            try { Capture(game); Finish(null); }
            catch (Exception exception) { Finish(exception); }
        }

        static void Capture(MetroGame game)
        {
            Checks.Clear(); Images.Clear();
            game.QaMode = true;
            game.StartRun();
            for (int i = 0; i < 1000 && game.Run.Distance < 12 && game.Run.Phase == RunPhase.Running; i++)
                game.Advance(1f / 120);
            Require(game.Run.Phase == RunPhase.Running && game.Run.Grounded && game.Run.Y < .01f,
                "Preview uses an actual grounded normal run at12m, not an airborne concept pose");
            if (Application.isBatchMode) Require(AudioListener.volume == 0, "Preview preserves batch-only speaker mute");
            var view = game.presentation;
            view.Sync(game.Run);
            var camera = view.followCamera;
            var originalPosition = camera.transform.position;
            var originalRotation = camera.transform.rotation;
            float originalAspect = camera.aspect, originalFov = camera.fieldOfView;
            var renderers = view.rider.GetComponentsInChildren<Renderer>(true);
            var originals = renderers.ToDictionary(renderer => renderer, renderer => renderer.sharedMaterials);
            var sourceJson = originals.Values.SelectMany(materials => materials).Where(material => material)
                .Distinct().ToDictionary(material => material, material => EditorJsonUtility.ToJson(material));
            try
            {
                foreach (string direction in new[] { "A", "B" })
                {
                    var clones = new Dictionary<Material, Material>();
                    try
                    {
                        foreach (var pair in originals)
                        {
                            pair.Key.sharedMaterials = pair.Value.Select(material =>
                            {
                                if (!material) return null;
                                if (!clones.TryGetValue(material, out var clone))
                                {
                                    clone = new Material(material) { name = material.name + " preview " + direction,
                                        hideFlags = HideFlags.HideAndDontSave };
                                    Tune(clone, material.name, direction == "A");
                                    clones.Add(material, clone);
                                }
                                return clone;
                            }).ToArray();
                        }
                        camera.aspect = 390f / 844;
                        camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
                        camera.fieldOfView = originalFov;
                        Render(camera, "p1-preview-" + direction + "-gameplay.png");
                        var bounds = new Bounds(view.rider.position + Vector3.up, Vector3.one * .01f);
                        foreach (var renderer in renderers)
                            if (renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.transform != view.shield)
                                bounds.Encapsulate(renderer.bounds);
                        var target = bounds.center;
                        camera.fieldOfView = 43;
                        // Stay inside the corridor; same position and pose in both directions.
                        camera.transform.position = target + new Vector3(1.35f, .30f, 3.55f);
                        camera.transform.LookAt(target);
                        Render(camera, "p1-preview-" + direction + "-quarter.png");
                    }
                    finally
                    {
                        foreach (var pair in originals) if (pair.Key) pair.Key.sharedMaterials = pair.Value;
                        foreach (var clone in clones.Values) Object.DestroyImmediate(clone);
                    }
                }
                foreach (var pair in sourceJson)
                    Require(EditorJsonUtility.ToJson(pair.Key) == pair.Value,
                        "Original material remains unchanged: " + pair.Key.name);
                Require(!File.ReadAllBytes(Path.Combine(Output, Images[0])).SequenceEqual(
                    File.ReadAllBytes(Path.Combine(Output, Images[2]))), "A and B produce distinct real scene material images");
                Checks.Add("Identical rig, pose, light, camera, scene and skin/neon identity; no new geometry or animation is claimed");
                Checks.Add("Only temporary cloned materials; no scene/prefab/asset Save call and no player reward test");
            }
            finally
            {
                camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
                camera.aspect = originalAspect; camera.fieldOfView = originalFov;
            }
        }

        static void Tune(Material material, string name, bool detailed)
        {
            bool cloth = name.StartsWith("Jacket_", StringComparison.Ordinal) || name.StartsWith("Cargo_", StringComparison.Ordinal) ||
                         name.StartsWith("Cap_", StringComparison.Ordinal) || name.StartsWith("Shoes_", StringComparison.Ordinal);
            bool metal = name.IndexOf("Metal", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Carbon", StringComparison.OrdinalIgnoreCase) >= 0;
            if (cloth)
            {
                Set(material, "_BumpScale", detailed ? .42f : .06f);
                Set(material, "_Glossiness", detailed ? .13f : .38f);
                Set(material, "_RimStrength", detailed ? .52f : 1.02f);
                Set(material, "_RimPower", detailed ? 4.1f : 2.6f);
            }
            if (metal) { Set(material, "_Glossiness", detailed ? .64f : .42f); }
        }

        static void Set(Material material, string property, float value)
        { if (material.HasProperty(property)) material.SetFloat(property, value); }

        static void Render(Camera camera, string name)
        {
            const int width = 780, height = 1688;
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                camera.targetTexture = rt;
                camera.Render(); RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                var pixels = texture.GetPixels32();
                int min = 255, max = 0;
                for (int i = 0; i < pixels.Length; i += 131)
                { min = Math.Min(min, pixels[i].r); max = Math.Max(max, pixels[i].r); }
                Require(max - min > 30, "Nonblank real render " + name);
                Directory.CreateDirectory(Output); File.WriteAllBytes(Path.Combine(Output, name), texture.EncodeToPNG());
                Images.Add(name);
            }
            finally
            {
                camera.targetTexture = previous; RenderTexture.active = active;
                rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(texture);
            }
        }

        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); Checks.Add(message); }

        static void Finish(Exception exception)
        {
            SessionState.SetBool(Key, false); EditorApplication.update -= Tick;
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output, "p1-preview-results.json"), JsonUtility.ToJson(new Report
            {
                utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                scope = "Real scene material direction A/B only; not completedP1, not physical device acceptance",
                success = exception == null, checks = Checks.ToArray(), images = Images.ToArray(),
                errors = exception == null ? Array.Empty<string>() : new[] { exception.ToString() }
            }, true));
            if (exception != null) Debug.LogException(exception);
            if (Application.isBatchMode) EditorApplication.Exit(exception == null ? 0 : 1);
            else if (exception != null) throw exception;
        }
    }
}
