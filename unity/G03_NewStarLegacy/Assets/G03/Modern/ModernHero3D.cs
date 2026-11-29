using System.Collections.Generic;
using UnityEngine;

namespace G03.Modern
{
    /// <summary>Real geometry portraits, rendered once per cosmetic. No bitmap player atlas.</summary>
    internal static class ModernHero3D
    {
        private static readonly Dictionary<int, RenderTexture> Portraits = new Dictionary<int, RenderTexture>();
        private static RenderTexture tunnel;
        private static bool rendering;
        private const int Layer = 29;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach(var texture in Portraits.Values) if(texture){texture.Release();Release(texture);}
            Portraits.Clear();if(tunnel){tunnel.Release();Release(tunnel);}tunnel=null;rendering=false;
        }

        internal static Texture CachedPortrait(int outfit,bool matchKit,bool bust)
        {
            int key=Mathf.Clamp(outfit,0,4)+(matchKit?10:0)+(bust?20:0);
            return Portraits.TryGetValue(key,out var cached)&&cached?cached:null;
        }
        internal static Texture CachedTunnel => tunnel;

        internal static Texture Portrait(int outfit,bool matchKit,bool bust)
        {
            int key=Mathf.Clamp(outfit,0,4)+(matchKit?10:0)+(bust?20:0);
            if(Portraits.TryGetValue(key,out var cached)&&cached)return cached;
            if(rendering)return null;
            var stage=new GameObject("Modern Pro portrait render stage");stage.transform.position=new Vector3(1600,0,0);
            Color shirt=matchKit?new Color(.91f,.95f,.93f):OutfitColor(outfit);
            var actor=ModernFootballer3D.Create(stage.transform,"Deniz portrait",Layer,shirt,new Color(.04f,.13f,.10f),new Color(.67f,.44f,.30f),false,10);
            actor.Root.localRotation=Quaternion.Euler(0,165,0);
            actor.Pose(.7f,Vector2.zero,0,0,0,1,0,false);
            AddLight(stage.transform,"Portrait key",new Vector3(32,-35,0),new Color(.86f,.96f,1),.85f);
            AddLight(stage.transform,"Portrait rim",new Vector3(20,140,0),new Color(.68f,1,.65f),.35f);
            var camera=CameraFor(stage.transform,true);
            camera.transform.localPosition=bust?new Vector3(-.18f,1.52f,-2.7f):new Vector3(-.15f,1.12f,-3.5f);
            camera.transform.LookAt(stage.transform.TransformPoint(new Vector3(0,bust?1.35f:.98f,0)));
            camera.fieldOfView=bust?30:34;
            var target=Target(bust?384:384,bust?384:640,"G03 Pro portrait "+key);
            Portraits[key]=target;Render(stage,camera,target);return target;
        }

