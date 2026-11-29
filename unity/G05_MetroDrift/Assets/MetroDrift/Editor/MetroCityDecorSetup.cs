using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Author only the three city decorations using existing approved materials.
    public static class MetroCityDecorSetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/CitySetpieces";
        [MenuItem("Metro Drift/Art/Apply city setpieces to existing station")]
        public static void Run()
        {
            BuildTemplates();
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();
            if(!game||!game.presentation)throw new InvalidOperationException("Existing MetroStation presentation required");
            Apply(game.presentation);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        public static void Apply(MetroPresentation presentation)
        {
            if(!presentation)throw new ArgumentNullException(nameof(presentation));
            var view=presentation.GetComponent<MetroCitySetpieceView>();
            if(!view)view=presentation.gameObject.AddComponent<MetroCitySetpieceView>();
            view.Templates=new GameObject[3];
            for(int i=0;i<3;i++)
            {
                view.Templates[i]=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Setpiece-"+i+".prefab");
                if(!view.Templates[i])throw new InvalidOperationException("Missing authored city setpiece "+i);
            }
            EditorUtility.SetDirty(view);
        }
        public static void BuildTemplates()
        {
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            Material[] materials={Existing("Arch blue alloy"),Existing("Cyan tube"),Existing("Magenta tube")};
            Mesh cube;
            var source=GameObject.CreatePrimitive(PrimitiveType.Cube);
            source.hideFlags=HideFlags.HideAndDontSave;
            try{cube=source.GetComponent<MeshFilter>().sharedMesh;}
            finally{Object.DestroyImmediate(source);}
            for(int setpiece=0;setpiece<3;setpiece++)
            {
                var root=new GameObject("City setpiece "+setpiece);
                try
                {
                    var groups=new[]{new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>()};
                    void Box(int m,Vector3 p,Vector3 size)
                    {groups[m].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.identity,size)});}
                    void SidePair(float z,float y,float height,float depth)
                    {
                        foreach(int side in new[]{-1,1})
                        {
                            Box(0,new Vector3(side*3.35f,y,z),new Vector3(.25f,height,depth));
                            Box(side<0?1:2,new Vector3(side*3.19f,y,z),new Vector3(.025f,height*.8f,depth*.75f));
                        }
                    }
                    // z is world meters; base canonical start is at chunk origin.
                    // All posts are beyond the outer-lane board envelope, all crossbars
                    // are above raised1.05m support+human silhouette.
                    if(setpiece==0)
                    {
                        foreach(float z in new[]{25f,34f,43f})
                        {SidePair(z*1.4f,3.2f,6.4f,.35f);Box(0,new Vector3(0,6.3f,z*1.4f),new Vector3(6.7f,.25f,.35f));}
                        foreach(int side in new[]{-1,1})
                            Box(1,new Vector3(side*3.1f,.4f,53*1.4f),new Vector3(.06f,.12f,28*1.4f));
                    }
                    else if(setpiece==1)
                    {
                        foreach(float z in new[]{28f,44f,60f,76f})SidePair(z*1.4f,1.9f,3.8f,.30f);
                        foreach(int side in new[]{-1,1})
                        {Box(0,new Vector3(side*3.35f,2.1f,52*1.4f),new Vector3(.18f,.18f,56*1.4f));
                         Box(2,new Vector3(side*3.19f,2.25f,52*1.4f),new Vector3(.04f,.06f,56*1.4f));}
                    }
                    else
                    {
                        foreach(float z in new[]{30f,48f,66f,84f})SidePair(z*1.4f,.55f,1.1f,.48f);
                        foreach(int side in new[]{-1,1})
                        {Box(0,new Vector3(side*3.35f,.6f,57*1.4f),new Vector3(.16f,.14f,60*1.4f));
                         Box(1,new Vector3(side*3.2f,.75f,57*1.4f),new Vector3(.025f,.04f,60*1.4f));}
                    }
                    for(int m=0;m<groups.Length;m++)
                    {
                        if(groups[m].Count==0)continue;
                        var mesh=new Mesh{name="City setpiece "+setpiece+" material "+m};
                        mesh.CombineMeshes(groups[m].ToArray(),true,true);
                        string path=Folder+"/Setpiece-"+setpiece+"-"+m+".asset";
                        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                        if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}
                        else AssetDatabase.CreateAsset(mesh,path);
                        var child=new GameObject("Shared material "+m,typeof(MeshFilter),typeof(MeshRenderer));
                        child.transform.SetParent(root.transform,false);
                        child.GetComponent<MeshFilter>().sharedMesh=mesh;child.GetComponent<MeshRenderer>().sharedMaterial=materials[m];
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Setpiece-"+setpiece+".prefab");
                }
                finally{Object.DestroyImmediate(root);}
            }
            AssetDatabase.SaveAssets();
        }
        static Material Existing(string name)
        {
            foreach(string id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/MetroDrift"}))
            {var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));if(m&&m.name==name)return m;}
            throw new InvalidOperationException("Missing approved neon material "+name);
        }
    }
}
