using System;
using UnityEditor;
using UnityEngine;

namespace G02.Editor
{
    // Native artwork stays 4096px on disk; GPU copies include filtered mip levels and alpha compression.
    public sealed class SapphireWheelTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(assetPath.IndexOf("/Resources/G02/WheelSapphire/",StringComparison.OrdinalIgnoreCase)<0)return;
            var importer=(TextureImporter)assetImporter;
            int size=assetPath.EndsWith("hub.png",StringComparison.OrdinalIgnoreCase)?1024:
                assetPath.EndsWith("pointer.png",StringComparison.OrdinalIgnoreCase)?512:4096;
            importer.textureType=TextureImporterType.Default;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.isReadable=false;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true;importer.maxTextureSize=size;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.compressionQuality=100;
            SetPlatform(importer,"Standalone",TextureImporterFormat.DXT5,size);
            SetPlatform(importer,"Android",TextureImporterFormat.ASTC_4x4,size);
            SetPlatform(importer,"iPhone",TextureImporterFormat.ASTC_4x4,size);
        }

        private static void SetPlatform(TextureImporter importer,string platform,TextureImporterFormat format,int size)
        {
            var settings=importer.GetPlatformTextureSettings(platform);
            settings.name=platform;settings.overridden=true;settings.maxTextureSize=size;
            settings.format=format;settings.textureCompression=TextureImporterCompression.CompressedHQ;
            settings.compressionQuality=100;importer.SetPlatformTextureSettings(settings);
        }
    }
}
