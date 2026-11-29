using System;

namespace G03.Modern
{
    public sealed partial class ModernProfile
    {
        // Additive v2 content payload. Missing legacy fields are initialized by Normalize.
        public int contentVersion, seasonStartMatch, seasonPoints, seasonGoals, seasonPasses, seasonDefenses;
        public int completedSeason, completedSeasonPoints, completedSeasonGoals, completedSeasonPasses;
        public int lastGoals, lastPasses, lastWonBalls, lastRating, lastHomeScore, lastAwayScore;
        public string lastOpponent = "";
        public bool lastDefended;
        public int cosmeticMask = 7;
        public int[] storyWeeks;
        public int storyChosenWeek = -1, storyChosenId = -1, storyChosenOption;
    }

    public static class ModernCareer
    {
        private static readonly string[] Opponents={"ATLAS FK","LİMAN SPOR","YILDIZ SK","ATLAS FK","YILDIZ SK","LİMAN SPOR","ATLAS FK","LİMAN SPOR"};
        public static int Played(ModernProfile p) {return Math.Max(0,p.matches-p.seasonStartMatch);}
        public static int SeasonNumber(ModernProfile p) {return Played(p)/8+1;}
        public static int Week(ModernProfile p) {return Played(p)%8+1;}
        public static string Opponent(ModernProfile p) {return p.expansionEnabled?ModernExpansionCareer.OpponentAt(p,p.matches):Opponents[p.matches%8];}
        public static int Points(ModernProfile p) {return Played(p)%8==0?0:p.seasonPoints;}
        public static int Goals(ModernProfile p) {return Played(p)%8==0?0:p.seasonGoals;}
        public static int Passes(ModernProfile p) {return Played(p)%8==0?0:p.seasonPasses;}
        public static int GoalRequirement(ModernProfile p) {return p.trust>=70?5:6;}
        public static int PassRequirement(ModernProfile p) {return p.trust>=70?6:4;}
        public static string GoalTarget(ModernProfile p) {return "GOL HEDEFİ  "+Goals(p)+" / "+GoalRequirement(p);}
        public static string PassTarget(ModernProfile p) {return "PAS HEDEFİ  "+Passes(p)+" / "+PassRequirement(p);}
        public static string Role(ModernProfile p) {return p.captain?"TAKIM KAPTANI":p.expansionEnabled?(p.firstTeamConfidence>=85?"İLK 11 · VAZGEÇİLMEZ":p.firstTeamConfidence>=65?"İLK 11 · FORMAYI KAZANDIN":p.firstTeamConfidence<45?"YEDEK · FORMANI GERİ AL":"İLK 11 · FORMA REKABETİ"):p.trust>=75?"LİDER OYUNCU":p.trust>=60?"İLK 11 ADAYI":"GENÇ YETENEK";}
        public static string Sponsor(ModernProfile p) {return p.followers>=1000?"Ulusal marka teklifi":p.followers>=300?"Yerel sponsor teklifi":"300 takipçide sponsor fırsatı";}
        public static string SeasonSummary(ModernProfile p)
        {return p.completedSeason==0?"8 maç, iki kişisel hedef. Hikâyeni yaz.":p.completedSeason+". sezon: "+p.completedSeasonPoints+" puan · "+p.completedSeasonGoals+" gol · "+p.completedSeasonPasses+" pas";}
        public static string LastMatchSummary(ModernProfile p)
        {return p.matches==0?"İlk maçın seni bekliyor.":String.IsNullOrEmpty(p.lastOpponent)?"Kariyerin korundu. Yeni maç seni bekliyor.":p.lastOpponent+"  "+p.lastHomeScore+" : "+p.lastAwayScore+" · Not "+p.lastRating+"/10";}
        public static void Normalize(ModernProfile p)
        {
            ModernPlayerDevelopment.Normalize(p);
            ModernExpansionCareer.Normalize(p);
            if(p.contentVersion==0)
            {
                p.contentVersion=1;p.cosmeticMask=7;p.seasonStartMatch=p.matches;
                p.storyWeeks=new int[12];for(int i=0;i<12;i++)p.storyWeeks[i]=-1000;
                p.storyChosenWeek=-1;p.storyChosenId=-1;p.storyChosenOption=0;
                // Old v2 stored that a reply happened, not which reply. Keep the lock
                // without inventing an option or paying a second phone reward.
                if(p.lastMessageMatch==p.matches)
                {p.storyChosenWeek=p.matches;p.storyChosenId=0;p.storyChosenOption=0;p.storyWeeks[0]=p.matches;}
            }
            if(p.storyWeeks==null||p.storyWeeks.Length!=12)
            {p.storyWeeks=new int[12];for(int i=0;i<12;i++)p.storyWeeks[i]=-1000;}
            if(p.lastOpponent==null)p.lastOpponent="";
        }
        public static bool Valid(ModernProfile p)
        {
            if(!ModernPlayerDevelopment.Valid(p)||!ModernExpansionCareer.Valid(p))return false;
            if(p.contentVersion==0)return true; // Raw legacy JSON is normalized only after validation.
            if(p.contentVersion!=1||p.cosmeticMask<7||p.cosmeticMask>31||p.storyWeeks==null||p.storyWeeks.Length!=12)return false;
            if(p.seasonStartMatch<0||p.seasonStartMatch>p.matches)return false;
            int passLimit=p.expansionEnabled?32:16;
            if(p.seasonPoints<0||p.seasonPoints>24||p.seasonGoals<0||p.seasonGoals>16||p.seasonPasses<0||p.seasonPasses>passLimit||p.seasonDefenses<0||p.seasonDefenses>8)return false;
            if(p.completedSeason<0||p.completedSeason>Played(p)/8||p.completedSeasonPoints<0||p.completedSeasonPoints>24||p.completedSeasonGoals<0||p.completedSeasonGoals>16||p.completedSeasonPasses<0||p.completedSeasonPasses>passLimit)return false;
            if(p.lastGoals<0||p.lastGoals>2||p.lastPasses<0||p.lastPasses>(p.expansionEnabled?4:2)||p.lastWonBalls<0||p.lastWonBalls>3||p.lastRating<0||p.lastRating>10||p.lastHomeScore<0||p.lastHomeScore>(p.expansionEnabled?3:2)||p.lastAwayScore<0||p.lastAwayScore>2)return false;
            if(p.storyChosenWeek < -1||p.storyChosenWeek>p.matches||p.storyChosenId < -1||p.storyChosenId>=12||p.storyChosenOption<0||p.storyChosenOption>2)return false;
            if(p.storyChosenOption>0&&(p.storyChosenWeek<0||p.storyChosenId<0))return false;
            for(int i=0;i<12;i++)if(p.storyWeeks[i]<-1000||p.storyWeeks[i]>p.matches)return false;
            return (p.cosmeticMask&(1<<p.outfit))!=0;
        }
    }

