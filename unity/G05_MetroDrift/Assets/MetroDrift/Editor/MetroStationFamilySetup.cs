using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroStationFamilySetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/Stations/";
        const string RootName="PRODUCT — station families";
        sealed class Parts
        {
            public readonly List<CombineInstance>[] Groups={new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>()};
            readonly Mesh cube,cylinder;
            public Parts(Mesh cube,Mesh cylinder){this.cube=cube;this.cylinder=cylinder;}
            public void Box(int group,float x,float y,float z,float w,float h,float d)=>Groups[group].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.identity,new Vector3(w,h,d))});
            public void Pipe(int group,float x,float y,float z,float radius,float length)=>Groups[group].Add(new CombineInstance{mesh=cylinder,transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(90,0,0),new Vector3(radius,length/2,radius))});
        }
        [MenuItem("Metro Drift/Product/Build station families")]
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"MetroDrift/Art/Production/Stations"));AssetDatabase.Refresh();
            var temporaryCube=GameObject.CreatePrimitive(PrimitiveType.Cube);var temporaryCylinder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            temporaryCube.hideFlags=temporaryCylinder.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var meshes=new Mesh[3,4];var cube=temporaryCube.GetComponent<MeshFilter>().sharedMesh;var cylinder=temporaryCylinder.GetComponent<MeshFilter>().sharedMesh;
                for(int family=0;family<3;family++)
                {
                    var parts=new Parts(cube,cylinder);Build(parts,family);
                    for(int group=0;group<4;group++)
                    {
                        string path=Folder+"Family-"+family+"-"+group+".asset";
                        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                        if(!mesh){mesh=new Mesh{name=MetroStationFamilies.FamilyName(family)+" / "+group};AssetDatabase.CreateAsset(mesh,path);}
                        mesh.Clear();mesh.CombineMeshes(parts.Groups[group].ToArray(),true,true);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);meshes[family,group]=mesh;
                    }
                }
                // Low-chroma blue neutrals, authored at OKLCH L .32/.61/.26.
                // Architecture is readable by diffuse light; hazard emission stays brighter.
                var materials=new[]{Surface("Station inset panels",Material("Arch blue alloy"),new Color(.1782f,.1942f,.2701f),.10f,.40f),
                    Surface("Station brushed alloy",Material("Rail violet alloy"),new Color(.4924f,.5104f,.587f),.12f,.46f),
                    Surface("Station window glass",Material("Ramp purple alloy"),new Color(.0537f,.1567f,.1871f),.25f,.78f),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat")};
                foreach(var material in materials)if(!material)throw new InvalidOperationException("Missing existing station material");
                var families=view.stationFlow.GetComponent<MetroStationFamilies>();if(!families)families=view.stationFlow.gameObject.AddComponent<MetroStationFamilies>();
                families.Rows=new MetroStationFamilies.Row[view.stationModules.Length];
                for(int i=0;i<view.stationModules.Length;i++)
                {
                    var module=view.stationModules[i];var old=module.Find(RootName);if(old)Object.DestroyImmediate(old.gameObject);
                    var parent=Child(RootName,module);var row=new MetroStationFamilies.Row{Module=module};families.Rows[i]=row;
                    for(int family=0;family<3;family++)
                    {
                        var root=Child(MetroStationFamilies.FamilyName(family),parent);row.Roots[family]=root.gameObject;
                        for(int group=0;group<4;group++)
                        {
                            var part=Child("Shared side architecture "+group,root);part.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[family,group];
                            var renderer=part.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[group];renderer.shadowCastingMode=ShadowCastingMode.Off;
                        }
                        AddLabel(root,MetroStationFamilies.FamilyName(family));root.gameObject.SetActive(family==0);
                    }
                }
                EditorUtility.SetDirty(families);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                Debug.Log("METRO_M4_THREE_STATION_FAMILIES_READY");
            }
            finally{Object.DestroyImmediate(temporaryCube);Object.DestroyImmediate(temporaryCylinder);}
        }
        static Material Material(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/NeonStation/"+name+".mat");
        static Material Surface(string name,Material source,Color color,float metallic,float smoothness)
        {
            string path=Folder+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(source){name=name};AssetDatabase.CreateAsset(material,path);}
            material.color=color;material.SetFloat("_Metallic",metallic);material.SetFloat("_Glossiness",smoothness);
            material.SetColor("_EmissionColor",Color.black);material.DisableKeyword("_EMISSION");EditorUtility.SetDirty(material);return material;
        }
        static Transform Child(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static void AddLabel(Transform root,string name)
        {
            var holder=Child("Side station sign",root);holder.localPosition=new Vector3(4.145f,2.72f,0);holder.localRotation=Quaternion.Euler(0,90,0);
            var text=holder.gameObject.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text=name;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.characterSize=.052f;text.fontSize=64;text.color=new Color(.63f,.88f,.94f);
            text.GetComponent<Renderer>().sharedMaterial=text.font.material;
            var renderer=text.GetComponent<Renderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static void Build(Parts p,int family)
        {
            p.Box(0,4.45f,2.72f,0,.5f,.42f,3.8f);
            if(family==0)
            {
                // Train-side doors/windows and the opposite seating/map rhythm.
                p.Box(1,-4.97f,1.40f,0,.80f,2.65f,11.5f);
                p.Box(0,-4.54f,.42f,0,.035f,.48f,11.3f);
                for(int window=0;window<6;window++)p.Box(2,-4.55f,1.69f,-4.8f+window*1.85f,.055f,.78f,1.18f);
                foreach(float z in new[]{-2.75f,2.75f})
                {
                    p.Box(0,-4.52f,1.35f,z,.05f,2.08f,1.45f);
                    p.Box(2,-4.48f,1.74f,z-.34f,.04f,.65f,.52f);p.Box(2,-4.48f,1.74f,z+.34f,.04f,.65f,.52f);
                    p.Box(3,-4.455f,1.35f,z,.025f,1.92f,.025f);
                }
                p.Box(0,4.91f,1.7f,0,.35f,3.4f,11.7f);
                foreach(float z in new[]{-3f,3f})
                {
                    p.Box(1,4.52f,.48f,z,.66f,.14f,2.1f);p.Box(1,4.76f,.88f,z,.10f,.70f,2.1f);
                    p.Box(0,4.5f,.24f,z-.78f,.16f,.40f,.14f);p.Box(0,4.5f,.24f,z+.78f,.16f,.40f,.14f);
                }
                p.Box(1,4.68f,2.02f,0,.10f,1.0f,2.7f);p.Box(2,4.61f,2.02f,0,.04f,.86f,2.52f);
                p.Box(3,4.58f,2.02f,0,.025f,.025f,2.25f);
                foreach(float z in new[]{-.85f,0,.85f})p.Box(3,4.565f,2.02f,z,.025f,.12f,.07f);
            }
            else if(family==1)
            {
                // Strong paired columns and deep side transfer portals.
                foreach(float side in new[]{-1f,1f})
                {
                    for(int column=0;column<3;column++)
                    {
                        float z=-4+column*4;
                        p.Box(1,side*4.43f,1.85f,z,.48f,3.7f,.48f);
                        p.Box(0,side*4.46f,.20f,z,.60f,.35f,.60f);
                        p.Box(3,side*4.17f,2.48f,z,.025f,.12f,.43f);
                    }
                    p.Box(0,side*5.1f,1.6f,0,.14f,3.2f,7.25f);
                    foreach(float z in new[]{-2.0f,2.0f})p.Box(1,side*4.73f,1.40f,z,1.12f,2.8f,.26f);
                    p.Box(1,side*4.73f,2.88f,0,1.12f,.30f,4.25f);
                    p.Box(3,side*4.16f,2.88f,0,.025f,.045f,3.9f);
                    p.Box(2,side*4.98f,.025f,0,1.60f,.05f,3.8f);
                }
            }
            else
            {
                // Maintenance niches, cylindrical conduits and equipment grilles.
                foreach(float side in new[]{-1f,1f})
                {
                    p.Box(0,side*5.02f,1.72f,0,.28f,3.44f,11.8f);
                    foreach(float z in new[]{-3f,3f})
                    {
                        p.Box(1,side*4.64f,.80f,z,.66f,1.6f,1.40f);
                        p.Box(2,side*4.27f,.88f,z,.04f,1.18f,1.18f);
                        p.Box(3,side*4.24f,1.32f,z,.02f,.035f,.94f);
                        for(int grille=0;grille<5;grille++)p.Box(0,side*4.235f,.50f+grille*.09f,z,.025f,.022f,1.0f);
                    }
                    p.Pipe(1,side*4.72f,2.50f,0,.12f,11.9f);p.Pipe(1,side*4.72f,2.83f,0,.085f,11.9f);
                    p.Pipe(3,side*4.69f,2.50f,0,.025f,11.9f);
                    foreach(float z in new[]{-5f,-1f,1f,5f})p.Box(1,side*4.72f,2.66f,z,.35f,.58f,.10f);
                }
            }
        }
    }
}
