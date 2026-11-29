using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static readonly ItemKind[] CueKinds = { ItemKind.Barrier, ItemKind.LuggageCart, ItemKind.Tunnel, ItemKind.Overhead };
        static void FairnessScene(MetroGame game)
        {
            var source = game.route; var view = game.presentation; float aspect = view.followCamera.aspect;
            var route = Object.Instantiate(source); route.firstSpeed = route.secondSpeed = 18; route.accelerationAt = 0;
            string store = Path.Combine(Path.GetTempPath(), "MetroDrift-P2-Cues-" + Guid.NewGuid().ToString("N"));
            byte[] scene = File.ReadAllBytes(MetroProjectSetup.ScenePath);
            try
            {
                game.Product.UseTestStore(store, "{\"wallet\":31,\"best\":11}"); game.Product.OpenHome(); game.route = route;
                Mesh jumpMesh = null, duckMesh = null; Material commonMaterial = null;
                foreach (var kind in CueKinds)
                {
                    int template = source.items.FindIndex(item => item.kind == kind);
                    Require(template >= 0, "P2 exact saved hazard template missing " + kind);
                    var cue = view.courseObjects[template].Find("Route action cue");
                    Require(cue && cue.Find("Action silhouette") && cue.Find("Contrast plate"), "P2 saved geometric cue missing " + kind);
                    var filter = cue.Find("Action silhouette").GetComponent<MeshFilter>();
                    var renderer = cue.Find("Action silhouette").GetComponent<MeshRenderer>();
                    Require(filter && filter.sharedMesh && filter.sharedMesh.vertexCount > 2 && renderer && renderer.sharedMaterial,
                        "P2 cue is not real visible geometry " + kind);
                    Require(cue.GetComponentsInChildren<Collider>(true).Length == 0 && cue.GetComponentsInChildren<TextMesh>(true).Length == 0,
                        "P2 geometric cue adds a collider or compulsory text " + kind);
                    if (commonMaterial == null) commonMaterial = renderer.sharedMaterial;
                    Require(commonMaterial == renderer.sharedMaterial, "P2 action cue meanings depend on different colors instead of silhouettes");
                    if (kind == ItemKind.Barrier || kind == ItemKind.LuggageCart) jumpMesh = filter.sharedMesh;
                    else duckMesh = filter.sharedMesh;
                }
                Check(jumpMesh && duckMesh && jumpMesh != duckMesh &&
                    (!jumpMesh.vertices.SequenceEqual(duckMesh.vertices) || !jumpMesh.triangles.SequenceEqual(duckMesh.triangles)),
                    "P2 jump chevrons and duck arch have genuinely different shared mesh geometry with the same cyan material");
                foreach (var kind in CueKinds)
                foreach (float frameAspect in new[] { 9f / 16, 9f / 19.5f, 9f / 22, 3f / 4 })
                {
                    int template = source.items.FindIndex(item => item.kind == kind);
                    var hazard = source.items[template].Copy(); hazard.lane = 0; hazard.z = 80; hazard.templateIndex = template;
                    hazard.instanceId = 1420000 + (int)kind;
                    view.followCamera.aspect = frameAspect; Fresh(game, new[] { hazard });
                    foreach (float ahead in new[] { 60f, 40f, 20f })
                    {
                        Until(game, hazard.z - ahead);
                        var cue = ActiveCue(game, hazard);
                        CheckCueGeometry(view, cue, kind, ahead);
                        VisibleBounds(view);
                        if (Mathf.Abs(frameAspect - 9f / 19.5f) < .001f)
                            CaptureHud(game, "p2-cue-" + kind.ToString().ToLowerInvariant() + "-" + (int)ahead + "m.png");
                    }
                    Until(game, hazard.z - (kind == ItemKind.Barrier || kind == ItemKind.LuggageCart ? 4f : 3.2f));
                    bool jump = kind == ItemKind.Barrier || kind == ItemKind.LuggageCart;
                    Require(jump ? game.Run.Jump() : game.Run.Duck(), "P2 max-speed real action rejected " + kind);
                    Until(game, hazard.z + hazard.length + 3);
                    Check(game.Run.Phase == RunPhase.Running && game.Run.ShieldBlocks == 0 && game.Run.HazardClears == 1 &&
                        (jump ? game.Run.Jumps == 1 : game.Run.Ducks == 1),
                        "P2 actual18m/s " + kind + " passes with one genuine " + (jump ? "jump" : "duck") + " at aspect " + frameAspect);
                    var passed = view.transform.Find("Pooled route views").GetComponentsInChildren<Transform>(true)
                        .Where(transform => transform.name == "Route action cue").ToArray();
                    Require(passed.All(transform => !transform.gameObject.activeInHierarchy), "P2 passed hazard retained action cue " + kind);
                    game.EndProductRun();
                }
                Check(new MetroProfileStore(store).Load().Wallet == 31, "P2 action/occlusion fixtures preserve isolated currency");
                Check(File.ReadAllBytes(MetroProjectSetup.ScenePath).SequenceEqual(scene), "P2 scene checks do not save or change authored scene bytes");
                Checks.Add("P2 actual triangles checked for opaque scene occlusion at60/40/20 canonical metres; this does not certify physical touch or readability on a phone");
            }
            finally
            {
                game.route = source; view.followCamera.aspect = aspect; game.Product.RestoreDefaultStore(); game.StartRun();
                Object.DestroyImmediate(route);
            }
        }
        static void Until(MetroGame game, float distance)
        {
            int guard = 120 * 15;
            while (game.Run.Phase == RunPhase.Running && game.Run.Distance < distance && guard-- > 0) Advance(game, 120, 1);
            Require(guard > 0 && game.Run.Phase == RunPhase.Running, "P2 actual approach failed at " + game.Run.Distance + ": " + game.Run.Reason);
        }
        static Transform ActiveCue(MetroGame game, RouteItem hazard)
        {
            var view = game.presentation;
            float z = (hazard.z - game.Run.Distance) * view.distanceScale;
            var pooled = view.transform.Find("Pooled route views");
            Require(pooled, "P2 live route pool absent");
            return pooled.Cast<Transform>().Where(transform => transform.gameObject.activeInHierarchy && Mathf.Abs(transform.position.z - z) < .02f)
                .Select(transform => transform.Find("Route action cue")).Single(transform => transform && transform.gameObject.activeInHierarchy);
        }
        static void CheckCueGeometry(MetroPresentation view, Transform cue, ItemKind kind, float ahead)
        {
            var camera = view.followCamera; var filter = cue.Find("Action silhouette").GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh; float minX=1,maxX=0,minY=1,maxY=0;
            foreach (var vertex in mesh.vertices)
            {
                var point = camera.WorldToViewportPoint(filter.transform.TransformPoint(vertex));
                Require(point.z > 0 && point.x > .01f && point.x < .99f && point.y > .01f && point.y < .99f,
                    "P2 cue is clipped: " + kind + " ahead=" + ahead + " aspect=" + camera.aspect + " point=" + point);
                minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);minY=Mathf.Min(minY,point.y);maxY=Mathf.Max(maxY,point.y);
            }
            Require((maxX-minX)*390 >= 1 && (maxY-minY)*844 >= 1,
                "P2 cue projects below one reference image pixel: " + kind + " ahead=" + ahead);
            var triangles = mesh.triangles; var vertices = mesh.vertices; int clear = 0;
            // Three visible-face triangle-centre samples, independent of colliders.
            for (int t = 0; t < triangles.Length && clear < 3; t += 3)
            {
                Vector3 target = filter.transform.TransformPoint((vertices[triangles[t]] + vertices[triangles[t+1]] + vertices[triangles[t+2]]) / 3);
                if (!Occluded(camera.transform.position, target, cue)) clear++;
            }
            Require(clear >= 3, "P2 action silhouette is occluded by real opaque scene triangles: " + kind + " ahead=" + ahead);
        }
        static bool Occluded(Vector3 from, Vector3 target, Transform cue)
        {
            Vector3 direction = target-from; float distance=direction.magnitude; var ray=new Ray(from,direction/distance);
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.transform.IsChildOf(cue) ||
                    renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly || renderer.sharedMaterials.All(material => !material || material.renderQueue >= 3000)) continue;
                if (!renderer.bounds.IntersectRay(ray, out float box) || box >= distance - .02f) continue;
                var filter = renderer.GetComponent<MeshFilter>(); if (!filter || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                Require(mesh.isReadable, "P2 occlusion candidate mesh is unreadable: " + renderer.name);
                var vertices = mesh.vertices; var triangles = mesh.triangles;
                for (int t=0;t<triangles.Length;t+=3)
                    if (Triangle(ray, filter.transform.TransformPoint(vertices[triangles[t]]),
                        filter.transform.TransformPoint(vertices[triangles[t+1]]), filter.transform.TransformPoint(vertices[triangles[t+2]]), out float hit) && hit < distance-.02f) return true;
            }
            foreach (var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (!skin.enabled || !skin.gameObject.activeInHierarchy || skin.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                    skin.sharedMaterials.All(material => !material || material.renderQueue >= 3000) ||
                    !skin.bounds.IntersectRay(ray, out float box) || box >= distance - .02f) continue;
                Require(skin.sharedMesh && skin.sharedMesh.isReadable, "P2 skinned occlusion candidate is unreadable: " + skin.name);
                var worldVertices = MetroChecks.SkinnedWorldVertices(skin).ToArray(); var triangles = skin.sharedMesh.triangles;
                for (int t=0;t<triangles.Length;t+=3)
                    if (Triangle(ray,worldVertices[triangles[t]],worldVertices[triangles[t+1]],worldVertices[triangles[t+2]],out float hit) && hit < distance-.02f) return true;
            }
            return false;
        }
        static bool Triangle(Ray ray,Vector3 a,Vector3 b,Vector3 c,out float distance)
        {
            distance=0;Vector3 edge1=b-a,edge2=c-a,p=Vector3.Cross(ray.direction,edge2);float det=Vector3.Dot(edge1,p);
            if (Mathf.Abs(det)<.000001f)return false;float inverse=1/det;Vector3 t=ray.origin-a;
            float u=Vector3.Dot(t,p)*inverse;if(u<0||u>1)return false;Vector3 q=Vector3.Cross(t,edge1);
            float v=Vector3.Dot(ray.direction,q)*inverse;if(v<0||u+v>1)return false;
            distance=Vector3.Dot(edge2,q)*inverse;return distance>.0001f;
        }
    }
}
