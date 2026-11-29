using System;
using System.Collections.Generic;

namespace MetroDrift
{
    public static class MetroProductCatalog
    {
        public const int CareerCount = 12;
        static readonly int[][] authoredPatterns =
        {
            Array.Empty<int>(), Array.Empty<int>(),
            new[] {0,4,1,2},
            new[] {1,3,0,4},
            new[] {2,5,0,4},
            new[] {4,7,0,2,9},
            new[] {6,1,3,8,0},
            new[] {2,5,8,2,4,6},
            new[] {1,6,3,8,0,5,4}
        };
        static readonly IReadOnlyList<int>[] patternViews = CreatePatternViews();
        static IReadOnlyList<int>[] CreatePatternViews()
        {
            var views = new IReadOnlyList<int>[authoredPatterns.Length];
            for (int i=0;i<views.Length;i++) views[i]=Array.AsReadOnly(authoredPatterns[i]);
            return views;
        }
        public static string LevelId(int index)
        {
            if (index < 0 || index >= CareerCount) throw new ArgumentOutOfRangeException(nameof(index));
            if (index >= MetroCareerFinals.FirstIndex) return MetroCareerFinals.Id(index);
            string family = index < 3 ? "kadikoy" : index < 6 ? "ayrilik" : "unalan";
            return family + "-" + (index % 3 + 1).ToString("00");
        }
        public static IReadOnlyList<int> CareerPatterns(int index)
        { LevelId(index); return index >= MetroCareerFinals.FirstIndex ? MetroCareerFinals.Patterns(index) : patternViews[index]; }
        public static int FirstClearReward(int index)
        { LevelId(index); return 100 + index * 50; }
        public static MetroRunDefinition Endless(MetroRoute route, int seed)
            =>Endless(route,seed,MetroTransferChunks.Revision);
        public static MetroRunDefinition Endless(MetroRoute route,int seed,int routeRevision)
        {
            MetroChunkCatalog.Validate(route);
            return new MetroRunDefinition("endless-kadikoy", "Sonsuz Akış", MetroMode.Endless, -1, 0,
                float.PositiveInfinity, 0, Array.Empty<RouteItem>(), Array.Empty<float>(), seed,
                105, 240, MetroChunkCatalog.MaxSpeed, routeRevision:routeRevision);
        }
        public static MetroRunDefinition Career(MetroRoute route, int index)
        {
            string id=LevelId(index);
            if(index>=MetroCareerFinals.FirstIndex)return MetroCareerFinals.Create(route,index);
            if(index<2)return OpeningCareer(route,index,id);
            var items=new List<RouteItem>();
            for(int chunk=0;chunk<authoredPatterns[index].Length;chunk++)
                items.AddRange(MetroChunkCatalog.Create(route,authoredPatterns[index][chunk],chunk));
            float length=authoredPatterns[index].Length*MetroChunkCatalog.Length;
            var powers=new List<float>();
            // A card must leave another readable stretch of play, not interrupt the last
            // second before arrival. All choices lie in local 105m quiet chunk suffixes.
            for(float gate=105;gate<=length-60;gate+=240)powers.Add(gate);
            string title;
            MetroCareerGoal goal;
            float target;
            switch(index)
            {
                case 2: title="Kadıköy · Çip Rotası";goal=MetroCareerGoal.CoinCollections;target=12;break;
                case 3: title="Ayrılık Çeşmesi · Geçiş Ritmi";goal=MetroCareerGoal.HazardClears;target=2;break;
                case 4: title="Ayrılık Çeşmesi · Üst Hat";goal=MetroCareerGoal.RoofDistance;target=18;break;
                case 5: title="Ayrılık Çeşmesi · Aktarma";goal=MetroCareerGoal.CoinCollections;target=20;break;
                case 6: title="Ünalan · Servis Hattı";goal=MetroCareerGoal.HazardClears;target=4;break;
                case 7: title="Ünalan · Yüksek Rota";goal=MetroCareerGoal.RoofDistance;target=36;break;
                default:title="Ünalan · Son Akış";goal=MetroCareerGoal.HazardClears;target=6;break;
            }
            return new MetroRunDefinition(id,title,MetroMode.Career,index,index/3,length,FirstClearReward(index),
                items.ToArray(),powers.ToArray(),goal:goal,goalTarget:target);
        }
        static MetroRunDefinition OpeningCareer(MetroRoute route,int index,string id)
        {
            var items=new List<RouteItem>();
            int repeats=index==0?1:2;
            for(int repeat=0;repeat<repeats;repeat++)
            for(int i=0;i<route.items.Count;i++)
            {
                var item=route.items[i].Copy();item.templateIndex=i;
                item.instanceId=(long)repeat*route.items.Count+i+1;
                item.z+=repeat*route.finish;
                if(index==1&&repeat==0)item.lane=-item.lane;
                item.collected=item.passed=item.hit=false;items.Add(item);
            }
            items.Sort((a,b)=>a.z.CompareTo(b.z));
            var powers=new List<float>();
            for(int repeat=0;repeat<repeats;repeat++)
                foreach(float gate in route.powerDistances)powers.Add(gate+repeat*route.finish);
            return new MetroRunDefinition(id,index==0?"Kadıköy · İlk Akış":"Kadıköy · Uzun Hat",
                MetroMode.Career,index,0,route.finish*repeats,FirstClearReward(index),items.ToArray(),powers.ToArray());
        }
    }
}
