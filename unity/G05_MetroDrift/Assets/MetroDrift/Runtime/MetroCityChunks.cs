using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Versioned city content; the original ten authored patterns remain unchanged.
    public static class MetroCityChunks
    {
        public const int Revision=2, LegacyCount=10, Count=16;
        static readonly string[] Names={"Bakım çıkışı","Viyadük servisi","İskele inişi",
            "Alt servis hattı","Peron yükselişi","Kıyı bağlantısı"};
        public static MetroChunkDefinition Descriptor(int pattern)
        {
            if(pattern<LegacyCount)return MetroChunkCatalog.Descriptor(pattern);
            if(pattern>=Count)throw new ArgumentOutOfRangeException(nameof(pattern));
            // The safe middle route exists for the entire chunk, in both mirrors.
            return new MetroChunkDefinition(pattern,Names[pattern-LegacyCount],0,0);
        }
        static uint Mix(uint value)
        {unchecked{value^=value>>16;value*=0x85ebca6bu;value^=value>>13;value*=0xc2b2ae35u;return value^(value>>16);}}
        public static int VariantAt(int seed,long chunk)
        {
            if(chunk<0)throw new ArgumentOutOfRangeException(nameof(chunk));
            return (int)(Mix(unchecked((uint)seed^(uint)chunk*0x9e3779b9u^(uint)(chunk>>32)*0x85ebca6bu))&1);
        }
        // Reproduces the exact1.3 bag for revision1; revision2 gets all16 patterns.
        public static int PatternAt(int seed,long chunk,int revision)
        {
            if(chunk<0||revision<1||revision>Revision)throw new ArgumentOutOfRangeException();
            int count=revision==1?LegacyCount:Count;
            long bagIndex=chunk/count;int[] bag=Shuffle(seed,bagIndex,count);
            if(bagIndex>0&&bag[0]==Shuffle(seed,bagIndex-1,count)[count-1])
            {int tmp=bag[0];bag[0]=bag[1];bag[1]=tmp;}
            return bag[(int)(chunk%count)];
        }
        static int[] Shuffle(int seed,long bag,int count)
        {
            var values=new int[count];for(int i=0;i<count;i++)values[i]=i;
            uint state=unchecked((uint)seed^(uint)bag*0x9e3779b9u^(uint)(bag>>32)*0x85ebca6bu^0xa341316cu);
            if(state==0)state=0x6d2b79f5u;
            for(int i=count-1;i>0;i--)
            {state^=state<<13;state^=state>>17;state^=state<<5;int j=(int)(state%(uint)(i+1));int v=values[i];values[i]=values[j];values[j]=v;}
            return values;
        }
        public static int SetpieceForPattern(int pattern)
        {if(pattern<LegacyCount||pattern>=Count)return -1;return (pattern-LegacyCount)%3;}

        public static RouteItem[] Create(MetroRoute route,int pattern,long chunk,int variant)
        {
            if(route==null)throw new ArgumentNullException(nameof(route));
            if(pattern<LegacyCount||pattern>=Count||chunk<0||(uint)variant>1)throw new ArgumentOutOfRangeException();
            float origin=chunk*MetroChunkCatalog.Length;
            int mirror=variant==0?1:-1;
            // Variant1 changes canonical collision planes as well as mirroring.
            // Keep fixed small offsets so the lower middle route, quiet seams and
            // authored32m platform/ramp geometry remain straightforward to audit.
            float shift2=variant==0?0:2,shift4=variant==0?0:4;
            var items=new List<RouteItem>(20);
            int Find(ItemKind kind)
            {
                int index=route.items.FindIndex(item=>item.kind==kind&&
                    (kind!=ItemKind.Coin||Mathf.Abs(item.y)<.001f)&&
                    (kind!=ItemKind.Platform||(Mathf.Abs(item.height-1.05f)<.001f&&
                        Mathf.Abs(item.length-32)<.001f&&Mathf.Abs(item.ramp-8)<.001f)));
                if(index<0)throw new InvalidOperationException("Missing exact city route template "+kind);
                return index;
            }
            void Add(ItemKind kind,int lane,float z,float coinY=0)
            {
                int template=Find(kind);var item=route.items[template].Copy();
                item.lane=lane*mirror;item.z=origin+z;item.templateIndex=template;
                if(kind==ItemKind.Coin)item.y=coinY;
                item.instanceId=checked((chunk+1)*1000+100+items.Count);
                item.collected=item.passed=item.hit=item.grindUsed=item.wallRideUsed=false;
                items.Add(item);
            }
            void Rail(int lane,float z)
            {items.Add(new RouteItem{kind=ItemKind.GrindRail,lane=lane*mirror,z=origin+z,height=.55f,length=24,
                templateIndex=-1,instanceId=checked((chunk+1)*1000+100+items.Count)});}
            void Wall(int lane,float z)
            {items.Add(new RouteItem{kind=ItemKind.WallRide,lane=lane*mirror,z=origin+z,height=.8f,length=16,
                templateIndex=-1,instanceId=checked((chunk+1)*1000+100+items.Count)});}
            void Coins(int lane,float height,params float[] zs)
            {foreach(float z in zs)Add(ItemKind.Coin,lane,z,height);}
            // Each center line is a real hazard-free lower alternative. Risk routes
            // use genuine rising platforms/rays/walls, never decoration as support.
            Coins(0,0,24,36,48,60,72,84,94);
            switch(pattern)
            {
                case 10:
                    Add(ItemKind.Tunnel,-1,26+shift2);Add(ItemKind.Platform,1,32+shift4);
                    Add(ItemKind.Barrier,-1,74+shift2);Coins(1,1.05f,44+shift4,50+shift4,56+shift4,60+shift4);break;
                case 11:
                    Add(ItemKind.Platform,-1,24+shift4);Add(ItemKind.Block,1,40+shift4);
                    Rail(1,64+shift2);Coins(-1,1.05f,36+shift4,42+shift4,48+shift4,52+shift4);Coins(1,.55f,72+shift2,78+shift2,84+shift2);break;
                case 12:
                    Add(ItemKind.Platform,1,24+shift4);Add(ItemKind.LuggageCart,-1,74-shift2);
                    Add(ItemKind.Barrier,1,84+shift4);Coins(1,1.05f,36+shift4,42+shift4,48+shift4,52+shift4);Coins(1,0,66+shift4,72+shift4);break;
                case 13:
                    Rail(-1,26+shift4);Add(ItemKind.Overhead,1,26+shift2);Add(ItemKind.Barrier,1,74+shift2);
                    Coins(-1,.55f,34+shift4,40+shift4,46+shift4);Coins(1,0,26+shift2,28+shift2,30+shift2);break;
                case 14:
                    Wall(1,30+shift2);Add(ItemKind.Platform,-1,48+shift4);
                    Coins(-1,1.05f,60+shift4,66+shift4,72+shift4,76+shift4);break;
                case 15:
                    Wall(-1,30+shift4);Add(ItemKind.Platform,1,24+shift4);Rail(-1,64+shift2);
                    Coins(1,1.05f,36+shift4,42+shift4,48+shift4,52+shift4);Coins(-1,.55f,72+shift2,78+shift2,84+shift2);break;
            }
            foreach(var item in items)
            {
                if(item.z<origin+24||item.z+item.length>origin+96)
                    throw new InvalidOperationException("City chunk violates quiet boundaries");
                if(item.kind!=ItemKind.Coin&&item.lane==0)
                    throw new InvalidOperationException("City chunk blocks its declared safe lower route");
            }
            items.Sort((a,b)=>a.z.CompareTo(b.z));return items.ToArray();
        }
    }
}
