using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    public sealed partial class MetroProfileV2
    {
        public List<MetroMissionState> ActiveMissions=new List<MetroMissionState>();
        public long MissionGeneration;
        public int MissionCursor, MissionPoolMask=(1<<MetroMissions.Count)-1;
        public List<string> OwnedBoards=new List<string>();
        public string EquippedBoardId=MetroBoardCatalog.OriginalId;

        partial void NormalizeProgression()
        {
            if(MissionGeneration<0)MissionGeneration=0;
            MissionCursor=((MissionCursor%MetroMissions.Count)+MetroMissions.Count)%MetroMissions.Count;
            MissionPoolMask&=(1<<MetroMissions.Count)-1;
            if(BitCount(MissionPoolMask)<3)MissionPoolMask=(1<<MetroMissions.Count)-1;
            ActiveMissions=ActiveMissions??new List<MetroMissionState>();
            if(ActiveMissions.Count>3)ActiveMissions.RemoveRange(3,ActiveMissions.Count-3);
            var ids=new HashSet<long>();var templates=new HashSet<int>();
            for(int i=0;i<ActiveMissions.Count;i++)
            {
                var mission=ActiveMissions[i];
                if(mission==null||mission.TemplateId<0||mission.TemplateId>=MetroMissions.Count||!templates.Add(mission.TemplateId)||
                   mission.InstanceId<=0||!ids.Add(mission.InstanceId)|| (MissionPoolMask&(1<<mission.TemplateId))==0)
                {ActiveMissions[i]=null;continue;}
                MissionGeneration=Math.Max(MissionGeneration,mission.InstanceId);
                var target=MetroMissions.Template(mission.TemplateId).Target;
                mission.Progress=float.IsNaN(mission.Progress)||float.IsInfinity(mission.Progress)?0:Mathf.Clamp(mission.Progress,0,target);
            }
            while(ActiveMissions.Count<3)ActiveMissions.Add(null);
            for(int i=0;i<3;i++)if(ActiveMissions[i]==null)ActiveMissions[i]=NewMission(i);
            OwnedBoards=OwnedBoards??new List<string>();
            var owned=new List<string>(3);
            owned.Add(MetroBoardCatalog.OriginalId);
            foreach(string id in OwnedBoards)if(MetroBoardCatalog.Exists(id)&&!owned.Contains(id))owned.Add(id);
            OwnedBoards=owned;
            if(!OwnedBoards.Contains(EquippedBoardId))EquippedBoardId=MetroBoardCatalog.OriginalId;
            NormalizeAccessibility();
        }
        static int BitCount(int value){int count=0;while(value!=0){count+=value&1;value>>=1;}return count;}
        MetroMissionState NewMission(int replacing)
        {
            if(MissionGeneration==long.MaxValue)throw new InvalidOperationException("Mission generation exhausted.");
            int chosen=-1;
            for(int scan=0;scan<MetroMissions.Count;scan++)
            {
                int id=(MissionCursor+scan)%MetroMissions.Count;
                if((MissionPoolMask&(1<<id))==0)continue;
                bool used=false;
                for(int i=0;i<ActiveMissions.Count;i++)if(i!=replacing&&ActiveMissions[i]!=null&&ActiveMissions[i].TemplateId==id){used=true;break;}
                if(!used){chosen=id;break;}
            }
            if(chosen<0)throw new InvalidOperationException("Three compatible mission templates are required.");
            MissionCursor=(chosen+1)%MetroMissions.Count;
            return new MetroMissionState{InstanceId=++MissionGeneration,TemplateId=chosen};
        }
        public void ConfigureMissionPool(MetroRoute route)
        {
            int mask=0;for(int i=0;i<MetroMissions.Count;i++)if(MetroMissions.Compatible(MetroMissions.Template(i),route))mask|=1<<i;
            if(BitCount(mask)<3)throw new InvalidOperationException("The route does not support three useful missions.");
            MissionPoolMask=mask;NormalizeProgression();
        }
        partial void OnSettledProgression(MetroRunSummary summary)
        {
            if(summary==null||(summary.Mode!=MetroMode.Career&&summary.Mode!=MetroMode.Endless&&summary.Mode!=MetroMode.Daily))return;
            for(int i=0;i<ActiveMissions.Count;i++)ActiveMissions[i].Progress=MetroMissions.Preview(ActiveMissions[i],summary);
            AdvanceCityContracts(summary);
        }
        public bool ClaimMission(int slot,long expectedInstanceId)
        {
            NormalizeProgression();
            if(slot<0||slot>=3||MissionGeneration==long.MaxValue)return false;
            var mission=ActiveMissions[slot];var template=MetroMissions.Template(mission.TemplateId);
            if(mission.InstanceId!=expectedInstanceId||mission.Progress<template.Target)return false;
            Wallet=(int)Math.Min(int.MaxValue,(long)Wallet+template.Reward);
            ActiveMissions[slot]=NewMission(slot);
            return true;
        }
        public bool BuyBoard(string id)
        {
            NormalizeProgression();
            if(!MetroBoardCatalog.Exists(id)||OwnedBoards.Contains(id)||Wallet<MetroBoardCatalog.Price(id))return false;
            Wallet-=MetroBoardCatalog.Price(id);OwnedBoards.Add(id);return true;
        }
        public bool EquipBoard(string id)
        {
            NormalizeProgression();
            if(!OwnedBoards.Contains(id)||EquippedBoardId==id)return false;
            EquippedBoardId=id;return true;
        }
    }
}
