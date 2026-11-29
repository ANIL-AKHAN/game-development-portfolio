using System;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroMissionMetric { Distance, Coins, Jumps, Ducks, Hazards, Tricks, Roof, Magnet, Double, Shield, ActiveTime, Combo }
    public sealed class MetroMissionTemplate
    {
        public readonly int Id;
        public readonly string Title, Unit;
        public readonly float Target;
        public readonly int Reward;
        public readonly MetroMissionMetric Metric;
        public MetroMissionTemplate(int id,string title,float target,int reward,MetroMissionMetric metric,string unit="")
        {Id=id;Title=title;Target=target;Reward=reward;Metric=metric;Unit=unit;}
    }
    [Serializable] public sealed class MetroMissionState { public long InstanceId; public int TemplateId; public float Progress; }
    public static class MetroMissions
    {
        public const int Count=12;
        static readonly MetroMissionTemplate[] templates={
            new MetroMissionTemplate(0,"MESAFE KAT ET",600,70,MetroMissionMetric.Distance,"m"),
            new MetroMissionTemplate(1,"ÇİP TOPLA",25,80,MetroMissionMetric.Coins),
            new MetroMissionTemplate(2,"YÜKSEL",10,75,MetroMissionMetric.Jumps),
            new MetroMissionTemplate(3,"EĞİL",6,80,MetroMissionMetric.Ducks),
            new MetroMissionTemplate(4,"ENGELİ AŞ",10,95,MetroMissionMetric.Hazards),
            new MetroMissionTemplate(5,"TEMİZ HAREKET",8,110,MetroMissionMetric.Tricks),
            new MetroMissionTemplate(6,"ÜST ROTA",80,100,MetroMissionMetric.Roof,"m"),
            new MetroMissionTemplate(7,"MIKNATIS AKIŞI",8,90,MetroMissionMetric.Magnet),
            new MetroMissionTemplate(8,"ÇİFT KAZANÇ",15,90,MetroMissionMetric.Double),
            new MetroMissionTemplate(9,"KALKANLA KORUN",2,100,MetroMissionMetric.Shield),
            new MetroMissionTemplate(10,"AKIŞTA KAL",90,70,MetroMissionMetric.ActiveTime,"sn"),
            new MetroMissionTemplate(11,"ART ARDA ENGEL",5,120,MetroMissionMetric.Combo)
        };
        public static MetroMissionTemplate Template(int id)
        {if(id<0||id>=Count)throw new ArgumentOutOfRangeException(nameof(id));return templates[id];}
        public static float Measure(MetroMissionTemplate template,MetroRunSummary summary)
        {
            float value;
            switch(template.Metric)
            {
                case MetroMissionMetric.Distance:value=summary.Distance;break;
                case MetroMissionMetric.Coins:value=summary.CoinCollections;break;
                case MetroMissionMetric.Jumps:value=summary.Jumps;break;
                case MetroMissionMetric.Ducks:value=summary.Ducks;break;
                case MetroMissionMetric.Hazards:value=summary.HazardClears;break;
                case MetroMissionMetric.Tricks:value=summary.Tricks;break;
                case MetroMissionMetric.Roof:value=summary.RoofDistance;break;
                case MetroMissionMetric.Magnet:value=summary.MagnetCoins;break;
                case MetroMissionMetric.Double:value=summary.BonusChips;break;
                case MetroMissionMetric.Shield:value=summary.ShieldBlocks;break;
                case MetroMissionMetric.ActiveTime:value=summary.ActiveTime;break;
                default:value=summary.BestCombo;break;
            }
            return float.IsNaN(value)||float.IsInfinity(value)?0:Mathf.Clamp(value,0,template.Target);
        }
        public static float Preview(MetroMissionState mission,MetroRunSummary summary)
        {
            var template=Template(mission.TemplateId);
            if(summary==null||summary.Mode==MetroMode.Legacy)return Mathf.Clamp(mission.Progress,0,template.Target);
            float value=Measure(template,summary);
            return Mathf.Min(template.Target,template.Metric==MetroMissionMetric.Combo?Mathf.Max(mission.Progress,value):mission.Progress+value);
        }
        public static bool Compatible(MetroMissionTemplate template,MetroRoute route)
        {
            bool coin=false,platform=false,opening=false,hazard=false,blockable=false;
            foreach(var item in route.items)
            {
                coin|=item.kind==ItemKind.Coin;platform|=item.kind==ItemKind.Platform;
                opening|=item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead;
                hazard|=item.kind!=ItemKind.Coin&&item.kind!=ItemKind.Power&&item.kind!=ItemKind.Platform;
                blockable|=item.kind==ItemKind.Barrier||item.kind==ItemKind.Block||item.kind==ItemKind.LuggageCart;
            }
            bool powers=route.powerDistances!=null&&route.powerDistances.Length>0;
            switch(template.Metric)
            {
                case MetroMissionMetric.Coins:return coin;
                case MetroMissionMetric.Jumps:case MetroMissionMetric.Tricks:return route.jumpSpeed>0&&route.gravity>0;
                case MetroMissionMetric.Ducks:return opening;
                case MetroMissionMetric.Hazards:case MetroMissionMetric.Combo:return hazard;
                case MetroMissionMetric.Roof:return platform;
                case MetroMissionMetric.Magnet:case MetroMissionMetric.Double:return coin&&powers;
                case MetroMissionMetric.Shield:return blockable&&powers;
                default:return true;
            }
        }
    }
}
