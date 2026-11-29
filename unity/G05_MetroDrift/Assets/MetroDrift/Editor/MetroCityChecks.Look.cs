using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static void LookScene(MetroGame game)
        {
            var view = game.presentation; var camera = view.followCamera;
            float aspect = camera.aspect, fov = camera.fieldOfView;
            string directory = Path.Combine(Path.GetTempPath(), "MetroDrift-P1-Look-" + Guid.NewGuid().ToString("N"));
            var scenePath = MetroProjectSetup.ScenePath;
            byte[] sceneBefore = File.ReadAllBytes(scenePath);
            var cityMaterials = view.rider.GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).Where(material => material &&
                    AssetDatabase.GetAssetPath(material).StartsWith(MetroCityLookSetup.Folder, StringComparison.Ordinal)).Distinct().ToArray();
            var originalMaterials = cityMaterials.ToDictionary(material => material, material => EditorJsonUtility.ToJson(material));
            try
            {
                game.Product.UseTestStore(directory, "{\"wallet\":5000,\"best\":11}"); game.Product.OpenHome();
                Fresh(game); Advance(game, 120, 120);
                var skin = MetroGhostController.FindSkin(view);
                Check(cityMaterials.Length >= 5 && skin && skin.bones.Length == 13,
                    "P1 selected B uses saved CityLook material assets on the actual original13-bone character/board");
                var sourceSkin = skin.sharedMaterials.Where(material => material.name.Contains("Skin_Warm") || material.name.Contains("Hair_Chestnut")).ToArray();
                Check(sourceSkin.Length >= 2 && sourceSkin.All(material => !AssetDatabase.GetAssetPath(material).StartsWith(MetroCityLookSetup.Folder, StringComparison.Ordinal)),
                    "P1 selected B preserves approved skin/hair original material assets");
                camera.aspect = 9f / 19.5f;
                view.Sync(game.Run);
                VisibleBounds(view);
                CaptureHud(game, "p1-look-B-gameplay.png");
                Inspection(game, "p1-look-B-rider-quarter.png", () =>
                {
                    var center = view.rider.position + Vector3.up * 1.1f;
                    camera.fieldOfView = 43;
                    camera.transform.position = center + new Vector3(1.35f, .30f, 3.55f); camera.transform.LookAt(center);
                });
                Inspection(game, "p1-look-B-face-quarter.png", () =>
                {
                    var head = skin.bones.Single(bone => bone.name == "Head");
                    var center = head.position + Vector3.up * .11f;
                    camera.transform.position = center + view.rider.forward * .85f + view.rider.right * .55f + Vector3.up * .035f;
                    camera.transform.LookAt(center);
                });
                int vertices = view.board.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh && filter.GetComponent<Renderer>() && filter.GetComponent<Renderer>().enabled && filter.gameObject.activeInHierarchy)
                    .Sum(filter => filter.sharedMesh.vertexCount);
                Check(vertices > 1000, "P1 board closeup uses actual approved visible high-detail PULSE C mesh, vertices=" + vertices);
                Inspection(game, "p1-look-B-board-closeup.png", () =>
                {
                    camera.fieldOfView = 40;
                    camera.transform.position = view.board.position + new Vector3(1.25f, .82f, -1.65f);
                    camera.transform.LookAt(view.board.position + Vector3.up * .02f);
                });
                game.EndProductRun();
                Checks.AddRange(MetroStreetChecks.S4Scene(game, name => CaptureHud(game, "p1-look-B-" + name)));
                Checks.AddRange(MetroStreetChecks.WardrobeScene(game, name => CaptureHud(game, "p1-look-B-" + name)));
                Check(originalMaterials.All(pair => EditorJsonUtility.ToJson(pair.Key) == pair.Value),
                    "P1 scene, environments and all wardrobe previews do not mutate saved CityLook source materials");
                Check(File.ReadAllBytes(scenePath).SequenceEqual(sceneBefore),
                    "P1 focused Play Mode visual acceptance does not save or alter the authored scene file");
            }
            finally
            {
                camera.aspect = aspect; camera.fieldOfView = fov;
                game.Product.RestoreDefaultStore(); game.StartRun();
            }
        }

        static void Inspection(MetroGame game, string name, Action position)
        {
            var camera = game.presentation.followCamera;
            Vector3 originalPosition = camera.transform.position; Quaternion originalRotation = camera.transform.rotation;
            float originalFov = camera.fieldOfView;
            var canvas = game.safeArea.GetComponentInParent<Canvas>(); bool enabled = canvas.enabled;
            try { canvas.enabled = false; position(); Capture(camera, name); }
            finally
            {
                canvas.enabled = enabled; camera.fieldOfView = originalFov;
                camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
            }
        }
        static void CaptureHud(MetroGame game, string name)
        {
            game.presentation.Sync(game.Run); game.SyncGhostAfterPresentation(); game.SendMessage("UpdateUI");
            var camera = game.presentation.followCamera;
            var canvas = game.safeArea.GetComponentInParent<Canvas>();
            RenderMode previousMode = canvas.renderMode; Camera previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f;
                Canvas.ForceUpdateCanvases(); Capture(camera, name);
            }
            finally { canvas.renderMode = previousMode; canvas.worldCamera = previousCamera; canvas.planeDistance = previousDistance; }
        }
    }
}
