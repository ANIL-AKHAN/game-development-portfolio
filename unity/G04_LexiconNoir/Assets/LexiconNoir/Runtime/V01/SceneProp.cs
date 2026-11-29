using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LexiconNoir.V01
{
    public enum SceneMotion { Rock, Slide, Hinge, Cloth, Roll, Press, Pendulum, Switch, Turn }
    public sealed class SceneProp:MonoBehaviour,IPointerClickHandler,IPointerDownHandler
    {
        public string id,label;
        public SceneMotion motion;
        public RectTransform moving;
        public Action clicked;
        public Vector2 travel=new Vector2(-8,-14);
        public float amplitude=1.6f,duration=.42f;
        public GameObject effect;
        public int Taps{get;private set;}
        public bool Moving=>elapsed<duration;
        public float Phase=>phase;
        public bool IsOpen=>open;
        Vector3 position,scale;Quaternion rotation;float elapsed=1,from,to,phase,startAngle;bool open;
        SceneFurnitureGraphic furniture;
        Vector2 furnitureRestEdge;
        public Func<SceneProp,bool> ActivationOverride;public Func<int> InputGeneration;
        bool initialized,pointerStamped;int pointerGeneration;
        public void Initialize(){if(initialized||!moving)return;initialized=true;position=moving.anchoredPosition3D;scale=moving.localScale;rotation=moving.localRotation;}
        public void InitializeFurniture(SceneFurnitureGraphic graphic)
        {
            furniture = graphic;
            furnitureRestEdge = graphic.MovingEdge;
            Initialize();
        }
        public void OnPointerDown(PointerEventData e){pointerGeneration=InputGeneration?.Invoke()??0;pointerStamped=true;}
        public void OnPointerClick(PointerEventData e)
        {
            if(!gameObject.activeInHierarchy||InputGeneration!=null&&(!pointerStamped||pointerGeneration!=InputGeneration()))return;
            var gesture=GetComponentInParent<RoomGesture>();
            if(e.dragging||gesture&&(gesture.IsDragging||Time.unscaledTime<gesture.BlockClickUntil))return;
            var dossier=GetComponentInParent<DossierShell>();if(dossier&&(dossier.ModalOpen||dossier.FrontEndOpen))return;
            pointerStamped=false;Activate();
        }
        public void Activate(){Initialize();if(ActivationOverride!=null&&ActivationOverride(this))return;Taps++;from=phase;startAngle=Mathf.DeltaAngle(rotation.eulerAngles.z,moving.localEulerAngles.z);open=!open;to=open?1:0;elapsed=0;if(effect)effect.SetActive(open);clicked?.Invoke();GetComponentInParent<RoomApplication>(true)?.PropActivated?.Invoke(id);}
        public void SetTarget(bool target,bool instant,bool countActivation=false){Initialize();if(countActivation)Taps++;from=phase;startAngle=Mathf.DeltaAngle(rotation.eulerAngles.z,moving.localEulerAngles.z);open=target;to=target?1:0;elapsed=instant?duration:0;if(effect)effect.SetActive(target);if(instant)Apply(1);}
        void Update(){if(elapsed>=duration)return;elapsed=Mathf.Min(duration,elapsed+Time.unscaledDeltaTime);Apply(Mathf.Clamp01(elapsed/Mathf.Max(.05f,duration)));}
        void Apply(float t)
        {
            float eased=t*t*(3-2*t);phase=Mathf.Lerp(from,to,eased);
            moving.anchoredPosition3D=position;moving.localScale=scale;moving.localRotation=rotation;
            if (furniture)
            {
                furniture.SetPhase(phase);
                Vector2 displacement = furniture.MovingEdge - furnitureRestEdge;
                moving.anchoredPosition3D = position + new Vector3(displacement.x, -displacement.y, 0);
                if (motion == SceneMotion.Hinge)
                    moving.localRotation = rotation * Quaternion.Euler(-furniture.OpeningAngle, 0, 0);
                return;
            }
            switch(motion)
            {
                case SceneMotion.Slide:moving.anchoredPosition3D=position+(Vector3)travel*phase;break;
                case SceneMotion.Hinge:moving.localRotation=rotation*Quaternion.Euler(-26*phase,0,0);break;
                case SceneMotion.Cloth:moving.localScale=new Vector3(scale.x*(1-.07f*phase),scale.y,scale.z);break;
                case SceneMotion.Press:moving.anchoredPosition3D=position+(Vector3)travel*Mathf.Sin(t*Mathf.PI);break;
                case SceneMotion.Switch:break;
                case SceneMotion.Roll:case SceneMotion.Turn:moving.localRotation=rotation*Quaternion.Euler(0,0,Mathf.Lerp(startAngle,0,eased)+Mathf.Sin(t*Mathf.PI)*amplitude*2);break;
                default:moving.localRotation=rotation*Quaternion.Euler(0,0,Mathf.Lerp(startAngle,0,eased)+Mathf.Sin(t*Mathf.PI*2)*(1-t)*amplitude);break;
            }
        }
    }
}
