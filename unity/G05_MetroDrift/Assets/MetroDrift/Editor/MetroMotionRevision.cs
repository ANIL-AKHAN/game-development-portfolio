using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroMotionRevision
    {
        const string Root="Assets/MetroDrift/";
        static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        public static void Apply()
        {
            EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;var route=game.route;
            route.stations=new[]{"Kadıköy","Ayrılık Çeşmesi","Acıbadem","Ünalan"};route.stationLength=90;EditorUtility.SetDirty(route);
            var flow=view.GetComponent<MetroStationFlow>();if(!flow)flow=view.gameObject.AddComponent<MetroStationFlow>();view.stationFlow=flow;flow.route=route;flow.modules=view.stationModules;
            var station=GameObject.Find("STATION — editable environment").transform;
            flow.landmarks=new[]{station.Find("Exit staircase")}.Where(t=>t).ToArray();flow.floor=station.Find("Tiled platform").GetComponent<Renderer>();flow.wall=station.Find("Ceramic wall").GetComponent<Renderer>();
            foreach(var sign in view.overheadSigns){if(!sign)continue;sign.gameObject.SetActive(true);foreach(var r in sign.GetComponentsInChildren<Renderer>(true)){
                var text=r.GetComponent<TextMesh>();if(text){if(text.name=="Line number")text.text="M4";continue;}
                string path=Root+"Materials/Flow fade "+r.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(r.sharedMaterial);AssetDatabase.CreateAsset(m,path);}
                m.SetFloat("_Mode",2);m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);m.SetInt("_ZWrite",0);m.DisableKeyword("_ALPHATEST_ON");m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;r.sharedMaterial=m;EditorUtility.SetDirty(m);
            }}
            foreach(var text in station.GetComponentsInChildren<TextMesh>(true))if(text.text.Contains("ÇIKIŞ")){text.text="ÇIKIŞ";text.characterSize=.045f;}
            if(!station.Find("Left platform enclosure")){var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Left platform enclosure";wall.transform.SetParent(station);wall.transform.localPosition=new Vector3(-6.25f,3,85);wall.transform.localScale=new Vector3(.22f,6,200);wall.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Ceramic tiles.mat");Object.DestroyImmediate(wall.GetComponent<Collider>());}
            if(!view.multiplierHalo){string[] rings=AssetDatabase.FindAssets("Ring_1",new[]{Root+"Art/Art01"});var mesh=rings.Select(id=>AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(id))).FirstOrDefault(m=>m);
                var halo=new GameObject("Double chips board halo",typeof(MeshFilter),typeof(MeshRenderer));halo.transform.SetParent(view.rider,false);halo.transform.localPosition=new Vector3(0,.15f,0);halo.transform.localRotation=Quaternion.Euler(90,0,0);halo.GetComponent<MeshFilter>().sharedMesh=mesh;halo.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/ART01 power Double.mat");view.multiplierHalo=halo.transform;halo.SetActive(false);
            }
            view.followCamera.fieldOfView=54;
            RestyleHud(game);EditorUtility.SetDirty(flow);EditorUtility.SetDirty(view);EditorUtility.SetDirty(game);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();Debug.Log("METRO_MOTION02_READY");
        }
        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi)
        {var existing=parent.Find(name);var t=existing?existing.GetComponent<RectTransform>():new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=min;t.anchorMax=max;t.offsetMin=lo;t.offsetMax=hi;return t;}
        static Text Label(string name,Transform parent,string value,int size,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi)
        {var r=Rect(name,parent,min,max,lo,hi);var t=r.GetComponent<Text>();if(!t)t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;t.text=value;t.color=ColorOf("f4f5ff");t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
        static void RestyleHud(MetroGame game)
        {
            string path=Root+"Art/Art01/HudPanel.png";var texture=new Texture2D(256,256,TextureFormat.RGBA32,false);
            for(int y=0;y<256;y++)for(int x=0;x<256;x++){var q=new Vector2(Mathf.Abs(x+.5f-128)-80,Mathf.Abs(y+.5f-128)-80);float d=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-48;var c=ColorOf(d> -4?"5cc4da":"362a47");c.a=Mathf.Clamp01(.5f-d)*.95f;texture.SetPixel(x,y,c);}texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spriteBorder=new Vector4(56,56,56,56);importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            foreach(string name in new[]{"Score","Chips","Journey","Pause"}){var node=game.safeArea.Find(name);if(!node)continue;var image=node.GetComponent<Image>();image.sprite=sprite;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=4;image.color=Color.white;}
            game.scoreText.fontStyle=FontStyle.BoldAndItalic;game.chipsText.fontStyle=FontStyle.BoldAndItalic;
            game.scoreText.rectTransform.offsetMax=new Vector2(-8,-20);game.chipsText.rectTransform.offsetMax=new Vector2(-8,-20);
            Label("Score caption",game.scoreText.transform.parent,"SKOR",9,new Vector2(0,1),Vector2.one,new Vector2(6,-20),new Vector2(-6,-3));
            Label("Chip caption",game.chipsText.transform.parent,"ÇİP",9,new Vector2(0,1),Vector2.one,new Vector2(6,-20),new Vector2(-6,-3));
            game.stationText=Label("Station status",game.safeArea,"M4 / KADIKÖY",10,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-99),new Vector2(-68,-81));
            game.powerText.transform.parent.GetComponent<RectTransform>().offsetMin=new Vector2(12,-128);game.powerText.transform.parent.GetComponent<RectTransform>().offsetMax=new Vector2(-68,-101);game.powerText.fontSize=10;
            var powerPanel=game.powerText.transform.parent.GetComponent<Image>();if(!powerPanel)powerPanel=game.powerText.transform.parent.gameObject.AddComponent<Image>();powerPanel.sprite=sprite;powerPanel.type=Image.Type.Sliced;powerPanel.pixelsPerUnitMultiplier=4;powerPanel.color=ColorOf("352940");powerPanel.raycastTarget=false;
            game.pickupText=Label("Pickup feedback",game.safeArea,"",11,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-151),new Vector2(-12,-131));game.pickupText.color=ColorOf("FFE184");
        }
    }
}
