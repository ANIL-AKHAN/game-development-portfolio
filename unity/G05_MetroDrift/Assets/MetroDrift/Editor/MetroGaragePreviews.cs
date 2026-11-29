using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Native 3D thumbnails from the approved board, not concept art or a replacement mesh.
    public static class MetroGaragePreviews
    {
        const string Folder="Assets/MetroDrift/Art/Production/Garage/";
        const int Width=320,Height=160,Layer=31;
        [Serializable] sealed class Preview { public string id,path;public int boardPixels,transparentPixels; }
        [Serializable] sealed class Report { public string utc,sourceMesh,sourceDependency;public Preview[] previews; }

        [MenuItem("Metro Drift/Product/Render garage board previews")]
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();
            var product=game.GetComponent<MetroProductSession>();
            if(!product)throw new InvalidOperationException("Build product screens before garage previews.");
            product.BuildProgressionUI(game);product.BuildGaragePreviewImages();
            var source=game.presentation.board.Find(MetroPulseBoard.Marker);
            if(!source)throw new InvalidOperationException("The approved PULSE C board is missing.");
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"MetroDrift/Art/Production/Garage"));
            var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var lightStates=new bool[lights.Length];for(int i=0;i<lights.Length;i++)lightStates[i]=lights[i].enabled;
            var oldMode=RenderSettings.ambientMode;var oldAmbient=RenderSettings.ambientLight;
            GameObject clone=null,studio=null;
            var records=new List<Preview>();
            string sourcePath="";
            try
            {
                foreach(var light in lights)light.enabled=false;
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.28f,.30f,.36f);
                studio=new GameObject("Temporary garage preview studio"){hideFlags=HideFlags.HideAndDontSave};
                clone=Object.Instantiate(source.gameObject);clone.name="Temporary approved C board";
                clone.transform.position=new Vector3(500,500,500);clone.transform.rotation=Quaternion.identity;clone.transform.localScale=source.lossyScale;
                foreach(var child in clone.GetComponentsInChildren<Transform>(true)){child.gameObject.layer=Layer;child.gameObject.hideFlags=HideFlags.HideAndDontSave;}
                var renderers=clone.GetComponentsInChildren<Renderer>(true);
                if(renderers.Length==0)throw new InvalidOperationException("PULSE C has no thumbnail renderers.");
                var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                var filter=clone.GetComponentInChildren<MeshFilter>();if(filter)sourcePath=AssetDatabase.GetAssetPath(filter.sharedMesh);
                AddLight(studio.transform,new Vector3(55,-35,0),Color.white,1.25f);
                AddLight(studio.transform,new Vector3(35,150,0),new Color(.68f,.87f,1),.65f);
                AddLight(studio.transform,new Vector3(150,25,0),new Color(1,.61f,.83f),.55f);
                var cameraObject=new GameObject("Garage thumbnail camera"){hideFlags=HideFlags.HideAndDontSave};cameraObject.transform.SetParent(studio.transform);
                var camera=cameraObject.AddComponent<Camera>();camera.cullingMask=1<<Layer;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
                camera.orthographic=true;camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.aspect=Width/(float)Height;camera.allowHDR=false;camera.allowMSAA=true;
                camera.transform.position=bounds.center+new Vector3(1.05f,1.20f,-1.55f);camera.transform.LookAt(bounds.center);
                camera.orthographicSize=Fit(camera,bounds)*1.09f;
                var block=new MaterialPropertyBlock();
                for(int variant=0;variant<MetroBoardCatalog.Count;variant++)
                {
                    string id=MetroBoardCatalog.Id(variant);
                    foreach(var renderer in renderers)
                    {
                        var materials=renderer.sharedMaterials;
                        for(int slot=0;slot<materials.Length;slot++)
                        {
                            if(!materials[slot]||materials[slot].name!="PULSE_Magenta")continue;
                            if(id==MetroBoardCatalog.OriginalId){renderer.SetPropertyBlock(null,slot);continue;}
                            block.Clear();Color accent=MetroBoardCatalog.Accent(id);block.SetColor("_Color",accent);block.SetColor("_EmissionColor",accent*1.25f);renderer.SetPropertyBlock(block,slot);
                        }
                    }
                    string path=Folder+id+".png";
                    var record=Capture(camera,path);record.id=id;records.Add(record);
                }
            }
            finally
            {
                if(clone)Object.DestroyImmediate(clone);if(studio)Object.DestroyImmediate(studio);
                RenderSettings.ambientMode=oldMode;RenderSettings.ambientLight=oldAmbient;
                for(int i=0;i<lights.Length;i++)if(lights[i])lights[i].enabled=lightStates[i];
            }
            for(int i=0;i<records.Count;i++)
            {
                var image=product.GaragePreviews[i];image.sprite=ImportSprite(records[i].path);image.preserveAspect=true;image.raycastTarget=false;
                EditorUtility.SetDirty(image);
            }
            string qa=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));Directory.CreateDirectory(qa);
            File.WriteAllText(Path.Combine(qa,"m4-garage-previews.json"),JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("o"),sourceMesh=sourcePath,
                sourceDependency=string.IsNullOrEmpty(sourcePath)?"":AssetDatabase.GetAssetDependencyHash(sourcePath).ToString(),previews=records.ToArray()},true));
            EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void AddLight(Transform parent,Vector3 rotation,Color color,float intensity)
        {
            var child=new GameObject("Thumbnail studio light"){hideFlags=HideFlags.HideAndDontSave};child.transform.SetParent(parent);
            var light=child.AddComponent<Light>();light.type=LightType.Directional;child.transform.rotation=Quaternion.Euler(rotation);light.color=color;light.intensity=intensity;light.cullingMask=1<<Layer;
        }
        static float Fit(Camera camera,Bounds bounds)
        {
            float width=0,height=0;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
            {
                var point=camera.transform.InverseTransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
                width=Mathf.Max(width,Mathf.Abs(point.x));height=Mathf.Max(height,Mathf.Abs(point.y));
            }
            return Mathf.Max(height,width/camera.aspect);
        }
        static Preview Capture(Camera camera,string path)
        {
            var target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            var image=new Texture2D(Width,Height,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,Width,Height),0,0);image.Apply();
                int visible=0,transparent=0;foreach(var pixel in image.GetPixels32()){if(pixel.a>100)visible++;if(pixel.a<5)transparent++;}
                if(visible<500||transparent<500)throw new InvalidOperationException("Garage preview is empty or lost its transparent background.");
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath,"..",path)),image.EncodeToPNG());return new Preview{path=path,boardPixels=visible,transparentPixels=transparent};
            }
            finally
            {
                camera.targetTexture=null;RenderTexture.active=previous;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
            }
        }
        static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=512;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
