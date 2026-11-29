using UnityEngine;
using UnityEngine.EventSystems;
namespace LexiconNoir
{
    public sealed class RoomGesture:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IScrollHandler
    {
        public RectTransform world; public float zoom=1; public bool IsDragging{get;private set;}
        Vector2 lastSize; float lastPinch; bool pinching; public float BlockClickUntil{get;private set;}
        RectTransform View=>(RectTransform)transform;
        RoomApplication owner;V01.DossierShell dossier;
        bool InputBlocked=>(owner&&owner.DialogOpen)||(dossier&&(dossier.ModalOpen||dossier.FrontEndOpen));
        void Awake(){owner=GetComponentInParent<RoomApplication>();dossier=GetComponentInParent<V01.DossierShell>();}
        void OnDisable(){IsDragging=false;pinching=false;lastPinch=0;BlockClickUntil=Time.unscaledTime+.1f;}
        void Start()=>ResetView();
        void Update(){if(View.rect.size!=lastSize)ResetView();if(InputBlocked){pinching=false;lastPinch=0;return;}if(Input.touchCount==2){var a=Input.GetTouch(0);var b=Input.GetTouch(1);float d=Vector2.Distance(a.position,b.position);if(pinching&&lastPinch>1)SetZoom(zoom*d/lastPinch);pinching=true;lastPinch=d;BlockClickUntil=Time.unscaledTime+.15f;}else{pinching=false;lastPinch=0;}}
        float Width=>world.rect.width;float Height=>world.rect.height;
        float Base=>Mathf.Max(View.rect.width/Width,View.rect.height/Height);
        public void ResetView(){lastSize=View.rect.size;zoom=1;world.localScale=Vector3.one*Base;world.anchoredPosition=new Vector2(View.rect.width/2-(Mathf.Approximately(Width,1774)?810:Width*.5f)*Base,0);Clamp();}
        public void SetZoom(float value){float old=Base*zoom;zoom=Mathf.Clamp(value,1,2);float next=Base*zoom;var center=new Vector2(View.rect.width/2,-View.rect.height/2);world.anchoredPosition=center-(center-world.anchoredPosition)*(next/old);world.localScale=Vector3.one*next;Clamp();}
        public void Clamp(){var s=Base*zoom;var p=world.anchoredPosition;p.x=Mathf.Clamp(p.x,View.rect.width-Width*s,0);p.y=Mathf.Clamp(p.y,0,Height*s-View.rect.height);world.anchoredPosition=p;}
        public void Focus(RectTransform target){float s=Base*zoom;Vector2 c=(Vector2)world.InverseTransformPoint(target.TransformPoint(target.rect.center));world.anchoredPosition=new Vector2(View.rect.width/2-c.x*s,-View.rect.height*.45f-c.y*s);Clamp();}
        public void OnBeginDrag(PointerEventData e){if(InputBlocked)return;IsDragging=true;BlockClickUntil=Time.unscaledTime+.1f;}
        public void OnDrag(PointerEventData e){if(InputBlocked||pinching||!IsDragging)return;float scale=GetComponentInParent<Canvas>().scaleFactor;world.anchoredPosition+=e.delta/scale;Clamp();}
        public void OnEndDrag(PointerEventData e){IsDragging=false;BlockClickUntil=Time.unscaledTime+.1f;}
        public void OnScroll(PointerEventData e){if(!InputBlocked)SetZoom(zoom+e.scrollDelta.y*.12f);}
    }
}
