using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Revision3 is an additive content family. Revision1/2 never enter this bag.
    public static class MetroTransferChunks
    {
        public const int Revision=3,Count=18,FirstPattern=16;
        public const string Signature="metro-transfer-r3-v1";
        public const float WallStart=28,WallLength=32,WallHeight=.8f;
        public const float LaunchStart=36,LaunchEnd=54,RailStart=38,RailLength=44,RailHeight=.55f;
        public static MetroChunkDefinition Descriptor(int pattern)
        {
            if(pattern<FirstPattern||pattern>=Count)throw new ArgumentOutOfRangeException(nameof(pattern));
            int safe=pattern==16?-1:1;
            return new MetroChunkDefinition(pattern,pattern==16?"Sağ duvar aktarması":"Sol duvar aktarması",safe,safe);
        }
        public static int PatternAt(int seed,long chunk)
        {
            if(chunk<0)throw new ArgumentOutOfRangeException(nameof(chunk));
            long bagIndex=chunk/Count;int[] bag=Shuffle(seed,bagIndex);
            if(bagIndex>0&&bag[0]==Shuffle(seed,bagIndex-1)[Count-1])
            {int value=bag[0];bag[0]=bag[1];bag[1]=value;}
            return bag[(int)(chunk%Count)];
        }
        static int[] Shuffle(int seed,long bag)
        {
            var values=new int[Count];for(int i=0;i<Count;i++)values[i]=i;
            uint state=unchecked((uint)seed^(uint)bag*0x9e3779b9u^(uint)(bag>>32)*0x85ebca6bu^0xa341316cu);
            if(state==0)state=0x6d2b79f5u;
            for(int i=Count-1;i>0;i--)
            {state^=state<<13;state^=state>>17;state^=state<<5;int j=(int)(state%(uint)(i+1));int value=values[i];values[i]=values[j];values[j]=value;}
            // The opening chunk cannot offer a transfer before its 60m cue
            // budget. Swap within the first bag without losing any pattern.
            if(bag==0&&values[0]>=FirstPattern)
                for(int index=1;index<Count;index++)
                    if(values[index]<FirstPattern)
                    {int value=values[0];values[0]=values[index];values[index]=value;break;}
            return values;
        }
        public static RouteItem[] CreateLocal(MetroRoute route,int pattern)
        {
            if(!route)throw new ArgumentNullException(nameof(route));Descriptor(pattern);
            int side=pattern==16?1:-1;
            var items=new List<RouteItem>(12)
            {
                new RouteItem{kind=ItemKind.WallRide,lane=side,z=WallStart,height=WallHeight,length=WallLength,
                    templateIndex=-1,instanceId=900,transferPairId=900,transferLaunchStart=LaunchStart,transferLaunchEnd=LaunchEnd},
                new RouteItem{kind=ItemKind.GrindRail,lane=0,z=RailStart,height=RailHeight,length=RailLength,
                    templateIndex=-1,instanceId=901,transferPairId=900,transferLaunchStart=LaunchStart,transferLaunchEnd=LaunchEnd}
            };
            int coinTemplate=route.items.FindIndex(item=>item.kind==ItemKind.Coin&&Mathf.Abs(item.y)<.001f);
            if(coinTemplate<0)throw new InvalidOperationException("Transfer route requires an existing ground coin template");
            void Coin(int lane,float z,float y)
            {
                var item=route.items[coinTemplate].Copy();item.kind=ItemKind.Coin;item.lane=lane;item.z=z;item.y=y;
                item.instanceId=900+items.Count;item.templateIndex=coinTemplate;
                item.collected=item.passed=item.hit=item.grindUsed=item.wallRideUsed=false;
                item.transferPairId=0;item.transferLaunchStart=item.transferLaunchEnd=0;items.Add(item);
            }
            // The opposite outside lane is a continuous, grounded alternative.
            foreach(float z in new[]{12f,20f,32f,48f,68f,88f})Coin(-side,z,0);
            foreach(float z in new[]{56f,64f,72f})Coin(0,z,RailHeight);
            items.Sort((a,b)=>a.z.CompareTo(b.z));return items.ToArray();
        }
        public static RouteItem[] Create(MetroRoute route,int pattern,long chunk)
        {
            if(chunk<0)throw new ArgumentOutOfRangeException(nameof(chunk));
            var items=CreateLocal(route,pattern);float origin=(float)(chunk*MetroChunkCatalog.Length);
            long idOrigin=checked((chunk+1)*1000);
            foreach(var item in items)
            {
                item.z+=origin;item.instanceId=checked(idOrigin+item.instanceId);
                if(item.transferPairId>0)
                {item.transferPairId=checked(idOrigin+item.transferPairId);item.transferLaunchStart+=origin;item.transferLaunchEnd+=origin;}
            }
            RouteItem wall=null;foreach(var item in items)if(item.kind==ItemKind.WallRide){wall=item;break;}
            if(!TryFindTarget(items,wall,out _))throw new InvalidOperationException("Malformed authored transfer pair");
            MetroRouteFairness.Validate(route,items,MetroChunkCatalog.MaxSpeed,30);return items;
        }
        public static bool TryFindTarget(IReadOnlyList<RouteItem> items,RouteItem wall,out RouteItem rail)
        {
            rail=null;
            if(items==null||wall==null||wall.kind!=ItemKind.WallRide||(wall.lane!=-1&&wall.lane!=1)||
                wall.instanceId<=0||wall.transferPairId<=0||!Finite(wall.z)||!Finite(wall.height)||wall.height<=0||
                !Finite(wall.length)||wall.length<=0||!Finite(wall.transferLaunchStart)||!Finite(wall.transferLaunchEnd)||
                wall.transferLaunchStart<wall.z||wall.transferLaunchEnd<=wall.transferLaunchStart||
                wall.transferLaunchEnd>wall.z+wall.length)return false;
            int sources=0,targets=0;bool foundSource=false;RouteItem target=null;
            for(int index=0;index<items.Count;index++)
            {
                var item=items[index];
                if(item==null)continue;
                if(item.instanceId==wall.instanceId&&!ReferenceEquals(item,wall))return false;
                if(item.transferPairId!=wall.transferPairId)continue;
                if(item.kind==ItemKind.WallRide){sources++;foundSource|=ReferenceEquals(item,wall);}
                else if(item.kind==ItemKind.GrindRail){targets++;target=item;}
                else return false;
            }
            if(!foundSource||sources!=1||targets!=1||target.instanceId<=0||target.instanceId==wall.instanceId||target.lane!=0||
                !Finite(target.z)||!Finite(target.height)||target.height<=0||target.height>=wall.height||!Finite(target.length)||target.length<=0||
                target.transferLaunchStart!=wall.transferLaunchStart||target.transferLaunchEnd!=wall.transferLaunchEnd)return false;
            for(int index=0;index<items.Count;index++)
            {var item=items[index];if(item!=null&&item.instanceId==target.instanceId&&!ReferenceEquals(item,target))return false;}
            rail=target;return true;
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
    }
}