    public sealed class ModernCosmetic
    {
        public readonly int Id,Price,RequiredFollowers;
        public readonly string Name;
        public ModernCosmetic(int id,string name,int price,int followers){Id=id;Name=name;Price=price;RequiredFollowers=followers;}
    }
    public static class ModernCosmetics
    {
        public static readonly ModernCosmetic[] All={new ModernCosmetic(0,"Kulüp Forması",0,0),new ModernCosmetic(1,"Deplasman Forması",0,0),new ModernCosmetic(2,"Gece Forması",0,0),new ModernCosmetic(3,"Tribün Koleksiyonu",350,300),new ModernCosmetic(4,"Altın On Numara",600,1000)};
        public static bool Owns(ModernProfile p,int id){return id>=0&&id<All.Length&&(p.cosmeticMask&(1<<id))!=0;}
        public static bool CanBuy(ModernProfile p,int id){return id>=0&&id<All.Length&&!Owns(p,id)&&p.coins>=All[id].Price&&p.followers>=All[id].RequiredFollowers;}
        public static bool Buy(ModernProfile p,int id){if(!CanBuy(p,id))return false;p.coins-=All[id].Price;p.cosmeticMask|=1<<id;return true;}
        public static bool Select(ModernProfile p,int id){if(!Owns(p,id))return false;p.outfit=id;return true;}
    }

    public sealed partial class ModernMatch
    {
        partial void InitializeContent(){ModernCareer.Normalize(Profile);}
        partial void CompleteCareerMatch()
        {
            int round=(ModernCareer.Played(Profile)-1)%8+1;
            if(round==1)Profile.seasonPoints=Profile.seasonGoals=Profile.seasonPasses=Profile.seasonDefenses=0;
            Profile.lastGoals=Goals;Profile.lastPasses=Math.Min(Profile.expansionEnabled?4:2,CompletedPasses);Profile.lastWonBalls=Math.Min(3,WonBalls);Profile.lastRating=(int)Math.Round(PlayerRating);
            Profile.lastHomeScore=TeamHomeScore;Profile.lastAwayScore=OpponentGoals;
            Profile.lastDefended=Defended;
            Profile.lastOpponent=Profile.expansionEnabled?ModernExpansionCareer.OpponentAt(Profile,Math.Max(0,Profile.matches-1)):ModernCareer.Opponent(new ModernProfile{matches=Math.Max(0,Profile.matches-1)});
            Profile.seasonPoints+=TeamHomeScore>OpponentGoals?3:TeamHomeScore==OpponentGoals?1:0;
            Profile.seasonGoals+=Goals;Profile.seasonPasses+=Math.Min(Profile.expansionEnabled?4:2,CompletedPasses);if(Defended)Profile.seasonDefenses++;
            if(round==8)
            {
                Profile.completedSeason=ModernCareer.Played(Profile)/8;Profile.completedSeasonPoints=Profile.seasonPoints;
                Profile.completedSeasonGoals=Profile.seasonGoals;Profile.completedSeasonPasses=Profile.seasonPasses;
                int bonus=(Profile.seasonGoals>=ModernCareer.GoalRequirement(Profile)?75:0)+(Profile.seasonPasses>=ModernCareer.PassRequirement(Profile)?75:0);
                Profile.coins=Math.Min(1000000000,Profile.coins+bonus);
            }
            ModernPlayerDevelopment.Complete(this);
            ModernExpansionCareer.Complete(this);
        }
        partial void CaptureContent(ModernRecord record){}
        partial void RestoreContent(ModernRecord record){ModernCareer.Normalize(Profile);}
        static partial void ValidateContent(ModernRecord record,ref bool valid){valid &= ModernCareer.Valid(record.profile);}
        partial void CompleteFixture(){}
    }
}
