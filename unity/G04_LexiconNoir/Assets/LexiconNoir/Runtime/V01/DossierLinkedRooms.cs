using System;
using System.Linq;

namespace LexiconNoir.V01
{
    public sealed class LinkedRoomObservation
    {
        public string CaseId { get; }
        public string AreaId { get; }
        public string Id { get; }
        public string Text { get; }
        public string RelatedSourceId { get; }
        internal LinkedRoomObservation(string caseId,LinkedObservationDefinition item){CaseId=caseId;AreaId=item.AreaId;Id=item.Id;Text=item.Text;RelatedSourceId=item.RelatedSourceId;}
    }
    public sealed partial class DossierShell
    {
        LinkedRoomCatalog linkedRoomCatalog;
        public LinkedRoomDefinition LinkedRoomDefinition=>Case==null||linkedRoomCatalog==null?null:linkedRoomCatalog.Find(Case.id);
        public bool LinkedRoomsAvailable=>LinkedRoomDefinition?.Available==true;
        public LinkedRoomProgress LinkedRoomState=>LinkedRoomRules.Clone(reasoning?.linkedRooms);
        public string LinkedRoomCatalogRevision=>LinkedRoomDefinition?.Revision;
        public string CurrentLinkedAreaId=>reasoning?.linkedRooms?.activeAreaId??"";
        public int LinkedAreaGeneration{get;private set;}
        public bool LinkedPrimaryAreaActive=>!LinkedRoomsAvailable||CurrentLinkedAreaId=="primary";
        bool LinkedForeignOverlayOpen=>(modal&&modal.gameObject.activeSelf)||(app&&(app.DialogOpen||app.menu&&app.menu.activeSelf))||ReadingOverlayOpen||GameMenuOpen||MechanicOpen||ReasoningOpen||ReasoningDetailOpen||ReasoningReplacementPending||HypothesesOpen||HypothesisSourcePickerOpen||ReconstructionOpen||ReconstructionEditorOpen||IdentificationOpen;
        bool LinkedInputReady=>LinkedRoomsAvailable&&!loadBlocked&&!FrontEndOpen&&!reasoningCommitBusy&&Page==DossierPage.CrimeScene&&!LinkedForeignOverlayOpen&&reasoning?.linkedRooms?.caseId==Case.id&&reasoning.linkedRooms.catalogRevision==LinkedRoomCatalogRevision;
        public bool LinkedWorldClickAllowed=>LinkedInputReady&&!LinkedRoomCardOpen&&app&&app.gesture&&!app.gesture.IsDragging&&UnityEngine.Time.unscaledTime>=app.gesture.BlockClickUntil;
        void InitializeLinkedRooms(){linkedRoomCatalog=LinkedRoomCatalog.Load();}
        public bool IsLinkedContextCurrent(string caseId,string areaId,int generation)=>LinkedInputReady&&caseId==Case.id&&areaId==CurrentLinkedAreaId&&generation==LinkedAreaGeneration;
        public bool LinkedPropEnabled(string areaId,string propId)=>LinkedRoomsAvailable&&reasoning?.linkedRooms!=null&&LinkedRoomRules.Target(reasoning.linkedRooms,areaId+"|"+propId);
        public bool LinkedAreaAvailable(string areaId)=>LinkedRoomsAvailable&&!loadBlocked&&LinkedRoomRules.AreaAvailable(reasoning.linkedRooms,LinkedRoomDefinition,areaId);
        public bool CanInspectLinkedObservation(string id)=>LinkedInputReady&&LinkedRoomRules.CanInspect(reasoning.linkedRooms,LinkedRoomDefinition,id);
        public bool TryGetLinkedObservation(string id,out LinkedRoomObservation observation)
        {
            observation=null;
            if(loadBlocked||!LinkedRoomsAvailable||reasoning?.linkedRooms?.caseId!=Case.id||reasoning.linkedRooms.catalogRevision!=LinkedRoomCatalogRevision||!reasoning.linkedRooms.observedIds.Contains(id,StringComparer.Ordinal))return false;
            var item=LinkedRoomDefinition.Observation(id);if(item==null)return false;observation=new LinkedRoomObservation(Case.id,item);return true;
        }
        public bool TryGetLinkedRelatedSource(string observationId,out ReasoningSource source)
        {source=null;return TryGetLinkedObservation(observationId,out var observation)&&!string.IsNullOrEmpty(observation.RelatedSourceId)&&TryResolveReasoningSource(Case.id,new ReasoningPin{sourceId=observation.RelatedSourceId},out source);}
        public LinkedRoomCommandResult SetLinkedPropTarget(string areaId,string propId,bool enabled)
        {
            if(!LinkedInputReady||areaId!=CurrentLinkedAreaId||LinkedRoomDefinition.Prop(areaId,propId)==null||!linkedMotors.TryGetValue(areaId+"|"+propId,out var motor)||!motor.Valid)return LinkedRoomCommandResult.Rejected;
            if(LinkedPropEnabled(areaId,propId)==enabled)return LinkedRoomCommandResult.Unchanged;
            var result=CommitLinkedCandidate(LinkedRoomRules.SetTarget(reasoning,areaId,propId,enabled,LinkedRoomDefinition),LinkedRoomCommandResult.TargetChanged);
            if(result!=LinkedRoomCommandResult.TargetChanged)return result;
            CloseLinkedRoomCard();motor.Apply(enabled,false,true);RefreshLinkedMarks();RefreshLinkedRoomsUI();
            // The old Depth observer receives exactly one real, committed activation; restore never enters this path.
            app.PropActivated?.Invoke(propId);
            Notify("İncelendi.");if(!LinkedForeignOverlayOpen)ShowLinkedPropCard(areaId,propId);return result;
        }
        public LinkedRoomCommandResult InspectLinkedObservation(string observationId)
        {
            if(!LinkedInputReady)return LinkedRoomCommandResult.Rejected;
            if(TryGetLinkedObservation(observationId,out _))return LinkedRoomCommandResult.Unchanged;
            if(!CanInspectLinkedObservation(observationId))return LinkedRoomCommandResult.Rejected;
            var result=CommitLinkedCandidate(LinkedRoomRules.Inspect(reasoning,observationId,LinkedRoomDefinition),LinkedRoomCommandResult.Observed);
            if(result==LinkedRoomCommandResult.Observed){RefreshLinkedMarks();RefreshLinkedRoomsUI();ShowLinkedObservationCard(observationId);Notify("Gözlem kaydedildi.");}return result;
        }
        public LinkedRoomCommandResult VisitLinkedArea(string areaId)
        {
            if(!LinkedInputReady||!LinkedAreaAvailable(areaId)||!LinkedWorldForArea(areaId))return LinkedRoomCommandResult.Rejected;
            if(CurrentLinkedAreaId==areaId)return LinkedRoomCommandResult.Unchanged;
            var result=CommitLinkedCandidate(LinkedRoomRules.Visit(reasoning,areaId,LinkedRoomDefinition),LinkedRoomCommandResult.AreaChanged);
            if(result==LinkedRoomCommandResult.AreaChanged){CloseReasoningOverlays();SwitchLinkedAreaWorld(true);RefreshLinkedRoomsUI();Notify(LinkedRoomDefinition.Area(areaId).Label);}return result;
        }
        LinkedRoomCommandResult CommitLinkedCandidate(ReasoningSave candidate,LinkedRoomCommandResult success)
        {
            ValidateReasoning(candidate);reasoningCommitBusy=true;
            try{if(!SaveWithReasoning(candidate)){if(toast)toast.transform.SetAsLastSibling();return LinkedRoomCommandResult.SaveFailed;}reasoning=ReasoningRules.Clone(candidate);return success;}
            finally{reasoningCommitBusy=false;}
        }
        bool LinkedAllowsEvidenceRead(int index)=>LinkedPrimaryAreaActive||Case!=null&&index>=0&&index<Case.evidence.Length&&found.Contains(Case.evidence[index].id);
    }
}
