using System;
using System.Collections.Generic;

namespace G03.Modern
{
    public sealed partial class ModernProfile
    {
        // Separate additive payload: old v2 careers opt in without fabricated history.
        public int expansionVersion;
        public bool expansionEnabled;
        public int expansionStartMatch, expansionMatches, expansionGoals, expansionPasses, expansionGoodShots;
        public int matchPlan, planChosenMatch=-1;
        public int signatureMask, signatureSlotA, signatureSlotB;
        public int rivalEncounters, rivalWins, rivalReplyMatch=-1, firstTeamConfidence=50, formerClubId=-1;
        public string lastRivalReport="";
        public ModernCoachAttempt[] coachHistory;
        public int tournamentKind, tournamentStage, tournamentStatus, tournamentRewardMask, cupTitles, nationalTitles;
        public string tournamentRunId="", tournamentLastMatchId="", tournamentPendingMatchId="", tournamentReport="";
    }

    public static class ModernExpansionCareer
    {
        public static void Normalize(ModernProfile p)
        {
            if(p.expansionVersion==0)
            {
                p.expansionVersion=1;p.expansionEnabled=false;p.expansionStartMatch=p.matches;
                p.expansionMatches=p.expansionGoals=p.expansionPasses=p.expansionGoodShots=0;
                p.matchPlan=p.signatureMask=p.signatureSlotA=p.signatureSlotB=0;
                p.planChosenMatch=p.rivalReplyMatch=-1;p.formerClubId=-1;p.firstTeamConfidence=50;
                p.rivalEncounters=p.rivalWins=0;p.lastRivalReport="";p.coachHistory=new ModernCoachAttempt[0];
                p.tournamentKind=p.tournamentStage=p.tournamentStatus=p.tournamentRewardMask=p.cupTitles=p.nationalTitles=0;
                p.tournamentRunId=p.tournamentLastMatchId=p.tournamentPendingMatchId=p.tournamentReport="";
            }
            if(p.coachHistory==null)p.coachHistory=new ModernCoachAttempt[0];
            if(p.lastRivalReport==null)p.lastRivalReport="";
            if(p.tournamentRunId==null)p.tournamentRunId="";
            if(p.tournamentLastMatchId==null)p.tournamentLastMatchId="";
            if(p.tournamentPendingMatchId==null)p.tournamentPendingMatchId="";
            if(p.tournamentReport==null)p.tournamentReport="";
        }
        public static bool Valid(ModernProfile p)
        {
            if(p.expansionVersion==0)return true;
            if(p.expansionVersion!=1||p.expansionStartMatch<0||p.expansionStartMatch>p.matches||p.expansionMatches<0||p.expansionMatches>p.matches-p.expansionStartMatch)return false;
            if(p.expansionGoals<0||p.expansionGoals>p.expansionMatches*2||p.expansionPasses<0||p.expansionPasses>p.expansionMatches*4||p.expansionGoodShots<0||p.expansionGoodShots>p.expansionMatches*8)return false;
            if(p.matchPlan<0||p.matchPlan>2||p.planChosenMatch < -1||p.planChosenMatch>p.matches||p.rivalReplyMatch < -1||p.rivalReplyMatch>p.matches)return false;
            if(p.signatureMask<0||p.signatureMask>7||!ModernSignatureSkills.ValidSlots(p)||p.firstTeamConfidence<0||p.firstTeamConfidence>100||p.formerClubId < -1||p.formerClubId>1)return false;
            if(p.rivalEncounters<0||p.rivalEncounters>p.expansionMatches||p.rivalWins<0||p.rivalWins>p.rivalEncounters||p.lastRivalReport==null||p.lastRivalReport.Length>240)return false;
            if(p.coachHistory==null||p.coachHistory.Length>20)return false;
            foreach(var a in p.coachHistory)if(!ValidAttempt(a))return false;
            if(p.tournamentKind<0||p.tournamentKind>1||p.tournamentStage<0||p.tournamentStage>3||p.tournamentStatus<0||p.tournamentStatus>3||p.tournamentRewardMask<0||p.tournamentRewardMask>3)return false;
            if(p.cupTitles<0||p.cupTitles>1000000||p.nationalTitles<0||p.nationalTitles>1000000||p.tournamentReport==null||p.tournamentReport.Length>240)return false;
            if(p.tournamentRunId==null||p.tournamentLastMatchId==null||p.tournamentPendingMatchId==null)return false;
            if(p.tournamentPendingMatchId!=""&&(!GuidId(p.tournamentPendingMatchId)||p.tournamentStatus!=1))return false;
            if(p.tournamentStatus==0)return p.tournamentStage==0&&p.tournamentRunId==""&&p.tournamentLastMatchId==""&&p.tournamentPendingMatchId=="";
            if(!GuidId(p.tournamentRunId)||(p.tournamentLastMatchId!=""&&!GuidId(p.tournamentLastMatchId)))return false;
            if(p.tournamentStatus==1&&p.tournamentStage>=3||p.tournamentStatus==2&&p.tournamentStage!=3)return false;
            return true;
        }
        private static bool GuidId(string value){Guid id;return value!=null&&value.Length==32&&Guid.TryParseExact(value,"N",out id);}
        private static bool ValidAttempt(ModernCoachAttempt a)
        {
            return ModernCoachAttempt.Valid(a)&&a.resolved;
        }
        public static bool Activate(ModernProfile p)
        {
            Normalize(p);if(p.expansionEnabled)return false;
            p.expansionEnabled=true;p.expansionStartMatch=p.matches;return true;
        }
        public static bool ChoosePlan(ModernProfile p,int plan)
        {
            Normalize(p);if(!p.expansionEnabled||plan<0||plan>2||p.planChosenMatch==p.matches)return false;
            p.matchPlan=plan;p.planChosenMatch=p.matches;return true;
        }
        public static string PlanName(ModernProfile p){return new[]{"DENGELİ","RİSK AL","OYUNU TUT"}[Math.Max(0,Math.Min(2,p.matchPlan))];}
        private static int ContextIndex(ModernProfile p){return Math.Max(0,p.matches-p.expansionStartMatch)%4;}
        public static int ContextHomeLead(ModernProfile p){return p.expansionEnabled&&ContextIndex(p)==1?1:0;}
        public static int ContextAwayGoals(ModernProfile p){return p.expansionEnabled&&(ContextIndex(p)==0||ContextIndex(p)==3)?1:0;}
        public static int ContextMinute(ModernProfile p,int fallback){return !p.expansionEnabled?fallback:new[]{86,82,71,77}[ContextIndex(p)];}
        public static int ContextDefenderCount(ModernProfile p){return p.expansionEnabled&&ContextIndex(p)==2?1:2;}
        public static string Context(ModernProfile p)
        {
            if(!p.expansionEnabled)return "Yeni futbol paketini açarak maç bağlamlarını etkinleştir.";
            string[] captions={"SON DAKİKA · BERABERLİĞİ ARA","ÖNDESİN · SKORU KORU","RAKİP 10 KİŞİ · BOŞLUĞU BUL","DERBİ BASKISI · SORUMLULUK AL"};
            return ContextMinute(p,62)+"' · "+ContextHomeLead(p)+":"+ContextAwayGoals(p)+" · "+captions[ContextIndex(p)]+"\nPLAN: "+PlanName(p);
        }
        public static string AttackId(ModernProfile p,int position,string fallback)
        {
            if(!p.expansionEnabled)return fallback;
            int week=Math.Max(0,p.matches-p.expansionStartMatch);
            if(p.matchPlan==1)return position==0?(week%2==0?"chain-attack":"duel-dribble"):"set-corner";
            if(p.matchPlan==2)return position==0?(ContextIndex(p)==2?"duel-dribble":"chain-attack"):"set-free-kick";
            string[] ids={"chain-attack","duel-dribble","set-free-kick","set-penalty","set-corner"};
            return ids[(week*2+Math.Min(1,Math.Max(0,position)))%ids.Length];
        }
        public static double CurveMultiplier(ModernProfile p,bool pass){return ModernSignatureSkills.CurveMultiplier(p,pass);}
        public static double PassSpeedMultiplier(ModernProfile p){return ModernSignatureSkills.PassSpeedMultiplier(p);}
        public static double ShotSpeedMultiplier(ModernProfile p){return ModernSignatureSkills.ShotSpeedMultiplier(p);}

