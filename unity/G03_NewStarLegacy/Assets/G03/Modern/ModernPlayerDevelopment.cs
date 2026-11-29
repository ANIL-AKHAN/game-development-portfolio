using System;

namespace G03.Modern
{
    public sealed partial class ModernProfile
    {
        public int depthVersion, strongFoot, playerArchetype, developmentPoints;
        public int finishingLevel, passingLevel, controlLevel;
        public bool identityChosen, captain;
        public int jointTrainingMatch=-1, comboPreparedMatch=-1;
        public int clubId, shirtNumber=10, contractWeeks=8, careerDecisionMatch=-1;
        public int weeklyRewardMask;
        public ModernGoalMemory[] goalMemories;
    }
    [Serializable] public sealed class ModernGoalMemory
    {
        public string matchId,opponent,scenario;
        public int match,goals,home,away;
    }
    // Pure career rules; rendering, touch and file IO belong to their own modules.
    public static class ModernPlayerDevelopment
    {
        public static void Normalize(ModernProfile p)
        {
            if(p.depthVersion==0)
            {
                p.depthVersion=1;p.jointTrainingMatch=p.comboPreparedMatch=p.careerDecisionMatch=-1;
                p.shirtNumber=10;p.contractWeeks=8;p.goalMemories=new ModernGoalMemory[0];
                p.strongFoot=p.playerArchetype=p.developmentPoints=p.finishingLevel=p.passingLevel=p.controlLevel=p.clubId=p.weeklyRewardMask=0;
                p.identityChosen=p.captain=false;
                // No historical goals, training or earned points are inferred from legacy totals.
            }
            if(p.goalMemories==null)p.goalMemories=new ModernGoalMemory[0];
        }
        public static bool Valid(ModernProfile p)
        {
            if(p.depthVersion==0)return true;
            if(p.depthVersion!=1||p.strongFoot<0||p.strongFoot>1||p.playerArchetype<0||p.playerArchetype>2||p.developmentPoints<0||p.developmentPoints>1000000)return false;
            if(p.finishingLevel<0||p.finishingLevel>3||p.passingLevel<0||p.passingLevel>3||p.controlLevel<0||p.controlLevel>3)return false;
            if(p.jointTrainingMatch < -1||p.jointTrainingMatch>p.matches||p.comboPreparedMatch < -1||p.comboPreparedMatch>p.matches||p.careerDecisionMatch < -1||p.careerDecisionMatch>p.matches)return false;
            if(p.clubId<0||p.clubId>1||p.shirtNumber<1||p.shirtNumber>99||p.contractWeeks<0||p.contractWeeks>16||p.weeklyRewardMask<0||p.weeklyRewardMask>31||p.goalMemories==null||p.goalMemories.Length>12)return false;
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var g in p.goalMemories)if(g==null||String.IsNullOrEmpty(g.matchId)||g.matchId.Length>64||!ids.Add(g.matchId)||g.match<1||g.match>p.matches||g.goals<1||g.goals>2||g.home<g.goals||g.home>g.goals+(p.expansionEnabled?1:0)||g.away<0||g.away>2||String.IsNullOrEmpty(g.opponent)||g.opponent.Length>80||String.IsNullOrEmpty(g.scenario)||g.scenario.Length>80)return false;
            return true;
        }
        public static bool ChooseIdentity(ModernProfile p,int foot,int archetype)
        {
            Normalize(p);if(p.identityChosen||foot<0||foot>1||archetype<0||archetype>2)return false;
            p.strongFoot=foot;p.playerArchetype=archetype;p.identityChosen=true;return true;
        }
        public static string Identity(ModernProfile p){return !p.identityChosen?"KİMLİK SEÇİLMEDİ":(p.strongFoot==0?"SAĞ AYAK":"SOL AYAK")+" · "+new[]{"BİTİRİCİ","OYUN KURUCU","KANAT"}[Math.Max(0,Math.Min(2,p.playerArchetype))];}
        public static bool Upgrade(ModernProfile p,int skill)
        {
            Normalize(p);if(!p.identityChosen||p.developmentPoints<1||skill<0||skill>2)return false;
            int level=skill==0?p.finishingLevel:skill==1?p.passingLevel:p.controlLevel;if(level>=3)return false;
            if(skill==0)p.finishingLevel++;else if(skill==1)p.passingLevel++;else p.controlLevel++;
            p.developmentPoints--;return true;
        }
        public static bool JointTraining(ModernProfile p)
        {
            Normalize(p);if(p.jointTrainingMatch==p.matches)return false;
            p.jointTrainingMatch=p.matches;p.chemistry=Math.Min(100,p.chemistry+3);return true;
        }
        public static bool ComboReady(ModernProfile p){return p.chemistry>=65&&p.jointTrainingMatch==p.matches&&p.comboPreparedMatch==p.matches;}
        public static double ShotPower(ModernProfile p){return 1+p.finishingLevel*.02+(p.identityChosen&&p.playerArchetype==0?.03:0);}
        public static double PassAccuracy(ModernProfile p){return p.passingLevel*.015+(p.identityChosen&&p.playerArchetype==1?.015:0);}
        public static double ControlBonus(ModernProfile p){return p.controlLevel*.015+(p.identityChosen&&p.playerArchetype==2?.015:0);}
        public static string Club(ModernProfile p){return p.clubId==1?"KIYI SK":"MARTI SK";}
        public static bool CanCaptain(ModernProfile p){return !p.captain&&p.matches>=4&&p.trust>=70&&p.chemistry>=65;}
        public static bool DecideCareer(ModernProfile p,int decision)
        {
            Normalize(p);if(p.careerDecisionMatch==p.matches)return false;
            if(decision==0){if(!CanCaptain(p))return false;p.captain=true;}
            else if(decision==1){if(p.contractWeeks>2||p.clubId!=0||p.trust<60)return false;if(p.expansionEnabled)p.formerClubId=p.clubId;p.clubId=1;p.captain=false;p.contractWeeks=8;p.coins=Math.Min(1000000000,p.coins+150);}
            else if(decision==2){if(p.contractWeeks>2)return false;p.contractWeeks=8;p.trust=Math.Min(100,p.trust+3);}
            else if(decision==3){if(p.shirtNumber==7)return false;p.shirtNumber=7;}
            else if(decision==4){if(p.shirtNumber==10)return false;p.shirtNumber=10;}
            else return false;
            p.careerDecisionMatch=p.matches;return true;
        }
        public static string FanReaction(ModernProfile p)
        {
            if(p.lastOpponent=="")return "Forma hazır. İlk maçın hikâyesini bekliyoruz!";
            if(p.lastGoals>0)return p.captain?"Kaptan golle öne çıktı. Tribün ayakta!":"Golün konuşuluyor. Takımın emeği de unutulmadı!";
            if(p.lastPasses>0)return "Skor yazmadı ama o pas oyunu açtı. Efe teşekkür ediyor.";
            if(p.lastHomeScore<p.lastAwayScore)return "Zor bir maçtı. Hoca toparlanma antrenmanı bekliyor.";
            return "Puan cebimizde. Sıradaki hafta için birlikte çalışalım.";
        }
        public static void Complete(ModernMatch m)
        {
            var p=m.Profile;Normalize(p);p.developmentPoints=Math.Min(1000000,p.developmentPoints+1);p.contractWeeks=Math.Max(0,p.contractWeeks-1);
            if(m.Goals<=0)return;
            foreach(var g in p.goalMemories)if(g.matchId==m.MatchId)return;
            var list=new System.Collections.Generic.List<ModernGoalMemory>(p.goalMemories);
            list.Insert(0,new ModernGoalMemory{matchId=m.MatchId,opponent=p.lastOpponent,scenario="match-summary",match=p.matches,goals=m.Goals,home=m.TeamHomeScore,away=m.OpponentGoals});
            if(list.Count>12)list.RemoveAt(list.Count-1);p.goalMemories=list.ToArray();
        }
    }
}
