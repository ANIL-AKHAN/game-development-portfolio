using System;

namespace G03.Modern
{
    public sealed class ModernChallenge
    {
        public readonly string Id,Title,Objective,ScenarioId,ContactHint;
        public readonly int Seed;
        public readonly WeatherKind Weather;
        public readonly bool IsPractice;
        public ModernChallenge(string id,string title,string objective,string scenario,int seed,WeatherKind weather,string hint,bool practice=false)
        {Id=id;Title=title;Objective=objective;ScenarioId=scenario;Seed=seed;Weather=weather;ContactHint=hint;IsPractice=practice;}
    }
    public static class ModernChallenges
    {
        // Offline UTC Monday rotation; the week is embedded in the definition/run ID.
        public static ModernChallenge Weekly(DateTime utc)
        {
            int day=(int)(utc.ToUniversalTime().Date-new DateTime(2026,1,5,0,0,0,DateTimeKind.Utc)).TotalDays;
            int week=(int)Math.Floor(day/7.0);int slot=((week%All.Length)+All.Length)%All.Length;
            var source=All[slot];return new ModernChallenge("weekly-"+week,"HAFTANIN SAHASI",source.Objective,source.ScenarioId,1000+Math.Abs(week%100000),source.Weather,source.ContactHint);
        }
        public static int Stars(int score){return score>=260?3:score>=200?2:score>=100?1:0;}
        public static bool ClaimWeeklyReward(ModernProfile career,ModernChallenge definition,ModernMatch match)
        {
            if(career==null||definition==null||!definition.Id.StartsWith("weekly-")||match==null||match.ActiveFixture==null||match.ActiveFixture.Id!=definition.ScenarioId||match.ActiveFixture.Seed!=definition.Seed||match.Weather!=definition.Weather||!Completed(definition,match)||Stars(Score(definition,match))<2)return false;
            ModernCareer.Normalize(career);if((career.weeklyRewardMask&16)!=0)return false;
            career.weeklyRewardMask|=16;career.cosmeticMask|=16;return true;
        }
        public static readonly ModernChallenge[] All={
            new ModernChallenge("final-equalizer","SON FIRSAT","Bir golle beraberliği bul.","comeback-final",16,WeatherKind.Sunny,"Köşeyi seç, topun merkezine yakın vur."),
            new ModernChallenge("rain-curve","YAĞMURDA TERS KÖŞE","Falsolu vuruşla gol bul.","free-kick",17,WeatherKind.Rain,"Yan temas ters yöne falso verir."),
            new ModernChallenge("one-two","TEK PASLA AŞ","Efe ile pas yap, sonra gol bul.","wall-one-two",18,WeatherKind.Sunset,"Önce PAS ile Efe'nin koşu yolunu bul."),
            new ModernChallenge("snow-control","KARDA KONTROL","İyi ilk kontrolün ardından gol bul.","aerial-control",19,WeatherKind.Snow,"Top yaklaşınca boşluğa kaydır."),
            new ModernChallenge("tight-angle","DAR AÇI USTASI","Dar açıdan çerçeveyi geç.","narrow-angle",20,WeatherKind.Sunset,"Gücü ayarla, yakın köşeyi oku.")
        };
        public static readonly ModernChallenge[] Practice={
            new ModernChallenge("practice-straight","DÜZ VURUŞ","Merkez temas ve nişanlamayı dene.","open-play",0,WeatherKind.Sunny,"Ortaya temas: falsosuz doğal yay.",true),
            new ModernChallenge("practice-curve","FALSO","Sağ ve sol temasın farkını gör.","free-kick",1,WeatherKind.Sunny,"Temas topunda yana basılı tutup gezdir.",true),
            new ModernChallenge("practice-low","ALÇAK TOP","Üst temasla topu alçakta tut.","split-pass",2,WeatherKind.Rain,"Üst temas alçak; alt temas yüksek.",true),
            new ModernChallenge("practice-loft","YÜKSEK TOP","Topu savunmanın üstünden geçir.","wing-cross",3,WeatherKind.Snow,"Alt teması ölçülü kullan.",true),
            new ModernChallenge("practice-pass","DUVAR PASI","Efe'ye pas ver ve dönüşe koş.","wall-one-two",4,WeatherKind.Sunset,"PAS → Efe'ye nişan → merkez temas.",true)
        };
        public static ModernMatch Create(ModernChallenge definition)
        {
            if(definition==null)throw new ArgumentNullException("definition");
            var profile=new ModernProfile{matches=definition.Seed,chemistry=65,focus=50};
            var match=new ModernMatch(profile);
            if(!match.StartFixture(new ScenarioFixture{Id=definition.ScenarioId,Version=1,Seed=definition.Seed,Weather=definition.Weather,AwayGoals=definition.IsPractice?0:1,SingleOpportunity=true}))
                throw new InvalidOperationException("Challenge fixture could not start");
            return match;
        }
        public static bool Completed(ModernChallenge definition,ModernMatch match)
        {
            if(definition==null||match==null||!match.IsFixture||match.Phase!=ModernPhase.Summary)return false;
            if(definition.IsPractice)return true;
            if(match.Goals==0)return false;
            if(definition.Id=="rain-curve"||(definition.Id.StartsWith("weekly-")&&definition.ScenarioId=="free-kick"))return Math.Abs(match.Spin)>=.15;
            if(definition.Id=="one-two"||(definition.Id.StartsWith("weekly-")&&definition.ScenarioId=="wall-one-two"))return match.CompletedPasses>0;
            if(definition.Id=="snow-control"||(definition.Id.StartsWith("weekly-")&&definition.ScenarioId=="aerial-control"))return match.TouchQuality>=.60;
            return true;
        }
        public static int Score(ModernChallenge definition,ModernMatch match)
        {
            if(definition==null||match==null||match.Phase!=ModernPhase.Summary||!match.IsFixture)return 0;
            int score=match.Goals*100+match.CompletedPasses*35+match.WonBalls*20+(int)Math.Round(match.TouchQuality*30);
            return Math.Max(0,score+(Completed(definition,match)?100:0));
        }
    }
}
