// Frozen P0 archive oracle: namespace relocation only, not current Runtime.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift.Editor.P0Frozen
{
    // Both paths exist before selection; nothing is hidden or spawned on choice.
    public static class MetroBranchCatalog
    {
        public const float Cue=4,Decision=40,FenceStart=44,Join=96,PlatformStart=44,PlatformEnd=90;
        public const float DividerX=.5f,DividerHeight=2.8f,DividerHalfWidth=.035f;
        public const int PlatformTemplateKey=-9000;
        public static float DividerStart(MetroRoute route)=>Mathf.Max(FenceStart,Decision+MetroChunkCatalog.MaxSpeed*route.laneSeconds+.5f);
        public static bool HasBranch(MetroRun run,long chunk)
        {
            if(run.Mode==MetroMode.Legacy||chunk<0)return false;
            if(run.Mode==MetroMode.Endless)return MetroChunkCatalog.PatternAt(run.Definition.Seed,chunk)==9;
            if(run.Mode==MetroMode.Daily)return chunk<MetroDailyRoute.Chunks&&MetroChunkCatalog.PatternAt(run.Definition.Seed,chunk)==9;
            // Career routes are authored pattern sequences, independent of the Endless seed.
            int index=run.Definition.CareerIndex;
            if(index<2||index>=MetroProductCatalog.CareerCount)return false;
            var patterns=MetroProductCatalog.CareerPatterns(index);
            return chunk<patterns.Count&&patterns[(int)chunk]==9;
        }
        public static void AddToChunk(MetroRoute route,int pattern,long chunk,List<RouteItem> items)
        {
            if(pattern!=9)return;
            float origin=chunk*MetroChunkCatalog.Length;long key=checked((chunk+1)*1000);
            // An authored technical roof replaces the old solid right-lane block.
            items.RemoveAll(item=>item.kind==ItemKind.Block&&item.lane==1&&Mathf.Abs(item.z-origin-64)<.01f);
            items.Add(new RouteItem{kind=ItemKind.BranchDivider,lane=0,z=origin+Decision,height=DividerHeight,length=Join-Decision,templateIndex=-1,instanceId=key+830});
            items.Add(new RouteItem{kind=ItemKind.Platform,lane=1,z=origin+PlatformStart,height=.8f,length=PlatformEnd-PlatformStart,ramp=8,templateIndex=PlatformTemplateKey,instanceId=key+831});
            items.Add(new RouteItem{kind=ItemKind.GrindRail,lane=1,z=origin+52,height=1.25f,length=24,templateIndex=-1,instanceId=key+832});
            int coinTemplate=route.items.FindIndex(item=>item.kind==ItemKind.Coin&&Mathf.Abs(item.y-1.05f)<.01f);
            if(coinTemplate<0)throw new InvalidOperationException("The raised coin template is required.");
            for(int n=0;n<6;n++)
            {
                var coin=route.items[coinTemplate].Copy();coin.lane=1;coin.z=origin+54+n*6;coin.y=n<4?1.25f:.8f;
                coin.instanceId=key+840+n;coin.templateIndex=coinTemplate;coin.collected=coin.passed=coin.hit=false;items.Add(coin);
            }
            // Keep the original safe-lane rail/coins untouched. No paid bonus for selecting a lane.
        }
    }
}
