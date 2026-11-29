using UnityEngine;
namespace G03.Modern
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernClubCrest : UnityEngine.UI.MaskableGraphic
    {
        protected override void Awake(){base.Awake();useLegacyMeshGeneration=false;raycastTarget=false;}
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();Rect r=rectTransform.rect;
            Vector2[] outline={new Vector2(.5f,.02f),new Vector2(.15f,.24f),new Vector2(.06f,.52f),new Vector2(.06f,.87f),new Vector2(.5f,.98f),new Vector2(.94f,.87f),new Vector2(.94f,.52f),new Vector2(.85f,.24f)};
            for(int i=0;i<outline.Length;i++)
            {
                Vector2 a=outline[i],b=outline[(i+1)%outline.Length];int v=vh.currentVertCount;
                Vector2 ia=Vector2.Lerp(a,new Vector2(.5f,.53f),.10f),ib=Vector2.Lerp(b,new Vector2(.5f,.53f),.10f);
                vh.AddVert(P(r,a),color,Vector2.zero);vh.AddVert(P(r,b),color,Vector2.zero);vh.AddVert(P(r,ib),color,Vector2.zero);vh.AddVert(P(r,ia),color,Vector2.zero);vh.AddTriangle(v,v+2,v+1);vh.AddTriangle(v,v+3,v+2);
            }
            for(int stripe=0;stripe<3;stripe++)
            {
                float x=.28f+stripe*.17f;
                Quad(vh,r,new Vector2(x,.39f),new Vector2(x+.10f,.32f),new Vector2(x+.10f,.75f),new Vector2(x,.75f));
            }
            Vector2 star=new Vector2(.5f,.85f);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5+Mathf.PI*.5f,b=(i+1)*Mathf.PI*2/5+Mathf.PI*.5f;
                Quad(vh,r,star,star+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.06f,star+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*.06f,star);
            }
        }
        private void Quad(UnityEngine.UI.VertexHelper vh,Rect r,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            int v=vh.currentVertCount;vh.AddVert(P(r,a),color,Vector2.zero);vh.AddVert(P(r,b),color,Vector2.zero);vh.AddVert(P(r,c),color,Vector2.zero);vh.AddVert(P(r,d),color,Vector2.zero);vh.AddTriangle(v,v+1,v+2);vh.AddTriangle(v,v+2,v+3);
        }
        private static Vector2 P(Rect r,Vector2 p){return new Vector2(r.xMin+p.x*r.width,r.yMin+p.y*r.height);}
    }
}
