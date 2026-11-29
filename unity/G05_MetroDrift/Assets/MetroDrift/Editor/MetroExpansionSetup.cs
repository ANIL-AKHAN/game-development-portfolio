using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroExpansionSetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            var expansion=view.GetComponent<MetroExpansionViews>();if(!expansion)expansion=view.gameObject.AddComponent<MetroExpansionViews>();
            var old=view.transform.Find("Expansion templates");if(old)Object.DestroyImmediate(old.gameObject);
            var storage=new GameObject("Expansion templates").transform;storage.SetParent(view.transform,false);
            var root=new GameObject("Grind rail template").transform;root.SetParent(storage,false);expansion.RailTemplate=root;
            var steel=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat");
            var cyan=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            float length=MetroExpansionViews.RailLength*view.distanceScale,top=MetroExpansionViews.RailHeight*view.heightScale;
            Part(root,"Rail surface",PrimitiveType.Cylinder,new Vector3(0,top-.045f,length/2),new Vector3(.09f,length/2,.09f),Quaternion.Euler(90,0,0),steel);
            Part(root,"Rail guidance",PrimitiveType.Cube,new Vector3(0,top+.004f,length/2),new Vector3(.035f,.015f,length),Quaternion.identity,cyan);
            for(int i=0;i<4;i++){float z=(i+.5f)*length/4;Part(root,"Rail support",PrimitiveType.Cylinder,new Vector3(0,top/2,z),new Vector3(.065f,top/2,.065f),Quaternion.identity,steel);}
            var cue=new GameObject("Rail entry marker").transform;cue.SetParent(root,false);cue.localPosition=new Vector3(0,top+.50f,-.35f);
            var text=cue.gameObject.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text="↑ GRIND";text.fontSize=60;text.characterSize=.045f;text.anchor=TextAnchor.MiddleCenter;text.color=Color.cyan;text.GetComponent<Renderer>().sharedMaterial=text.font.material;
            storage.gameObject.SetActive(false);
            game.Product?.BuildExpansionUI(game);
            var product=game.GetComponent<MetroProductSession>();if(product)product.BuildExpansionUI(game);
            EditorUtility.SetDirty(expansion);if(product)EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void Part(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Quaternion rotation,Material material)
        {
            var part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localRotation=rotation;part.transform.localScale=scale;
            part.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }
}
