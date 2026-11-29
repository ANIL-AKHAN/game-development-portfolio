// OFF-ASSETS DRAFT. Integrate only at the S5 gate; see INTEGRATION.md.
using System;
using System.Collections.Generic;

namespace MetroDrift
{
    public static class MetroCareerFinals
    {
        public const int FirstIndex = 9, Count = 3;
        static readonly int[][] patterns = {
            new[] { 6, 8, 6, 8, 0, 4 },
            new[] { 0, 4, 9, 0, 4, 9 },
            new[] { 9, 4, 6, 0, 8, 1, 9 }
        };
        static readonly string[] titles = { "Kadıköy · Gece Sınavı", "Ayrılık Çeşmesi · Üst Hat Sınavı", "Ünalan · Son Aktarma" };
        static readonly string[] stories = {
            "Son vapura yetişen kurye, boşalan çıkışta temiz bir hat arıyor.",
            "Bakım ışıkları yandı. Üst geçit, hattın iki yakasını yeniden birleştiriyor.",
            "Şehrin son aktarması bekliyor. Peronlardan getirdiğin ritmi tek sürüşte tamamla."
        };
        static readonly string[] ids={"final-wall","final-manual","final-pulse"};
        static readonly string[] tutorials={
            "İşaretli duvara dış şeritten zıplayarak yaklaş.\nDuvar sürüşünde en az 6 metre tamamla ve varışa ulaş.",
            "Temiz grind inişinden sonra kısa süre basılı tut.\nEn az 3 metre manual sür, bırak ve varışa ulaş.",
            "Gerçek geçişleri ve temiz inişleri birbirine bağla.\nPULSE zincirini 5'e çıkar ve varışa ulaş."
        };
        static int Slot(int index) {
            int slot=index-FirstIndex;
            if(slot<0||slot>=Count)throw new ArgumentOutOfRangeException(nameof(index));
            return slot;
        }
        public static string Id(int index) => ids[Slot(index)];
        public static string Story(int index) => stories[Slot(index)];
        public static string Tutorial(int index) => tutorials[Slot(index)];
        public static IReadOnlyList<int> Patterns(int index) => Array.AsReadOnly(patterns[Slot(index)]);
        public static MetroRunDefinition Create(MetroRoute route,int index) {
            int slot=Slot(index);var items=new List<RouteItem>();
            for(int chunk=0;chunk<patterns[slot].Length;chunk++)
                items.AddRange(MetroChunkCatalog.Create(route,patterns[slot][chunk],chunk));
            items.Sort((a,b)=>a.z.CompareTo(b.z));
            float length=patterns[slot].Length*MetroChunkCatalog.Length;
            var powers=new List<float>();
            for(float distance=105;distance<=length-60;distance+=240)powers.Add(distance);
            // Append these enum values at the S5 gate. Counters come from the tested S1/S2 rules.
            var goal=slot==0?MetroCareerGoal.WallRideDistance:slot==1?MetroCareerGoal.CleanManuals:MetroCareerGoal.PulseBest;
            float target=slot==0?6:slot==1?1:5;
            return new MetroRunDefinition(Id(index),titles[slot],MetroMode.Career,index,slot,
                length,MetroProductCatalog.FirstClearReward(index),items.ToArray(),powers.ToArray(),goal:goal,goalTarget:target);
        }
    }
}
