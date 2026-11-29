using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LexiconNoir.V01
{
    public sealed class ForensicObservation
    {
        public string id,title,description,location,relatedEvidenceId;
        public Sprite art;
    }
    public sealed class ForensicTrace:MonoBehaviour,IPointerClickHandler,IPointerDownHandler
    {
        public DossierShell owner;public int index;public bool fingerprint;
        int generation;bool stamped;
        public void OnPointerDown(PointerEventData data){generation=owner?owner.LinkedAreaGeneration:0;stamped=true;}
        public void OnPointerClick(PointerEventData e)
        {
            var gesture=GetComponentInParent<RoomGesture>();
            if(!owner||!isActiveAndEnabled||!owner.LinkedPrimaryAreaActive||owner.LinkedRoomsAvailable&&(!stamped||generation!=owner.LinkedAreaGeneration)||!owner.ForensicMode||owner.ModalOpen||owner.FrontEndOpen||e.dragging||gesture&&(gesture.IsDragging||Time.unscaledTime<gesture.BlockClickUntil))return;
            stamped=false;
            owner.InspectForensicTrace(index);
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ForensicTraceGraphic:MaskableGraphic
    {
        public bool fingerprint;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float w=r.width,h=r.height;
            if(fingerprint)
            {
                for(int ridge=0;ridge<11;ridge++)
                {
                    float rx=w*(.045f+ridge*.037f),ry=h*(.07f+ridge*.035f);Vector2 last=Vector2.zero;
                    for(int j=0;j<=38;j++){float a=(-.28f+j/38f*1.62f)*Mathf.PI;var p=r.center+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry);if(j>0)Line(vh,last,p,w*.018f);last=p;}
                }
            }
            else
            {
                for(int foot=0;foot<2;foot++)
                {
                    var c=r.center+new Vector2((foot==0?-.22f:.22f)*w,(foot==0?.16f:-.16f)*h);
                    for(int j=0;j<7;j++){float y=j*h*.035f;float half=w*(.065f+.027f*Mathf.Sin(j/6f*Mathf.PI));Line(vh,c+new Vector2(-half,y),c+new Vector2(half,y+.012f*h),h*.019f);}
                    for(int j=0;j<3;j++)Line(vh,c+new Vector2(-w*.06f,-h*(.06f+j*.03f)),c+new Vector2(w*.06f,-h*(.06f+j*.03f)),h*.021f);
                }
            }
        }
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width)
        {
            var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*width*.5f;int i=vh.currentVertCount;
            vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
    }
}
