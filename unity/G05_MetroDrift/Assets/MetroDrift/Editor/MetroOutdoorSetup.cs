using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Draft only. Promote after review, then run once on the existing scene AFTER family/living setup.
    public static class MetroOutdoorSetup
    {
        const string Folder = "Assets/MetroDrift/Art/Production/Outdoors/";
        const string RootName = "S4 — outdoor module";
        sealed class Geometry
        {
            public readonly List<CombineInstance>[] Groups = { new List<CombineInstance>(), new List<CombineInstance>(), new List<CombineInstance>(), new List<CombineInstance>() };
            readonly Mesh cube;
            public Geometry(Mesh cube) { this.cube = cube; }
            public void Box(int material, Vector3 p, Vector3 size) => Groups[material].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p, Quaternion.identity, size) });
            public void TurnedBox(int material,Vector3 p,Vector3 size,float yaw)=>Groups[material].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),size)});
            public void Beam(int material, Vector3 a, Vector3 b, float width) => Groups[material].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS((a+b)*.5f, Quaternion.LookRotation(b-a), new Vector3(width,width,(b-a).magnitude)) });
        }
        public static void Apply()
        {
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            // Earlier authoring saved this exact default primitive before finally cleanup.
            // Never remove arbitrary authored cubes: match only the isolated origin helper.
            GameObject helper=null;
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if(root.name=="Cube"&&root.transform.position==Vector3.zero&&root.transform.localScale==Vector3.one&&root.GetComponent<BoxCollider>()&&root.GetComponent<MeshFilter>()&&root.GetComponent<MeshFilter>().sharedMesh.name=="Cube"&&root.GetComponent<MeshRenderer>()&&root.transform.childCount==0)
                {if(helper)throw new InvalidOperationException("Ambiguous authoring helper; preserve scene for inspection");helper=root;}
            if(helper)Object.DestroyImmediate(helper);
            var view = Object.FindAnyObjectByType<MetroPresentation>();
            if (!view || !view.stationFlow || view.stationModules == null || view.stationModules.Length == 0) throw new InvalidOperationException("Open existing MetroStation scene before S4 setup.");
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var materials = new[] { Existing("Arch blue alloy"), Existing("Rail violet alloy"), Existing("Cyan tube"), Existing("Magenta tube") };
            var temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temporary.name="S4 temporary mesh source";temporary.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var cube = temporary.GetComponent<MeshFilter>().sharedMesh;
                var meshes = new Mesh[3][];
                for (int environment = 0; environment < 3; environment++)
                {
                    var geometry = new Geometry(cube); BuildEnvironment(geometry, environment);
                    meshes[environment] = Save(geometry, "Environment-" + environment);
                }
                var rainGeometry = new Geometry(cube);
                for (int i = 0; i < 48; i++)
                {
                    // Side strips leave the central hazard/character corridor clear.
                    float x = (i%2==0?-1:1)*(3.2f+(i%7)*.22f), y = 1+(i%12)*.48f, z = -5.6f+(i*37%113)*.1f;
                    rainGeometry.Beam(2,new Vector3(x,y,z),new Vector3(x+.05f,y+.20f,z+.02f),.006f);
                }
                var rainMeshes = Save(rainGeometry,"Rain");
                var outdoor = view.GetComponent<MetroOutdoorStation>();
                if (!outdoor) outdoor = view.gameObject.AddComponent<MetroOutdoorStation>();
                // Restore old masks BEFORE replacing serialized rows during a rebuild.
                foreach(var oldRow in outdoor.Rows)
                    for(int j=0;j<oldRow.InteriorSurfaces.Length;j++)
                        if(oldRow.InteriorSurfaces[j]) oldRow.InteriorSurfaces[j].enabled=j<oldRow.InteriorEnabled.Length&&oldRow.InteriorEnabled[j];
                outdoor.Presentation = view; outdoor.Rows = new MetroOutdoorStation.Row[view.stationModules.Length];
                for (int i = 0; i < view.stationModules.Length; i++)
                {
                    var module = view.stationModules[i]; var old = module.Find(RootName); if (old) Object.DestroyImmediate(old.gameObject);
                    var interiors = new List<Renderer>(); var enabled = new List<bool>();
                    foreach (var renderer in module.GetComponentsInChildren<Renderer>(true))
                    {
                        // Explicitly keep shared floor/edge furniture. Legacy wall/ceiling are
                        // already disabled by MetroNeonStation.Apply; preserve those flags.
                        if (Keep(renderer.name)) continue;
                        interiors.Add(renderer); enabled.Add(renderer.enabled);
                    }
                    var parent = Child(RootName, module);
                    var row = new MetroOutdoorStation.Row { Module=module,InteriorSurfaces=interiors.ToArray(),InteriorEnabled=enabled.ToArray() };
                    outdoor.Rows[i]=row;
                    for(int e=0;e<3;e++)
                    {
                        var root=Child(((MetroOutdoorStation.Environment)(e+1)).ToString(),parent);
                        MakeMeshes(root,meshes[e],materials);
                        if(e==0)
                        {
                            row.RainLayers=new Transform[2];
                            for(int layer=0;layer<2;layer++){var rain=Child("Sparse side rain "+layer,root);MakeMeshes(rain,rainMeshes,materials);row.RainLayers[layer]=rain;}
                        }
                        root.gameObject.SetActive(false);row.OutdoorRoots[e]=root.gameObject;
                    }
                    // One physical sign per every third module, parented to outdoor shared root.
                    // Hide it with each outdoor root instead: signs are authored into each environment.
                    if(i%3==0) for(int e=0;e<3;e++) AddSign(row.OutdoorRoots[e].transform,MetroOutdoorStation.Name((MetroOutdoorStation.Environment)(e+1)));
                }
                var oldHorizon=view.transform.Find("S4 — stable horizon");if(oldHorizon)Object.DestroyImmediate(oldHorizon.gameObject);
                var horizon=Child("S4 — stable horizon",view.transform); outdoor.Horizon=horizon;
                var skyline=new Geometry(cube);
                for(int i=0;i<25;i++)
                {
                    float x=-65+i*5.5f,h=5+(i*17%19),z=115+(i*7%5)*3;
                    skyline.Box(0,new Vector3(x,h*.5f-2,z),new Vector3(3.5f,h,5));
                    skyline.Box(2,new Vector3(x,h-1,z-2.55f),new Vector3(1.4f,.04f,.03f));
                }
                MakeMeshes(horizon,Save(skyline,"StableHorizon"),materials);horizon.gameObject.SetActive(false);
                EditorUtility.SetDirty(outdoor);EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();
                Debug.Log("METRO_S4_OUTDOORS_READY");
            }
            finally { Object.DestroyImmediate(temporary); }
        }
        static bool Keep(string name) => name=="Neon grid platform" || name=="Neon guardrail" || name=="Neon shoulder grid" || name=="Cyan floor reflection" || name=="Magenta floor reflection";
        static Material Existing(string name)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/NeonStation/"+name+".mat");
            if(!material)throw new InvalidOperationException("Missing approved neon material "+name);return material;
        }
        static Transform Child(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static Mesh[] Save(Geometry geometry,string key)
        {
            var result=new Mesh[4];
            for(int i=0;i<4;i++)
            {
                if(geometry.Groups[i].Count==0)continue;
                string path=Folder+key+"-"+i+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh){mesh=new Mesh{name=key+" "+i};AssetDatabase.CreateAsset(mesh,path);}
                mesh.Clear();mesh.CombineMeshes(geometry.Groups[i].ToArray(),true,true);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);result[i]=mesh;
            }
            return result;
        }
        static void MakeMeshes(Transform root,Mesh[] meshes,Material[] materials)
        {
            for(int i=0;i<meshes.Length;i++)if(meshes[i])
            {
                var t=Child("Shared outdoor geometry "+i,root);t.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[i];
                var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[i];renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        static void AddSign(Transform root,string text)
        {
            var sign=Child("Physical outdoor sign",root);sign.localPosition=new Vector3(4.72f,2.4f,0);sign.localRotation=Quaternion.Euler(0,-65,0);
            var label=sign.gameObject.AddComponent<TextMesh>();label.text=text;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=64;label.characterSize=.043f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.65f,.93f,.96f);
            label.GetComponent<Renderer>().sharedMaterial=label.font.material;
        }
        static void BuildEnvironment(Geometry g,int environment)
        {
            // Original cyan/magenta arch meshes also contain lane lines. Replace only those lines.
            foreach(float x in new[]{-3.67f,-.936f,.936f,3.67f})g.Beam(x<0?2:3,new Vector3(x,.025f,-6),new Vector3(x,.025f,6),.031f);
            if(environment==0)
            {
                foreach(float side in new[]{-1f,1f})
                {
                    g.Box(0,new Vector3(side*6.6f,5.5f,0),new Vector3(3.2f,11,11.9f));
                    g.Box(1,new Vector3(side*5.1f,2.8f,0),new Vector3(.16f,1,8.8f));
                    g.Box(side<0?2:3,new Vector3(side*5.0f,2.3f,0),new Vector3(.04f,.06f,9));
                    for(int z=0;z<3;z++)for(int y=0;y<3;y++)g.Box(1,new Vector3(side*4.97f,4+y*2.1f,-4+z*4),new Vector3(.06f,1.1f,1.3f));
                    g.Box(1,new Vector3(side*4.8f,1.9f,-4),new Vector3(.10f,3.8f,.10f));
                    g.Box(2,new Vector3(side*4.6f,3.7f,-4),new Vector3(.5f,.08f,.3f));
                }
            }
            else if(environment==1)
            {
                foreach(float side in new[]{-1f,1f})
                {
                    g.Box(0,new Vector3(side*5.3f,-1.9f,0),new Vector3(.8f,4,11.9f));
                    g.Box(1,new Vector3(side*4.8f,1.4f,0),new Vector3(.13f,.13f,12));
                    foreach(float z in new[]{-4f,0,4f})g.Beam(1,new Vector3(side*4.8f,.1f,z-1.8f),new Vector3(side*4.8f,1.4f,z+1.8f),.08f);
                    g.Beam(side<0?2:3,new Vector3(side*4.8f,1.48f,-6),new Vector3(side*4.8f,1.48f,6),.035f);
                    g.Box(0,new Vector3(side*6.4f,-6,0),new Vector3(1.5f,10,1.5f));
                }
            }
            else
            {
                // Water is a side surface only; the approved gameplay floor remains untouched.
                g.Box(0,new Vector3(-11,-.9f,0),new Vector3(12,.10f,12));
                for(int z=0;z<6;z++)g.Box(2,new Vector3(-8,-.83f,-5+z*2),new Vector3(4,.012f,.025f));
                g.Box(0,new Vector3(7.2f,1.2f,0),new Vector3(3.3f,2.3f,10));
                g.TurnedBox(0,new Vector3(7.2f,1.2f,-5),new Vector3(2.33f,2.3f,2.33f),45);
                g.Box(1,new Vector3(7.2f,2.8f,0),new Vector3(2.7f,1,7));
                g.Box(1,new Vector3(7.2f,3.6f,-2),new Vector3(2.2f,.65f,2.1f));
                g.Box(0,new Vector3(7.45f,4.15f,1),new Vector3(.65f,1.2f,.8f));
                g.Box(3,new Vector3(7.45f,4.78f,1),new Vector3(.7f,.08f,.85f));
                g.Beam(1,new Vector3(6.45f,3.1f,-3),new Vector3(6.45f,5.1f,-3),.065f);
                g.Beam(2,new Vector3(6.45f,4.9f,-3),new Vector3(7.2f,4.9f,-3),.035f);
                for(int z=0;z<5;z++)g.Box(2,new Vector3(5.82f,2.9f,-2.8f+z*1.4f),new Vector3(.04f,.42f,.75f));
                foreach(float z in new[]{-4.5f,4.5f})
                {
                    g.Box(1,new Vector3(-4.8f,.5f,z),new Vector3(.25f,1,.25f));
                    g.Box(3,new Vector3(-4.8f,1.02f,z),new Vector3(.32f,.05f,.32f));
                    g.Beam(1,new Vector3(-4.8f,.75f,z),new Vector3(-7,.55f,z+1),.06f);
                }
            }
        }
    }
}
