using UnityEngine;
using UnityEngine.EventSystems;
namespace MetroDrift
{
    // Attached only to the photo viewport, never the game's gesture surface.
    public sealed class MetroPhotoDrag:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,ICancelHandler
    {
        public MetroPhotoMode Mode;
        int pointer=int.MinValue;
        public void OnBeginDrag(PointerEventData data){if(Mode&&Mode.IsOpen&&pointer==int.MinValue)pointer=data.pointerId;}
        public void OnDrag(PointerEventData data){if(data.pointerId==pointer&&Mode)Mode.Orbit(data.delta.x*.18f,-data.delta.y*.14f);}
        public void OnEndDrag(PointerEventData data){if(data.pointerId==pointer)pointer=int.MinValue;}
        public void OnCancel(BaseEventData data){pointer=int.MinValue;}
        void OnDisable(){pointer=int.MinValue;}
        void OnApplicationFocus(bool focus){if(!focus)pointer=int.MinValue;}
        void OnApplicationPause(bool paused){if(paused)pointer=int.MinValue;}
    }
}