        public static string OpponentAt(ModernProfile p,int match)
        {
            string[] opponents={"ATLAS FK","LİMAN SPOR","YILDIZ SK","ATLAS FK","YILDIZ SK","LİMAN SPOR","ATLAS FK","LİMAN SPOR"};
            if(p.expansionEnabled&&p.formerClubId>=0&&Math.Max(0,match-p.expansionStartMatch)%4==1)
                return p.formerClubId==0?"MARTI SK":"KIYI SK";
            return opponents[Math.Max(0,match)%opponents.Length];
        }
        public static string RivalName(ModernProfile p){return OpponentAt(p,p.matches)=="ATLAS FK"?"BORA · ATLAS SAVUNMACISI":p.formerClubId>=0&&OpponentAt(p,p.matches)==(p.formerClubId==0?"MARTI SK":"KIYI SK")?"ESKİ KULÜBÜN":"ARDA · FORMA RAKİBİN";}
        public static string RivalBody(ModernProfile p)
        {
            if(!p.expansionEnabled)return "Futbol merkezi açıldığında yeni hikâyeler başlayacak.";
            string rival=RivalName(p);
            string body=rival.StartsWith("BORA")?"Bora ile "+p.rivalEncounters+" karşılaşma, "+p.rivalWins+" galibiyet. Bu kez pas yolunu birlikte açalım.":rival=="ESKİ KULÜBÜN"?"Eski takımına dönüyorsun. Saygılı kalıp sahada cevap vermek mi, baskıyı üstlenmek mi?":"Arda forma için çalışıyor. İlk 11 hazırlığın "+p.firstTeamConfidence+"/100. Bir sonraki maçtaki katkın belirleyici.";
            return body;
        }
        public static bool ReplyRival(ModernProfile p,bool calm)
        {
            Normalize(p);if(!p.expansionEnabled||p.rivalReplyMatch==p.matches)return false;
            p.rivalReplyMatch=p.matches;
            if(calm){p.focus=Math.Min(100,p.focus+3);p.chemistry=Math.Min(100,p.chemistry+2);}
            else{p.firstTeamConfidence=Math.Min(100,p.firstTeamConfidence+4);p.focus=Math.Max(0,p.focus-2);}
            return true;
        }
        public static string CoachSummary(ModernProfile p)
        {
            if(p.coachHistory==null||p.coachHistory.Length==0)return "Henüz ölçülmüş kariyer vuruşun yok. Futbol paketini açıp maçını tamamla.";
            var last=p.coachHistory[p.coachHistory.Length-1];
            return last.feedback+"\nSon temas: "+Math.Abs(last.touchTimingError).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" sn · Hedef sapması "+Math.Abs(last.targetError).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
        }
        public static string CoachTrend(ModernProfile p)
        {
            if(p.coachHistory==null||p.coachHistory.Length<4)return "Gelişim karşılaştırması için en az 4 ölçülmüş deneme gerekiyor.";
            int span=Math.Min(5,p.coachHistory.Length/2);double oldError=0,newError=0;
            for(int i=0;i<span;i++){oldError+=Math.Abs(p.coachHistory[i].targetError);newError+=Math.Abs(p.coachHistory[p.coachHistory.Length-span+i].targetError);}
            oldError/=span;newError/=span;
            return "Hedef sapması · İlk "+span+": "+oldError.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" → Son "+span+": "+newError.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"\n"+(newError<oldError-.005?"İsabetin gelişiyor.":newError>oldError+.005?"Son denemelerde sapma arttı; nişanı tekrar çalış.":"İsabetin benzer düzeyde.");
        }
        public static void Complete(ModernMatch m)
        {
            var p=m.Profile;Normalize(p);if(!p.expansionEnabled||m.IsFixture)return;
            p.expansionMatches++;p.expansionGoals+=m.Goals;p.expansionPasses+=Math.Min(4,m.CompletedPasses);
            var history=new List<ModernCoachAttempt>(p.coachHistory);
            foreach(var a in m.CoachAttempts)
            {
                if(!a.resolved||!ValidAttempt(a))continue;
                // Serialize independent snapshots; later rig/replay mutation cannot rewrite career history.
                history.Add(CloneAttempt(a));
                if(!a.pass&&a.goal)p.expansionGoodShots++;
            }
            if(history.Count>20)history.RemoveRange(0,history.Count-20);p.coachHistory=history.ToArray();
            p.firstTeamConfidence=Math.Max(0,Math.Min(100,p.firstTeamConfidence+(m.Goals>0?6:m.CompletedPasses>0?3:-3)));
            if(p.lastOpponent=="ATLAS FK")
            {
                p.rivalEncounters++;bool won=m.TeamHomeScore>m.OpponentGoals;if(won)p.rivalWins++;
                p.lastRivalReport="Bora'ya karşı "+m.TeamHomeScore+":"+m.OpponentGoals+" · "+(won?"Bu kez üstünlük sende.":"Rövanş için yeni bir hafta var.");
            }
            else p.lastRivalReport=p.lastOpponent+" sonrası ilk 11 hazırlığın "+p.firstTeamConfidence+"/100.";
            ModernSignatureSkills.Refresh(p);
        }
        private static ModernCoachAttempt CloneAttempt(ModernCoachAttempt a)
        {
            return new ModernCoachAttempt{scenarioId=a.scenarioId,outcome=a.outcome,feedback=a.feedback,touchTimingError=a.touchTimingError,targetError=a.targetError,heightError=a.heightError,supportDistance=a.supportDistance,contactX=a.contactX,contactY=a.contactY,sequence=a.sequence,position=a.position,pass=a.pass,goal=a.goal,weakFoot=a.weakFoot,resolved=a.resolved};
        }