        internal static Texture Tunnel()
        {
            if(tunnel)return tunnel;
            if(rendering)return null;
            var stage=new GameObject("Modern Pro club tunnel render stage");stage.transform.position=new Vector3(1620,0,0);
            var wall=Material(new Color(.055f,.11f,.09f),.38f);var floor=Material(new Color(.08f,.12f,.11f),.7f);
            Cube(stage.transform,"Tunnel floor",new Vector3(0,-.07f,3),new Vector3(4,.12f,13),floor);
            Cube(stage.transform,"Tunnel left wall",new Vector3(-2,1.65f,3),new Vector3(.15f,3.4f,13),wall);
            Cube(stage.transform,"Tunnel right wall",new Vector3(2,1.65f,3),new Vector3(.15f,3.4f,13),wall);
            Cube(stage.transform,"Tunnel ceiling",new Vector3(0,3.4f,3),new Vector3(4,.12f,13),wall);
            var strip=Material(new Color(.63f,.92f,.71f),0,true);
            var white=Material(new Color(.74f,.81f,.77f),.2f);
            for(int i=0;i<7;i++)
            {
                float z=-1+i*1.6f;
                Cube(stage.transform,"Ceiling light "+i,new Vector3(0,3.28f,z),new Vector3(2.8f,.035f,.12f),strip);
                Cube(stage.transform,"Wall seam "+i,new Vector3(-1.90f,1.6f,z),new Vector3(.04f,2.9f,.055f),white);
                Cube(stage.transform,"Right locker "+i,new Vector3(1.86f,1.2f,z),new Vector3(.16f,2.2f,1.15f),wall);
                Cube(stage.transform,"Locker handle "+i,new Vector3(1.74f,1.1f,z-.32f),new Vector3(.05f,.24f,.04f),white);
            }
            var pitchEnd=Material(new Color(.21f,.46f,.32f),0,true);
            Cube(stage.transform,"Distant pitch light",new Vector3(0,1.4f,8.5f),new Vector3(3.5f,2.8f,.10f),pitchEnd);
            AddLight(stage.transform,"Tunnel key",new Vector3(40,-20,0),new Color(.80f,.95f,.86f),1.1f);
            AddLight(stage.transform,"Tunnel fill",new Vector3(15,145,0),new Color(.55f,.75f,.72f),.7f);
            var camera=CameraFor(stage.transform,false);camera.transform.localPosition=new Vector3(-.45f,1.4f,-2.8f);camera.transform.LookAt(stage.transform.TransformPoint(new Vector3(.3f,1.55f,6)));camera.fieldOfView=60;
            tunnel=Target(768,768,"G03 Pro tunnel");Render(stage,camera,tunnel);
            Release(wall);Release(floor);Release(strip);Release(white);Release(pitchEnd);return tunnel;
        }

        private static Color OutfitColor(int outfit)
        {
            switch(outfit){case 1:return new Color(.73f,.68f,.54f);case 2:return new Color(.12f,.40f,.39f);case 3:return new Color(.91f,.85f,.63f);case 4:return new Color(.35f,.54f,.68f);default:return new Color(.10f,.15f,.14f);}
        }
        private static Camera CameraFor(Transform parent,bool transparent)
        {
            var camera=new GameObject("Portrait render camera").AddComponent<Camera>();camera.transform.SetParent(parent,false);camera.enabled=false;camera.cullingMask=1<<Layer;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=transparent?Color.clear:new Color(.025f,.07f,.05f);camera.nearClipPlane=.05f;camera.farClipPlane=25;camera.allowHDR=false;camera.allowMSAA=true;return camera;
        }
        private static RenderTexture Target(int width,int height,string name)
        {
            var texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name=name,antiAliasing=2,filterMode=FilterMode.Bilinear};texture.Create();return texture;
        }
        private static void Render(GameObject stage,Camera camera,RenderTexture target)
        {
            rendering=true;
            try{camera.targetTexture=target;camera.aspect=target.width/(float)target.height;camera.Render();}
            finally{camera.targetTexture=null;stage.SetActive(false);Release(stage);rendering=false;}
        }
        private static void AddLight(Transform parent,string name,Vector3 angle,Color color,float intensity)
        {
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.localRotation=Quaternion.Euler(angle);light.type=LightType.Directional;light.color=color;light.intensity=intensity;light.cullingMask=1<<Layer;light.shadows=LightShadows.None;
        }
        private static Material Material(Color color,float smooth,bool emissive=false)
        {
            var material=new Material(Shader.Find("Standard"));material.color=color;material.SetFloat("_Glossiness",smooth);
            if(emissive){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.55f);}return material;
        }
        private static void Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name=name;cube.transform.SetParent(parent,false);cube.transform.localPosition=position;cube.transform.localScale=scale;cube.layer=Layer;cube.GetComponent<Renderer>().sharedMaterial=material;Release(cube.GetComponent<Collider>());
        }
        private static void Release(Object value){if(!value)return;if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);}
    }
}
