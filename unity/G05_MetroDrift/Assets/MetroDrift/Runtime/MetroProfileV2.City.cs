// Mastery state shares the existing atomic v2 profile transaction boundary.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace MetroDrift
{
    [Serializable] public sealed class MetroCityContractState
    {public string Id;public float Progress;public bool Claimed;}
    public sealed partial class MetroProfileV2
    {
        // Preserve Version2 outer envelope; missing old fields initialize safely.
        public int CityRevision=1;
        public long CityAppliedSequence;
        public List<MetroCityContractState> CityContracts=new List<MetroCityContractState>();
        void NormalizeCity()
        {
            CityRevision=MetroMasteryContracts.Revision;
            CityAppliedSequence=Math.Max(0,Math.Min(CityAppliedSequence,SettledSequence));
            var normalized=new List<MetroCityContractState>(MetroMasteryContracts.Count);
            for(int i=0;i<MetroMasteryContracts.Count;i++)
            {
                var definition=MetroMasteryContracts.At(i);var result=new MetroCityContractState{Id=definition.Id};
                if(CityContracts!=null)foreach(var existing in CityContracts)
                    if(existing!=null&&existing.Id==definition.Id)
                    {
                        float value=float.IsNaN(existing.Progress)||float.IsInfinity(existing.Progress)?0:existing.Progress;
                        result.Progress=Mathf.Max(result.Progress,Mathf.Clamp(value,0,definition.Target));result.Claimed|=existing.Claimed;
                    }
                if(result.Claimed)result.Progress=definition.Target;
                normalized.Add(result);
            }
            // Retain bounded unknown future IDs on downgrade rather than silently
            // deleting them. They never affect current rank, progress or rewards.
            if(CityContracts!=null)foreach(var item in CityContracts)
            {
                if(normalized.Count>=128)break;
                if(item==null||string.IsNullOrEmpty(item.Id)||item.Id.Length>96||MetroMasteryContracts.TryGet(item.Id,out _)||
                    normalized.Exists(value=>value.Id==item.Id))continue;
                normalized.Add(new MetroCityContractState{Id=item.Id,Claimed=item.Claimed,
                    Progress=float.IsNaN(item.Progress)||float.IsInfinity(item.Progress)?0:Mathf.Clamp(item.Progress,0,1000000)});
            }
            CityContracts=normalized;OwnedWardrobe=OwnedWardrobe??new List<string>();
            // Atomic claim files normally already contain this pair. Reconcile a
            // recovered valid claim without turning arbitrary Owned entries into claims.
            foreach(var state in CityContracts)
                if(state.Claimed&&MetroMasteryContracts.TryGet(state.Id,out var definition)&&
                    !string.IsNullOrEmpty(definition.RewardId)&&!OwnedWardrobe.Contains(definition.RewardId))OwnedWardrobe.Add(definition.RewardId);
        }
        public MetroCityContractState CityState(string id)
        {
            // Read-only lookup: loading/mutations own normalization. Never replace
            // the list or allocate18 states from a HUD/menu getter.
            if(CityContracts!=null)foreach(var state in CityContracts)
                if(state!=null&&state.Id==id)return state;
            return null;
        }
        public int CityClaims
        {
            get{int count=0;if(CityContracts!=null)foreach(var state in CityContracts)
                if(state!=null&&state.Claimed&&MetroMasteryContracts.TryGet(state.Id,out _))count++;return count;}
        }
        public int CityRank=>Math.Min(3,CityClaims/6);
        public string CityRankTitle
        {get{int rank=CityRank;return rank==3?"PULSE EFSANESİ":rank==2?"TEKNİK USTA":rank==1?"AKIŞÇI":"RÜTBE YOLCULUĞU";}}
        public bool CityUnlocked(MetroCityContract contract)
        {
            if(contract.Order==0)return CityState(contract.Id)!=null;
            var previous=MetroMasteryContracts.At(contract.Branch,contract.Order-1);
            var state=CityState(previous.Id);return state!=null&&state.Claimed;
        }
        void AdvanceCityContracts(MetroRunSummary summary)
        {
            if(summary==null||!MetroMasteryContracts.PayableMode(summary.Mode)||string.IsNullOrEmpty(summary.RunId)||
                summary.EndReason==MetroEndReason.None||SettledSequence<=CityAppliedSequence)return;
            NormalizeCity();
            // Only each branch's first unclaimed target is active. A single result
            // does not retroactively complete six goals or carry overflow to locked ones.
            foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))
            for(int order=0;order<MetroMasteryContracts.PerBranch;order++)
            {
                var definition=MetroMasteryContracts.At(branch,order);
                var state=CityContracts.Find(item=>item.Id==definition.Id);if(state.Claimed)continue;
                float value=MetroMasteryContracts.Measure(definition.Metric,summary);
                state.Progress=Mathf.Clamp(definition.Maximum?Mathf.Max(state.Progress,value):state.Progress+value,0,definition.Target);
                break;
            }
            CityAppliedSequence=SettledSequence;
        }
        public bool ClaimCityContract(string id)
        {
            NormalizeCity();if(!MetroMasteryContracts.TryGet(id,out var definition)||!CityUnlocked(definition))return false;
            var state=CityContracts.Find(item=>item.Id==id);
            if(state==null||state.Claimed||state.Progress+.0001f<definition.Target)return false;
            state.Claimed=true;state.Progress=definition.Target;
            if(!string.IsNullOrEmpty(definition.RewardId)&&!OwnedWardrobe.Contains(definition.RewardId))OwnedWardrobe.Add(definition.RewardId);
            // This mutation must be called only inside the Session's existing
            // ProgressionTransaction snapshot/save/IOException rollback boundary.
            return true;
        }
    }
}
