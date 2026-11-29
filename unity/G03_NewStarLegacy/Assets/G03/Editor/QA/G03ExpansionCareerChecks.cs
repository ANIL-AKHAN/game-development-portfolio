using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03ExpansionCareerChecks
    {
        private static void Check(bool ok,string label,List<string> checks){if(!ok)throw new Exception("G03 expansion career: "+label);checks.Add(label);}
        public static string[] Run()
        {
            var checks=new List<string>();
            var old=new ModernMatch(new ModernProfile{matches=17,goals=12,coins=987,trust=66}).Profile;
            Check(old.expansionVersion==1&&!old.expansionEnabled&&old.expansionStartMatch==17&&old.expansionMatches==0&&old.expansionGoals==0&&old.coachHistory.Length==0,"Legacy additive migration leaves new package opt-in with no invented history",checks);
            Check(old.matches==17&&old.goals==12&&old.coins==987&&old.trust==66,"Expansion migration preserves real legacy totals",checks);
            Check(!ModernExpansionCareer.ChoosePlan(old,1)&&!ModernSignatureSkills.Equip(old,0,SignatureSkill.OutsideFoot),"Disabled package rejects preparation and locked skills",checks);
            Check(ModernExpansionCareer.Activate(old)&&!ModernExpansionCareer.Activate(old)&&old.expansionStartMatch==17,"Explicit activation occurs once and does not reset earned totals",checks);
            Check(ModernExpansionCareer.ChoosePlan(old,1)&&!ModernExpansionCareer.ChoosePlan(old,2)&&old.matchPlan==1,"Match plan commits once per career week",checks);
            old.matches++;Check(ModernExpansionCareer.ChoosePlan(old,2),"Next real career week admits a new plan",checks);
            for(int context=0;context<4;context++)
            {
                var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);m.Profile.matches=context;
                Check(m.Start()&&m.TeamHomeScore-m.Goals==ModernExpansionCareer.ContextHomeLead(m.Profile)&&m.OpponentGoals==ModernExpansionCareer.ContextAwayGoals(m.Profile),"Context uses actual team score with no fabricated personal goal "+context,checks);
                Check(m.ScenarioMinute==ModernExpansionCareer.ContextMinute(m.Profile,0),"Context minute is shown by live match "+context,checks);
                if(context==2)Check(!m.Defender2Active,"Ten-man context actually removes second live defender",checks);
                Check(ModernMatch.Valid(m.Capture()),"Context career state remains valid "+context,checks);
            }
            var p=new ModernMatch().Profile;ModernExpansionCareer.Activate(p);
            Check(ModernExpansionCareer.AttackId(p,0,"open-play")=="chain-attack"&&ModernExpansionCareer.AttackId(p,1,"open-play")=="duel-dribble","Balanced plan produces short chain and duel opportunities",checks);
            p.matchPlan=1;Check(ModernExpansionCareer.AttackId(p,1,"open-play")=="set-corner","Risk plan changes the next actual opportunity to attacking corner",checks);
            p.matchPlan=2;Check(ModernExpansionCareer.AttackId(p,1,"open-play")=="set-free-kick","Hold plan changes next actual opportunity to controlled set play",checks);
            Check(ModernSignatureSkills.CurveMultiplier(p,false)==1&&ModernSignatureSkills.PassSpeedMultiplier(p)==1&&!ModernSignatureSkills.Equip(p,0,SignatureSkill.PlacedShot),"No skill effect or equipment before earned mastery",checks);
            p.matches=3;p.expansionMatches=3;p.expansionGoals=3;p.expansionGoodShots=3;p.expansionPasses=4;ModernSignatureSkills.Refresh(p);
            Check(ModernSignatureSkills.Unlocked(p,SignatureSkill.OutsideFoot)&&ModernSignatureSkills.Unlocked(p,SignatureSkill.OneTouch)&&!ModernSignatureSkills.Unlocked(p,SignatureSkill.PlacedShot),"Actual accumulated goals and passes unlock distinct mastery skills",checks);
            Check(ModernSignatureSkills.Equip(p,0,SignatureSkill.OutsideFoot)&&ModernSignatureSkills.Equip(p,1,SignatureSkill.OneTouch)&&!ModernSignatureSkills.Equip(p,1,SignatureSkill.OutsideFoot),"Two slots reject duplicate skill and third equipment",checks);
            Check(Math.Abs(ModernSignatureSkills.CurveMultiplier(p,false)-1.12)<1e-9&&ModernSignatureSkills.CurveMultiplier(p,true)==1&&Math.Abs(ModernSignatureSkills.PassSpeedMultiplier(p)-1.05)<1e-9,"Equipped skills expose bounded deterministic trajectory effects",checks);
            p.matches=5;p.expansionMatches=5;p.expansionGoals=p.expansionGoodShots=5;ModernSignatureSkills.Refresh(p);
            Check(ModernSignatureSkills.Unlocked(p,SignatureSkill.PlacedShot)&&ModernSignatureSkills.Equip(p,0,SignatureSkill.PlacedShot)&&!ModernSignatureSkills.Active(p,SignatureSkill.OutsideFoot)&&ModernSignatureSkills.ShotSpeedMultiplier(p)==.97,"Replacing a slot removes previous effect and enables earned placed shot",checks);
            Check(ModernSignatureSkills.Equip(p,0,SignatureSkill.None)&&ModernSignatureSkills.ValidSlots(p),"Emptying a signature slot is supported",checks);
            int focus=p.focus;Check(ModernExpansionCareer.ReplyRival(p,true)&&!ModernExpansionCareer.ReplyRival(p,false)&&p.focus==focus+3,"Rival phone reply changes focus once and rejects repeated reward",checks);
            var transfer=new ModernMatch(new ModernProfile{matches=5,trust=65}).Profile;ModernExpansionCareer.Activate(transfer);transfer.contractWeeks=2;
            Check(ModernPlayerDevelopment.DecideCareer(transfer,1)&&transfer.formerClubId==0&&transfer.clubId==1,"Authorized transfer remembers previous club without replacing transfer rules",checks);
            transfer.matches++;
            Check(ModernCareer.Opponent(transfer)=="MARTI SK"&&ModernExpansionCareer.RivalName(transfer)=="ESKİ KULÜBÜN","Return-to-former-club story changes actual scheduled opponent",checks);
            var empty=new ModernMatch().Profile;ModernExpansionCareer.Activate(empty);
            Check(!ModernExpansionCareer.NationalEligible(empty)&&!ModernExpansionCareer.EnterTournament(empty,1)&&ModernExpansionCareer.EnterTournament(empty,0),"Cup is accessible while national selection is earned",checks);
            Check(!ModernExpansionCareer.EnterTournament(empty,0),"An active bracket cannot be overwritten",checks);
            empty.clubId=1;empty.shirtNumber=7;empty.outfit=2;
            var losing=ModernExpansionCareer.CreateTournamentMatch(empty);Check(losing!=null&&!ReferenceEquals(losing.Profile,empty)&&empty.tournamentPendingMatchId==losing.MatchId,"Tournament creates a separate issued fixture and binds its match ID",checks);
            Check(losing.Profile.clubId==empty.clubId&&losing.Profile.shirtNumber==empty.shirtNumber&&losing.Profile.outfit==empty.outfit,"Tournament athlete snapshot preserves transferred club, shirt number and owned outfit",checks);
            Check(!ModernExpansionCareer.CompleteTournament(empty,losing),"Unfinished fixture cannot advance tournament",checks);
            FinishNoInput(losing);
            Check(losing.Phase==ModernPhase.Summary&&ModernExpansionCareer.CompleteTournament(empty,losing)&&empty.tournamentStatus==3&&empty.tournamentStage==0,"Actual scoreless play eliminates at current round",checks);
            Check(!ModernExpansionCareer.CompleteTournament(empty,losing)&&empty.coins==250,"Repeated elimination cannot grant reward",checks);
            Check(ModernExpansionCareer.EnterTournament(empty,0),"Eliminated player can restart free of energy or coin cost",checks);
            var fresh=ModernExpansionCareer.CreateTournamentMatch(empty);Check(fresh!=null&&!ModernExpansionCareer.CompleteTournament(empty,losing),"Old bracket result cannot be replayed into restarted tournament",checks);
            // Serialized-summary contract checks below do not claim actual shooting skill.
            for(int round=0;round<3;round++)
            {
                var issued=round==0?fresh:ModernExpansionCareer.CreateTournamentMatch(empty);
                var summary=WinningSummaryContract(issued);
                Check(ModernExpansionCareer.CompleteTournament(empty,summary)&&!ModernExpansionCareer.CompleteTournament(empty,summary),"Issued serialized win advances exactly once at round "+round,checks);
            }
            Check(empty.tournamentStatus==2&&empty.tournamentStage==3&&empty.cupTitles==1&&empty.coins==400&&(empty.cosmeticMask&8)!=0,"First three-round title grants one trophy and first-title reward",checks);
            int rewarded=empty.coins;ModernExpansionCareer.EnterTournament(empty,0);
            for(int round=0;round<3;round++)ModernExpansionCareer.CompleteTournament(empty,WinningSummaryContract(ModernExpansionCareer.CreateTournamentMatch(empty)));
            Check(empty.cupTitles==2&&empty.coins==rewarded,"Replayable cup grows trophy count without farming first-title coins",checks);
            var national=new ModernMatch(new ModernProfile{matches=4,goals=3,trust=65}).Profile;ModernExpansionCareer.Activate(national);
            Check(ModernExpansionCareer.NationalEligible(national)&&ModernExpansionCareer.EnterTournament(national,1)&&ModernExpansionCareer.Fixture(national).Id=="duel-dribble","National eligibility opens a distinct three-match fixture path",checks);
            var bad=new ModernMatch().Capture();bad.profile.expansionVersion=2;Check(!ModernMatch.Valid(bad),"Unknown expansion schema rejects save",checks);
            bad=new ModernMatch().Capture();bad.profile.signatureSlotA=1;Check(!ModernMatch.Valid(bad),"Locked signature in save rejects payload",checks);
            bad=new ModernMatch().Capture();bad.profile.tournamentStatus=1;bad.profile.tournamentRunId="../escape";Check(!ModernMatch.Valid(bad),"Malformed tournament identifier rejects payload",checks);
            var completed=new ModernMatch();ModernExpansionCareer.Activate(completed.Profile);completed.Start();FinishNoInput(completed);
            Check(completed.Finish()&&completed.Profile.expansionMatches==1&&completed.Profile.expansionGoals==completed.Goals&&!completed.Finish(),"Real career finish advances new history once without fake goal",checks);
            Check(ModernExpansionCareer.Valid(completed.Profile)&&completed.Profile.coachHistory.Length<=20,"Actual completed package career remains valid with bounded coach history",checks);
            string path=Path.Combine(Application.temporaryCachePath,"g03-expansion-career-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new ModernStore(path);Check(store.Save(new ModernMatch(empty)),"Completed tournament writes through hashed career store",checks);
                var reloaded=store.Load().Profile;Check(reloaded.cupTitles==2&&reloaded.tournamentRewardMask==1&&reloaded.expansionEnabled&&ModernExpansionCareer.Valid(reloaded),"Tournament entitlement and opt-in survive real disk reload",checks);
                Check(store.Save(new ModernMatch(national))&&store.Load().Profile.tournamentStatus==1,"Active national bracket persists separately from fixture progress",checks);
                Check(!store.Save(fresh),"Tournament fixture cannot replace career file",checks);
            }
            finally{if(Directory.Exists(path))Directory.Delete(path,true);}
            return checks.ToArray();
        }
        private static void FinishNoInput(ModernMatch m)
        {
            for(int i=0;i<12&&m.Phase!=ModernPhase.Summary;i++){m.Advance(60);if(m.Phase==ModernPhase.Result)m.Next();}
        }
        private static ModernMatch WinningSummaryContract(ModernMatch issued)
        {
            FinishNoInput(issued);var record=issued.Capture();record.homeGoals=1;record.awayGoals=0;record.result="QA serialized winning summary";
            if(!ModernMatch.Valid(record))throw new Exception("Tournament serialized summary contract invalid");
            return ModernMatch.Restore(record);
        }
    }
}
