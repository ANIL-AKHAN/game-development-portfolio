using UnityEngine;
using UnityEngine.UI;

namespace G02
{
    // Blender's face and bezel share the same transparent, centred canvas.
    public sealed class SapphireWheelArtwork : MonoBehaviour
    {
        public const float HubDiameter=.276111f;
        public const float PointerDiameter=.116667f;
        public const float PointerCenter=.474444f;
        private Canvas canvas;
        private static Texture2D face,bezel,hub,pointer;
        public static Texture2D Face { get { return face!=null?face:face=Resources.Load<Texture2D>("G02/WheelSapphire/face"); } }
        public static Texture2D Bezel { get { return bezel!=null?bezel:bezel=Resources.Load<Texture2D>("G02/WheelSapphire/bezel"); } }
        public static Texture2D Hub { get { return hub!=null?hub:hub=Resources.Load<Texture2D>("G02/WheelSapphire/hub"); } }
        public static Texture2D Pointer { get { return pointer!=null?pointer:pointer=Resources.Load<Texture2D>("G02/WheelSapphire/pointer"); } }

        public static void EnsureBezel(RectTransform disk)
        {
            if(Face==null||Bezel==null||disk.Find("Sapphire Bezel")!=null)return;
            var go=new GameObject("Sapphire Bezel",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));
            go.transform.SetParent(disk,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<UnityEngine.UI.RawImage>();image.texture=Bezel;image.raycastTarget=false;
            go.AddComponent<SapphireWheelArtwork>().Align();
        }

        public static bool AddPointer(Transform parent,float x,float y,float diameter)
        {
            if(Pointer==null)return false;
            var go=new GameObject("Sapphire Pointer",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));
            go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=Vector2.one*.5f;
            rect.anchoredPosition=new Vector2(x+diameter*.5f,-(y+diameter*(.5f-PointerCenter)));
            rect.sizeDelta=Vector2.one*(diameter*PointerDiameter);
            var image=go.GetComponent<UnityEngine.UI.RawImage>();image.texture=Pointer;image.raycastTarget=false;
            return true;
        }

        public static void Quad(VertexHelper mesh,Rect rect,Color tint)
        {
            mesh.AddVert(new Vector2(rect.xMin,rect.yMin),tint,new Vector2(0,0));
            mesh.AddVert(new Vector2(rect.xMin,rect.yMax),tint,new Vector2(0,1));
            mesh.AddVert(new Vector2(rect.xMax,rect.yMax),tint,new Vector2(1,1));
            mesh.AddVert(new Vector2(rect.xMax,rect.yMin),tint,new Vector2(1,0));
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(2,3,0);
        }

        private void OnEnable(){canvas=GetComponentInParent<Canvas>();Align();}
        private void LateUpdate(){Align();}
        private void Align(){transform.rotation=canvas==null?Quaternion.identity:canvas.transform.rotation;}
    }
}
