using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    // One bar per actual recorded touch. Shorter bars mean less timing error.
    public sealed class ModernCoachTrend : MaskableGraphic
    {
        public ModernCoachAttempt[] Attempts;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(Attempts==null||Attempts.Length==0)return;
            var rect=rectTransform.rect;int count=Mathf.Min(20,Attempts.Length);float step=rect.width/count;
            Bar(mesh,rect.xMin,rect.yMin,rect.width,1,ModernApplication.Border);
            float max=.8f;
            for(int i=Attempts.Length-count;i<Attempts.Length;i++)max=Mathf.Max(max,(float)System.Math.Abs(Attempts[i].touchTimingError));
            for(int i=0;i<count;i++)
            {
                float value=(float)System.Math.Abs(Attempts[Attempts.Length-count+i].touchTimingError);
                Bar(mesh,rect.xMin+i*step+2,rect.yMin,Mathf.Max(1,step-4),Mathf.Max(2,rect.height*value/max),i==count-1?ModernApplication.Gold:ModernApplication.Muted);
            }
        }
        private static void Bar(VertexHelper mesh,float x,float y,float width,float height,Color color)
        {
            int start=mesh.currentVertCount;
            mesh.AddVert(new Vector3(x,y),color,Vector2.zero);mesh.AddVert(new Vector3(x,y+height),color,Vector2.zero);
            mesh.AddVert(new Vector3(x+width,y+height),color,Vector2.zero);mesh.AddVert(new Vector3(x+width,y),color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
