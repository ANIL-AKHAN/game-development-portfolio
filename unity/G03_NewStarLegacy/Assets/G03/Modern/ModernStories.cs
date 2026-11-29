using System;

namespace G03.Modern
{
    public sealed class ModernStory
    {
        public readonly int Id;
        public readonly string Sender,Body,OptionA,OptionB;
        internal readonly int Kind;
        public ModernStory(int id,string sender,string body,string a,string b,int kind){Id=id;Sender=sender;Body=body;OptionA=a;OptionB=b;Kind=kind;}
        public string EffectA(ModernProfile p){return Kind%3==0?"Kimya +"+Gain(p.chemistry,4)+" · Odak +"+Gain(p.focus,2):Kind%3==1?"Güven +"+Gain(p.trust,3)+" · Odak +"+Gain(p.focus,3):"Takipçi +"+Math.Min(30,1000000000-p.followers)+" · Kimya +"+Gain(p.chemistry,2);}
        public string EffectB(ModernProfile p){return Kind%3==0?"Odak +"+Gain(p.focus,5)+" · Takipçi +"+Math.Min(15,1000000000-p.followers):Kind%3==1?"Takipçi +"+Math.Min(40,1000000000-p.followers)+" · Odak −"+Math.Min(p.focus,2):"Güven +"+Gain(p.trust,4)+" · Takipçi +"+Math.Min(10,1000000000-p.followers);}
        private static int Gain(int value,int gain){return Math.Max(0,Math.Min(gain,100-value));}
    }
    public static class ModernStories
    {
        public static readonly ModernStory[] All={
            new ModernStory(0,"EFE","Birlikte bitiriş çalışalım mı?\nKoşu yolunu sana bırakırım.","Birlikte çalışalım","Tekniğime odaklanayım",0),
            new ModernStory(1,"HAKAN HOCA","Bu hafta bitirişe dönelim.\nBir sonraki şansını hazırlayalım.","Ek çalışma yapayım","Baskıyı üzerime alırım",1),
            new ModernStory(2,"TRİBÜN SESİ","Son maçta golünü gördük!\nBu anı nasıl paylaşacaksın?","Takımla kutlayayım","Hocama teşekkür edeyim",2),
            new ModernStory(3,"EFE","O pas oyunu açtı.\nAynı koşuyu yine deneyelim mi?","Koşuyu birlikte çalışalım","Kendi vuruşumu geliştireyim",0),
            new ModernStory(4,"TAKIM KAPTANI","Pas arasını unutmadık.\nSavunmaya yardımın değerli.","Aynı disiplini sürdüreyim","İleri çıkmayı deneyeyim",1),
            new ModernStory(5,"SELİN · MENAJER","Yerel bir marka seni fark etti.\nSahadaki hikâyeni duymak istiyor.","Takımımı da anlatayım","Önce hocamla konuşayım",2),
            new ModernStory(6,"HAKAN HOCA","Formanı kazanman için alan var.\nBu hafta hangi tavrı göreceğiz?","Çalışmam konuşsun","Sorumluluğu alırım",1),
            new ModernStory(7,"TAKIM KAPTANI","Hocanın güvenini kazandın.\nGençlere örnek olur musun?","Beraber çalışalım","Hazırlığıma odaklanayım",0),
            new ModernStory(8,"EFE","Yağmurda top daha hızlı.\nPas mesafemizi ayarlayalım.","Islak zeminde çalışalım","Şutlarımı ayarlayayım",0),
            new ModernStory(9,"HAKAN HOCA","Kar zemini yavaşlatıyor.\nBugün sabır fark yaratır.","Kontrole odaklanayım","Cesur oynayacağım",1),
            new ModernStory(10,"SELİN · MENAJER","Sekiz maç geride kaldı.\nYeni sezonun hikâyesini seç.","Takımın gelişimini anlatayım","Hedeflerimi hocaya sunayım",2),
            new ModernStory(11,"MARTI SK","Yeni maç haftası başladı.\nHazırlıklarından bir not bırak.","Takım ruhunu paylaşayım","Kendi planımı yapayım",2)
        };
        public static bool CanChoose(ModernProfile p){return p.storyChosenWeek!=p.matches;}
        public static ModernStory Current(ModernProfile p)
        {
            ModernCareer.Normalize(p);
            if(p.storyChosenWeek==p.matches&&p.storyChosenId>=0&&p.storyChosenId<All.Length)return All[p.storyChosenId];
            int[] candidates={p.matches==0?0:-1,p.completedSeason>0&&ModernCareer.Played(p)>0&&ModernCareer.Played(p)%8==0?10:-1,p.lastGoals>0&&p.matches>0?2:-1,p.lastPasses>0&&p.matches>0?3:-1,p.lastDefended&&p.matches>0?4:-1,p.matches>0&&p.lastGoals==0?1:-1,p.followers>=300?5:-1,p.trust>=60?7:6,MatchWeather.ForMatch(p.matches)==WeatherKind.Rain?8:-1,MatchWeather.ForMatch(p.matches)==WeatherKind.Snow?9:-1,11};
            foreach(int id in candidates)if(id>=0&&p.matches-p.storyWeeks[id]>=4)return All[id];
            // Rotate the remaining neutral preparations without contradicting a match result.
            foreach(int id in new[]{0,6,7,11})if(p.matches-p.storyWeeks[id]>=4)return All[id];
            return All[11];
        }
        public static bool Choose(ModernProfile p,bool team)
        {
            ModernCareer.Normalize(p);if(!CanChoose(p))return false;
            var story=Current(p);p.storyChosenWeek=p.matches;p.storyChosenId=story.Id;p.storyChosenOption=team?1:2;p.storyWeeks[story.Id]=p.matches;
            int type=story.Kind%3;
            if(team)
            {
                if(type==0)p.comboPreparedMatch=p.matches;
                if(type==0){p.chemistry=Cap(p.chemistry+4);p.focus=Cap(p.focus+2);}
                else if(type==1){p.trust=Cap(p.trust+3);p.focus=Cap(p.focus+3);}
                else{p.followers=Follow(p.followers,30);p.chemistry=Cap(p.chemistry+2);}
            }
            else
            {
                if(type==0){p.focus=Cap(p.focus+5);p.followers=Follow(p.followers,15);}
                else if(type==1){p.followers=Follow(p.followers,40);p.focus=Cap(p.focus-2);}
                else{p.trust=Cap(p.trust+4);p.followers=Follow(p.followers,10);}
            }
            return true;
        }
        public static string Response(ModernProfile p){return p.storyChosenOption==0?"Bu haftanın mesajı yanıtlandı.":p.storyChosenOption==1?"Not edildi. Birlikte devam!":"Anlaşıldı. Sahada görüşürüz!";}
        public static string LastChoice(ModernProfile p){if(p.storyChosenOption==0)return "Bu haftanın mesajı yanıtlandı.";var s=Current(p);return p.storyChosenOption==1?s.OptionA:s.OptionB;}
        private static int Cap(int value){return Math.Max(0,Math.Min(100,value));}
        private static int Follow(int value,int gain){return Math.Min(1000000000,value+gain);}
    }
}
