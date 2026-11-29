using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MetroDrift
{
    public sealed class MetroChunkDefinition
    {
        public readonly int Index, EntryLane, ExitLane;
        public readonly string Name;
        public readonly float TurnAt;
        internal MetroChunkDefinition(int index, string name, int entry, int exit, float turn = 60)
        { Index=index;Name=name;EntryLane=entry;ExitLane=exit;TurnAt=turn; }
        public int SafeLaneAt(float localDistance) => localDistance < TurnAt ? EntryLane : ExitLane;
    }
    public static class MetroChunkCatalog
    {
        public const int LegacyCount = 10, Count = 16, MaxActiveItems = 96;
        public const float Length = 120, MaxSpeed = 18, SafePrefix = 24, SafeSuffixStarts = 96;
        static readonly MetroChunkDefinition[] definitions =
        {
            new MetroChunkDefinition(0,"Peron ritmi",-1,-1),
            new MetroChunkDefinition(1,"Alçak hat",0,0),
            new MetroChunkDefinition(2,"Üst yol",-1,0),
            new MetroChunkDefinition(3,"Servis kapısı",1,1),
            new MetroChunkDefinition(4,"Çift bariyer",0,0),
            new MetroChunkDefinition(5,"Rampa seçimi",0,-1),
            new MetroChunkDefinition(6,"Sağ geçit",0,0),
            new MetroChunkDefinition(7,"Bakım alanı",1,1),
            new MetroChunkDefinition(8,"Aktarma yolu",0,0),
            new MetroChunkDefinition(9,"Sakin slalom",-1,-1)
        };
        public static MetroChunkDefinition Descriptor(int index)
        { if(index<0||index>=MetroTransferChunks.Count)throw new ArgumentOutOfRangeException(nameof(index));return index<LegacyCount?definitions[index]:index<Count?MetroCityChunks.Descriptor(index):MetroTransferChunks.Descriptor(index); }
        public static int CountForRevision(int revision)
        {
            if(revision<1||revision>MetroTransferChunks.Revision)throw new ArgumentOutOfRangeException(nameof(revision));
            return revision==1?LegacyCount:revision==2?Count:MetroTransferChunks.Count;
        }
        public static int PatternAt(int seed, long chunkIndex)
        {
            if(chunkIndex<0)throw new ArgumentOutOfRangeException(nameof(chunkIndex));
            long bagIndex=chunkIndex/LegacyCount;
            int[] bag=Shuffle(seed,bagIndex);
            if(bagIndex>0 && bag[0]==Shuffle(seed,bagIndex-1)[LegacyCount-1])
            { int temporary=bag[0];bag[0]=bag[1];bag[1]=temporary; }
            return bag[(int)(chunkIndex%LegacyCount)];
        }
        static int[] Shuffle(int seed,long bag)
        {
            var values=new int[LegacyCount];for(int i=0;i<LegacyCount;i++)values[i]=i;
            uint state=unchecked((uint)seed ^ (uint)bag*0x9e3779b9u ^ (uint)(bag>>32)*0x85ebca6bu ^ 0xa341316cu);
            if(state==0)state=0x6d2b79f5u;
            for(int i=LegacyCount-1;i>0;i--)
            {
                state^=state<<13;state^=state>>17;state^=state<<5;
                int j=(int)(state%(uint)(i+1));int value=values[i];values[i]=values[j];values[j]=value;
            }
            return values;
        }
        public static int PatternAt(int seed,long chunkIndex,int routeRevision)
            =>routeRevision==MetroTransferChunks.Revision?MetroTransferChunks.PatternAt(seed,chunkIndex):routeRevision==1?PatternAt(seed,chunkIndex):MetroCityChunks.PatternAt(seed,chunkIndex,routeRevision);
        public static RouteItem[] Create(MetroRoute route,int patternIndex,long chunkIndex,int routeRevision,int seed)
        {
            if(patternIndex<0||patternIndex>=CountForRevision(routeRevision))throw new ArgumentOutOfRangeException(nameof(patternIndex));
            if(patternIndex>=MetroTransferChunks.FirstPattern)return MetroTransferChunks.Create(route,patternIndex,chunkIndex);
            if(patternIndex<LegacyCount)return Create(route,patternIndex,chunkIndex);
            if(routeRevision==1)throw new ArgumentOutOfRangeException(nameof(patternIndex));
            var items=MetroCityChunks.Create(route,patternIndex,chunkIndex,MetroCityChunks.VariantAt(seed,chunkIndex));
            MetroRouteFairness.Validate(route,items,MaxSpeed,30);return items;
        }
        public static RouteItem[] CreateVariant(MetroRoute route,int patternIndex,long chunkIndex,int routeRevision,int variant)
        {
            if(patternIndex<0||patternIndex>=CountForRevision(routeRevision)||(uint)variant>1)throw new ArgumentOutOfRangeException();
            if(patternIndex<LegacyCount)return Create(route,patternIndex,chunkIndex);
            if(patternIndex>=MetroTransferChunks.FirstPattern)return MetroTransferChunks.Create(route,patternIndex,chunkIndex);
            var items=MetroCityChunks.Create(route,patternIndex,chunkIndex,variant);
            MetroRouteFairness.Validate(route,items,MaxSpeed,30);return items;
        }
        public static RouteItem[] Create(MetroRoute route,int patternIndex,long chunkIndex)
        {
            if(patternIndex<0||patternIndex>=LegacyCount)throw new ArgumentOutOfRangeException(nameof(patternIndex));
            Descriptor(patternIndex);
            if(chunkIndex<0)throw new ArgumentOutOfRangeException(nameof(chunkIndex));
            var result=new List<RouteItem>();
            void Add(ItemKind kind,int lane,float z,float coinY=0)
            {
                int index=route.items.FindIndex(source=>source.kind==kind &&
                    (kind!=ItemKind.Coin || Mathf.Abs(source.y-coinY)<.01f));
                if(index<0)throw new InvalidOperationException("Missing saved route template for "+kind+" at height "+coinY);
                var item=route.items[index].Copy();item.lane=lane;item.z=(float)(chunkIndex*Length)+z;
                item.templateIndex=index;item.instanceId=checked((chunkIndex+1)*1000+result.Count+1);
                item.collected=item.passed=item.hit=false;result.Add(item);
            }
            void Coins(int lane,float y,params float[] zs){foreach(float z in zs)Add(ItemKind.Coin,lane,z,y);}
            switch(patternIndex)
            {
                case 0:
                    Coins(0,0,12,18,24);Add(ItemKind.Barrier,0,42);Add(ItemKind.LuggageCart,1,78);
                    Coins(-1,0,36,48,60,72,84);break;
                case 1:
                    Add(ItemKind.Tunnel,-1,28);Add(ItemKind.Barrier,-1,64);Add(ItemKind.Block,1,86);
                    Coins(-1,0,24,28,31,36,56,60,68);Coins(0,0,76,84);break;
                case 2:
                    Add(ItemKind.Platform,0,24);Add(ItemKind.Overhead,1,36);Add(ItemKind.LuggageCart,-1,80);
                    Coins(0,1.05f,36,42,48,52);Coins(-1,0,12,18);Coins(0,0,72,84);break;
                case 3:
                    Add(ItemKind.Overhead,0,28);Add(ItemKind.LuggageCart,0,64);Add(ItemKind.Block,-1,84);
                    Coins(0,0,24,28,32,52,58,68);Coins(1,0,76,88);break;
                case 4:
                    Add(ItemKind.Barrier,-1,38);Add(ItemKind.Barrier,1,70);
                    Coins(0,0,12,20,30,42,54,66,78,88);break;
                case 5:
                    Add(ItemKind.Platform,1,24);Add(ItemKind.Block,-1,44);Add(ItemKind.Barrier,0,74);
                    Coins(1,1.05f,36,42,48,52);Coins(0,0,12,18);Coins(-1,0,72,84);break;
                case 6:
                    Add(ItemKind.Tunnel,1,28);Add(ItemKind.Barrier,1,76);Add(ItemKind.LuggageCart,-1,84);
                    Coins(1,0,24,28,31,36,56,60,68);Coins(0,0,76,88);break;
                case 7:
                    Add(ItemKind.Block,0,40);Add(ItemKind.LuggageCart,-1,76);
                    Coins(1,0,12,20,30,42,54,66,78,88);break;
                case 8:
                    Add(ItemKind.Overhead,-1,28);Add(ItemKind.Platform,1,32);Add(ItemKind.Barrier,-1,80);Add(ItemKind.Block,1,86);
                    Coins(1,1.05f,44,50,56,60);Coins(0,0,12,18);Coins(-1,0,72,84);break;
                case 9:
                    Add(ItemKind.Block,0,32);Add(ItemKind.Block,1,64);Add(ItemKind.LuggageCart,0,84);
                    Coins(-1,0,12,20,30,42,54,66,78,88);break;
            }
            if(patternIndex==0||patternIndex==4||patternIndex==9)
            {
                int lane=definitions[patternIndex].EntryLane;
                result.Add(new RouteItem{kind=ItemKind.GrindRail,lane=lane,z=(float)(chunkIndex*Length)+26,height=.55f,length=24,
                    templateIndex=-1,instanceId=checked((chunkIndex+1)*1000+result.Count+1)});
                int coinTemplate=route.items.FindIndex(item=>item.kind==ItemKind.Coin&&Mathf.Abs(item.y-1.05f)<.01f);
                foreach(float z in new[]{34f,40f,46f})
                {
                    var coin=route.items[coinTemplate].Copy();coin.lane=lane;coin.z=(float)(chunkIndex*Length)+z;coin.templateIndex=coinTemplate;
                    coin.instanceId=checked((chunkIndex+1)*1000+result.Count+1);coin.collected=coin.passed=coin.hit=false;result.Add(coin);
                }
            }
            // Optional marked outer walls leave the authored safe middle lane intact.
            // Opening careers use saved route items, so their content is unchanged.
            if(patternIndex==6 || patternIndex==8)
            {
                float start=patternIndex==6?38:40, end=patternIndex==6?52:56;
                result.Add(new RouteItem{kind=ItemKind.WallRide,lane=patternIndex==6?1:-1,
                    z=(float)(chunkIndex*Length)+start,height=.8f,length=end-start,
                    templateIndex=-1,instanceId=checked((chunkIndex+1)*1000+860)});
            }
            MetroDynamicCatalog.AddToChunk(route,patternIndex,chunkIndex,result);
            MetroBranchCatalog.AddToChunk(route,patternIndex,chunkIndex,result);
            result.Sort((a,b)=>a.z.CompareTo(b.z));
            var authored=result.ToArray();
            // Validate once at chunk creation, outside the per-step movement loop.
            MetroRouteFairness.Validate(route,authored,MaxSpeed,30);
            return authored;
        }
        public static string Fingerprint(MetroRoute route,int patternIndex)
        {
            var text=new StringBuilder();
            foreach(var item in Create(route,patternIndex,0))
                text.Append((int)item.kind).Append(':').Append(item.lane).Append(':')
                    .Append(item.z.ToString("R",CultureInfo.InvariantCulture)).Append(':')
                    .Append(item.y.ToString("R",CultureInfo.InvariantCulture)).Append(':').Append(item.templateIndex).Append(';');
            return text.ToString();
        }
        public static IReadOnlyList<string> Validate(MetroRoute route,float maxSpeed=MaxSpeed)
        {
            if(maxSpeed<=0||maxSpeed>MaxSpeed)throw new ArgumentOutOfRangeException(nameof(maxSpeed));
            var messages=new List<string>();
            for(int pattern=0;pattern<LegacyCount;pattern++)
            {
                var items=Create(route,pattern,0);
                foreach(var item in items)
                {
                    if(item.kind==ItemKind.Coin)continue;
                    if(item.z<SafePrefix||item.z+item.length>SafeSuffixStarts)
                        throw new InvalidOperationException("Chunk "+pattern+" violates quiet entry/exit bounds.");
                    if(item.kind!=ItemKind.Tunnel&&item.kind!=ItemKind.Overhead)continue;
                    foreach(var next in items)
                    {
                        if(next.z<=item.z+item.length || (next.kind!=ItemKind.Barrier&&next.kind!=ItemKind.LuggageCart))continue;
                        float gap=next.z-(next.kind==ItemKind.Barrier?.65f:.32f)-(item.z+item.length+.32f);
                        if(gap/maxSpeed<1.1f)throw new InvalidOperationException("Chunk "+pattern+" has an unfair duck-to-jump transition.");
                    }
                }
                messages.Add("Chunk "+pattern+" has quiet boundaries and >=1.10s roof-to-jump recovery at "+maxSpeed+"m/s");
            }
            float laneRecovery=route.laneSeconds*2+.35f;
            if((SafePrefix+Length-SafeSuffixStarts)/maxSpeed<laneRecovery)
                throw new InvalidOperationException("Chunk seams do not allow lane recovery.");
            messages.Add("Every chunk seam has 48m of hazard-free recovery and allows a two-lane change");
            return messages;
        }
    }
}
