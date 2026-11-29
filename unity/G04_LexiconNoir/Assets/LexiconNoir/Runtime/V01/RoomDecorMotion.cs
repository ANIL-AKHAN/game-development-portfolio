using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    // Each room owns its disposable cosmetic responses; no serialized case state.
    [DisallowMultipleComponent]
    public sealed class RoomDecorMotion : MonoBehaviour
    {
        readonly List<RoomDecorProp> props = new List<RoomDecorProp>();
        static int nextGeneration;
        DossierShell owner;
        RoomGesture gesture;
        string roomId;
        public IReadOnlyList<RoomDecorProp> Props => props;
        public string RoomId => roomId;
        public int Generation { get; private set; }
        internal Camera EventCamera => owner ? owner.GetComponent<Canvas>().worldCamera : null;
        internal bool InputReady => isActiveAndEnabled && owner && owner.Case != null && owner.Page == DossierPage.CrimeScene &&
            !owner.FrontEndOpen && !owner.GameMenuOpen && !owner.ModalOpen && owner.ActiveRoomRoot == (RectTransform)transform &&
            gameObject.activeInHierarchy && Input.touchCount < 2 &&
            (!gesture || !gesture.IsDragging && Time.unscaledTime >= gesture.BlockClickUntil);

        public static void Build(DossierShell shell, RectTransform world, string key)
        {
            if (!shell || !world || string.IsNullOrEmpty(key)) return;
            var existing = world.GetComponent<RoomDecorMotion>();
            if (existing) { existing.RefreshContext(); return; }
            var entry = RoomDecorCatalog.Find(key);
            if (entry == null || entry.props.Length == 0) return;
            var source = Source.Find(world);
            if (source == null) throw new InvalidOperationException("Dekor için özgün oda resmi bulunamadı: " + key);
            var module = world.gameObject.AddComponent<RoomDecorMotion>();
            module.owner = shell; module.roomId = entry.roomId; module.gesture = world.GetComponentInParent<RoomGesture>(true);
            var root = Rect(world, "Room decor responses", world.rect.size, Vector2.zero);
            // Existing evidence, UV graphics and authored motors retain their order above these decorations.
            root.SetSiblingIndex(Mathf.Min(source.Graphic.transform.GetSiblingIndex() + 1, world.childCount - 1));
            foreach (var definition in entry.props)
            {
                var shape = RoomDecorCatalog.Shapes(definition);
                var pivot = Vector2.Scale(definition.pivot, world.rect.size);
                RoomDecorGraphic patch = null;
                if (definition.kind != "Light")
                {
                    var clean = Rect(root, definition.id + " background edge", world.rect.size, definition.pivot);
                    patch = clean.gameObject.AddComponent<RoomDecorGraphic>(); patch.raycastTarget = false;
                    patch.Initialize(source, shape, world.rect.size, pivot, true, Mathf.Clamp(definition.sampleBand, 6, 14));
                }
                var target = Rect(root, definition.id + " — " + definition.label, world.rect.size, definition.pivot);
                var graphic = target.gameObject.AddComponent<RoomDecorGraphic>(); graphic.raycastTarget = true;
                graphic.Initialize(source, shape, world.rect.size, pivot, false, 0);
                var prop = target.gameObject.AddComponent<RoomDecorProp>();
                prop.Initialize(module, definition, graphic, patch, world.rect.size); module.props.Add(prop);
            }
            module.RefreshContext();
        }
        void RefreshContext()
        {
            Generation = unchecked(++nextGeneration);
            foreach (var prop in props) if (prop) prop.ResetContext();
        }
        void OnDisable() => RefreshContext();
        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 normalizedPivot)
        {
            var node = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)node.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(normalizedPivot.x, 1 - normalizedPivot.y); r.sizeDelta = size;
            r.anchoredPosition = new Vector2(normalizedPivot.x * size.x, -normalizedPivot.y * size.y);
            return r;
        }

        internal sealed class Source
        {
            public Graphic Graphic { get; private set; }
            public Texture Texture { get; private set; }
            Rect uv;
            RectTransform world, image;
            Vector2 size;
            public static Source Find(RectTransform world)
            {
                Graphic painting = null;
                var all = world.GetComponentsInChildren<Graphic>(true);
                foreach (var g in all)
                    if (g.name == "Approved room painting" && g is RawImage || g.name == "Room Background" && g is Image)
                    { painting = g; break; }
                if (!painting || !painting.mainTexture) return null;
                Rect textureUv;
                if (painting is RawImage raw) textureUv = raw.uvRect;
                else
                {
                    var sprite = ((Image)painting).sprite;
                    if (!sprite) return null;
                    var outside = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                    textureUv = new Rect(outside.x, outside.y, outside.z - outside.x, outside.w - outside.y);
                }
                return new Source { Graphic = painting, Texture = painting.mainTexture, world = world,
                    image = painting.rectTransform, uv = textureUv, size = world.rect.size };
            }
            public Vector2 Uv(Vector2 point)
            {
                // Mapping goes through the actual source rect, including the three base-room atlas crops.
                point.x = Mathf.Clamp(point.x, 0, size.x); point.y = Mathf.Clamp(point.y, 0, size.y);
                var p = new Vector3(world.rect.xMin + point.x, world.rect.yMax - point.y, 0);
                Vector3 local;
                if (image.parent == world)
                {
                    // Avoid cancelling the room's pan/zoom transform twice. That
                    // round trip loses source-texel precision on distant details.
                    local = Quaternion.Inverse(image.localRotation) * (p - image.localPosition);
                    var scale = image.localScale;
                    local = new Vector3(local.x / scale.x, local.y / scale.y, local.z / scale.z);
                }
                else local = image.InverseTransformPoint(world.TransformPoint(p));
                var normalized = new Vector2((local.x - image.rect.xMin) / image.rect.width, (local.y - image.rect.yMin) / image.rect.height);
                return uv.position + Vector2.Scale(normalized, uv.size);
            }
        }
    }
}
