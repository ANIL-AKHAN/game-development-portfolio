using UnityEditor;
using UnityEngine;

namespace G03.Editor
{
    public sealed class G03ClubArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/G03/Resources/G03Modern/Club"))return;
            var importer=(TextureImporter)assetImporter;
            importer.textureType=TextureImporterType.Default;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency=assetPath.EndsWith("ClubPlayers.png");
            importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;
            importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;
        }
    }
}
