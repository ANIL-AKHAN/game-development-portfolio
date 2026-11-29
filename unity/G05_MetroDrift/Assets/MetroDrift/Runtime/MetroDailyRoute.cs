// Deterministic daily content with explicit route revisions.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MetroDrift
{
    public static class MetroDailyRoute
    {
        public const int Revision=2,AttemptsPerDay=3,Chunks=12;
        public const float Length=Chunks*MetroChunkCatalog.Length;
        public static int DayKey(DateTime utc) {
            if(utc.Kind!=DateTimeKind.Utc)throw new ArgumentException("UTC clock required",nameof(utc));
            return utc.Year*10000+utc.Month*100+utc.Day;
        }
        public static bool ValidDay(int key) => DateTime.TryParseExact(key.ToString(CultureInfo.InvariantCulture),
            "yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _);
        public static int Seed(int key)=>Seed(key,Revision);
        public static int Seed(int key,int revision) {
            if(revision<1||revision>Revision)throw new ArgumentOutOfRangeException(nameof(revision));
            if(!ValidDay(key))throw new ArgumentOutOfRangeException(nameof(key));
            // Explicit stable hash: neither GetHashCode nor random device clock ticks.
            unchecked { uint v=(uint)key ^ (uint)revision*0x9e3779b9u;
                v^=v>>16;v*=0x85ebca6bu;v^=v>>13;v*=0xc2b2ae35u;v^=v>>16;
                return (int)(v&0x7fffffff); }
        }
        public static string Id(int key)=>Id(key,Revision);
        public static string Id(int key,int revision) {
            if(!ValidDay(key)||revision<1||revision>Revision)throw new ArgumentOutOfRangeException();
            return "daily-r"+revision+"-"+key.ToString(CultureInfo.InvariantCulture);
        }
        public static MetroRunDefinition Create(MetroRoute route,int key) {
            MetroChunkCatalog.Validate(route);int seed=Seed(key);
            var items=new List<RouteItem>();
            for(int chunk=0;chunk<Chunks;chunk++)items.AddRange(MetroChunkCatalog.Create(route,MetroChunkCatalog.PatternAt(seed,chunk,Revision),chunk,Revision,seed));
            items.Sort((a,b)=>a.z.CompareTo(b.z));
            var powers=new List<float>();for(float d=105;d<=Length-60;d+=240)powers.Add(d);
            // Finite authored items retain the existing bounded route window without a new stream implementation.
            return new MetroRunDefinition(Id(key),"Günlük Hat",MetroMode.Daily,-1,0,Length,0,
                items.ToArray(),powers.ToArray(),seed,speedCap:MetroChunkCatalog.MaxSpeed,routeRevision:Revision);
        }
    }
}
