using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class ExpandedRoomMotionPolygon { public Vector2[] points; }
    [Serializable] public sealed class ExpandedRoomMotionEllipse { public Vector2 center, radius; }
    [Serializable] public sealed class ExpandedRoomMotionDefinition
    {
        public string id, label, kind;
        public ExpandedRoomMotionPolygon[] polygons;
        public Vector2 pivot, axis;
        public float angle = 1.2f, distance = 3, duration = .55f;
        public ExpandedRoomMotionEllipse ellipse;
    }
    [Serializable] public sealed class ExpandedRoomMotionRoom
    {
        public string roomId;
        public ExpandedRoomMotionDefinition[] props;
    }
    [Serializable] public sealed class ExpandedRoomMotionManifest
    {
        public int schemaVersion;
        public ExpandedRoomMotionRoom[] rooms;
    }

    [Serializable] public sealed class ExpandedRoomMotionTileRect { public float x, y, w, h; }
    [Serializable] public sealed class ExpandedRoomMotionTile
    {
        public string id, roomId, originalResource, cleanResource;
        public ExpandedRoomMotionTileRect rect;
    }
    [Serializable] public sealed class ExpandedRoomMotionTiles
    {
        public int schemaVersion;
        public ExpandedRoomMotionTile[] props;
    }

    // This module owns presentation only. Evidence, campaign state and saved data remain unchanged.
    public sealed class ExpandedRoomMotion : MonoBehaviour
    {
        readonly List<ExpandedRoomMotionProp> props = new List<ExpandedRoomMotionProp>();
        public IReadOnlyList<ExpandedRoomMotionProp> Props => props;
        public string RoomId { get; private set; }

        public static ExpandedRoomMotion Build(DossierShell owner, RectTransform world, ExpandedRoomDefinition room)
        {
            if (!owner || !world || room == null) throw new ArgumentNullException("Expanded room motion requires owner, world and room.");
            if (world.GetComponent<ExpandedRoomMotion>()) throw new InvalidOperationException("Room motion already built.");
            var text = Resources.Load<TextAsset>("ExpandedRoomMotion/catalog");
            var manifest = text ? JsonUtility.FromJson<ExpandedRoomMotionManifest>(text.text) : null;
            if (manifest == null || manifest.schemaVersion != 1 || manifest.rooms == null)
                throw new InvalidOperationException("Expanded room motion catalogue missing or invalid.");
            ExpandedRoomMotionRoom entry = null;
            foreach (var candidate in manifest.rooms)
                if (candidate != null && candidate.roomId == room.id) { entry = candidate; break; }
            if (entry == null || entry.props == null || entry.props.Length != 3)
                throw new InvalidOperationException("Three motion targets required: " + room.id);
            var painting = Resources.Load<Texture2D>(room.resource);
            if (!painting) throw new InvalidOperationException("Room painting missing: " + room.resource);
            var tileText = Resources.Load<TextAsset>("ExpandedRoomMotion/sprite-tiles");
            var tiles = tileText ? JsonUtility.FromJson<ExpandedRoomMotionTiles>(tileText.text) : null;
            if (tiles == null || tiles.schemaVersion != 1 || tiles.props == null)
                throw new InvalidOperationException("Motion sprite tiles missing or invalid.");
            var component = world.gameObject.AddComponent<ExpandedRoomMotion>();
            component.RoomId = room.id;
            var size = new Vector2(room.width, room.height);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in entry.props)
            {
                Validate(definition, ids, room.id);
                bool isLight = definition.kind == "Light";
                bool needsClean = definition.kind == "ReturnRotate" || definition.kind == "ReturnShift";
                ExpandedRoomMotionTile tile = null;
                foreach (var candidate in tiles.props)
                    if (candidate.id == definition.id && candidate.roomId == room.id) { tile = candidate; break; }
                var original = isLight ? painting : tile != null ? Resources.Load<Texture2D>(tile.originalResource) : null;
                var clean = needsClean && tile != null ? Resources.Load<Texture2D>(tile.cleanResource) : null;
                if (!isLight && (!original || tile.rect == null || tile.rect.w <= 0 || tile.rect.h <= 0) || needsClean && !clean)
                    throw new InvalidOperationException("Motion sprite tile missing: " + definition.id);
                var pivot = Vector2.Scale(definition.pivot, size);
                var patchRoot = CreateRect(world, definition.id + " — clean silhouette", size, Vector2.zero, Vector2.zero);
                if (needsClean)
                {
                    var under = AddGraphic(patchRoot, definition.id + " clean pixels", clean, size, Vector2.zero, definition.polygons[0].points, false);
                    under.SetTile(tile.rect, definition.polygons);
                }
                patchRoot.gameObject.SetActive(false);
                var target = CreateRect(world, definition.id + " — " + definition.label, size, definition.pivot, pivot);
                var graphic = AddGraphic(target, definition.id + " original pixels", original, size, pivot, definition.polygons[0].points, true);
                if (isLight) graphic.SetSoftLight(definition.polygons[0].points);
                else graphic.SetTile(tile.rect, definition.polygons);
                var graphics = new List<ExpandedRoomMotionGraphic> { graphic };
                var prop = target.gameObject.AddComponent<ExpandedRoomMotionProp>();
                prop.Initialize(owner, definition, target, patchRoot.gameObject, graphics.ToArray());
                component.props.Add(prop);
            }
            return component;
        }

        static void Validate(ExpandedRoomMotionDefinition prop, HashSet<string> ids, string roomId)
        {
            if (prop == null || string.IsNullOrWhiteSpace(prop.id) || !ids.Add(prop.id) || string.IsNullOrWhiteSpace(prop.label) ||
                (prop.kind != "ReturnRotate" && prop.kind != "ReturnShift" && prop.kind != "Light" && prop.kind != "Spin") ||
                prop.polygons == null || prop.polygons.Length == 0 || !Normalized(prop.pivot) ||
                !float.IsFinite(prop.duration) || prop.duration < .05f || !float.IsFinite(prop.angle) || !float.IsFinite(prop.distance) ||
                !float.IsFinite(prop.axis.x) || !float.IsFinite(prop.axis.y))
                throw new InvalidOperationException("Invalid motion target: " + roomId);
            foreach (var polygon in prop.polygons)
            {
                if (polygon?.points == null || polygon.points.Length < 3) throw new InvalidOperationException("Motion polygon missing: " + prop.id);
                foreach (var point in polygon.points)
                    if (!Normalized(point)) throw new InvalidOperationException("Motion points must be normalized: " + prop.id);
            }
            if (prop.kind == "Spin" && (prop.ellipse == null || !Normalized(prop.ellipse.center) ||
                !Normalized(prop.ellipse.radius) || prop.ellipse.radius.x <= 0 || prop.ellipse.radius.y <= 0))
                throw new InvalidOperationException("Solid spin target requires ellipse: " + prop.id);
        }
        static bool Normalized(Vector2 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;

        static RectTransform CreateRect(RectTransform parent, string name, Vector2 size, Vector2 pivot, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(pivot.x, 1 - pivot.y);
            r.sizeDelta = size;
            r.anchoredPosition = new Vector2(position.x, -position.y);
            return r;
        }
        static ExpandedRoomMotionGraphic AddGraphic(RectTransform parent, string name, Texture2D texture, Vector2 size, Vector2 origin, Vector2[] points, bool hit)
        {
            var r = CreateRect(parent, name, size, new Vector2(origin.x / size.x, origin.y / size.y), origin);
            // Parent's top-left is the room's top-left even when its pivot is on an object.
            var g = r.gameObject.AddComponent<ExpandedRoomMotionGraphic>();
            g.Initialize(texture, size, origin, points);
            g.raycastTarget = hit;
            return g;
        }
    }
}
