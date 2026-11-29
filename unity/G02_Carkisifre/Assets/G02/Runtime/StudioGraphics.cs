using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace G02
{
    public static class StudioTheme
    {
        public static readonly Color Navy=Hex("10244D"), Surface=Hex("173577"), SurfaceTop=Hex("254C9E");
        public static readonly Color Gold=Hex("FFD265"), GoldShade=Hex("D99923"), Ivory=Hex("FFF8E8");
        public static readonly Color Teal=Hex("35D5D0"), TealDark=Hex("076268"), Coral=Hex("FF7166"), Muted=Hex("C4D8EF");
        public static Color Hex(string hex){Color c;ColorUtility.TryParseHtmlString("#"+hex,out c);return c;}
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StudioPanel:MaskableGraphic
    {
        public Color Top=StudioTheme.SurfaceTop,Bottom=StudioTheme.Surface,Edge=StudioTheme.Gold;
        public float Radius=15,Border=2;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect rect=rectTransform.rect;if(rect.width<=0||rect.height<=0)return;
            Polygon(mesh,rect,Radius,Edge,Edge);
            if(Border>0){rect.xMin+=Border;rect.xMax-=Border;rect.yMin+=Border;rect.yMax-=Border;}
            Polygon(mesh,rect,Mathf.Max(0,Radius-Border),Top,Bottom);
        }
        private static void Polygon(VertexHelper mesh,Rect rect,float radius,Color top,Color bottom)
        {
            float r=Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f);var points=new List<Vector2>();
            for(int corner=0;corner<4;corner++){
                Vector2 center=new Vector2(corner==0||corner==3?rect.xMax-r:rect.xMin+r,corner<2?rect.yMax-r:rect.yMin+r);
                for(int step=0;step<=8;step++){
                    float angle=(corner*90+step*90f/8)*Mathf.Deg2Rad;
                    points.Add(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r);
                }
            }
            int start=mesh.currentVertCount;mesh.AddVert(rect.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            foreach(var p in points)mesh.AddVert(p,Color.Lerp(bottom,top,Mathf.InverseLerp(rect.yMin,rect.yMax,p.y)),Vector2.zero);
            for(int i=0;i<points.Count;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%points.Count);
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StudioSymbol:MaskableGraphic
    {
        public enum Shape{Heart,Star,Pointer,Spin}
        public Shape Kind;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=rectTransform.rect;var center=rect.center;
            if (Kind == Shape.Spin)
            {
                float size = Mathf.Min(rect.width, rect.height);
                const int steps = 24;
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (30f + 293f * i / steps) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + direction * (size * .43f), color, Vector2.zero);
                    mesh.AddVert(center + direction * (size * .32f), color, Vector2.zero);
                    if (i == 0) continue;
                    int index = (i - 1) * 2;
                    mesh.AddTriangle(index, index + 1, index + 2);
                    mesh.AddTriangle(index + 2, index + 1, index + 3);
                }
                int tip = mesh.currentVertCount;
                mesh.AddVert(center + new Vector2(.46f, .28f) * size, color, Vector2.zero);
                mesh.AddVert(center + new Vector2(.43f, -.35f) * size, color, Vector2.zero);
                mesh.AddVert(center + new Vector2(.08f, -.06f) * size, color, Vector2.zero);
                mesh.AddTriangle(tip, tip + 1, tip + 2);
                return;
            }
            int count=Kind==Shape.Heart?64:Kind==Shape.Star?10:3;mesh.AddVert(center,color,Vector2.zero);
            for(int i=0;i<count;i++){
                Vector2 p;
                if(Kind==Shape.Heart){float t=i*Mathf.PI*2/count;p=new Vector2(16*Mathf.Pow(Mathf.Sin(t),3)/34,(13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t)+2)/34);}
                else if(Kind==Shape.Star){float t=i*Mathf.PI/5;float r=i%2==0?.5f:.23f;p=new Vector2(Mathf.Sin(t),Mathf.Cos(t))*r;}
                else p=i==0?new Vector2(-.5f,.5f):i==1?new Vector2(.5f,.5f):new Vector2(0,-.5f);
                mesh.AddVert(center+Vector2.Scale(p,rect.size),color,Vector2.zero);
            }
            for(int i=0;i<count;i++)mesh.AddTriangle(0,i+1,(i+1)%count+1);
        }
    }
}
