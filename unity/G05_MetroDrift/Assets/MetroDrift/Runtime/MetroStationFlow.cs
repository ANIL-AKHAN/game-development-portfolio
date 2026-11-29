using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MetroDrift
{
    public class MetroStationFlow : MonoBehaviour
    {
        public MetroRoute route;
        public Transform[] modules, landmarks;
        public Renderer floor, wall;
        public const float ModuleLength=12, BackMargin=30;
        readonly List<Label> labels=new List<Label>();
        readonly List<Tint> tints=new List<Tint>();
        Vector3[] landmarkBases;
        Material floorMaterial,wallMaterial;
        MetroStationFamilies familyView;
        class Label { public TextMesh text;public Transform root,module;public int moduleIndex,station=-1;public Renderer[] surfaces;public Color[] colors;public MaterialPropertyBlock properties=new MaterialPropertyBlock(); }
        class Tint {public Renderer surface;public int moduleIndex,station=-1;public MaterialPropertyBlock properties=new MaterialPropertyBlock();}
        public bool Looping { get; private set; }
        public int CurrentStation(float distance)=>Looping?Mathf.Max(0,Mathf.FloorToInt(distance/route.stationLength))%route.stations.Length:Mathf.Clamp(Mathf.FloorToInt(distance/route.stationLength),0,route.stations.Length-1);
        public string StationName(float distance)=>route.stations[CurrentStation(distance)];
        public static float ModuleZ(int i,float travel,int count,out int cycle)
        {
            float start=i*ModuleLength,span=count*ModuleLength;
            cycle=Mathf.Max(0,Mathf.CeilToInt((travel-start-BackMargin)/span));return start+cycle*span-travel;
        }
        void Awake()
        {
            familyView=GetComponent<MetroStationFamilies>();
            landmarkBases=new Vector3[landmarks.Length];for(int i=0;i<landmarks.Length;i++)landmarkBases[i]=landmarks[i].position;
            if(floor)floorMaterial=floor.material;if(wall)wallMaterial=wall.material;
            for(int i=0;i<modules.Length;i++)foreach(var text in modules[i].GetComponentsInChildren<TextMesh>(true))if(text.name=="Label"&&text.transform.parent.name=="KADIKÖY"){
                var surfaces=new List<Renderer>();var colors=new List<Color>();foreach(var r in text.transform.parent.GetComponentsInChildren<Renderer>(true))if(!r.GetComponent<TextMesh>()){surfaces.Add(r);colors.Add(r.sharedMaterial.color);}
                labels.Add(new Label{text=text,root=text.transform.parent,module=modules[i],moduleIndex=i,surfaces=surfaces.ToArray(),colors=colors.ToArray()});
            }
            for(int i=0;i<modules.Length;i++)foreach(var surface in modules[i].GetComponentsInChildren<Renderer>())if(surface.name=="Column pink band"||surface.name=="Ceiling side neon")tints.Add(new Tint{surface=surface,moduleIndex=i});
        }
        public void Sync(MetroRun s,float distanceScale)
        {
            Looping=s.Mode==MetroMode.Endless||s.Mode==MetroMode.Daily;
            float travel=s.Distance*distanceScale,span=modules.Length*ModuleLength;
            for(int i=0;i<modules.Length;i++){modules[i].localPosition=new Vector3(0,0,ModuleZ(i,travel,modules.Length,out _));}
            foreach(var label in labels){ModuleZ(label.moduleIndex,travel,modules.Length,out int cycle);float absolute=(label.moduleIndex*ModuleLength+cycle*span+label.root.localPosition.z)/distanceScale;int station=CurrentStation(absolute);
                if(station!=label.station){label.station=station;label.text.text=route.stations[station].ToUpper(new CultureInfo("tr-TR"));label.text.characterSize=.070f*Mathf.Min(1,8f/label.text.text.Length);}
                // Fade only as a sign physically passes the camera; never blink on 12m boundaries.
                float alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,16,label.root.position.z));
                foreach(var t in label.root.GetComponentsInChildren<TextMesh>()){var c=t.color;c.a=alpha;t.color=c;}
                for(int j=0;j<label.surfaces.Length;j++){var c=label.colors[j];c.a*=alpha;label.properties.SetColor("_Color",c);label.surfaces[j].SetPropertyBlock(label.properties);}
            }
            foreach(var tint in tints){ModuleZ(tint.moduleIndex,travel,modules.Length,out int cycle);int station=CurrentStation((tint.moduleIndex*ModuleLength+cycle*span)/distanceScale);if(tint.station==station)continue;tint.station=station;string[] accents={"#E443A7","#1CE7ED","#E9BD52","#9B7FD4"};ColorUtility.TryParseHtmlString(accents[station%4],out var c);tint.properties.SetColor("_Color",c);tint.properties.SetColor("_EmissionColor",c.linear*.8f);tint.surface.SetPropertyBlock(tint.properties);}
            for(int i=0;i<landmarks.Length;i++)if(landmarks[i]){Vector3 p=landmarkBases[i];float z=p.z-travel;if(z< -BackMargin)z+=Mathf.Ceil((-BackMargin-z)/span)*span;p.z=z;landmarks[i].position=p;}
            if(floorMaterial)floorMaterial.mainTextureOffset=new Vector2(0,-travel/200*floorMaterial.mainTextureScale.y);
            if(wallMaterial)wallMaterial.mainTextureOffset=new Vector2(travel/200*wallMaterial.mainTextureScale.x,0);
            if(familyView)familyView.Sync(s,distanceScale);
        }
        void OnDestroy(){if(floorMaterial)Destroy(floorMaterial);if(wallMaterial)Destroy(wallMaterial);}
    }
}