        public static bool NationalEligible(ModernProfile p){return p.expansionEnabled&&p.matches>=4&&p.goals>=3&&p.trust>=65;}
        public static bool CanEnterTournament(ModernProfile p,int kind){return p.expansionEnabled&&kind>=0&&kind<=1&&p.tournamentStatus!=1&&(kind==0||NationalEligible(p));}
        public static bool EnterTournament(ModernProfile p,int kind)
        {
            Normalize(p);if(!CanEnterTournament(p,kind))return false;
            p.tournamentKind=kind;p.tournamentStage=0;p.tournamentStatus=1;p.tournamentRunId=Guid.NewGuid().ToString("N");p.tournamentLastMatchId=p.tournamentPendingMatchId="";p.tournamentReport="Üç maçlık yolculuk başladı. Beraberlikte tur geçilmez.";return true;
        }
        public static string TournamentName(ModernProfile p){return p.tournamentKind==1?"MİLLÎ TAKIM TURNUVASI":"KIYI KUPASI";}
        public static string TournamentRound(ModernProfile p){return p.tournamentStatus==2?"ŞAMPİYON":p.tournamentStatus==3?"ELENDİN":new[]{"ÇEYREK FİNAL","YARI FİNAL","FİNAL","TAMAMLANDI"}[Math.Max(0,Math.Min(3,p.tournamentStage))];}
        public static ScenarioFixture Fixture(ModernProfile p)
        {
            if(!p.expansionEnabled||p.tournamentStatus!=1||p.tournamentStage<0||p.tournamentStage>2)return null;
            string[] cup={"chain-attack","set-free-kick","set-penalty"},national={"duel-dribble","set-corner","set-penalty"};
            return new ScenarioFixture{Id=(p.tournamentKind==0?cup:national)[p.tournamentStage],Version=1,Seed=730000+p.tournamentKind*100+p.tournamentStage,Weather=(WeatherKind)((p.tournamentStage+p.tournamentKind)%4),AwayGoals=0,SingleOpportunity=true};
        }
        public static ModernMatch CreateTournamentMatch(ModernProfile p,ModernMatchRole role=ModernMatchRole.None)
        {
            var fixture=Fixture(p);if(fixture==null)return null;
            var athlete=new ModernMatch().Profile;
            athlete.chemistry=p.chemistry;athlete.focus=p.focus;athlete.trust=p.trust;athlete.outfit=p.outfit;athlete.cosmeticMask=p.cosmeticMask;
            athlete.identityChosen=p.identityChosen;athlete.strongFoot=p.strongFoot;athlete.playerArchetype=p.playerArchetype;
            athlete.finishingLevel=p.finishingLevel;athlete.passingLevel=p.passingLevel;athlete.controlLevel=p.controlLevel;athlete.shirtNumber=p.shirtNumber;athlete.clubId=p.clubId;
            // Fresh profile with copied owned abilities: fixture completion cannot mutate the career owner.
            Activate(athlete);athlete.signatureMask=p.signatureMask;athlete.signatureSlotA=p.signatureSlotA;athlete.signatureSlotB=p.signatureSlotB;
            var match=new ModernMatch(athlete);if(!match.SelectMatchRole(role)||!match.StartFixture(fixture))return null;
            p.tournamentPendingMatchId=match.MatchId;return match;
        }
        public static bool CompleteTournament(ModernProfile p,ModernMatch result)
        {
            var expected=Fixture(p);
            if(expected==null||result==null||!result.IsFixture||result.Phase!=ModernPhase.Summary||result.MatchId==p.tournamentLastMatchId||result.MatchId!=p.tournamentPendingMatchId||result.ActiveFixture==null)return false;
            var actual=result.ActiveFixture;
            if(actual.Id!=expected.Id||actual.Version!=expected.Version||actual.Seed!=expected.Seed||actual.Weather!=expected.Weather||actual.AwayGoals!=expected.AwayGoals||!actual.SingleOpportunity)return false;
            p.tournamentLastMatchId=result.MatchId;p.tournamentPendingMatchId="";
            if(result.Goals<=result.OpponentGoals){p.tournamentStatus=3;p.tournamentReport=TournamentRound(p)+" · "+result.Goals+":"+result.OpponentGoals+". Yeni turnuva ücretsiz.";return true;}
            p.tournamentStage++;
            if(p.tournamentStage<3){p.tournamentReport="TUR GEÇTİN · "+result.Goals+":"+result.OpponentGoals+" · Sırada "+TournamentRound(p);return true;}
            p.tournamentStatus=2;int bit=1<<p.tournamentKind;
            if(p.tournamentKind==0)p.cupTitles=Math.Min(1000000,p.cupTitles+1);else p.nationalTitles=Math.Min(1000000,p.nationalTitles+1);
            bool first=(p.tournamentRewardMask&bit)==0;
            if(first){p.tournamentRewardMask|=bit;p.coins=Math.Min(1000000000,p.coins+(p.tournamentKind==0?150:200));p.cosmeticMask|=8;}
            p.tournamentReport="ŞAMPİYON! "+(first?"İlk zafer ödülü ve Tribün Koleksiyonu açıldı.":"Yeni kupa vitrine eklendi; ilk zafer ödülü tekrarlanmaz.");return true;
        }
    }
}
