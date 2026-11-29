using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03CareerDepthChecks
    {
        public static string[] RunUI(ModernApplication app)
        {
            var checks=new List<string>();
            var m=new ModernMatch(new ModernProfile{chemistry=65});app.SetFixture(m);
            Invoke(app,"DevelopmentPanel");Capture(app,"identity",checks);
            var stale=G03ClubChecks.Find(app,"SOL · OYUN KURUCU · PAS");stale.onClick.Invoke();
            Check(m.Profile.identityChosen&&m.Profile.strongFoot==1&&m.Profile.playerArchetype==1,"Actual identity button commits foot and archetype",checks);
            string identity=JsonUtility.ToJson(m.Profile);stale.onClick.Invoke();
            Check(identity==JsonUtility.ToJson(m.Profile),"Old identity callback cannot mutate a replacement modal",checks);
            m.Profile.developmentPoints=2;Invoke(app,"DevelopmentPanel");
            G03ClubChecks.Click(app,"PAS 0 / 3 · +1");G03ClubChecks.Click(app,"EFE İLE ÇALIŞ · KİMYA +3");Capture(app,"development",checks);
            Check(m.Profile.passingLevel==1&&m.Profile.developmentPoints==1&&m.Profile.jointTrainingMatch==m.Profile.matches,"Actual development buttons spend a point and prepare Efe training",checks);
            G03ClubChecks.Click(app,"TAMAM");app.SwitchTab("Telefon");app.OpenPhoneApp("Chat");G03ClubChecks.Click(app,ModernStories.Current(m.Profile).OptionA);
            Check(ModernPlayerDevelopment.ComboReady(m.Profile),"Actual phone conversation completes combo preparation",checks);
            app.OpenPhoneApp("Messages");G03ClubChecks.Click(app,"MENAJER · SÖZLEŞME / KARAR");Capture(app,"contract",checks);G03ClubChecks.Click(app,"TAMAM");
            var captain=new ModernMatch(new ModernProfile{matches=4,trust=70,chemistry=65});app.SetFixture(captain);
            Invoke(app,"CareerDecisionPanel");G03ClubChecks.Click(app,"KAPTANLIK · 4 MAÇ / GÜVEN 70 / KİMYA 65");
            Check(captain.Profile.captain&&app.Store.Load().Profile.captain,"Actual captaincy button survives career disk reload",checks);
            G03ClubChecks.Click(app,"TAMAM");var agent=new ModernMatch(new ModernProfile{trust=60});agent.Profile.contractWeeks=2;app.SetFixture(agent);
            Invoke(app,"CareerDecisionPanel");G03ClubChecks.Click(app,"KIYI SK · TRANSFER +150");
            Check(agent.Profile.clubId==1&&app.Store.Load().Profile.contractWeeks==8,"Actual transfer button changes saved club and contract",checks);Capture(app,"transfer",checks);G03ClubChecks.Click(app,"TAMAM");
            app.SwitchTab("Görevler");Capture(app,"weekly",checks);
            var weekly=ModernChallenges.Weekly(DateTime.UtcNow);
            Check(G03ClubChecks.HasButton(app,"HAFTALIK · ★0 · REKOR 0")||G03ClubChecks.HasTextContaining(app,"HAFTALIK"),"Weekly fixture is exposed through the existing challenge screen",checks);
            agent.Profile.matches=1;agent.Profile.goalMemories=new[]{new ModernGoalMemory{matchId=Guid.NewGuid().ToString("N"),opponent="QA RAKİP",scenario="match-summary",match=1,goals=1,home=1,away=0}};
            app.SwitchTab("Telefon");app.OpenPhoneApp("Gallery");app.SetPhoneGalleryFilter(3);Capture(app,"goal-list",checks);app.OpenGoalMemory(0);Capture(app,"goal-metadata",checks);
            Check(G03ClubChecks.HasTextContaining(app,"Gerçek kariyer maçından sonuç kaydı.")&&G03ClubChecks.HasTextContaining(app,"görüntü kaydı bulunmuyor"),"Gallery metadata never masquerades as a missing goal image",checks);
            return checks.ToArray();
        }
        private static void Invoke(ModernApplication app,string method){typeof(ModernApplication).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(app,null);}
        private static void Capture(ModernApplication app,string state,List<string> checks)
        {
            foreach(var size in new[]{new Vector2Int(430,860),new Vector2Int(360,640),new Vector2Int(390,844)})
                G03ClubChecks.Capture(app,"depth-career-"+state+"-"+size.x,size.x,size.y,size.x==390,(ok,label)=>Check(ok,label,checks));
        }
        public static string[] Run()
        {
            var checks=new List<string>();
            var legacy=new ModernMatch(new ModernProfile{matches=20,goals=18,coins=777,chemistry=68}).Profile;
            Check(legacy.depthVersion==1&&legacy.developmentPoints==0&&legacy.goalMemories.Length==0&&legacy.goals==18&&legacy.coins==777,"Depth migration preserves earned totals without invented history or skill points",checks);
            Check(!legacy.identityChosen&&legacy.jointTrainingMatch==-1&&legacy.contractWeeks==8,"Legacy identity stays unchosen with no invented preparation",checks);
            Check(ModernPlayerDevelopment.ShotPower(legacy)==1&&ModernPlayerDevelopment.PassAccuracy(legacy)==0&&ModernPlayerDevelopment.ControlBonus(legacy)==0,"Unchosen identity has no hidden archetype bonus",checks);
            for(int role=0;role<3;role++)for(int foot=0;foot<2;foot++)
            {
                var p=new ModernMatch().Profile;
                Check(ModernPlayerDevelopment.ChooseIdentity(p,foot,role)&&p.strongFoot==foot&&p.playerArchetype==role&&!ModernPlayerDevelopment.ChooseIdentity(p,1-foot,(role+1)%3),"Identity choice persists and cannot be changed twice "+foot+"/"+role,checks);
                p.developmentPoints=9;
                for(int skill=0;skill<3;skill++)
                {
                    Check(ModernPlayerDevelopment.Upgrade(p,skill)&&ModernPlayerDevelopment.Upgrade(p,skill)&&ModernPlayerDevelopment.Upgrade(p,skill)&&!ModernPlayerDevelopment.Upgrade(p,skill),"Skill has three earned levels and a hard cap "+foot+"/"+role+"/"+skill,checks);
                }
                Check(p.developmentPoints==0&&!ModernPlayerDevelopment.Upgrade(p,0)&&ModernPlayerDevelopment.Valid(p),"Upgrades spend each point once and remain valid "+foot+"/"+role,checks);
            }
            var team=new ModernMatch(new ModernProfile{chemistry=65}).Profile;
            Check(!ModernPlayerDevelopment.ComboReady(team)&&ModernPlayerDevelopment.JointTraining(team)&&!ModernPlayerDevelopment.JointTraining(team)&&team.chemistry==68&&!ModernPlayerDevelopment.ComboReady(team),"Joint training is once per week and alone cannot unlock combo",checks);
            Check(ModernStories.Current(team).Id==0&&ModernStories.Choose(team,true)&&ModernPlayerDevelopment.ComboReady(team),"Team message plus training and chemistry unlocks the real match combo",checks);
            team.matches++;
            Check(!ModernPlayerDevelopment.ComboReady(team),"Special combo preparation expires at the next match week",checks);
            var solo=new ModernMatch(new ModernProfile{chemistry=90}).Profile;ModernPlayerDevelopment.JointTraining(solo);ModernStories.Choose(solo,false);
            Check(!ModernPlayerDevelopment.ComboReady(solo),"Individual reply does not grant the teamwork combo",checks);
            var leader=new ModernMatch(new ModernProfile{matches=4,trust=70,chemistry=65}).Profile;
            Check(ModernPlayerDevelopment.DecideCareer(leader,0)&&leader.captain&&ModernCareer.Role(leader)=="TAKIM KAPTANI"&&!ModernPlayerDevelopment.DecideCareer(leader,3),"Captaincy requires earned milestones and consumes the weekly decision",checks);
            var agent=new ModernMatch(new ModernProfile{trust=60}).Profile;
            Check(!ModernPlayerDevelopment.DecideCareer(agent,1)&&agent.clubId==0,"Transfer cannot bypass active contract",checks);
            agent.contractWeeks=2;
            Check(ModernPlayerDevelopment.DecideCareer(agent,1)&&agent.clubId==1&&agent.contractWeeks==8&&agent.coins==400&&!ModernPlayerDevelopment.DecideCareer(agent,1),"Transfer changes club and contract and pays signing fee once",checks);
            agent.matches++;Check(ModernPlayerDevelopment.DecideCareer(agent,3)&&agent.shirtNumber==7,"Shirt number is a saved career decision",checks);
            var bad=new ModernMatch().Capture();bad.profile.strongFoot=2;Check(!ModernMatch.Valid(bad),"Invalid new profile fields fail the existing save validator",checks);
            var monday=new DateTime(2026,11,23,0,0,0,DateTimeKind.Utc);var weekly=ModernChallenges.Weekly(monday);var sunday=ModernChallenges.Weekly(monday.AddDays(6));var next=ModernChallenges.Weekly(monday.AddDays(7));
            Check(weekly.Id==sunday.Id&&weekly.Seed==sunday.Seed&&weekly.Id!=next.Id&&weekly.Seed!=next.Seed,"Offline weekly ID and seed stay fixed Monday to Sunday and rotate next week",checks);
            var a=ModernChallenges.Create(weekly);var b=ModernChallenges.Create(weekly);
            Check(a.ActiveFixture.Seed==b.ActiveFixture.Seed&&a.BallX==b.BallX&&a.BallZ==b.BallZ&&a.Weather==b.Weather,"Weekly fixtures reproduce actual starting state",checks);
            Check(!ModernChallenges.ClaimWeeklyReward(agent,weekly,a)&&ModernChallenges.Stars(99)==0&&ModernChallenges.Stars(200)==2&&ModernChallenges.Stars(260)==3,"Unfinished weekly run cannot claim cosmetic and star thresholds are explicit",checks);
            var m=new ModernMatch();m.Start();for(int n=0;n<8&&m.Phase!=ModernPhase.Summary;n++){m.Advance(60);if(m.Phase==ModernPhase.Result)m.Next();}
            Check(m.Phase==ModernPhase.Summary&&m.Finish()&&m.Profile.developmentPoints==1&&m.Profile.contractWeeks==7&&!m.Finish()&&m.Profile.developmentPoints==1,"Actual completed match awards one point, decrements contract once and rejects double finish",checks);
            Check(m.Profile.goalMemories.Length==0,"No-input scoreless match does not invent a gallery goal",checks);
            string directory=Path.Combine(Application.temporaryCachePath,"g03-career-depth-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new ModernStore(directory);var persisted=new ModernMatch(agent);
                Check(store.Save(persisted),"New depth payload writes through existing hashed career store",checks);
                var reload=store.Load().Profile;
                Check(reload.clubId==1&&reload.shirtNumber==7&&reload.contractWeeks==8&&ModernPlayerDevelopment.Valid(reload),"Club contract and shirt survive actual JSON disk reload",checks);
                var scores=new ChallengeStore(directory);for(int step=0;step<8&&a.Phase!=ModernPhase.Summary;step++){a.Advance(60);if(a.Phase==ModernPhase.Result)a.Next();}
                Check(scores.Record(weekly,a)&&!scores.Record(weekly,a)&&new ChallengeStore(directory).Attempts(weekly.Id)==1,"Weekly attempt persists once and rejects same run ID",checks);
                Check(store.Load().Profile.matches==agent.matches&&store.Load().Profile.coins==agent.coins,"Weekly score file cannot replace career progress",checks);
            }
            finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
            return checks.ToArray();
        }
        private static void Check(bool ok,string name,List<string> checks){if(!ok)throw new Exception("Career depth QA: "+name);checks.Add(name);}
    }
}
