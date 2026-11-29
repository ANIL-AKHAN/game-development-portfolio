using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
    public static class MetroProductionM0
    {
        const string Folder="Assets/MetroDrift/Art/Production/";
        public static void Apply()
        {
            MetroAudioAssets.Generate();
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();
            if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/MetroDrift/Art","Production");
            foreach(var module in game.presentation.stationModules)
            foreach(var r in module.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled) continue;
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var original=materials[i]; if(!original) continue;
                    string name=original.name.Replace("M0 calm ","");
                    if(name!="Cyan tube"&&name!="Magenta tube") continue;
                    string path=Folder+"M0 calm "+name+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!material) { material=new Material(original); AssetDatabase.CreateAsset(material,path); }
                    material.name="M0 calm "+name;
                    Color tint=name=="Cyan tube"?new Color(.13f,.92f,.98f):new Color(1,.13f,.79f);
                    material.SetColor("_EmissionColor",tint*.62f); material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
                    EditorUtility.SetDirty(material);materials[i]=material;
                }
                r.sharedMaterials=materials;
            }
            var obstacle=AssetDatabase.LoadAssetAtPath<Material>("Assets/MetroDrift/Art/NeonStation/Obstacle graphite.mat");
            if(obstacle){obstacle.color=new Color(.32f,.34f,.43f);EditorUtility.SetDirty(obstacle);}
            var finish=game.presentation.followCamera.GetComponent<MetroImageFinish>();
            if(finish){finish.bloom=.14f;EditorUtility.SetDirty(finish);}
            game.presentation.followCamera.allowHDR=true;
            if(game.pickupText)game.pickupText.fontSize=11;
            EditorUtility.SetDirty(game.presentation);EditorUtility.SetDirty(game);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("METRO_M0_READABILITY_READY");
        }
    }
}
