using UnityEngine;
using UnityEngine.EventSystems;

namespace LexiconNoir.V01
{
    public sealed class SceneEvidenceTarget:MonoBehaviour,IPointerClickHandler,IPointerDownHandler
    {
        public DossierShell owner;public int index;
        int generation;bool stamped;
        public void OnPointerDown(PointerEventData data){generation=owner?owner.LinkedAreaGeneration:0;stamped=true;}
        public void OnPointerClick(PointerEventData e)
        {
            if(!owner||!gameObject.activeInHierarchy||owner.ModalOpen||owner.FrontEndOpen||!owner.LinkedPrimaryAreaActive||owner.LinkedRoomsAvailable&&(!stamped||!owner.LinkedEvidencePointerCurrent(generation)))return;
            var gesture=GetComponentInParent<RoomGesture>();
            if(e.dragging||gesture&&(gesture.IsDragging||Time.unscaledTime<gesture.BlockClickUntil))return;
            stamped=false;
            var prop=GetComponentInParent<SceneProp>();if(prop)prop.Activate();
            owner.InspectEvidence(index);
        }
    }
}
