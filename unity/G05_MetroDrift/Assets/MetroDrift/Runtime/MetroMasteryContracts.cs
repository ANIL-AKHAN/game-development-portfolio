// Stable mastery definitions consume committed run-summary counters.
using System;
namespace MetroDrift
{
    public enum MetroCityBranch { Flow, Technique, Courage }
    public enum MetroCityMetric { Distance, Hazards, Manuals, GrindDistance, PulseBest, Walls, Grinds, Turns180,
        Boardslides, TechnicalPair, CleanFinishDistance, RoofDistance, CleanPulse, CleanSlidePass, FullChain }
    public readonly struct MetroCityContract
    {
        public readonly string Id, Title, RewardId;
        public readonly MetroCityBranch Branch;
        public readonly MetroCityMetric Metric;
        public readonly int Order;
        public readonly float Target;
        public readonly bool Maximum;
        public MetroCityContract(string id,string title,MetroCityBranch branch,int order,MetroCityMetric metric,
            float target,bool maximum=false,string reward="")
        {Id=id;Title=title;Branch=branch;Order=order;Metric=metric;Target=target;Maximum=maximum;RewardId=reward;}
    }
    public static class MetroMasteryContracts
    {
        public const int Revision=1, Count=18, PerBranch=6;
        static readonly MetroCityContract[] all={
            new MetroCityContract("city-flow-01","1200 metre akış",MetroCityBranch.Flow,0,MetroCityMetric.Distance,1200),
            new MetroCityContract("city-flow-02","12 temiz engel",MetroCityBranch.Flow,1,MetroCityMetric.Hazards,12),
            new MetroCityContract("city-flow-03","3 temiz manual",MetroCityBranch.Flow,2,MetroCityMetric.Manuals,3,reward:"jacket-city-flow"),
            new MetroCityContract("city-flow-04","120 metre grind",MetroCityBranch.Flow,3,MetroCityMetric.GrindDistance,120),
            new MetroCityContract("city-flow-05","Tek koşuda PULSE 6",MetroCityBranch.Flow,4,MetroCityMetric.PulseBest,6,true),
            new MetroCityContract("city-flow-06","6 temiz duvar inişi",MetroCityBranch.Flow,5,MetroCityMetric.Walls,6,reward:"shoes-city-flow"),
            new MetroCityContract("city-tech-01","3 temiz grind inişi",MetroCityBranch.Technique,0,MetroCityMetric.Grinds,3),
            new MetroCityContract("city-tech-02","3 temiz duvar inişi",MetroCityBranch.Technique,1,MetroCityMetric.Walls,3),
            new MetroCityContract("city-tech-03","1 temiz 180°",MetroCityBranch.Technique,2,MetroCityMetric.Turns180,1,reward:"jacket-city-tech"),
            new MetroCityContract("city-tech-04","3 temiz boardslide",MetroCityBranch.Technique,3,MetroCityMetric.Boardslides,3),
            new MetroCityContract("city-tech-05","5 temiz 180°",MetroCityBranch.Technique,4,MetroCityMetric.Turns180,5),
            new MetroCityContract("city-tech-06","Aynı koşuda 180° + boardslide",MetroCityBranch.Technique,5,MetroCityMetric.TechnicalPair,1,true,"shoes-city-tech"),
            new MetroCityContract("city-risk-01","360 metreyi darbesiz bitir",MetroCityBranch.Courage,0,MetroCityMetric.CleanFinishDistance,360,true),
            new MetroCityContract("city-risk-02","80 metre üst yol",MetroCityBranch.Courage,1,MetroCityMetric.RoofDistance,80),
            new MetroCityContract("city-risk-03","4 temiz duvar inişi",MetroCityBranch.Courage,2,MetroCityMetric.Walls,4,reward:"head-city-risk"),
            new MetroCityContract("city-risk-04","Darbesiz koşuda PULSE 6",MetroCityBranch.Courage,3,MetroCityMetric.CleanPulse,6,true),
            new MetroCityContract("city-risk-05","Boardslide + 2 temiz engel",MetroCityBranch.Courage,4,MetroCityMetric.CleanSlidePass,1,true),
            new MetroCityContract("city-risk-06","180° + boardslide + manual",MetroCityBranch.Courage,5,MetroCityMetric.FullChain,1,true,"neon-city-risk")
        };
        public static MetroCityContract At(int index)
        {if(index<0||index>=Count)throw new ArgumentOutOfRangeException(nameof(index));return all[index];}
        public static MetroCityContract At(MetroCityBranch branch,int order)
        {if(order<0||order>=PerBranch)throw new ArgumentOutOfRangeException(nameof(order));return At((int)branch*PerBranch+order);}
        public static bool TryGet(string id,out MetroCityContract contract)
        {foreach(var item in all)if(item.Id==id){contract=item;return true;}contract=default;return false;}
        public static bool PayableMode(MetroMode mode)=>mode==MetroMode.Career||mode==MetroMode.Endless||mode==MetroMode.Daily;
        public static float Measure(MetroCityMetric metric,MetroRunSummary s)
        {
            if(s==null||!PayableMode(s.Mode))return 0;
            switch(metric)
            {
                case MetroCityMetric.Distance:return Safe(s.Distance);
                case MetroCityMetric.Hazards:return Math.Max(0,s.HazardClears);
                case MetroCityMetric.Manuals:return Math.Max(0,s.CleanManuals);
                case MetroCityMetric.GrindDistance:return Safe(s.GrindDistance);
                case MetroCityMetric.PulseBest:return Math.Max(0,s.PulseBest);
                case MetroCityMetric.Walls:return Math.Max(0,s.CleanWallRideLandings);
                case MetroCityMetric.Grinds:return Math.Max(0,s.CleanGrindLandings);
                case MetroCityMetric.Turns180:return Math.Max(0,s.CleanCity180s);
                case MetroCityMetric.Boardslides:return Math.Max(0,s.CleanBoardslides);
                case MetroCityMetric.TechnicalPair:return s.CleanCity180s>0&&s.CleanBoardslides>0?1:0;
                case MetroCityMetric.CleanFinishDistance:return s.EndReason==MetroEndReason.Completed&&s.ShieldBlocks==0?Safe(s.Distance):0;
                case MetroCityMetric.RoofDistance:return Safe(s.RoofDistance);
                case MetroCityMetric.CleanPulse:return s.ShieldBlocks==0&&s.EndReason!=MetroEndReason.Collision?Math.Max(0,s.PulseBest):0;
                case MetroCityMetric.CleanSlidePass:return s.ShieldBlocks==0&&s.EndReason!=MetroEndReason.Collision&&s.CleanBoardslides>0&&s.HazardClears>=2?1:0;
                case MetroCityMetric.FullChain:return s.ShieldBlocks==0&&s.EndReason!=MetroEndReason.Collision&&s.CleanCity180s>0&&s.CleanBoardslides>0&&s.CleanManuals>0?1:0;
                default:return 0;
            }
        }
        static float Safe(float v)=>float.IsNaN(v)||float.IsInfinity(v)?0:Math.Max(0,v);
    }
}
