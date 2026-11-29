using System.IO;
using UnityEditor;
using UnityEngine;

namespace G03.Editor
{
    public sealed class G03ProArtImporter : AssetPostprocessor
    {
        private const string Directory="Assets/G03/Resources/G03ProArt/";
        private void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith(Directory)||!assetPath.EndsWith(".png"))return;
            Configure((TextureImporter)assetImporter,Path.GetFileNameWithoutExtension(assetPath));
        }
        private static void Configure(TextureImporter importer,string name)
        {
            bool world=name=="grass"||name=="crowd";
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=4096;importer.sRGBTexture=true;importer.mipmapEnabled=world;
            importer.wrapMode=world?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=world?FilterMode.Trilinear:FilterMode.Bilinear;
            importer.anisoLevel=world?8:1;importer.textureCompression=TextureImporterCompression.CompressedHQ;
        }
        public static void Prepare()
        {
            foreach(string file in System.IO.Directory.GetFiles(Directory,"*.png"))
            {
                var importer=AssetImporter.GetAtPath(file.Replace('\\','/')) as TextureImporter;if(!importer)continue;
                bool world=Path.GetFileNameWithoutExtension(file)=="grass"||Path.GetFileNameWithoutExtension(file)=="crowd";
                if(importer.npotScale==TextureImporterNPOTScale.None&&importer.mipmapEnabled==world&&importer.maxTextureSize==4096)continue;
                Configure(importer,Path.GetFileNameWithoutExtension(file));importer.SaveAndReimport();
            }
        }
    }
}
