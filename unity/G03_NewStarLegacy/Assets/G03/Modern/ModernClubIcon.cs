using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public enum ClubIcon {Football,Phone,Shirt,Mail,Coin,Settings,Trophy,Arrow,Check}
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernClubIcon : MaskableGraphic
    {
        public ClubIcon Kind;
        public ModernClubIcon(){useLegacyMeshGeneration=false;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            var m=new ProIconMesh(vh,rectTransform.rect,color);
            switch(Kind)
            {
                case ClubIcon.Football:
                    m.Ring(.5f,.5f,.41f,.055f);m.Polygon(.5f,.5f,.14f,5);
                    for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5+.3f;m.Line(.5f+Mathf.Cos(a)*.15f,.5f+Mathf.Sin(a)*.15f,.5f+Mathf.Cos(a)*.36f,.5f+Mathf.Sin(a)*.36f,.045f);}break;
                case ClubIcon.Phone:
                    m.Outline(.27f,.08f,.46f,.84f,.045f);m.Line(.40f,.81f,.60f,.81f,.035f);m.Disc(.5f,.19f,.026f);break;
                case ClubIcon.Shirt:
                    m.Path(.055f,.32f,.89f,.08f,.72f,.23f,.57f,.34f,.64f,.34f,.12f,.66f,.12f,.66f,.64f,.77f,.57f,.92f,.72f,.68f,.89f);
                    m.Line(.32f,.89f,.40f,.79f,.045f);m.Line(.40f,.79f,.60f,.79f,.045f);m.Line(.60f,.79f,.68f,.89f,.045f);break;
                case ClubIcon.Mail:
                    m.Outline(.12f,.20f,.76f,.60f,.05f);m.Path(.045f,.13f,.76f,.50f,.45f,.87f,.76f);break;
                case ClubIcon.Coin:
                    m.Ring(.5f,.5f,.40f,.05f);m.Ring(.5f,.5f,.29f,.025f);m.Path(.045f,.61f,.69f,.40f,.69f,.36f,.55f,.62f,.45f,.58f,.31f,.36f,.31f);m.Line(.49f,.77f,.49f,.23f,.035f);break;
                case ClubIcon.Settings:
                    m.Ring(.5f,.5f,.29f,.08f);m.Ring(.5f,.5f,.10f,.04f);
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;m.Line(.5f+Mathf.Cos(a)*.27f,.5f+Mathf.Sin(a)*.27f,.5f+Mathf.Cos(a)*.41f,.5f+Mathf.Sin(a)*.41f,.12f);}break;
                case ClubIcon.Trophy:
                    m.Path(.055f,.25f,.85f,.28f,.50f,.39f,.39f,.61f,.39f,.72f,.50f,.75f,.85f,.25f,.85f);
                    m.Path(.045f,.25f,.76f,.11f,.76f,.13f,.55f,.30f,.48f);m.Path(.045f,.75f,.76f,.89f,.76f,.87f,.55f,.70f,.48f);
                    m.Line(.5f,.39f,.5f,.19f,.055f);m.Line(.30f,.16f,.70f,.16f,.055f);break;
                case ClubIcon.Arrow:m.Line(.15f,.5f,.84f,.5f,.06f);m.Path(.06f,.59f,.77f,.86f,.5f,.59f,.23f);break;
                case ClubIcon.Check:m.Path(.075f,.16f,.49f,.40f,.25f,.85f,.77f);break;
            }
        }
    }
    internal sealed class ProIconMesh
    {
        private readonly VertexHelper mesh;private readonly Rect rect;private readonly Color color;
        internal ProIconMesh(VertexHelper mesh,Rect rect,Color color){this.mesh=mesh;this.rect=rect;this.color=color;mesh.Clear();}
        private Vector2 P(float x,float y){float size=Mathf.Min(rect.width,rect.height);return rect.center+new Vector2(x-.5f,y-.5f)*size;}
        internal void Line(float x1,float y1,float x2,float y2,float width)
        {
            Vector2 a=P(x1,y1),b=P(x2,y2),n=new Vector2(-(b-a).y,(b-a).x).normalized*(width*Mathf.Min(rect.width,rect.height)*.5f);
            Quad(a-n,b-n,b+n,a+n);Disc(x1,y1,width*.5f);Disc(x2,y2,width*.5f);
        }
        internal void Path(float width,params float[] xy){for(int i=2;i<xy.Length;i+=2)Line(xy[i-2],xy[i-1],xy[i],xy[i+1],width);}
        internal void Outline(float x,float y,float w,float h,float width){Path(width,x,y,x+w,y,x+w,y+h,x,y+h,x,y);}
        internal void Ring(float x,float y,float radius,float width)
        {for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20,inner=radius-width*.5f,outer=radius+width*.5f;Quad(P(x+Mathf.Cos(a)*inner,y+Mathf.Sin(a)*inner),P(x+Mathf.Cos(a)*outer,y+Mathf.Sin(a)*outer),P(x+Mathf.Cos(b)*outer,y+Mathf.Sin(b)*outer),P(x+Mathf.Cos(b)*inner,y+Mathf.Sin(b)*inner));}}
        internal void Polygon(float x,float y,float radius,int sides)
        {Vector2 c=P(x,y);for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides+.3f,b=(i+1)*Mathf.PI*2/sides+.3f;Quad(c,P(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius),P(x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius),c);}}
        internal void Disc(float x,float y,float radius){Polygon(x,y,radius,24);}
        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d){int i=mesh.currentVertCount;mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);mesh.AddVert(d,color,Vector2.zero);mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);}
    }
}
