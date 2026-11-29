using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    // Vector outline samples the approved painting. The moving object and its stationary
    // clean plate use identical UVs, avoiding replacement illustrations or double objects.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ScenePieceGraphic:MaskableGraphic,ICanvasRaycastFilter
    {
        public Texture2D painting;
        public Vector2[] outline;
        public Vector2 origin;
        public override Texture mainTexture=>painting?painting:s_WhiteTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!painting||outline==null||outline.Length<3)return;
            foreach(var p in outline)vh.AddVert(new Vector3(p.x-origin.x,origin.y-p.y),color,new Vector2(p.x/1536f,1-p.y/1024f));
            var ids=new List<int>();float area=0;
            for(int i=0;i<outline.Length;i++){ids.Add(i);area+=Cross(outline[i],outline[(i+1)%outline.Length]);}
            float sign=area>=0?1:-1;int guard=outline.Length*outline.Length;
            while(ids.Count>2&&guard-->0)
            {
                bool clipped=false;
                for(int j=0;j<ids.Count;j++)
                {
                    int a=ids[(j+ids.Count-1)%ids.Count],b=ids[j],c=ids[(j+1)%ids.Count];
                    if(Cross(outline[b]-outline[a],outline[c]-outline[b])*sign<=.001f)continue;
                    bool inside=false;
                    foreach(int k in ids){if(k==a||k==b||k==c)continue;if(InTriangle(outline[k],outline[a],outline[b],outline[c],sign)){inside=true;break;}}
                    if(inside)continue;
                    vh.AddTriangle(a,b,c);ids.RemoveAt(j);clipped=true;break;
                }
                if(!clipped)break;
            }
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool InTriangle(Vector2 p,Vector2 a,Vector2 b,Vector2 c,float sign)=>Cross(b-a,p-a)*sign>=0&&Cross(c-b,p-b)*sign>=0&&Cross(a-c,p-c)*sign>=0;
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera camera)
        {
            if(outline==null)return false;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screenPoint,camera,out var local))return false;
            Vector2 p=new Vector2(local.x+origin.x,origin.y-local.y);bool hit=false;
            for(int i=0,j=outline.Length-1;i<outline.Length;j=i++)
            {var a=outline[i];var b=outline[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)hit=!hit;}
            return hit;
        }
    }
}
