using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
    public static class MetroPursuitSetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var view=Object.FindAnyObjectByType<MetroPresentation>();
            var pursuit=view.GetComponent<MetroPursuitView>();if(!pursuit)pursuit=view.gameObject.AddComponent<MetroPursuitView>();
            if(pursuit.Drone)Object.DestroyImmediate(pursuit.Drone.gameObject);
            pursuit.Drone=new GameObject("Security pursuit drone").transform;pursuit.Drone.SetParent(view.transform,false);
            var steel=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat");
            var cyan=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            Part(pursuit.Drone,"Drone fuselage",PrimitiveType.Sphere,Vector3.zero,new Vector3(.34f,.14f,.28f),steel);
            Part(pursuit.Drone,"Tracking optic",PrimitiveType.Sphere,new Vector3(0,-.035f,.14f),new Vector3(.12f,.09f,.06f),cyan);
            pursuit.Rotors=new Transform[4];
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-.23f:.23f,z=i<2?-.20f:.20f;
                Part(pursuit.Drone,"Rotor arm",PrimitiveType.Cube,new Vector3(x/2,0,z/2),new Vector3(.28f,.025f,.035f),steel).localRotation=Quaternion.Euler(0,x*z>0?-40:40,0);
                Part(pursuit.Drone,"Rotor ring",PrimitiveType.Cylinder,new Vector3(x,.015f,z),new Vector3(.19f,.012f,.19f),steel);
                pursuit.Rotors[i]=Part(pursuit.Drone,"Rotor blade",PrimitiveType.Cube,new Vector3(x,.045f,z),new Vector3(.17f,.012f,.026f),cyan);
            }
            pursuit.Drone.gameObject.SetActive(false);EditorUtility.SetDirty(pursuit);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static Transform Part(Transform root,string name,PrimitiveType primitive,Vector3 position,Vector3 scale,Material material)
        {var p=GameObject.CreatePrimitive(primitive);p.name=name;p.transform.SetParent(root,false);p.transform.localPosition=position;p.transform.localScale=scale;p.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(p.GetComponent<Collider>());return p.transform;}
    }
}
