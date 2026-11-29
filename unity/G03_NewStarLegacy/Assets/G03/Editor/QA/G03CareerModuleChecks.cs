using System;
using System.Collections.Generic;
using G03.Modern;

namespace G03.Editor
{
    public static class G03CareerModuleChecks
    {
        public static string[] Run()
        {
            var checks=new List<string>();
            var legacy=new ModernProfile{matches=7,goals=3,coins=457,trust=65,followers=333,outfit=2};
            var match=new ModernMatch(legacy);
            Check(legacy.contentVersion==1&&legacy.cosmeticMask==7&&legacy.coins==457&&legacy.goals==3&&legacy.outfit==2&&legacy.storyChosenWeek==-1,
                "Modules M4-M5: legacy career normalization preserves earned progress",checks);
            Check(ModernCareer.Week(legacy)==1&&ModernCareer.SeasonNumber(legacy)==1&&ModernCareer.Opponent(legacy)=="LİMAN SPOR"&&legacy.seasonStartMatch==7,
                "Module M4: migrated career starts a complete new season without changing its opponent sequence",checks);
            Check(ModernCareer.LastMatchSummary(legacy)=="Kariyerin korundu. Yeni maç seni bekliyor.",
                "Module M4: old career without score history does not invent a zero-zero result",checks);
            var migratedSeason=new ModernMatch(new ModernProfile{matches=3,goals=2,coins=400});
            for(int n=0;n<5;n++)Complete(migratedSeason);
            Check(migratedSeason.Profile.completedSeason==0&&ModernCareer.Week(migratedSeason.Profile)==6&&migratedSeason.Profile.matches==8&&migratedSeason.Profile.goals==2,
                "Module M4: five new games cannot finish an old three-game career's new season",checks);
            migratedSeason=ModernMatch.Restore(migratedSeason.Capture());
            for(int n=0;n<3;n++)Complete(migratedSeason);
            Check(migratedSeason.Profile.completedSeason==1&&ModernCareer.Played(migratedSeason.Profile)==8&&ModernCareer.Week(migratedSeason.Profile)==1&&migratedSeason.Profile.matches==11&&ModernMatch.Valid(migratedSeason.Capture()),
                "Module M4: old career plays eight new matches across restore before completing its season",checks);
            var badBaseline=migratedSeason.Capture();badBaseline.profile.seasonStartMatch=badBaseline.profile.matches+1;
            Check(!ModernMatch.Valid(badBaseline),"Module M4: a season baseline from a future match is rejected",checks);
            var oldReply=new ModernMatch(new ModernProfile{matches=4,lastMessageMatch=4}).Profile;
            Check(!ModernStories.CanChoose(oldReply)&&oldReply.storyChosenOption==0&&ModernStories.LastChoice(oldReply)=="Bu haftanın mesajı yanıtlandı."&&!ModernStories.Choose(oldReply,true),
                "Module M5: migrated old phone reply stays locked without inventing its text",checks);
            var season=new ModernMatch();
            for(int i=0;i<8;i++)
            {
                int before=season.Profile.matches;
                Complete(season);
                Check(season.Profile.matches==before+1&&!season.Finish()&&ModernMatch.Valid(season.Capture()),
                    "Module M4: actual career match "+(i+1)+" completes once with a valid save",checks);
            }
            Check(season.Profile.completedSeason==1&&ModernCareer.SeasonNumber(season.Profile)==2&&ModernCareer.Week(season.Profile)==1&&ModernCareer.Points(season.Profile)==0,
                "Module M4: eight played matches produce a season summary and next season",checks);
            var restored=ModernMatch.Restore(season.Capture());
            Check(restored.Profile.completedSeason==1&&restored.Profile.completedSeasonPoints==season.Profile.completedSeasonPoints,
                "Module M4: season result survives model restore",checks);
            Check(ModernCareer.Role(new ModernProfile{trust=50})!=ModernCareer.Role(new ModernProfile{trust=60})&&ModernCareer.Role(new ModernProfile{trust=60})!=ModernCareer.Role(new ModernProfile{trust=75}),
                "Module M4: trust has visible role milestones",checks);
            Check(ModernCareer.Sponsor(new ModernProfile{followers=100})!=ModernCareer.Sponsor(new ModernProfile{followers=300}),
                "Module M4: followers unlock a concrete sponsor milestone",checks);
            var wardrobe=new ModernMatch(new ModernProfile{coins=1000,followers=299}).Profile;
            Check(!ModernCosmetics.CanBuy(wardrobe,3)&&!ModernCosmetics.Buy(wardrobe,3)&&wardrobe.coins==1000,
                "Module M4: cosmetic cannot be bought before its sponsor threshold",checks);
            wardrobe.followers=300;
            Check(ModernCosmetics.Buy(wardrobe,3)&&wardrobe.coins==650&&ModernCosmetics.Owns(wardrobe,3)&&!ModernCosmetics.Buy(wardrobe,3)&&ModernCosmetics.Select(wardrobe,3),
                "Module M4: earned cosmetic charges once and can be selected",checks);
            var cosmeticRecord=new ModernMatch(wardrobe).Capture();
            Check(ModernMatch.Valid(cosmeticRecord)&&ModernCosmetics.Owns(ModernMatch.Restore(cosmeticRecord).Profile,3),
                "Module M4: cosmetic ownership survives career restore",checks);

            Check(ModernStories.All.Length==12,"Module M5: twelve distinct two-choice stories exist",checks);
            bool allChoices=true,allLocks=true,allEffects=true;
            for(int id=0;id<12;id++)for(int option=0;option<2;option++)
            {
                var p=StoryProfile(id);var current=ModernStories.Current(p);
                allChoices &= current.Id==id&&!String.IsNullOrEmpty(current.Body)&&!String.IsNullOrEmpty(current.OptionA)&&!String.IsNullOrEmpty(current.OptionB);
                int trust=p.trust,focus=p.focus,chem=p.chemistry,followers=p.followers;
                allChoices &= ModernStories.Choose(p,option==0)&&p.storyChosenId==id&&p.storyChosenOption==option+1;
                int changed=(p.trust-trust)+(p.focus-focus)+(p.chemistry-chem)+(p.followers-followers);
                allEffects &= changed!=0&&!String.IsNullOrEmpty(option==0?current.EffectA(p):current.EffectB(p));
                int savedFollowers=p.followers,savedFocus=p.focus;
                allLocks &= !ModernStories.Choose(p,option!=0)&&p.followers==savedFollowers&&p.focus==savedFocus&&ModernStories.Current(p).Id==id;
            }
            Check(allChoices,"Module M5: all twenty-four story choices are reachable and persist exact identity",checks);
            Check(allEffects,"Module M5: every story choice changes career values and discloses an effect",checks);
            Check(allLocks,"Module M5: a stale or changed choice cannot reward the same week twice",checks);
            var storyMatch=new ModernMatch();ModernStories.Choose(storyMatch.Profile,true);
            var storyReload=ModernMatch.Restore(storyMatch.Capture());
            Check(!ModernStories.CanChoose(storyReload.Profile)&&ModernStories.LastChoice(storyReload.Profile)==ModernStories.All[0].OptionA,
                "Module M5: chosen story text and weekly lock survive career restore",checks);
            var history=new ModernMatch().Profile;var recent=new Queue<int>();bool noRepeat=true;
            for(int week=0;week<24;week++)
            {
                history.matches=week;var selected=ModernStories.Current(history);noRepeat &= !recent.Contains(selected.Id);
                ModernStories.Choose(history,true);recent.Enqueue(selected.Id);if(recent.Count>3)recent.Dequeue();
            }
            Check(noRepeat,"Module M5: event selection does not repeat the previous three weeks",checks);
            var noGoal=new ModernMatch(new ModernProfile{matches=3}).Profile;
            Check(ModernStories.Current(noGoal).Id!=2,"Module M5: no-goal career is never congratulated on an invented goal",checks);

            Check(ModernChallenges.All.Length==5&&ModernChallenges.Practice.Length==5,
                "Module M6: five offline challenges and five free drills exist",checks);
            bool fixedStart=true,allComplete=true,careerProtected=true;
            foreach(var definition in ModernChallenges.All)
            {
                var a=ModernChallenges.Create(definition);var b=ModernChallenges.Create(definition);
                fixedStart &= a.IsFixture&&a.Weather==definition.Weather&&a.Scenario==b.Scenario&&a.BallX==b.BallX&&a.BallZ==b.BallZ;
                int coins=a.Profile.coins,played=a.Profile.matches,goals=a.Profile.goals,followers=a.Profile.followers;
                CompleteFixture(a);
                allComplete &= a.Phase==ModernPhase.Summary;
                bool finished=a.Finish();
                careerProtected &= finished&&a.Profile.coins==coins&&a.Profile.matches==played&&a.Profile.goals==goals&&a.Profile.followers==followers;
            }
            Check(fixedStart,"Module M6: challenge seed reproduces weather and starting geometry",checks);
            Check(allComplete,"Module M6: all five offline missions terminate without input",checks);
            Check(careerProtected,"Module M6: standalone missions cannot award career coins or matches",checks);
            foreach(var definition in ModernChallenges.All)
            {
                var success=WinningFixture(definition);
                Check(ModernChallenges.Completed(definition,success)&&ModernChallenges.Score(definition,success)>=100,
                    "Module M6: offline challenge "+definition.Id+" has a physically successful route",checks);
            }
            foreach(var drill in ModernChallenges.Practice){var practice=ModernChallenges.Create(drill);CompleteFixture(practice);Check(practice.Phase==ModernPhase.Summary,"Module M6: free drill "+drill.Id+" terminates",checks);}
            return checks.ToArray();
        }
        private static ModernProfile StoryProfile(int id)
        {
            var p=new ModernMatch(new ModernProfile{matches=id==8?17:id==9?18:16,trust=id==7?70:40,followers=id==5?350:120}).Profile;
            if(id==10){p.seasonStartMatch=0;p.completedSeason=2;}
            p.lastGoals=id==2?1:0;p.lastPasses=id==3?1:0;p.lastWonBalls=id==4?1:0;p.lastDefended=id==4;
            for(int n=0;n<12;n++)p.storyWeeks[n]=p.matches;p.storyWeeks[id]=-1000;
            return p;
        }
        public static ModernMatch WinningFixture(ModernChallenge definition)
        {
            double x=definition.Id=="snow-control"?-.3:-.6;
            double y=definition.Id=="snow-control"?-.45:definition.Id=="tight-angle"?-.65:0;
            return PlayChallenge(definition,-.6,x,y);
        }
        private static ModernMatch PlayChallenge(ModernChallenge definition,double target,double contactX,double contactY)
        {
            var match=ModernChallenges.Create(definition);match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);
            for(int tick=0;tick<1800&&match.Phase!=ModernPhase.Result;tick++)
            {
                if(match.Phase==ModernPhase.Aim&&!match.Controlling)
                {
                    bool pass=definition.Id=="one-two"&&match.CompletedPasses==0&&match.CanPass;
                    match.SelectPass(pass);double aim=pass?match.TeammateX:target;
                    double ratio=(match.BallX-aim)*(1-match.BallZ)/(1.35*(match.AimDepth-match.BallZ));double pull=.23/Math.Sqrt(1+ratio*ratio);
                    if(match.Fire(ratio*pull,pull))match.Strike(pass?0:contactX,pass?0:contactY);
                }
                match.Advance(ModernMatch.Step);
            }
            if(match.Phase==ModernPhase.Result)match.Next();return match;
        }
        private static void Complete(ModernMatch match)
        {
            if(!match.Start())throw new Exception("Career match failed to start");
            for(int n=0;n<4&&match.Phase!=ModernPhase.Summary;n++){match.Advance(60);if(match.Phase==ModernPhase.Result)match.Next();}
            if(match.Phase!=ModernPhase.Summary||!match.Finish())throw new Exception("Career match did not finish");
        }
        private static void CompleteFixture(ModernMatch match)
        {
            for(int n=0;n<4&&match.Phase!=ModernPhase.Summary;n++){match.Advance(60);if(match.Phase==ModernPhase.Result)match.Next();}
        }
        private static void Check(bool condition,string name,List<string> checks){if(!condition)throw new Exception(name);checks.Add(name);}
    }
}
