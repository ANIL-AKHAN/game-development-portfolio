using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    // A reused card is a new input context even when its button GameObject is unchanged.
    public sealed class LinkedCardContextButton : UnityEngine.UI.Button, UnityEngine.EventSystems.ICancelHandler
    {
        readonly Dictionary<int,int> presses=new Dictionary<int,int>();
        readonly HashSet<int> released=new HashSet<int>();
        Func<bool> current;
        int generation;
        public void Bind(Func<bool> isCurrent){generation++;ClearPointers();current=isCurrent;}
        public void InvalidateBinding(){generation++;ClearPointers();current=null;}
        bool ContextReady=>IsActive()&&IsInteractable()&&current!=null&&current();
        void ClearPointers(){presses.Clear();released.Clear();}
        public override void OnPointerDown(UnityEngine.EventSystems.PointerEventData data)
        {
            if(data.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left)
            {
                released.Remove(data.pointerId);
                if(ContextReady)presses[data.pointerId]=generation;else presses.Remove(data.pointerId);
            }
            base.OnPointerDown(data);
        }
        public override void OnPointerUp(UnityEngine.EventSystems.PointerEventData data)
        {
            base.OnPointerUp(data);
            if(presses.ContainsKey(data.pointerId))released.Add(data.pointerId);
        }
        public override void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {
            if(data.button!=UnityEngine.EventSystems.PointerEventData.InputButton.Left)return;
            bool captured=presses.TryGetValue(data.pointerId,out int pressedGeneration);
            presses.Remove(data.pointerId);released.Remove(data.pointerId);
            if(captured&&pressedGeneration==generation&&ContextReady)base.OnPointerClick(data);
        }
        public override void OnSubmit(UnityEngine.EventSystems.BaseEventData data)
        {
            if(!ContextReady)return;
            ClearPointers();base.OnSubmit(data);
        }
        public void OnCancel(UnityEngine.EventSystems.BaseEventData data){ClearPointers();}
        protected override void OnDisable(){ClearPointers();base.OnDisable();}
        void OnApplicationFocus(bool focused){if(!focused){ClearPointers();if(IsPressed())InstantClearState();}}
        void OnApplicationPause(bool paused){if(paused){ClearPointers();if(IsPressed())InstantClearState();}}
        void LateUpdate()
        {
            // uGUI dispatches Up then Click synchronously. A drag/cancel may send only Up.
            foreach(int pointerId in released)presses.Remove(pointerId);
            released.Clear();
        }
    }
    public sealed partial class DossierShell
    {
        public bool LinkedRoomCardOpen=>linkedRoomCard&&linkedRoomCard.gameObject.activeSelf;
        public RectTransform LinkedRoomCardRoot=>linkedRoomCard;
        public string LinkedRoomCardVisibleText=>LinkedRoomCardOpen?VisibleReadingText(linkedRoomCard):"";
        RectTransform linkedRoomTabs,linkedRoomCard,linkedRoomCardContent;
        UnityEngine.UI.Text linkedRoomCardTitle;
        LinkedCardContextButton linkedRoomCardAction,linkedRoomCardSource,linkedRoomCardClose;
        readonly List<UnityEngine.UI.Button> linkedAreaButtons=new List<UnityEngine.UI.Button>();
        string selectedLinkedProp,selectedLinkedObservation;int linkedCardGeneration;bool linkedLargeText;
        void InitializeLinkedRoomsUI()
        {
            if(linkedRoomCard)return;
            linkedRoomTabs=Rect(shell,"M13AreaTabs",400,48);
            linkedRoomCard=Rect(shell,"M13CompactCard",360,300);Panel(linkedRoomCard,Paper);
            linkedRoomCardTitle=Text(linkedRoomCard,"Heading","İnceleme",21,PageInk);linkedRoomCardTitle.alignment=TextAnchor.MiddleLeft;linkedRoomCardTitle.fontStyle=FontStyle.Bold;
            linkedRoomCardContent=ReadingScroll(linkedRoomCard,"M13CardScroll",out var viewport);var scroll=(RectTransform)viewport.parent;scroll.offsetMin=new Vector2(12,176);scroll.offsetMax=new Vector2(-12,-58);
            linkedRoomCardAction=LinkedCardButton(linkedRoomCard,"M13CardAction","İncele",()=>{},true);
            linkedRoomCardSource=LinkedCardButton(linkedRoomCard,"M13CardSourceReturn","Kaynağa dön",()=>{});
            linkedRoomCardClose=LinkedCardButton(linkedRoomCard,"M13CloseCard","Geri dön",CloseLinkedRoomCard,false,true);
            linkedRoomCard.gameObject.SetActive(false);linkedRoomTabs.gameObject.SetActive(false);
        }
        LinkedCardContextButton LinkedCardButton(Transform parent,string name,string label,UnityEngine.Events.UnityAction action,bool gold=false,bool light=false)
        {
            var rt=Rect(parent,name,100,48);
            var image=Panel(rt,gold?RoomApplication.Accent:light?new Color32(244,222,182,255):new Color32(18,47,61,255));
            var b=rt.gameObject.AddComponent<LinkedCardContextButton>();b.targetGraphic=image;
            Text(rt,"Label",label,14,gold||light?PageInk:new Color32(255,238,209,255));
            b.onClick.AddListener(action);return b;
        }
        public void CloseLinkedRoomCard()
        {
            linkedCardGeneration++;selectedLinkedProp=selectedLinkedObservation=null;
            if(linkedRoomCardAction)linkedRoomCardAction.InvalidateBinding();
            if(linkedRoomCardSource)linkedRoomCardSource.InvalidateBinding();
            if(linkedRoomCardClose)linkedRoomCardClose.InvalidateBinding();
            if(linkedRoomCard)linkedRoomCard.gameObject.SetActive(false);
        }
        public bool ShowLinkedPropCard(string areaId,string propId)
        {
            if(!LinkedInputReady||areaId!=CurrentLinkedAreaId||!linkedMotors.TryGetValue(areaId+"|"+propId,out var motor)||!motor.Valid)return false;
            InitializeLinkedRoomsUI();CloseReasoningOverlays();selectedLinkedProp=propId;linkedRoomCard.gameObject.SetActive(true);linkedRoomCard.SetAsLastSibling();RenderLinkedCard();LayoutLinkedRoomsUI();return true;
        }
        public bool ShowLinkedObservationCard(string observationId)
        {
            if(!LinkedInputReady||!TryGetLinkedObservation(observationId,out _)&&!CanInspectLinkedObservation(observationId))return false;
            InitializeLinkedRoomsUI();CloseReasoningOverlays();selectedLinkedObservation=observationId;linkedRoomCard.gameObject.SetActive(true);linkedRoomCard.SetAsLastSibling();RenderLinkedCard();LayoutLinkedRoomsUI();return true;
        }
        void RenderLinkedCard()
        {
            if(!LinkedRoomCardOpen)return;
            int cardGeneration=++linkedCardGeneration,areaGeneration=LinkedAreaGeneration;string caseId=Case.id,areaId=CurrentLinkedAreaId;
            bool Current()=>cardGeneration==linkedCardGeneration&&LinkedRoomCardOpen&&IsLinkedContextCurrent(caseId,areaId,areaGeneration);
            Clear(linkedRoomCardContent);linkedRoomCardContent.anchoredPosition=Vector2.zero;linkedRoomCardAction.onClick.RemoveAllListeners();linkedRoomCardSource.onClick.RemoveAllListeners();
            linkedRoomCardSource.gameObject.SetActive(false);linkedRoomCardAction.gameObject.SetActive(true);
            if(!string.IsNullOrEmpty(selectedLinkedProp))
            {
                string propId=selectedLinkedProp;var motor=linkedMotors[areaId+"|"+propId];bool enabled=LinkedPropEnabled(areaId,propId);
                linkedRoomCardTitle.text=motor.room?motor.room.label:motor.scene?motor.scene.label:motor.expanded.Label;
                ReadingText(linkedRoomCardContent,enabled?"Açık.":"Kapalı.");
                linkedRoomCardAction.GetComponentInChildren<UnityEngine.UI.Text>().text=enabled?"Kapat":"Aç";
                linkedRoomCardAction.onClick.AddListener(()=>{if(Current())SetLinkedPropTarget(areaId,propId,!enabled);});
            }
            else
            {
                string observationId=selectedLinkedObservation;linkedRoomCardTitle.text="İnceleme";
                bool known=TryGetLinkedObservation(observationId,out var observation);
                ReadingText(linkedRoomCardContent,known?observation.Text:"İncele");
                linkedRoomCardAction.GetComponentInChildren<UnityEngine.UI.Text>().text=known?"✓ Gözlem kaydedildi":"İncele";linkedRoomCardAction.interactable=!known;
                linkedRoomCardAction.onClick.AddListener(()=>{if(Current())InspectLinkedObservation(observationId);});
                if(known&&!string.IsNullOrEmpty(observation.RelatedSourceId))
                {
                    if(TryGetLinkedRelatedSource(observationId,out var source))
                    {
                        ReadingText(linkedRoomCardContent,"İlgili kaynak: "+source.Title+" · "+source.SourceId);
                        linkedRoomCardSource.gameObject.SetActive(true);string id=source.SourceId;
                        linkedRoomCardSource.onClick.AddListener(()=>{if(Current())ReturnToReasoningSource(caseId,id);});
                    }
                    else ReadingText(linkedRoomCardContent,Case.id=="LN-06-A"?"İlgili kaynak henüz dosyada yok; perona dönebilirsin.":"İlgili kaynak henüz dosyada yok.");
                }
            }
            if(!string.IsNullOrEmpty(selectedLinkedProp))linkedRoomCardAction.interactable=true;
            linkedRoomCardAction.Bind(Current);linkedRoomCardSource.Bind(Current);linkedRoomCardClose.Bind(Current);
        }
        void RefreshLinkedRoomsUI()
        {
            if(!LinkedRoomsAvailable)return;InitializeLinkedRoomsUI();Clear(linkedRoomTabs);linkedAreaButtons.Clear();
            string caseId=Case.id,currentArea=CurrentLinkedAreaId;int generation=LinkedAreaGeneration;
            foreach(var area in LinkedRoomDefinition.Areas.Where(a=>LinkedAreaAvailable(a.Id)))
            {
                string id=area.Id;var b=Button(linkedRoomTabs,"M13Visit-"+id,area.Label,140,48);Tint(b,id==CurrentLinkedAreaId);StyleHudButton(b);
                b.onClick.AddListener(()=>{if(IsLinkedContextCurrent(caseId,currentArea,generation))VisitLinkedArea(id);});linkedAreaButtons.Add(b);
            }
            if(LinkedRoomCardOpen)RenderLinkedCard();LayoutLinkedRoomsUI();
        }
        void AppendLinkedRoomRecords(Transform parent,string location)
        {
            if(!LinkedRoomsAvailable||loadBlocked||reasoning.linkedRooms.observedIds.Length==0)return;
            var b=ReadingAction(parent,"Kaydedilen oda gözlemleri",ShowLinkedRecordedObservations);b.name="M13RecordedObservations"+location;b.GetComponent<UnityEngine.UI.LayoutElement>().minHeight=48;
        }
        public void ShowLinkedRecordedObservations()
        {
            if(!LinkedRoomsAvailable||loadBlocked||FrontEndOpen)return;
            Dialog("Oda gözlemleri");dialogHeight=600;string caseId=Case.id;
            foreach(var id in reasoning.linkedRooms.observedIds)
            {
                if(!TryGetLinkedObservation(id,out var observation))continue;Paragraph(modalBody,observation.Text);
                if(TryGetLinkedRelatedSource(id,out var source)){string sourceId=source.SourceId;var b=Action("Kaynağa dön · "+source.Title,()=>{if(Case.id==caseId)ReturnToReasoningSource(caseId,sourceId);});b.name="M13RecordedSource-"+id;}
                else if(!string.IsNullOrEmpty(observation.RelatedSourceId))Paragraph(modalBody,"İlgili kaynak henüz dosyada yok.");
            }
            Action("Geri dön",CloseModal);
        }
        void LayoutLinkedRoomsUI()
        {
            if(!linkedRoomCard)return;
            bool large=Preferences!=null&&Preferences.largeReadingText;if(large!=linkedLargeText){linkedLargeText=large;if(LinkedRoomCardOpen)RenderLinkedCard();}
            bool visible=LinkedRoomsAvailable&&!FrontEndOpen&&Page==DossierPage.CrimeScene;
            linkedRoomTabs.gameObject.SetActive(visible&&linkedAreaButtons.Count>1);
            float w=shell.rect.width,h=shell.rect.height;bool narrow=w<700;
            Top(linkedRoomTabs,78,Mathf.Min(480,w-24),48);
            float tw=Mathf.Min(480,w-24),bw=(tw-8)/2;
            for(int i=0;i<linkedAreaButtons.Count;i++){var r=(RectTransform)linkedAreaButtons[i].transform;Top(r,0,bw,48);r.anchoredPosition+=new Vector2((i-.5f)*(bw+8),0);}
            if(!LinkedRoomCardOpen)return;
            float width=narrow?w-24:Mathf.Min(360,w*.32f),height=Mathf.Min(340,h-(narrow?180:146)-90);
            Bottom(linkedRoomCard,narrow?158:136,width,Mathf.Max(220,height));if(!narrow)linkedRoomCard.anchoredPosition=new Vector2(w/2-width/2-24,136);
            Top(linkedRoomCardTitle.rectTransform,8,width-24,46);
            Bottom((RectTransform)linkedRoomCardClose.transform,12,width-24,48);
            Bottom((RectTransform)linkedRoomCardSource.transform,68,width-24,48);
            Bottom((RectTransform)linkedRoomCardAction.transform,linkedRoomCardSource.gameObject.activeSelf?124:68,width-24,48);
            var scroll=(RectTransform)linkedRoomCardContent.parent.parent;scroll.offsetMin=new Vector2(12,linkedRoomCardSource.gameObject.activeSelf?184:128);
        }
    }
}
