using UnityEditor;

namespace LexiconNoir.Editor
{
    // Only the newly approved room/menu assets; existing prop import settings stay intact.
    public sealed class SceneRoomArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool menu=assetPath.StartsWith("Assets/LexiconNoir/Resources/FrontEnd/");
            if(!menu&&!assetPath.StartsWith("Assets/LexiconNoir/Resources/SceneRooms/"))return;
            var importer=(TextureImporter)assetImporter;
            importer.textureType=menu?TextureImporterType.Sprite:TextureImporterType.Default;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=false;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=menu;
            importer.isReadable=false;
        }
    }
}
