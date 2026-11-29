using System;
using UnityEngine;

namespace MetroDrift
{
    // Draft: scene-authored, presentation only. Call Sync AFTER StationFlow and LivingStation.
    [DisallowMultipleComponent]
    public sealed class MetroOutdoorStation : MonoBehaviour
    {
        public enum Environment { Station, RainStreet, Viaduct, Pier }
        [Serializable] public sealed class Row
        {
            public Transform Module;
            public GameObject[] OutdoorRoots = new GameObject[3];
            public Renderer[] InteriorSurfaces = Array.Empty<Renderer>();
            public bool[] InteriorEnabled = Array.Empty<bool>();
            public Transform[] RainLayers = Array.Empty<Transform>();
            [NonSerialized] public long AbsoluteModule = long.MinValue;
            [NonSerialized] public Environment Active;
        }
        public Row[] Rows = Array.Empty<Row>();
        public Transform Horizon;
        public MetroPresentation Presentation;
        public int ActiveOutdoorModules { get; private set; }
        public const float SectionDistance = 120;
        public static Environment EnvironmentAt(MetroRun run, float absoluteDistance)
            => run != null && run.IsStreamed ? (Environment)(Mathf.Max(0, Mathf.FloorToInt(absoluteDistance / SectionDistance)) % 4) : Environment.Station;
        public static string Name(Environment environment)
            => environment == Environment.RainStreet ? "YAĞMUR SOKAĞI" : environment == Environment.Viaduct ? "VİYADÜK" : environment == Environment.Pier ? "VAPUR İSKELESİ" : "METRO";
        public bool IsOutdoorModule(int index) => index >= 0 && index < Rows.Length && Rows[index].Active != Environment.Station;
        public void Sync(MetroRun run, float distanceScale, bool reducedMotion)
        {
            if (run == null || distanceScale <= 0 || Rows.Length == 0) return;
            float travel = run.Distance * distanceScale;
            float span = Rows.Length * MetroStationFlow.ModuleLength;
            ActiveOutdoorModules = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                var row = Rows[i];
                MetroStationFlow.ModuleZ(i, travel, Rows.Length, out int cycle);
                // Bind content to an absolute module identity, NEVER current camera section.
                long id = (long)cycle * Rows.Length + i;
                float absolute = (i * MetroStationFlow.ModuleLength + cycle * span) / distanceScale;
                var environment = EnvironmentAt(run, absolute);
                if (row.AbsoluteModule != id || row.Active != environment)
                {
                    row.AbsoluteModule = id; row.Active = environment;
                    for (int j = 0; j < row.OutdoorRoots.Length; j++)
                        if (row.OutdoorRoots[j]) row.OutdoorRoots[j].SetActive((int)environment == j + 1);
                }
                bool outdoor = environment != Environment.Station;
                if (outdoor) ActiveOutdoorModules++;
                // Do not alter family Root active state: StationFamilies caches ActiveFamily.
                for (int j = 0; j < row.InteriorSurfaces.Length; j++)
                    if (row.InteriorSurfaces[j]) row.InteriorSurfaces[j].enabled = !outdoor && j < row.InteriorEnabled.Length && row.InteriorEnabled[j];
                for (int j = 0; j < row.RainLayers.Length; j++)
                {
                    var rain = row.RainLayers[j]; if (!rain) continue;
                    rain.gameObject.SetActive(environment == Environment.RainStreet && !reducedMotion);
                    if (!reducedMotion) rain.localPosition = new Vector3(0, -Mathf.Repeat(run.Time * 4.2f + j * 3, 6), 0);
                }
            }
            // Fixed distant skyline: no 120m/cycle re-seeding, no sky material allocations.
            if (Horizon) Horizon.gameObject.SetActive(run.IsStreamed);
        }
        void OnDisable()
        {
            foreach (var row in Rows)
            {
                foreach (var root in row.OutdoorRoots) if (root) root.SetActive(false);
                for (int j = 0; j < row.InteriorSurfaces.Length; j++)
                    if (row.InteriorSurfaces[j]) row.InteriorSurfaces[j].enabled = j < row.InteriorEnabled.Length && row.InteriorEnabled[j];
                row.AbsoluteModule = long.MinValue;
            }
            if (Horizon) Horizon.gameObject.SetActive(false);
        }
    }
}
