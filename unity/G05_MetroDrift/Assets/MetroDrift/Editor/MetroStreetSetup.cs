using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
    public static class MetroStreetSetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            var expansion=view.GetComponent<MetroExpansionViews>();
            var old=view.transform.Find("Street templates");if(old)Object.DestroyImmediate(old.gameObject);
            var storage=new GameObject("Street templates").transform;storage.SetParent(view.transform,false);
            var wall=new GameObject("Wallride template").transform;wall.SetParent(storage,false);expansion.WallRideTemplate=wall;
            var steel=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat");
            var cyan=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            float length=16*view.distanceScale;
            Part(wall,"Banked ride surface",new Vector3(.68f,1.35f,length/2),new Vector3(.10f,2.3f,length),Quaternion.Euler(0,0,-25),steel);
            for(int i=0;i<8;i++)Part(wall,"Directional cyan guidance",new Vector3(.25f,1.23f,(i+.5f)*length/8),new Vector3(.045f,.05f,.85f),Quaternion.Euler(0,0,-25),cyan);
            var marker=new GameObject("Wall entry marker").transform;marker.SetParent(wall,false);marker.localPosition=new Vector3(0,2.1f,-1.4f);
            var text=marker.gameObject.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text="↑";text.fontSize=64;text.characterSize=.07f;text.anchor=TextAnchor.MiddleCenter;text.color=Color.cyan;text.GetComponent<Renderer>().sharedMaterial=text.font.material;
            storage.gameObject.SetActive(false);EditorUtility.SetDirty(expansion);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void Part(Transform parent,string name,Vector3 position,Vector3 scale,Quaternion rotation,Material material)
        {var p=GameObject.CreatePrimitive(PrimitiveType.Cube);p.name=name;p.transform.SetParent(parent,false);p.transform.localPosition=position;p.transform.localScale=scale;p.transform.localRotation=rotation;p.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(p.GetComponent<Collider>());}
    }
}
