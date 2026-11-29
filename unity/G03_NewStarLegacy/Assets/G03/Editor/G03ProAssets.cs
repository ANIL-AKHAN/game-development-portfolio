using System.IO;
using UnityEditor;
using UnityEngine;

namespace G03.Editor
{
    public static class G03ProAssets
    {
        // Runtime-created materials still need shader references in the player.
        public static void Prepare()
        {
            G03ProArtImporter.Prepare();
            const string directory="Assets/G03/Resources/G03Pro";
            Directory.CreateDirectory(directory);
            Retain(directory+"/RuntimeSurface.mat","Standard",false);
            Retain(directory+"/RuntimeEmission.mat","Standard",true);
            Retain(directory+"/RuntimeUnlit.mat","Unlit/Color",false);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        }
        private static void Retain(string path,string shaderName,bool emission)
        {
            if(AssetDatabase.LoadAssetAtPath<Material>(path))return;
            var shader=Shader.Find(shaderName);
            if(!shader)throw new System.Exception("Required Modern Pro shader missing: "+shaderName);
            var material=new Material(shader){name=Path.GetFileNameWithoutExtension(path),color=new Color(.12f,.25f,.19f)};
            if(emission){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.25f,.5f,.3f));}
            AssetDatabase.CreateAsset(material,path);
        }
    }
}
