using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    public static class DossierSetup
    {
        const string Art="Assets/LexiconNoir/Art/Dossier/";
        [MenuItem("Lexicon Noir/Dosya arayüzünü hazırla")]
        public static void Upgrade()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(ProjectSetup.ScenePath))throw new System.InvalidOperationException("Kayıtlı oda sahnesi yok; yeniden oluşturulmadı.");
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            foreach(var path in new[]{Art+"InterrogationRoom.png",Art+"Suspects01.png",Art+"SealBox.png"}){
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;var options=new TextureImporterSettings();importer.ReadTextureSettings(options);options.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(options);importer.alphaIsTransparency=true;importer.isReadable=path.EndsWith("SealBox.png");importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            }
            var app=Object.FindAnyObjectByType<RoomApplication>();var shell=app.GetComponent<DossierShell>();if(!shell)shell=app.gameObject.AddComponent<DossierShell>();
            shell.interrogationArt=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"InterrogationRoom.png");shell.sealBoxArt=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"SealBox.png");shell.receiptArt=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/LexiconNoir/Art/clueNote.png");
            var sheet=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Suspects01.png");var bodies=new[]{new Rect(0,120,492,760),new Rect(493,120,585,760),new Rect(1079,120,457,760)};var faces=new[]{new Rect(100,504,310,330),new Rect(650,514,280,350),new Rect(1180,504,280,330)};
            shell.portraits=new Sprite[3];shell.heads=new Sprite[3];for(int i=0;i<3;i++){shell.portraits[i]=SaveSprite(sheet,bodies[i],"SuspectBody"+i);shell.heads[i]=SaveSprite(sheet,faces[i],"SuspectHead"+i);}
            shell.BuildInterface();EditorUtility.SetDirty(shell);EditorSceneManager.MarkSceneDirty(app.gameObject.scene);EditorSceneManager.SaveScene(app.gameObject.scene,ProjectSetup.ScenePath);AssetDatabase.SaveAssets();Debug.Log("DOSSIER_LAYOUT_2_READY");
        }
        static Sprite SaveSprite(Texture2D texture,Rect rect,string name){string path=Art+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;var sprite=Sprite.Create(texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.CreateAsset(sprite,path);return sprite;}
    }
}
