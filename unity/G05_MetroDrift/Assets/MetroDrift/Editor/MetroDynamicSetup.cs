using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Only authored template meshes are made here; runtime moves shared assets.
    public static class MetroDynamicSetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/Dynamic/";
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            var expansion=view.GetComponent<MetroExpansionViews>();
            if(!expansion||!expansion.RailTemplate)throw new System.InvalidOperationException("Apply the grind setup before dynamic templates.");
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"MetroDrift/Art/Production/Dynamic"));AssetDatabase.Refresh();
            var storage=view.transform.Find("Expansion templates");
            var steel=Load("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat");
            var dark=Load("Assets/MetroDrift/Art/Production/Stations/Station inset panels.mat");
            var glass=Load("Assets/MetroDrift/Art/Production/Stations/Station window glass.mat");
            var cyan=Load("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            var danger=Load("Assets/MetroDrift/Art/NeonStation/Magenta tube.mat");
            var gold=Load("Assets/MetroDrift/Art/NeonStation/Warning gold.mat");
            var train=Replace(storage,"Moving train template");
            BuildTrain(train,view,steel,dark,glass,cyan,danger);expansion.TrainTemplate=train;
            var cart=Replace(storage,"Moving cart template");
            BuildCart(cart,view,steel,dark,gold,danger);expansion.MovingCartTemplate=cart;
            var gate=Replace(storage,"Timed gate template");
            BuildGate(gate,view,steel,dark,gold,danger);expansion.GateTemplate=gate;
            storage.gameObject.SetActive(false);EditorUtility.SetDirty(expansion);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("METRO_U3_DYNAMIC_TEMPLATES_READY");
        }
        static Material Load(string path)
        {var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material)throw new System.InvalidOperationException("Missing approved material: "+path);return material;}
        static Transform Replace(Transform parent,string name)
        {var old=parent.Find(name);if(old)Object.DestroyImmediate(old.gameObject);return Group(parent,name);}
        static Transform Group(Transform parent,string name)
        {var result=new GameObject(name).transform;result.SetParent(parent,false);return result;}
        static Transform Part(Transform parent,string name,PrimitiveType type,Vector3 center,Vector3 scale,Material material,Quaternion rotation=default)
        {
            var part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(parent,false);
            part.transform.localPosition=center;part.transform.localScale=scale;part.transform.localRotation=rotation==default?Quaternion.identity:rotation;
            part.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(part.GetComponent<Collider>());return part.transform;
        }
        static void Box(Transform parent,string name,float x,float y,float z,float w,float h,float d,Material material)
        {Part(parent,name,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),material);}
        static Transform Warning(Transform root,string text,float y)
        {
            var marker=Group(root,"Dynamic warning marker");marker.localPosition=new Vector3(0,y,-.35f);
            var label=marker.gameObject.AddComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=64;label.characterSize=.035f;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=Color.white;label.text=text;
            label.GetComponent<Renderer>().sharedMaterial=label.font.material;return marker;
        }
        static void BuildTrain(Transform root,MetroPresentation view,Material steel,Material dark,Material glass,Material cyan,Material danger)
        {
            float length=MetroDynamicCatalog.TrainBodyLength*view.distanceScale,height=2.8f*view.heightScale,width=view.laneWidth*.80f;
            var body=Group(root,"Train body");
            Box(body,"Train shell",0,height*.48f,length/2,width,height*.92f,length,steel);
            Box(body,"Front glass",0,height*.66f,-.025f,width*.80f,height*.27f,.07f,glass);
            Box(body,"Front lower skirt",0,height*.18f,-.035f,width*.94f,height*.26f,.08f,dark);
            foreach(float side in new[]{-1f,1f})
            {
                Box(body,"Front hazard edge",side*width*.45f,height*.52f,-.09f,.035f,height*.74f,.035f,danger);
                Box(body,"Headlight",side*width*.30f,height*.35f,-.10f,.18f,.12f,.04f,cyan);
                Box(body,"Side guidance",side*width*.505f,height*.28f,length/2,.035f,.045f,length*.96f,cyan);
                for(int window=0;window<6;window++)
                    Box(body,"Train side window",side*width*.505f,height*.64f,(window+.5f)*length/6,.045f,height*.29f,length/8,glass);
            }
            Bake(body,"Train");
            var dynamicView=root.gameObject.AddComponent<MetroDynamicView>();dynamicView.BaseHeight=2.8f;dynamicView.BaseLength=MetroDynamicCatalog.TrainBodyLength;dynamicView.WarningMarker=Warning(root,"YAKLAŞAN TREN",height+.35f);
        }
        static void BuildCart(Transform root,MetroPresentation view,Material steel,Material dark,Material gold,Material danger)
        {
            float length=1.4f*view.distanceScale,height=.60f*view.heightScale,width=view.laneWidth*.66f;
            var body=Group(root,"Cart body");
            Box(body,"Cart deck",0,.24f,length/2,width,.12f,length,steel);
            Box(body,"Suitcase large",-.16f,height*.60f,length*.45f,width*.55f,height*.65f,length*.55f,dark);
            Box(body,"Suitcase band",-.16f,height*.60f,length*.165f,width*.56f,.08f,.035f,gold);
            Box(body,"Suitcase small",width*.28f,height*.51f,length*.68f,width*.36f,height*.46f,length*.38f,steel);
            foreach(float x in new[]{-width*.46f,width*.46f})
            {
                Box(body,"Cart handle post",x,height*.52f,length*.91f,.055f,height*.90f,.055f,steel);
                Box(body,"Cart wheel rail",x,.20f,length/2,.06f,.06f,length*.95f,danger);
            }
            Box(body,"Cart handle",0,height*.96f,length*.91f,width,.06f,.06f,steel);
            Bake(body,"Cart");
            var wheels=new List<Transform>();
            foreach(float x in new[]{-width*.42f,width*.42f})foreach(float z in new[]{length*.16f,length*.84f})
                wheels.Add(Part(root,"Animated cart wheel",PrimitiveType.Cylinder,new Vector3(x,.14f,z),new Vector3(.24f,.055f,.24f),dark,Quaternion.Euler(0,0,90)));
            var dynamicView=root.gameObject.AddComponent<MetroDynamicView>();dynamicView.BaseHeight=.60f;dynamicView.BaseLength=1.4f;dynamicView.Wheels=wheels.ToArray();dynamicView.WarningMarker=Warning(root,"HAREKETLİ ARABA",height+.42f);
        }
        static void BuildGate(Transform root,MetroPresentation view,Material steel,Material dark,Material gold,Material danger)
        {
            float width=view.laneWidth*.80f,depth=1.2f*view.distanceScale,panelHeight=MetroDynamicCatalog.GateHeight*view.heightScale;
            var frame=Group(root,"Gate fixed frame");
            foreach(float side in new[]{-1f,1f})
            {
                Box(frame,"Gate side post",side*view.laneWidth*.45f,2.7f*view.heightScale/2,depth/2,.14f,2.7f*view.heightScale,depth,steel);
                Box(frame,"Gate danger edge",side*width*.52f,2.7f*view.heightScale/2,-.04f,.035f,2.7f*view.heightScale,.035f,danger);
            }
            Box(frame,"Gate fixed lintel",0,2.55f*view.heightScale,depth/2,width+.28f,.30f*view.heightScale,depth,steel);
            Bake(frame,"Gate-frame");
            var panel=Group(root,"Animated gate panel");
            float panelDepth=MetroDynamicCatalog.GatePanelLength*view.distanceScale;
            Box(panel,"Gate solid shutter",0,panelHeight/2,panelDepth/2,width,panelHeight,panelDepth,dark);
            for(int stripe=0;stripe<5;stripe++)Box(panel,"Gate shutter warning band",0,(stripe+.5f)*panelHeight/5,-.025f,width*.95f,.045f,.035f,gold);
            Bake(panel,"Gate-panel");
            var dynamicView=root.gameObject.AddComponent<MetroDynamicView>();dynamicView.Panel=panel;dynamicView.WarningMarker=Warning(root,"KAPI HAREKETLİ",2.9f*view.heightScale);
        }
        static void Bake(Transform root,string asset)
        {
            var filters=root.GetComponentsInChildren<MeshFilter>(true);var byMaterial=new Dictionary<Material,List<CombineInstance>>();
            foreach(var filter in filters)
            {
                var material=filter.GetComponent<Renderer>().sharedMaterial;
                if(!byMaterial.TryGetValue(material,out var parts))byMaterial[material]=parts=new List<CombineInstance>();
                parts.Add(new CombineInstance{mesh=filter.sharedMesh,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});
            }
            int index=0;
            foreach(var group in byMaterial)
            {
                string path=Folder+asset+"-"+index+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh){mesh=new Mesh{name=asset+" "+index};AssetDatabase.CreateAsset(mesh,path);}
                mesh.Clear();mesh.CombineMeshes(group.Value.ToArray(),true,true);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var target=Group(root,"Baked dynamic surface "+index++);target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=target.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=group.Key;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(var filter in filters)Object.DestroyImmediate(filter.gameObject);
        }
    }
}
