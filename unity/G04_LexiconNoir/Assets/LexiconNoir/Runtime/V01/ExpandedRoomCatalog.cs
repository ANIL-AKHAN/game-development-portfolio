using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable]
    public sealed class ExpandedRoomDefinition
    {
        public string id, caseId, name, resource;
        public float width, height;
        public Vector2[] evidenceAnchors;
    }

    public static class ExpandedRoomCatalog
    {
        [Serializable]
        sealed class Manifest
        {
            public int schemaVersion;
            public ExpandedRoomDefinition[] rooms;
        }

        static ExpandedRoomDefinition[] rooms;
        static Dictionary<string, ExpandedRoomDefinition> byCase;

        public static IReadOnlyList<ExpandedRoomDefinition> All
        {
            get { EnsureLoaded(); return rooms; }
        }

        public static ExpandedRoomDefinition Find(string caseId)
        {
            EnsureLoaded();
            return caseId != null && byCase.TryGetValue(caseId, out var room) ? room : null;
        }

        static void EnsureLoaded()
        {
            if (rooms != null) return;
            var asset = Resources.Load<TextAsset>("ExpandedRooms/rooms");
            var manifest = asset ? JsonUtility.FromJson<Manifest>(asset.text) : null;
            if (manifest == null || manifest.schemaVersion != 1 || manifest.rooms == null || manifest.rooms.Length != 30)
                throw new InvalidOperationException("30 yeni olay yeri kaydı gerekli.");

            var entries = new Dictionary<string, ExpandedRoomDefinition>(StringComparer.Ordinal);
            var identifiers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var room in manifest.rooms)
            {
                if (room == null || string.IsNullOrWhiteSpace(room.id) || string.IsNullOrWhiteSpace(room.caseId) ||
                    string.IsNullOrWhiteSpace(room.resource) || room.width <= 0 || room.height <= 0 ||
                    room.evidenceAnchors == null || room.evidenceAnchors.Length != 3 ||
                    !entries.TryAdd(room.caseId, room) || !identifiers.Add(room.id))
                    throw new InvalidOperationException("Yeni olay yeri eşlemesi geçersiz.");
                foreach (var point in room.evidenceAnchors)
                    if (point.x < 49 || point.y < 41 || point.x > room.width - 49 || point.y > room.height - 41)
                        throw new InvalidOperationException("Olay yeri delili kadraj dışında: " + room.id);
            }
            byCase = entries;
            rooms = manifest.rooms;
        }
    }
}
