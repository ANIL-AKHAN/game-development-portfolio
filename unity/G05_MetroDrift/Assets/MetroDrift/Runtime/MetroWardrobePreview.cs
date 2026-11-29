// OFF-ASSETS S6 DRAFT. Root owns screen integration and production promotion.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // An isolated actual-mesh preview: no gameplay component is cloned or invoked.
    public sealed class MetroWardrobePreview : MonoBehaviour
    {
        public const int PreviewLayer = 30, TextureWidth = 512, TextureHeight = 640;
        struct RestPose
        {
            public Vector3 Position, Scale;
            public Quaternion Rotation;
            public bool Active;
        }
        readonly Dictionary<Transform, RestPose> rest = new Dictionary<Transform, RestPose>();
        readonly Dictionary<SkinnedMeshRenderer, Mesh> originalMeshes = new Dictionary<SkinnedMeshRenderer, Mesh>();
        MetroPresentation source;
        Transform stage, rider, body, board;
        Camera previewCamera;
        MetroRiderCosmetics cosmetics;
        RenderTexture texture;
        public RenderTexture Texture => texture;
        public Transform Body => body;
        public Transform Rider => rider;
        public Transform Board => board;
        public bool Visible => stage && stage.gameObject.activeSelf;

        // Product.Initialize must call this before the very first Presentation.Sync.
        // The snapshot is immutable: reopening after a jump never captures a jump pose.
        public void Initialize(MetroPresentation view)
        {
            if (!view || !view.body || !view.board || !view.rider)
                throw new ArgumentException("Wardrobe preview requires the current rider/body/board", nameof(view));
            if (source)
            {
                if (source != view) throw new InvalidOperationException("Wardrobe preview cannot switch its captured rider");
                return;
            }
            source = view;
            Capture(view.body); Capture(view.board);
            bool rigFound = false;
            var initialCosmetics = view.GetComponent<MetroRiderCosmetics>();
            if (!initialCosmetics) initialCosmetics = view.body.GetComponentInParent<MetroRiderCosmetics>();
            foreach (var skin in view.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                rigFound |= skin.bones.Length == 13;
                originalMeshes[skin] = initialCosmetics ? initialCosmetics.OriginalMeshFor(skin) : skin.sharedMesh;
            }
            if (!rigFound) throw new InvalidOperationException("Wardrobe preview requires the approved 13-bone rider");
        }
        void Capture(Transform root)
        {
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                rest[item] = new RestPose { Position = item.localPosition, Rotation = item.localRotation,
                    Scale = item.localScale, Active = item.gameObject.activeSelf };
        }
        public void Show(MetroProfileV2 profile, string previewID = null)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            EnsureStage(); stage.gameObject.SetActive(true);
            string jacket = profile.EquippedJacket, shoes = profile.EquippedShoes;
            string head = profile.EquippedHead, neon = profile.EquippedNeon;
            // Preview selection intentionally permits unowned catalogue entries;
            // no profile/equipment/wallet field is written here.
            if (MetroWardrobeCatalog.TryGet(previewID, out var item))
            {
                switch (item.Slot)
                {
                    case MetroWardrobeSlot.Jacket: jacket = item.Id; break;
                    case MetroWardrobeSlot.Shoes: shoes = item.Id; break;
                    case MetroWardrobeSlot.Head: head = item.Id; break;
                    case MetroWardrobeSlot.Neon: neon = item.Id; break;
                }
            }
            cosmetics.Apply(body, jacket, shoes, head, neon);
            FrameRider();
            RenderNow();
        }
        void EnsureStage()
        {
            if (stage) return;
            if (!source || rest.Count == 0) throw new InvalidOperationException("Initialize the preview before gameplay Sync");
            stage = new GameObject("Metro wardrobe isolated stage") { layer = PreviewLayer }.transform;
            stage.position = new Vector3(1000, 0, 0);
            rider = new GameObject("Wardrobe preview rider") { layer = PreviewLayer }.transform;
            rider.SetParent(stage, false);
            body = MetroRiderClone.BuildClone(source.body, rider, out var bodyMap, PreviewLayer);
            board = MetroRiderClone.BuildClone(source.board, rider, out var boardMap, PreviewLayer);
            Restore(bodyMap); Restore(boardMap);

            var mainCosmetics = source.GetComponent<MetroRiderCosmetics>();
            if (!mainCosmetics) mainCosmetics = source.body.GetComponentInParent<MetroRiderCosmetics>();
            foreach (var pair in bodyMap)
            {
                // The lazy clone may copy a helmet created after Initialize.
                // Hide it immediately, before the private cosmetics instance builds its own.
                if (pair.Key.name == "Wardrobe Pulse helmet")
                { pair.Value.gameObject.SetActive(false); ReleaseObject(pair.Value.gameObject); continue; }
                var sourceSkin = pair.Key.GetComponent<SkinnedMeshRenderer>();
                if (sourceSkin)
                {
                    Mesh original = mainCosmetics ? mainCosmetics.OriginalMeshFor(sourceSkin) :
                        originalMeshes.TryGetValue(sourceSkin, out var captured) ? captured : sourceSkin.sharedMesh;
                    pair.Value.GetComponent<SkinnedMeshRenderer>().sharedMesh = original;
                }
            }
            cosmetics = stage.gameObject.AddComponent<MetroRiderCosmetics>();
            texture = new RenderTexture(TextureWidth, TextureHeight, 24, RenderTextureFormat.ARGB32)
            { name = "Metro wardrobe 3D preview", antiAliasing = 1, useMipMap = false, autoGenerateMips = false };
            texture.Create();
            previewCamera = new GameObject("Wardrobe portrait camera").AddComponent<Camera>();
            previewCamera.transform.SetParent(stage, false);
            previewCamera.enabled = false; previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.025f, .014f, .065f, 1);
            previewCamera.orthographic = true; previewCamera.aspect = TextureWidth / (float)TextureHeight;
            previewCamera.nearClipPlane = .05f; previewCamera.farClipPlane = 20;
            previewCamera.allowHDR = false; previewCamera.allowMSAA = false;
            previewCamera.targetTexture = texture;
            AddLight("Wardrobe key", new Vector3(2.6f, 3.2f, 3.3f), new Color(.68f, .88f, 1), 2.3f);
            AddLight("Wardrobe fill", new Vector3(-2.7f, 1.9f, 1.3f), new Color(1, .39f, .71f), 1.1f);
            FrameRider();
        }
        void Restore(Dictionary<Transform, Transform> mapping)
        {
            foreach (var pair in mapping)
                if (rest.TryGetValue(pair.Key, out var pose))
                {
                    pair.Value.localPosition = pose.Position; pair.Value.localRotation = pose.Rotation;
                    pair.Value.localScale = pose.Scale; pair.Value.gameObject.SetActive(pose.Active);
                }
        }
        void AddLight(string name, Vector3 offset, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(stage, false);
            light.transform.localPosition = offset; light.type = LightType.Point;
            light.color = color; light.intensity = intensity; light.range = 9;
            light.shadows = LightShadows.None; light.cullingMask = 1 << PreviewLayer;
        }
        void FrameRider()
        {
            bool first = true; var bounds = new Bounds();
            foreach (var renderer in rider.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
            }
            if (first) throw new InvalidOperationException("Wardrobe preview has no visible mesh bounds");
            // +Z is the rider's front; the main chase camera normally sees the back.
            previewCamera.transform.position = bounds.center + new Vector3(3, 1.25f, 4).normalized * 5;
            previewCamera.transform.LookAt(bounds.center);
            float size = .1f; var inverse = Quaternion.Inverse(previewCamera.transform.rotation);
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
            {
                var point = inverse * Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                size = Mathf.Max(size, Mathf.Abs(point.y), Mathf.Abs(point.x) / previewCamera.aspect);
            }
            previewCamera.orthographicSize = size * 1.13f;
        }
        public void RenderNow()
        {
            if (!Visible || !previewCamera || !texture) return;
            previewCamera.Render();
        }
        public void Hide() { if (stage) stage.gameObject.SetActive(false); }
        void OnDestroy()
        {
            if (previewCamera) previewCamera.targetTexture = null;
            if (texture) { texture.Release(); ReleaseObject(texture); texture = null; }
            if (stage) { stage.gameObject.SetActive(false); ReleaseObject(stage.gameObject); stage = null; }
            rest.Clear();
            originalMeshes.Clear();
        }
        static void ReleaseObject(UnityEngine.Object value)
        { if (!value) return; if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
    }
}
