using System;
using UnityEngine;

namespace MetroDrift
{
    // Saved, shared geometry only. Family changes happen when a module wraps
    // behind the camera, never by rebuilding its meshes during a run.
    public sealed class MetroStationFamilies : MonoBehaviour
    {
        [Serializable] public sealed class Row
        {
            public Transform Module;
            public GameObject[] Roots = new GameObject[3];
            [NonSerialized] public int ActiveFamily = -2;
        }
        public Row[] Rows = Array.Empty<Row>();
        public static string FamilyName(int index)=>index==1?"AYRILIK ÇEŞMESİ":index==2?"ÜNALAN":"KADIKÖY";
        public static int FamilyAt(MetroRun run,float absoluteDistance)=>run.Mode==MetroMode.Career?
            Mathf.Clamp(run.Definition.Family,0,2):(run.Mode==MetroMode.Endless||run.Mode==MetroMode.Daily)?Mathf.Max(0,Mathf.FloorToInt(absoluteDistance/600))%3:0;
        public int ActiveFamilyForModule(int index)=>Rows[index].ActiveFamily;
        public void Sync(MetroRun run,float distanceScale)
        {
            float travel=run.Distance*distanceScale,span=Rows.Length*MetroStationFlow.ModuleLength;
            for(int i=0;i<Rows.Length;i++)
            {
                MetroStationFlow.ModuleZ(i,travel,Rows.Length,out int cycle);
                float absolute=(i*MetroStationFlow.ModuleLength+cycle*span)/distanceScale;
                int family=FamilyAt(run,absolute);
                // A short stretch of the original neutral tunnel separates families.
                if((run.Mode==MetroMode.Endless||run.Mode==MetroMode.Daily)&&absolute>=600&&Mathf.Repeat(absolute,600)<12)family=-1;
                var row=Rows[i];if(row.ActiveFamily==family)continue;
                row.ActiveFamily=family;
                for(int j=0;j<row.Roots.Length;j++)if(row.Roots[j])row.Roots[j].SetActive(j==family);
            }
        }
    }
}
