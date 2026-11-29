#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;

namespace MetroDrift
{
    public static class MetroQaDrive
    {
        public static void Drive(MetroRun run)
        {
            float z = run.Distance;
            int lane = z < 64 ? 0 : z < 87 ? -1 : z < 122 ? 1 : z < 151 ? 0 :
                       z < 188 ? -1 : z < 216 ? 1 : z < 259 ? 0 : z < 287 ? -1 : z < 326 ? 1 : -1;
            if (z >= 75.5f && z < 87) lane = 0;
            if (z >= 124 && z < 134) lane = -1;
            if (z >= 264 && z < 276) lane = 0;
            if (Mathf.Abs(run.X - run.Target) < .001f && run.Target != lane)
                run.Move(lane > run.Target ? 1 : -1);
            foreach (var item in run.Items)
            {
                if (item.lane == lane && (item.kind == ItemKind.Tunnel || item.kind == ItemKind.Overhead) &&
                    item.z - z <= 2 && item.z - z > 1)
                    run.Duck();
                // The full-route check must actually clear a jumpable hazard, not avoid
                // every duck-to-jump sequence through a perfect lane escape.
                if (item.lane == lane && (item.kind == ItemKind.Barrier || item.kind == ItemKind.LuggageCart) &&
                    item.z - z <= 3 && item.z - z > .9f)
                    run.Jump();
            }
        }
    }
}
#endif
