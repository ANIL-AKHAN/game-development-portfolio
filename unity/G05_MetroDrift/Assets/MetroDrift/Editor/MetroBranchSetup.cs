using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Author both fork paths and the physical divider as persistent shared geometry.
    public static class MetroBranchSetup
    {
        const string Folder="Assets/MetroDrift/Art/Production/Branches/";
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var view=game.presentation;
            var expansion=view.GetComponent<MetroExpansionViews>();
            if(!expansion||!expansion.RailTemplate)throw new System.InvalidOperationException("Grind templates are required first.");
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"MetroDrift/Art/Production/Branches"));AssetDatabase.Refresh();
            var storage=view.transform.Find("Expansion templates");
            var glass=FenceGlass(Load("Assets/MetroDrift/Art/Production/Stations/Station window glass.mat"));
            var steel=Load("Assets/MetroDrift/Art/Production/Stations/Station brushed alloy.mat");
            var cyan=Load("Assets/MetroDrift/Art/Production/M0 calm Cyan tube.mat");
            var gold=Load("Assets/MetroDrift/Art/NeonStation/Warning gold.mat");
            var divider=Replace(storage,"Branch divider template");
            float start=MetroBranchCatalog.DividerStart(game.route)-MetroBranchCatalog.Decision;
            float length=MetroBranchCatalog.Join-MetroBranchCatalog.Decision-start;
            float center=(start+length/2)*view.distanceScale;
            float x=MetroBranchCatalog.DividerX*view.laneWidth,h=MetroBranchCatalog.DividerHeight*view.heightScale;
            Box(divider,"Transparent security fence",new Vector3(x,h/2,center),new Vector3(MetroBranchCatalog.DividerHalfWidth*2*view.laneWidth,h,length*view.distanceScale),glass);
            foreach(float height in new[]{.06f,MetroBranchCatalog.DividerHeight})
                Box(divider,"Visible divider edge",new Vector3(x,height*view.heightScale,center),new Vector3(.04f,.04f,length*view.distanceScale),cyan);
            for(float z=start;z<=56;z+=8)
                Box(divider,"Divider fence post",new Vector3(x,h/2,z*view.distanceScale),new Vector3(.06f,h,.06f),steel);
            // Low floor paint announces the fork before the settling lead becomes a wall.
            Box(divider,"Fork floor line",new Vector3(x,.012f,start*view.distanceScale/2),new Vector3(.05f,.022f,start*view.distanceScale),gold);
            var marker=new GameObject("Branch decision cue").transform;marker.SetParent(divider,false);
            marker.localPosition=new Vector3(0,2.8f*view.heightScale,(MetroBranchCatalog.Cue-MetroBranchCatalog.Decision)*view.distanceScale);
            Label(marker,"AKTARMA  ↖  |  ↗  ÜST YOL",.038f);
            var branchView=divider.gameObject.AddComponent<MetroBranchView>();branchView.DecisionMarker=marker;
            var jump=new GameObject("Optional rail jump cue").transform;jump.SetParent(divider,false);
            jump.localPosition=new Vector3(view.laneWidth,1.7f*view.heightScale,5*view.distanceScale);Label(jump,"↑",.12f);
            expansion.DividerTemplate=divider;
            var platform=Replace(storage,"Branch raised platform template");
            var filter=platform.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=PlatformMesh(view);
            platform.gameObject.AddComponent<MeshRenderer>().sharedMaterial=steel;
            foreach(float side in new[]{-1f,1f})
                Box(platform,"Roof edge guidance",new Vector3(side*view.laneWidth*.40f,.805f*view.heightScale,27*view.distanceScale),new Vector3(.035f,.025f,37*view.distanceScale),cyan);
            expansion.BranchPlatformTemplate=platform;
            storage.gameObject.SetActive(false);EditorUtility.SetDirty(expansion);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static Material Load(string path)
        {var value=AssetDatabase.LoadAssetAtPath<Material>(path);if(!value)throw new System.InvalidOperationException(path);return value;}
        static Material FenceGlass(Material source)
        {
            string path=Folder+"Transparent divider glass.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(source){name="Transparent divider glass"};AssetDatabase.CreateAsset(material,path);}
            material.SetFloat("_Mode",3);
            material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite",0);
            material.DisableKeyword("_ALPHATEST_ON");material.DisableKeyword("_ALPHAPREMULTIPLY_ON");material.EnableKeyword("_ALPHABLEND_ON");
            material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3000;
            var color=source.color;color.a=.18f;material.color=color;EditorUtility.SetDirty(material);return material;
        }
        static Transform Replace(Transform parent,string name)
        {var old=parent.Find(name);if(old)Object.DestroyImmediate(old.gameObject);var value=new GameObject(name).transform;value.SetParent(parent,false);return value;}
        static void Box(Transform parent,string name,Vector3 center,Vector3 size,Material material)
        {var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(parent,false);box.transform.localPosition=center;box.transform.localScale=size;box.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(box.GetComponent<Collider>());}
        static void Label(Transform parent,string text,float size)
        {var mesh=parent.gameObject.AddComponent<TextMesh>();mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");mesh.fontSize=64;mesh.characterSize=size;mesh.anchor=TextAnchor.MiddleCenter;mesh.text=text;mesh.GetComponent<Renderer>().sharedMaterial=mesh.font.material;}
        static Mesh PlatformMesh(MetroPresentation view)
        {
            float w=view.laneWidth*.44f,h=.8f*view.heightScale,r=8*view.distanceScale,l=46*view.distanceScale;
            Vector3[] vertices={new Vector3(-w,0,0),new Vector3(w,0,0),new Vector3(-w,h,r),new Vector3(w,h,r),new Vector3(-w,h,l),new Vector3(w,h,l),new Vector3(-w,0,l),new Vector3(w,0,l)};
            int[] triangles={0,2,1,1,2,3,2,4,3,3,4,5,0,6,2,2,6,4,1,3,7,3,5,7,4,6,5,5,6,7,0,1,6,1,7,6};
            string path=Folder+"Branch raised platform.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh{name="Branch raised platform"};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
        }
    }
}
