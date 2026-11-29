using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MetroDrift.Editor
{
    // Narrow import/finish refinement; never rebuilds the approved authored scene.
    public static class MetroClaritySetup
    {
        public static void Apply()
        {
            var changed=new List<string>();
            var paths=new List<string>{
                "Art/Textures/FloorTiles.png","Art/Art01/PeronStone.png",
                "Art/Art04Station/Stone tiles.png","Art/Art03/StoneTileNormal.png",
                "Art/Art01/FabricWeaveNormal.png","Art/PulseRunner/CarbonWeave.png",
                "Art/PulseRunner/CarbonWeaveNormal.png"};
            foreach(var path in Directory.GetFiles("Assets/MetroDrift/Art/CityLook","*.png"))
                paths.Add(path.Replace('\\','/').Substring("Assets/MetroDrift/".Length));
            foreach(var relative in paths)
            {
                string path="Assets/MetroDrift/"+relative;
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!importer)throw new InvalidOperationException("Missing clarity texture: "+path);
                importer.anisoLevel=8;importer.filterMode=FilterMode.Trilinear;
                importer.mipmapEnabled=true;importer.SaveAndReimport();changed.Add(path);
            }
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var view=UnityEngine.Object.FindAnyObjectByType<MetroPresentation>();
            var finish=view.followCamera.GetComponent<MetroImageFinish>();
            finish.detail=.28f;
            view.followCamera.allowMSAA=true;
            EditorUtility.SetDirty(finish);EditorUtility.SetDirty(view.followCamera);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            MetroReleaseSettings.Apply();AssetDatabase.SaveAssets();
            var report=new Receipt{utc=DateTime.UtcNow.ToString("o"),success=true,
                version=PlayerSettings.bundleVersion,texturePaths=changed.ToArray(),detail=finish.detail,
                cameraAllowsMsaa=view.followCamera.allowMSAA,activeQualitySamples=QualitySettings.antiAliasing};
            File.WriteAllText(Path.GetFullPath("QA/n1-clarity-setup.json"),JsonUtility.ToJson(report,true));
        }
        [Serializable] sealed class Receipt
        {public string utc,version;public bool success,cameraAllowsMsaa;public float detail;public int activeQualitySamples;public string[] texturePaths;}
    }
}
