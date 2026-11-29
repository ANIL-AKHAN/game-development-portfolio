using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LexiconNoir
{
    public enum MotionKind{Wobble,Books,Cup,Pencils,Ivy,Frame,Chair,Lamp,Globe,Clock,Curtains,Cabinet,Drawer,Evidence}
    public sealed class RoomProp:MonoBehaviour,IPointerClickHandler,IPointerDownHandler,IPointerUpHandler,ICancelHandler
    {
        public string id,label; public MotionKind kind;
        public RectTransform moving,secondary; public Image effect,tieLeft,tieRight; public CurtainGraphic leftCloth,rightCloth;
        public Image hourHand,minuteHand,globeSurface; public bool active; public float elapsed=10,globeAngle,speed,phase; public int taps;
        Vector3 initialPosition,initialScale,initialSecondaryPosition; Quaternion initialRotation; float fromPhase,toPhase;
        RoomApplication app; Texture2D globeTexture; Color32[] front,texture,output; int[] outputIndex,texX,texY;
        StudyFurnitureMotion furniture;
        public Func<RoomProp,bool> ActivationOverride;
        public Func<int> InputGeneration;
        bool initialized;
        struct PointerStamp{public Func<int> generationSource;public int generation;}
        readonly Dictionary<int,PointerStamp> pointerStamps=new Dictionary<int,PointerStamp>();
        readonly HashSet<int> releasedPointers=new HashSet<int>();
        public bool Moving=>elapsed<Duration||speed>.025f;
        float Duration=>kind==MotionKind.Chair?.32f:kind==MotionKind.Books?.39f:kind==MotionKind.Curtains?.48f:kind==MotionKind.Cup?.51f:kind==MotionKind.Cabinet?.38f:kind==MotionKind.Drawer?.34f:.71f;
        void Awake()=>EnsureInitialized();
        public void EnsureInitialized(){if(initialized)return;initialized=true;app=GetComponentInParent<RoomApplication>(true);if(!moving)moving=(RectTransform)transform;initialPosition=moving.anchoredPosition3D;initialScale=moving.localScale;initialRotation=moving.localRotation;if(secondary)initialSecondaryPosition=secondary.anchoredPosition3D;if(kind==MotionKind.Globe)PrepareGlobe();if(kind==MotionKind.Cabinet||kind==MotionKind.Drawer)PrepareFurniture();}
        void PrepareFurniture()
        {
            furniture = StudyFurnitureMotion.Create(this);
            if (furniture == null) return;
            if (kind == MotionKind.Cabinet)
            {
                // The old right sprite pivot included the fixed casing beyond the hinge.
                moving.anchoredPosition3D = new Vector3(3, initialPosition.y, initialPosition.z);
                secondary.anchoredPosition3D = new Vector3(StudyFurnitureMotion.RightHinge, initialSecondaryPosition.y, initialSecondaryPosition.z);
            }
            furniture.SetPhase(phase);
        }
        public void OnPointerDown(PointerEventData e){if(!isActiveAndEnabled)return;var source=InputGeneration;releasedPointers.Remove(e.pointerId);pointerStamps[e.pointerId]=new PointerStamp{generationSource=source,generation=source?.Invoke()??0};}
        public void OnPointerUp(PointerEventData e){if(pointerStamps.ContainsKey(e.pointerId))releasedPointers.Add(e.pointerId);}
        // uGUI dispatches Up then Click synchronously. Drag/cancel releases with no Click
        // are cleaned after that dispatch, while each finger retains its own down context.
        void LateUpdate(){foreach(int pointerId in releasedPointers)pointerStamps.Remove(pointerId);releasedPointers.Clear();}
        void ClearPointerStamps(){pointerStamps.Clear();releasedPointers.Clear();}
        public void OnCancel(BaseEventData e)=>ClearPointerStamps();
        void OnDisable()=>ClearPointerStamps();
        void OnApplicationFocus(bool focused){if(!focused)ClearPointerStamps();}
        void OnApplicationPause(bool paused){if(paused)ClearPointerStamps();}
        public void OnPointerClick(PointerEventData e)
        {
            bool stamped=pointerStamps.TryGetValue(e.pointerId,out var stamp);pointerStamps.Remove(e.pointerId);releasedPointers.Remove(e.pointerId);
            // Every real uGUI Click starts with Down. Missing stamps stay rejected after
            // disable/re-enable or cancellation; direct legacy Activate is independent.
            if(!stamped)return;
            var source=InputGeneration;
            // A linked down remains linked even after its world binding is released.
            if(source!=null&&(stamp.generationSource!=source||stamp.generation!=source())||source==null&&stamp.generationSource!=null)return;
            var gesture=GetComponentInParent<RoomGesture>();var dossier=GetComponentInParent<V01.DossierShell>();
            if(!gameObject.activeInHierarchy||dossier&&(dossier.ModalOpen||dossier.FrontEndOpen)||e.dragging||gesture&&(gesture.IsDragging||Time.unscaledTime<gesture.BlockClickUntil))return;
            Activate();
        }
        public void Activate(){EnsureInitialized();if(ActivationOverride!=null&&ActivationOverride(this))return;taps++;if(kind==MotionKind.Evidence){app.Inspect(id);return;}elapsed=0;fromPhase=phase;active=!active;toPhase=active?1:0;if(kind==MotionKind.Globe)speed=Mathf.Min(10,speed+4);if(kind==MotionKind.Lamp&&effect)effect.gameObject.SetActive(active);app?.Notice(label+" · İncelendi.");app?.PropActivated?.Invoke(id);}
        // Stable target setter: no toggle, Notice or PropActivated. Restore never increments taps.
        public void SetTarget(bool target,bool instant,bool countActivation=false)
        {
            EnsureInitialized();if(countActivation)taps++;fromPhase=phase;active=target;toPhase=target?1:0;elapsed=instant?Duration:0;
            if(kind==MotionKind.Lamp&&effect)effect.gameObject.SetActive(target);
            if(!instant)return;phase=toPhase;
            if(kind==MotionKind.Drawer){moving.anchoredPosition3D=initialPosition+(Vector3)(StudyFurnitureMotion.DrawerTravel*phase);furniture?.SetPhase(phase);}
            else if(kind==MotionKind.Cabinet){moving.localRotation=Quaternion.Euler(0,-StudyFurnitureMotion.CabinetAngle*phase,0);if(secondary)secondary.localRotation=Quaternion.Euler(0,StudyFurnitureMotion.CabinetAngle*phase,0);furniture?.SetPhase(phase);}
            else if(kind==MotionKind.Curtains){if(leftCloth)leftCloth.SetPhase(phase);if(rightCloth)rightCloth.SetPhase(phase);if(tieLeft)tieLeft.color=new Color(1,1,1,1-phase);if(tieRight)tieRight.color=new Color(1,1,1,1-phase);}
            else{moving.anchoredPosition3D=initialPosition;moving.localRotation=initialRotation;moving.localScale=initialScale;}
        }
        void Update(){float dt=Time.unscaledDeltaTime;elapsed+=dt;if(kind==MotionKind.Clock){var now=DateTime.Now;if(hourHand)hourHand.rectTransform.localRotation=Quaternion.Euler(0,0,-((now.Hour%12)*30+now.Minute*.5f));if(minuteHand)minuteHand.rectTransform.localRotation=Quaternion.Euler(0,0,-(now.Minute*6+now.Second*.1f));moving.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.unscaledTime*3.7f)*(elapsed<.71f?10:5));return;}if(kind==MotionKind.Globe){if(speed>.025f){float next=speed*Mathf.Exp(-1.5f*dt);globeAngle+=(speed-next)/1.5f;speed=next;DrawGlobe();}else speed=0;return;}
            float t=Mathf.Clamp01(elapsed/Duration),ease=t*t*(3-2*t);phase=Mathf.Lerp(fromPhase,toPhase,ease);
            if(kind==MotionKind.Curtains){leftCloth.SetPhase(phase);rightCloth.SetPhase(phase);if(tieLeft)tieLeft.color=new Color(1,1,1,1-phase);if(tieRight)tieRight.color=new Color(1,1,1,1-phase);return;}
            if (kind == MotionKind.Cabinet)
            {
                moving.localRotation = Quaternion.Euler(0, -StudyFurnitureMotion.CabinetAngle * phase, 0);
                if (secondary) secondary.localRotation = Quaternion.Euler(0, StudyFurnitureMotion.CabinetAngle * phase, 0);
                furniture?.SetPhase(phase);
                return;
            }
            if (kind == MotionKind.Drawer)
            {
                moving.anchoredPosition3D = initialPosition + (Vector3)(StudyFurnitureMotion.DrawerTravel * phase);
                furniture?.SetPhase(phase);
                return;
            }
            if(t>=1){moving.localRotation=initialRotation;moving.anchoredPosition3D=initialPosition;return;}
            float amplitude=kind==MotionKind.Cup?3:kind==MotionKind.Pencils?4:kind==MotionKind.Frame?1.4f:kind==MotionKind.Ivy?1.2f:kind==MotionKind.Chair?1.1f:2;
            float wave=Mathf.Sin(t*Mathf.PI*4)*(1-t);moving.localRotation=initialRotation*Quaternion.Euler(0,0,amplitude*wave);
            if(kind==MotionKind.Books)moving.anchoredPosition3D=initialPosition+new Vector3(Mathf.Sin(t*Mathf.PI*2)*3*(1-t),Mathf.Sin(t*Mathf.PI)*.7f,0);
        }
        void PrepareGlobe(){if(!globeSurface)return;const int n=128;var source=globeSurface.sprite.texture;var sr=globeSurface.sprite.textureRect;front=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++)front[y*n+x]=source.GetPixelBilinear((sr.x+x/(float)(n-1)*sr.width)/source.width,(sr.y+y/(float)(n-1)*sr.height)/source.height);texture=new Color32[512*256];for(int v=0;v<256;v++){float lat=(v/255f-.5f)*Mathf.PI;for(int u=0;u<512;u++){float lon=(u/512f-.5f)*Mathf.PI*2;int x=Mathf.Clamp(Mathf.RoundToInt(63.5f+63*Mathf.Cos(lat)*Mathf.Sin(lon)),0,127),y=Mathf.Clamp(Mathf.RoundToInt(63.5f+63*Mathf.Sin(lat)),0,127);texture[v*512+u]=front[y*128+x];}}
            var indexes=new System.Collections.Generic.List<int>();var us=new System.Collections.Generic.List<int>();var vs=new System.Collections.Generic.List<int>();for(int y=0;y<n;y++)for(int x=0;x<n;x++){float nx=(x+.5f-64)/63,ny=(y+.5f-64)/63,r=nx*nx+ny*ny;if(r>1)continue;indexes.Add(y*n+x);us.Add(Mathf.FloorToInt((Mathf.Atan2(nx,Mathf.Sqrt(1-r))/(2*Mathf.PI)+.5f)*512));vs.Add(Mathf.Clamp(Mathf.RoundToInt((Mathf.Asin(ny)/Mathf.PI+.5f)*255),0,255));}outputIndex=indexes.ToArray();texX=us.ToArray();texY=vs.ToArray();output=new Color32[n*n];globeTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);globeTexture.filterMode=FilterMode.Bilinear;globeSurface.sprite=Sprite.Create(globeTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);DrawGlobe();}
        void DrawGlobe(){if(!globeTexture)return;int shift=Mathf.RoundToInt(globeAngle/(2*Mathf.PI)*512);for(int i=0;i<outputIndex.Length;i++)output[outputIndex[i]]=texture[texY[i]*512+((texX[i]+shift)%512+512)%512];globeTexture.SetPixels32(output);globeTexture.Apply(false);}
        void OnDestroy(){if(globeTexture){Destroy(globeSurface.sprite);Destroy(globeTexture);}}
    }
}
