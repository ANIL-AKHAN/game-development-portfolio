using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        RectTransform linkedPrimaryWorld,linkedActiveWorld;
        string linkedPrimaryRoomId;
        readonly Dictionary<string,LinkedMotor> linkedMotors=new Dictionary<string,LinkedMotor>(StringComparer.Ordinal);
        readonly List<LinkedRoomMarkTarget> linkedMarks=new List<LinkedRoomMarkTarget>();
        sealed class LinkedMotor
        {
            internal RoomProp room;internal SceneProp scene;internal ExpandedRoomMotionProp expanded;
            internal bool Valid=>room||scene||expanded;
            internal void Apply(bool on,bool instant,bool count){if(room)room.SetTarget(on,instant,count);else if(scene)scene.SetTarget(on,instant,count);else if(expanded)expanded.SetTarget(on,instant,count);}
            internal RectTransform Moving=>room?room.moving:scene?scene.moving:expanded?expanded.Moving:null;
            internal void Clear(){if(room){room.ActivationOverride=null;room.InputGeneration=null;}if(scene){scene.ActivationOverride=null;scene.InputGeneration=null;}if(expanded){expanded.ActivationOverride=null;expanded.InputGeneration=null;}}
        }
        void ReleaseLinkedWorldBindings()
        {
            LinkedAreaGeneration++;CloseLinkedRoomCard();
            foreach(var motor in linkedMotors.Values)motor.Clear();linkedMotors.Clear();
            foreach(var mark in linkedMarks)if(mark){mark.gameObject.SetActive(false);Destroy(mark.gameObject);}linkedMarks.Clear();
            linkedActiveWorld=null;linkedPrimaryWorld=null;linkedPrimaryRoomId=null;
        }
        RectTransform LinkedWorldForArea(string areaId)=>areaId=="primary"?linkedPrimaryWorld:LinkedRoomDefinition?.Area(areaId)?.World=="Study"?originalWorld:null;
        void PrepareLinkedRoomWorlds()
        {
            if(!LinkedRoomsAvailable)return;
            linkedPrimaryWorld=app.gesture.world;linkedPrimaryRoomId=CurrentRoomId;
            foreach(var definition in LinkedRoomDefinition.Props)
            {
                var world=LinkedWorldForArea(definition.AreaId);if(!world)throw new InvalidOperationException("Bağlı alanın gerçek oda kökü eksik.");
                var motor=new LinkedMotor();
                if(definition.Motor=="RoomLamp"||definition.Motor=="RoomDrawer")
                {motor.room=world.GetComponentsInChildren<RoomProp>(true).FirstOrDefault(p=>p.id==definition.Id);if(motor.room)motor.room.EnsureInitialized();}
                else if(definition.Motor=="ExpandedLight")motor.expanded=world.GetComponentsInChildren<ExpandedRoomMotionProp>(true).FirstOrDefault(p=>p.Id==definition.Id&&p.Kind=="Light");
                else motor.scene=world.GetComponentsInChildren<SceneProp>(true).FirstOrDefault(p=>p.id==definition.Id);
                if(!motor.Valid)throw new InvalidOperationException("Bağlı eşyanın gerçek motoru eksik: "+definition.Id);
                linkedMotors.Add(definition.Key,motor);
            }
            foreach(var mark in LinkedRoomDefinition.Marks)BuildLinkedMark(mark);
            SwitchLinkedAreaWorld(true);InitializeLinkedRoomsUI();RefreshLinkedRoomsUI();
        }
        void BindLinkedMotorInputs()
        {
            string caseId=Case.id;int generation=LinkedAreaGeneration;
            foreach(var entry in linkedMotors)
            {
                string key=entry.Key;var definition=LinkedRoomDefinition.Props.Single(p=>p.Key==key);string area=definition.AreaId,id=definition.Id;
                bool Intercept(){if(IsLinkedContextCurrent(caseId,area,generation))SetLinkedPropTarget(area,id,!LinkedPropEnabled(area,id));return true;}
                if(entry.Value.room){entry.Value.room.ActivationOverride=_=>Intercept();entry.Value.room.InputGeneration=()=>LinkedAreaGeneration;}
                if(entry.Value.scene){entry.Value.scene.ActivationOverride=_=>Intercept();entry.Value.scene.InputGeneration=()=>LinkedAreaGeneration;}
                if(entry.Value.expanded){entry.Value.expanded.ActivationOverride=_=>Intercept();entry.Value.expanded.InputGeneration=()=>LinkedAreaGeneration;}
            }
        }
        void SwitchLinkedAreaWorld(bool instant)
        {
            if(!LinkedRoomsAvailable)return;
            var next=LinkedWorldForArea(CurrentLinkedAreaId);if(!next)throw new InvalidOperationException("Etkin bağlı oda bulunamadı.");
            // Deactivate both old contexts before assigning a new world or generation.
            linkedPrimaryWorld.gameObject.SetActive(false);if(originalWorld!=linkedPrimaryWorld)originalWorld.gameObject.SetActive(false);
            linkedActiveWorld=null;LinkedAreaGeneration++;ForensicMode=false;
            BindLinkedMotorInputs();
            foreach(var definition in LinkedRoomDefinition.Props)linkedMotors[definition.Key].Apply(LinkedPropEnabled(definition.AreaId,definition.Id),true,false);
            linkedActiveWorld=next;app.gesture.world=next;CurrentRoomId=CurrentLinkedAreaId=="primary"?linkedPrimaryRoomId:"study-office";
            foreach(var mark in linkedMarks)if(mark)mark.generation=LinkedAreaGeneration;
            RefreshLinkedMarks();next.gameObject.SetActive(true);app.gesture.ResetView();
            RoomDecorMotion.Build(this, next, CurrentRoomId);
            RoomPaletteGrade.Apply(next);
            if(LinkedPrimaryAreaActive)RestoreDepthRoomFocus();UpdateForensicVisibility();
        }
        void BuildLinkedMark(LinkedMarkDefinition definition)
        {
            Transform parent=LinkedWorldForArea(definition.AreaId);LinkedMotor parentMotor=null;
            if(!string.IsNullOrEmpty(definition.ParentPropId)){parentMotor=linkedMotors[definition.AreaId+"|"+definition.ParentPropId];parent=parentMotor.Moving;}
            var hit=Rect(parent,"M13Mark-"+definition.Id,Mathf.Max(76,definition.Width),Mathf.Max(60,definition.Height));
            hit.anchorMin=hit.anchorMax=string.IsNullOrEmpty(definition.ParentPropId)?new Vector2(0,1):new Vector2(.5f,1);hit.pivot=new Vector2(.5f,.5f);hit.anchoredPosition=new Vector2(definition.X,-definition.Y);
            var touch=hit.gameObject.AddComponent<UnityEngine.UI.Image>();touch.color=Color.clear;
            var print=Rect(hit,"Printed index",definition.Width,definition.Height);print.localRotation=Quaternion.Euler(0,0,definition.Angle);print.localScale=new Vector3(1,.76f,1);
            var paper=print.gameObject.AddComponent<UnityEngine.UI.Image>();paper.color=new Color32(211,191,152,210);paper.raycastTarget=false;
            var label=Text(print,"Index",definition.PrintedText,13,new Color32(89,65,42,255));label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;label.fontStyle=FontStyle.Bold;
            var target=hit.gameObject.AddComponent<LinkedRoomMarkTarget>();target.owner=this;target.caseId=Case.id;target.areaId=definition.AreaId;target.markId=definition.Id;target.observationId=definition.ObservationId;linkedMarks.Add(target);
            if(parentMotor!=null&&parentMotor.room&&parentMotor.room.kind==MotionKind.Drawer)
                target.BindDrawerAnchor(parentMotor.room.moving,parentMotor.room.transform);
            hit.gameObject.SetActive(false);
        }
        void RefreshLinkedMarks()
        {
            if(!LinkedRoomsAvailable)return;
            foreach(var mark in linkedMarks)if(mark){var definition=LinkedRoomDefinition.Marks.Single(m=>m.Id==mark.markId);mark.gameObject.SetActive(!loadBlocked&&LinkedRoomRules.MarkVisible(reasoning.linkedRooms,definition));}
        }
        public RectTransform GetLinkedMarkTarget(string id)=>linkedMarks.FirstOrDefault(m=>m&&m.markId==id)?.transform as RectTransform;
        public bool LinkedEvidencePointerCurrent(int generation)=>LinkedPrimaryAreaActive&&(!LinkedRoomsAvailable||generation==LinkedAreaGeneration);
    }
    public sealed class LinkedRoomMarkTarget:MonoBehaviour,UnityEngine.EventSystems.IPointerDownHandler,UnityEngine.EventSystems.IPointerClickHandler
    {
        public DossierShell owner;public string caseId,areaId,markId,observationId;public int generation;int pointerGeneration;bool stamped;
        RectTransform drawerAnchor;Transform drawerRenderParent;Vector3 drawerAnchorPoint;Quaternion drawerAnchorRotation;
        internal void BindDrawerAnchor(RectTransform anchor,Transform renderParent)
        {
            if(!anchor||!renderParent)return;
            drawerAnchor=anchor;drawerRenderParent=renderParent;
            drawerAnchorPoint=anchor.InverseTransformPoint(transform.position);drawerAnchorRotation=Quaternion.Inverse(anchor.rotation)*transform.rotation;
            // The old sprite follows the real front's translation, but its paint/filter is obsolete.
            transform.SetParent(renderParent,true);FollowDrawerAnchor();
        }
        void OnEnable()=>FollowDrawerAnchor();
        void LateUpdate()=>FollowDrawerAnchor();
        void FollowDrawerAnchor()
        {
            if(!drawerAnchor||!drawerRenderParent||transform.parent!=drawerRenderParent)return;
            var position=drawerAnchor.TransformPoint(drawerAnchorPoint);var rotation=drawerAnchor.rotation*drawerAnchorRotation;
            if(transform.position!=position||transform.rotation!=rotation)transform.SetPositionAndRotation(position,rotation);
            if(transform.GetSiblingIndex()!=drawerRenderParent.childCount-1)transform.SetAsLastSibling();
        }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData data){pointerGeneration=owner?owner.LinkedAreaGeneration:-1;stamped=true;}
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {
            if(!owner||!isActiveAndEnabled||!stamped||pointerGeneration!=owner.LinkedAreaGeneration||generation!=owner.LinkedAreaGeneration||data.dragging||!owner.LinkedWorldClickAllowed||!owner.IsLinkedContextCurrent(caseId,areaId,generation))return;
            stamped=false;owner.ShowLinkedObservationCard(observationId);
        }
    }
}
