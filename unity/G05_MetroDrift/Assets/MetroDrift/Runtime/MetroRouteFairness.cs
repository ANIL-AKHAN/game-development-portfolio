// P2 production guard: authored content must retain reaction and recovery budgets.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Content validation only: no profile, UI, renderer, random state or runtime mutation.
    public static class MetroRouteFairness
    {
        public const float StaticCueDistance = 60f;
        public const float ReactionSeconds = .35f;
        public const float DuckToJumpRecoverySeconds = 1.10f;

        public static void Validate(MetroRoute source, RouteItem[] items, float speed, int hz)
        {
            if (!source || items == null || speed <= 0 || speed > MetroChunkCatalog.MaxSpeed ||
                (hz != 30 && hz != 60 && hz != 120)) throw new ArgumentException("Invalid fairness input");
            float frameAllowance = 2f / hz;
            float twoLanes = source.laneSeconds * 2 + ReactionSeconds + frameAllowance;
            if (StaticCueDistance / speed < twoLanes || MetroRouteStream.Ahead < StaticCueDistance)
                throw new InvalidOperationException("Static cue has insufficient two-lane recovery");
            if (MetroDynamicCatalog.WarningDistance / (speed + MetroDynamicCatalog.TrainSpeed) <
                MetroDynamicCatalog.RequiredWarningSeconds)
                throw new InvalidOperationException("Train warning budget is too short");
            var ids = new HashSet<long>();
            foreach (var item in items)
            {
                if (item == null || !Finite(item.z) || !Finite(item.y) || !Finite(item.height) ||
                    !Finite(item.length) || item.lane < -1 || item.lane > 1 || item.instanceId <= 0 ||
                    !ids.Add(item.instanceId)) throw new InvalidOperationException("Malformed or duplicate route item");
                if (item.kind != ItemKind.Tunnel && item.kind != ItemKind.Overhead) continue;
                float roofExit = item.z + item.length + .40f;
                foreach (var next in items)
                {
                    // Only same-lane mandatory chains share crouch recovery. Other lanes
                    // require the independent real-motion witness, not this scalar test.
                    if (next.lane != item.lane || next.z <= item.z ||
                        (next.kind != ItemKind.Barrier && next.kind != ItemKind.LuggageCart)) continue;
                    float lip = next.kind == ItemKind.Barrier ? .65f : .32f;
                    float time = (next.z - lip - roofExit) / speed;
                    if (time < DuckToJumpRecoverySeconds)
                        throw new InvalidOperationException("Unfair same-lane duck/jump: " + item.instanceId + " -> " + next.instanceId);
                }
            }
        }

        public static RouteItem[] Pair(MetroRoute source, int seed, long firstChunk)=>Pair(source,seed,firstChunk,1);
        public static RouteItem[] Pair(MetroRoute source,int seed,long firstChunk,int routeRevision)
        {
            if (firstChunk < 0) throw new ArgumentOutOfRangeException(nameof(firstChunk));
            var result = new List<RouteItem>();
            for (long n = firstChunk; n <= firstChunk + 1; n++)
                result.AddRange(MetroChunkCatalog.Create(source, MetroChunkCatalog.PatternAt(seed,n,routeRevision),n,routeRevision,seed));
            result.Sort((a, b) => a.z.CompareTo(b.z));
            return result.ToArray();
        }
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
