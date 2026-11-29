using System;
using System.Collections.Generic;
using System.Linq;

namespace LexiconNoir.V01
{
    public enum LinkedRoomCommandResult { Rejected, Unchanged, TargetChanged, Observed, AreaChanged, SaveFailed }
    [Serializable] public sealed class LinkedPropTarget { public string areaId,propId;public bool enabled; }
    [Serializable] public sealed class LinkedRoomProgress
    {
        public int version=1;public string caseId,catalogRevision,activeAreaId="";
        public string[] visitedAreaIds=Array.Empty<string>(),everEnabledTargetIds=Array.Empty<string>(),observedIds=Array.Empty<string>();
        public LinkedPropTarget[] targets=Array.Empty<LinkedPropTarget>();
    }
    public static class LinkedRoomRules
    {
        public const int MaxAreas=2,MaxProps=4,MaxObservations=8;
        public static LinkedRoomProgress Clone(LinkedRoomProgress state)=>state==null?null:new LinkedRoomProgress{version=state.version,caseId=state.caseId,catalogRevision=state.catalogRevision,activeAreaId=state.activeAreaId,visitedAreaIds=state.visitedAreaIds==null?null:(string[])state.visitedAreaIds.Clone(),everEnabledTargetIds=state.everEnabledTargetIds==null?null:(string[])state.everEnabledTargetIds.Clone(),observedIds=state.observedIds==null?null:(string[])state.observedIds.Clone(),targets=state.targets==null?null:state.targets.Select(t=>t==null?null:new LinkedPropTarget{areaId=t.areaId,propId=t.propId,enabled=t.enabled}).ToArray()};
        static bool ValidIds(string[] ids,int max)=>ids!=null&&ids.Length<=max&&ids.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=96)&&ids.Distinct(StringComparer.Ordinal).Count()==ids.Length;
        internal static void ValidateShape(LinkedRoomProgress state,string caseId)
        {
            if(state==null||state.version!=1||state.caseId!=caseId||!HypothesisRules.RevisionValid(state.catalogRevision)||state.activeAreaId==null||state.activeAreaId.Length>96||!ValidIds(state.visitedAreaIds,MaxAreas)||!ValidIds(state.everEnabledTargetIds,MaxProps)||!ValidIds(state.observedIds,MaxObservations)||state.targets==null||state.targets.Length>MaxProps||state.targets.Any(t=>t==null||string.IsNullOrEmpty(t.areaId)||t.areaId.Length>96||string.IsNullOrEmpty(t.propId)||t.propId.Length>96)||state.targets.Select(t=>t.areaId+"|"+t.propId).Distinct().Count()!=state.targets.Length)throw new FormatException("Bağlı oda kayıt şeması geçersiz.");
        }
        public static bool Target(LinkedRoomProgress state,string key)=>state.targets.Any(t=>t.areaId+"|"+t.propId==key&&t.enabled);
        public static bool AreaAvailable(LinkedRoomProgress state,LinkedRoomDefinition definition,string areaId)
        {var area=definition?.Area(areaId);return area!=null&&(string.IsNullOrEmpty(area.UnlockObservation)||state.observedIds.Contains(area.UnlockObservation,StringComparer.Ordinal));}
        public static bool CanInspect(LinkedRoomProgress state,LinkedRoomDefinition definition,string observationId)
        {var item=definition?.Observation(observationId);return item!=null&&state.activeAreaId==item.AreaId&&item.RequiredTargets.All(t=>Target(state,t))&&item.RequiredObservations.All(id=>state.observedIds.Contains(id,StringComparer.Ordinal));}
        internal static bool MarkVisible(LinkedRoomProgress state,LinkedMarkDefinition mark)=>state.activeAreaId==mark.AreaId&&mark.RequiredTargets.All(t=>Target(state,t))&&mark.RequiredObservations.All(id=>state.observedIds.Contains(id,StringComparer.Ordinal));
        public static void Validate(ReasoningSave state,string caseId,string sourceRevision,string hypothesisRevision,IEnumerable<string> foundIds,IEnumerable<string> hypothesisIds,ReconstructionDefinition reconstruction,IdentificationDefinition identification,LinkedRoomDefinition definition)
        {
            IdentificationRules.Validate(state,caseId,sourceRevision,hypothesisRevision,foundIds,hypothesisIds,reconstruction,identification);
            if(state.version!=5||definition==null||definition.CaseId!=caseId||state.linkedRooms.catalogRevision!=definition.Revision)throw new FormatException("Bağlı oda kataloğu uyuşmuyor.");
            var progress=state.linkedRooms;
            if(!definition.Available){if(progress.activeAreaId!=""||progress.targets.Length!=0||progress.visitedAreaIds.Length!=0||progress.everEnabledTargetIds.Length!=0||progress.observedIds.Length!=0)throw new FormatException("Bu vakada bağlı oda içeriği yok.");return;}
            if(progress.targets.Length!=definition.Props.Count||progress.targets.Any(t=>definition.Prop(t.areaId,t.propId)==null)||progress.everEnabledTargetIds.Any(k=>!definition.Props.Any(p=>p.Key==k))||progress.observedIds.Any(id=>definition.Observation(id)==null)||!progress.visitedAreaIds.Contains("primary")||!progress.visitedAreaIds.Contains(progress.activeAreaId)||progress.visitedAreaIds.Any(id=>!AreaAvailable(progress,definition,id)))throw new FormatException("Oda/prop/gözlem kimliği veya alan önkoşulu geçersiz.");
            foreach(var prop in definition.Props)
            {
                bool ever=progress.everEnabledTargetIds.Contains(prop.Key,StringComparer.Ordinal);
                if(prop.DefaultEnabled&&!ever||Target(progress,prop.Key)&&!ever||ever&&!prop.DefaultEnabled&&!progress.visitedAreaIds.Contains(prop.AreaId))throw new FormatException("Eşya hedef geçmişi geçersiz.");
            }
            foreach(var id in progress.observedIds)
            {var item=definition.Observation(id);if(!progress.visitedAreaIds.Contains(item.AreaId)||item.RequiredObservations.Any(p=>!progress.observedIds.Contains(p))||item.RequiredTargets.Any(k=>!progress.everEnabledTargetIds.Contains(k)))throw new FormatException("Gözlemin önceki alan/inceleme koşulları eksik.");}
        }
        public static ReasoningSave MigrateV4(ReasoningSave validatedV4,LinkedRoomDefinition definition)
        {
            if(validatedV4==null||validatedV4.version!=4||definition==null||definition.CaseId!=validatedV4.caseId)throw new FormatException("Bağlı oda göçü geçersiz.");
            ReasoningRules.Validate(validatedV4,validatedV4.caseId,validatedV4.contentRevision,validatedV4.pins.Select(p=>p.sourceId).Concat(validatedV4.ratings.Select(r=>r.sourceId)).Concat(ReconstructionRules.ReferencedSources(validatedV4.reconstruction)));
            var candidate=ReasoningRules.Clone(validatedV4);candidate.version=5;candidate.linkedRooms=new LinkedRoomProgress{caseId=candidate.caseId,catalogRevision=definition.Revision,activeAreaId=definition.Available?"primary":"",visitedAreaIds=definition.Available?new[]{"primary"}:Array.Empty<string>(),targets=definition.Props.Select(p=>new LinkedPropTarget{areaId=p.AreaId,propId=p.Id,enabled=p.DefaultEnabled}).ToArray(),everEnabledTargetIds=definition.Props.Where(p=>p.DefaultEnabled).Select(p=>p.Key).ToArray()};return candidate;
        }
        public static ReasoningSave Empty(string caseId,string sourceRevision,string hypothesisRevision,string reconstructionRevision,IdentificationDefinition identification,LinkedRoomDefinition definition)=>MigrateV4(IdentificationRules.Empty(caseId,sourceRevision,hypothesisRevision,reconstructionRevision,identification),definition);
        public static ReasoningSave Restore(string json,string caseId,string sourceRevision,string hypothesisRevision,IEnumerable<string> foundIds,IEnumerable<string> hypothesisIds,ReconstructionDefinition reconstruction,IdentificationDefinition identification,LinkedRoomDefinition definition)
        {var found=(foundIds??Array.Empty<string>()).ToArray();var hypotheses=(hypothesisIds??Array.Empty<string>()).ToArray();var state=IdentificationRules.Restore(json,caseId,sourceRevision,hypothesisRevision,found,hypotheses,reconstruction,identification);if(state.version==4)state=MigrateV4(state,definition);Validate(state,caseId,sourceRevision,hypothesisRevision,found,hypotheses,reconstruction,identification,definition);return state;}
        public static ReasoningSave SetTarget(ReasoningSave state,string areaId,string propId,bool enabled,LinkedRoomDefinition definition)
        {
            if(state?.version!=5||state.linkedRooms==null||state.linkedRooms.activeAreaId!=areaId||definition.Prop(areaId,propId)==null)throw new ArgumentException("Eşya bu alanda değil.");
            var candidate=ReasoningRules.Clone(state);candidate.linkedRooms.targets.Single(t=>t.areaId==areaId&&t.propId==propId).enabled=enabled;string key=areaId+"|"+propId;
            if(enabled&&!candidate.linkedRooms.everEnabledTargetIds.Contains(key))candidate.linkedRooms.everEnabledTargetIds=candidate.linkedRooms.everEnabledTargetIds.Concat(new[]{key}).ToArray();return candidate;
        }
        public static ReasoningSave Inspect(ReasoningSave state,string observationId,LinkedRoomDefinition definition)
        {if(state?.version!=5||definition?.Observation(observationId)==null)throw new ArgumentException("Gözlem kimliği geçersiz.");if(state.linkedRooms.observedIds.Contains(observationId))return ReasoningRules.Clone(state);if(!CanInspect(state.linkedRooms,definition,observationId))throw new ArgumentException("Gözlem henüz erişilebilir değil.");var candidate=ReasoningRules.Clone(state);candidate.linkedRooms.observedIds=candidate.linkedRooms.observedIds.Concat(new[]{observationId}).ToArray();return candidate;}
        public static ReasoningSave Visit(ReasoningSave state,string areaId,LinkedRoomDefinition definition)
        {if(state?.version!=5||!AreaAvailable(state.linkedRooms,definition,areaId))throw new ArgumentException("Alan henüz açılmadı.");var candidate=ReasoningRules.Clone(state);candidate.linkedRooms.activeAreaId=areaId;if(!candidate.linkedRooms.visitedAreaIds.Contains(areaId))candidate.linkedRooms.visitedAreaIds=candidate.linkedRooms.visitedAreaIds.Concat(new[]{areaId}).ToArray();return candidate;}
    }
}
