using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class RoomDecorPolygon { public Vector2[] points; }
    [Serializable] public sealed class RoomDecorDefinition
    {
        public string id, label, kind;
        public Vector2[] points;
        public RoomDecorPolygon[] polygons;
        public Vector2 pivot, axis = new Vector2(1, 0);
        public float distance = 1.5f, angle = .45f, duration = .65f, sampleBand = 8;
    }
    [Serializable] public sealed class RoomDecorEntry
    {
        public string roomId;
        public RoomDecorDefinition[] props;
    }
    [Serializable] public sealed class RoomDecorManifest
    {
        public int schemaVersion;
        public RoomDecorEntry[] rooms;
    }

    public static class RoomDecorCatalog
    {
        static RoomDecorManifest manifest;
        public static RoomDecorEntry Find(string roomId)
        {
            if (manifest == null)
            {
                var text = Resources.Load<TextAsset>("RoomDecorMotion/catalog");
                if (!text) throw new InvalidOperationException("Dekor hareket kataloğu bulunamadı.");
                var candidate = JsonUtility.FromJson<RoomDecorManifest>(text.text);
                Validate(candidate);
                manifest = candidate;
            }
            if (roomId == "study-office") roomId = "study";
            foreach (var entry in manifest.rooms)
                if (string.Equals(entry.roomId, roomId, StringComparison.OrdinalIgnoreCase)) return entry;
            return null;
        }
        static void Validate(RoomDecorManifest data)
        {
            if (data == null || data.schemaVersion != 1 || data.rooms == null)
                throw new InvalidOperationException("Dekor hareket kataloğu geçersiz.");
            var rooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var room in data.rooms)
            {
                if (room == null || string.IsNullOrWhiteSpace(room.roomId) || !rooms.Add(room.roomId) || room.props == null)
                    throw new InvalidOperationException("Dekor oda tanımı geçersiz.");
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var prop in room.props)
                {
                    if (prop == null || string.IsNullOrWhiteSpace(prop.id) || !ids.Add(prop.id) ||
                        string.IsNullOrWhiteSpace(prop.label) || !Normalized(prop.pivot) ||
                        !Finite(prop.angle) || !Finite(prop.distance) || !Finite(prop.duration) || prop.duration < .1f ||
                        !Finite(prop.sampleBand) || !Finite(prop.axis.x) || !Finite(prop.axis.y) ||
                        prop.kind != "Rock" && prop.kind != "Sway" && prop.kind != "Turn" &&
                        prop.kind != "Slide" && prop.kind != "Press" && prop.kind != "Light")
                        throw new InvalidOperationException("Dekor nesnesi geçersiz: " + room.roomId + "/" + prop?.id);
                    var shapes = Shapes(prop);
                    if (shapes.Length == 0) throw new InvalidOperationException("Dekor silueti yok: " + prop.id);
                    foreach (var shape in shapes)
                    {
                        if (shape?.points == null || shape.points.Length < 3 || shape.points.Length > 128)
                            throw new InvalidOperationException("Dekor silueti geçersiz: " + prop.id);
                        foreach (var point in shape.points)
                            if (!Normalized(point)) throw new InvalidOperationException("Dekor koordinatı geçersiz: " + prop.id);
                    }
                }
            }
        }
        internal static RoomDecorPolygon[] Shapes(RoomDecorDefinition prop) =>
            prop.polygons != null && prop.polygons.Length > 0 ? prop.polygons :
            prop.points == null ? Array.Empty<RoomDecorPolygon>() : new[] { new RoomDecorPolygon { points = prop.points } };
        static bool Finite(float x) => float.IsFinite(x);
        static bool Normalized(Vector2 p) => Finite(p.x) && Finite(p.y) && p.x >= 0 && p.y >= 0 && p.x <= 1 && p.y <= 1;
    }
}
