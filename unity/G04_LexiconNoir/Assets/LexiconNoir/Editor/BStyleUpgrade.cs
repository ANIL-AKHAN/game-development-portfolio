using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.Editor
{
    // Changes artwork and its fitting only; RoomProp's animation/input rules stay intact.
    public static class BStyleUpgrade
    {
        static string Art="Assets/LexiconNoir/Art/BStyle/",Source="BStyle";
        static bool revision;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static Sprite Load(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+name+".png");
        public static void ApplyRevision()
        {
            Art="Assets/LexiconNoir/Art/BStyleRev03/";Source="BStyleRev03";revision=true;Apply();
        }
        public static void Apply()
        {
            Directory.CreateDirectory(Art);
            Prepare("lamp-source.png","LampBody",true);
            Prepare("chair-source.png","Chair",true);
            Prepare("room-source.png","RoomBackground",false);
            Import(Path.Combine(Root,"Tools/BStyle/lampChain.png"),"LampChain");
            Import(Path.Combine(Root,"Tools/BStyle/lampLight.png"),"LampLight");
            ProjectSetup.Prepare();
            var app=UnityEngine.Object.FindAnyObjectByType<RoomApplication>();
            if(!app)throw new InvalidOperationException("Existing room not found; no scene rebuild permitted.");
            var lamp=app.Find("lamp");var chair=app.Find("chair");
            FitLamp(lamp);FitChair(chair);
            app.gesture.world.Find("Room Background").GetComponent<Image>().sprite=Load("RoomBackground");
            // Update reusable prefabs too, without unpacking/rebuilding the scene or other props.
            UpdatePrefab("lamp",FitLamp);UpdatePrefab("chair",FitChair);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
            EditorSceneManager.SaveScene(app.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("BSTYLE_UPGRADE_PASS: scene and two prefabs updated; movement engine unchanged.");
        }
        static void UpdatePrefab(string id,Action<RoomProp> change)
        {
            var path="Assets/LexiconNoir/Prefabs/Props/"+id+".prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try{change(root.GetComponent<RoomProp>());PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static void SetRect(RectTransform r,float x,float y,float w,float h,float px=0,float py=0)
        {
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(px/w,1-py/h);
            r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x+px,-y-py);
        }
        static void FitLamp(RoomProp p)
        {
            var body=p.transform.Find("Painted surface").GetComponent<Image>();body.sprite=Load("LampBody");
            float h=188,w=h*body.sprite.rect.width/body.sprite.rect.height;
            SetRect(body.rectTransform,24,0,w,h);body.preserveAspect=false;
            var chain=p.moving.GetComponent<Image>();chain.sprite=Load("LampChain");
            SetRect(chain.rectTransform,revision?24+w*.83f:134,revision?78:73,10,48,5,0);
            p.effect.sprite=Load("LampLight");SetRect(p.effect.rectTransform,90,revision?79:74,135,revision?120:125);
            p.effect.raycastTarget=false;p.effect.gameObject.SetActive(false);
        }
        static void FitChair(RoomProp p)
        {
            var image=p.moving.GetComponent<Image>();image.sprite=Load("Chair");
            float h=revision?340:365;float w=h*image.sprite.rect.width/image.sprite.rect.height;
            SetRect(image.rectTransform,(295-w)/2,365-h,w,h,w*.52f,h-7);
            image.preserveAspect=false;
        }
        static void Prepare(string source,string name,bool trim)
        {
            var bytes=File.ReadAllBytes(Path.Combine(Root,"ArtSources",Source,source));
            if(!trim){File.WriteAllBytes(Art+name+".png",bytes);Configure(name);return;}
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);tex.LoadImage(bytes);
            var pixels=tex.GetPixels32();int x0=tex.width,y0=tex.height,x1=0,y1=0;
            for(int y=0;y<tex.height;y++)for(int x=0;x<tex.width;x++)if(pixels[y*tex.width+x].a>12){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);}
            if(x0>=x1||y0>=y1)throw new InvalidDataException("Missing sprite alpha bounds: "+source);
            x0=Math.Max(0,x0-3);y0=Math.Max(0,y0-3);x1=Math.Min(tex.width-1,x1+3);y1=Math.Min(tex.height-1,y1+3);
            int w=x1-x0+1,h=y1-y0+1;var cut=new Texture2D(w,h,TextureFormat.RGBA32,false);cut.SetPixels(tex.GetPixels(x0,y0,w,h));cut.Apply();
            File.WriteAllBytes(Art+name+".png",cut.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(cut);Configure(name);
        }
        static void Import(string source,string name){File.Copy(source,Art+name+".png",true);Configure(name);}
        static void Configure(string name)
        {
            var path=Art+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;
            i.spritePixelsPerUnit=100;i.alphaIsTransparency=true;i.isReadable=true;i.mipmapEnabled=false;
            i.textureCompression=TextureImporterCompression.Uncompressed;i.npotScale=TextureImporterNPOTScale.None;i.maxTextureSize=2048;
            var settings=new TextureImporterSettings();i.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;i.SetTextureSettings(settings);i.SaveAndReimport();
        }
    }
}
