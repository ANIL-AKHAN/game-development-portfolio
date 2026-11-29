using UnityEngine;
using UnityEngine.UI;
namespace LexiconNoir
{
    [RequireComponent(typeof(CanvasRenderer))] public sealed class CurtainGraphic:MaskableGraphic,ICanvasRaycastFilter
    {
        public Texture2D cloth; public bool mirror; [Range(0,1)]public float phase;
        public override Texture mainTexture=>cloth?cloth:Texture2D.whiteTexture;
        public float WidthAt(float t){float open=t<.53f?Mathf.Lerp(155,55,t/.53f):Mathf.Lerp(55,101,(t-.53f)/.47f);return Mathf.Lerp(open/242f,1,phase);}
        protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var r=rectTransform.rect;for(int i=0;i<48;i++){float a=i/48f,b=(i+1)/48f,wa=WidthAt(a)*r.width,wb=WidthAt(b)*r.width;float ya=r.yMax-a*r.height,yb=r.yMax-b*r.height;int n=vh.currentVertCount;vh.AddVert(new Vector3(mirror?r.xMax-wa:r.xMin,ya),color,new Vector2(mirror?1:0,1-a));vh.AddVert(new Vector3(mirror?r.xMax:r.xMin+wa,ya),color,new Vector2(mirror?0:1,1-a));vh.AddVert(new Vector3(mirror?r.xMax:r.xMin+wb,yb),color,new Vector2(mirror?0:1,1-b));vh.AddVert(new Vector3(mirror?r.xMax-wb:r.xMin,yb),color,new Vector2(mirror?1:0,1-b));vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}}
        public bool IsRaycastLocationValid(Vector2 point,Camera cam){Vector2 p;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,point,cam,out p);var r=rectTransform.rect;float t=(r.yMax-p.y)/r.height,x=(p.x-r.xMin)/r.width;return t>=0&&t<=1&&(mirror?x>=1-WidthAt(t):x<=WidthAt(t));}
        public void SetPhase(float value){phase=value;SetVerticesDirty();}
    }
}
