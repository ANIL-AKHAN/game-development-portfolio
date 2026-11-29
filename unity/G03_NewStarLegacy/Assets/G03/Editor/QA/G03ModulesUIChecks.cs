using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;

namespace G03.Editor
{
    // Background Play Mode checks. Rendering and pointer dispatch are real uGUI;
    // elapsed match time is driven deterministically and is not device performance evidence.
    public static class G03ModulesUIChecks
    {
        private static readonly List<string> passed=new List<string>();
        private static readonly List<string> frames=new List<string>();
        private static string Root {get{return Path.GetFullPath(Path.Combine(Application.dataPath,".."));}}
        private static void Check(bool ok,string label){if(!ok)throw new Exception("Modules UI: "+label);passed.Add(label);}
        private static void Click(ModernApplication app,string text){G03ClubChecks.Click(app,text);}
        private static void Capture(ModernApplication app,string name,int width=430,int height=860,bool notch=false)
        {
            G03ClubChecks.Capture(app,"modules-"+name,width,height,notch,Check);
            frames.Add("modern-club-modules-"+name+".png");
        }
        public static void Run(ModernApplication app)
        {
            passed.Clear();frames.Clear();
            typeof(ModernApplication).GetField("challengeStore",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,null);
            var career=new ModernMatch(new ModernProfile{matches=3,goals=2,coins=1200,followers=1200,trust=64});
            app.SetFixture(career);Click(app,"SEZON & HEDEFLER");
            Check(app.Tab=="Merkez"&&G03ClubChecks.HasText(app,ModernCareer.GoalTarget(career.Profile)+"\n"+ModernCareer.PassTarget(career.Profile)),
                "Career button opens real season targets in club hub");
            Click(app,"ANTRENMAN");Check(app.Tab=="Antrenman"&&AllTitles(app,ModernChallenges.Practice),"Hub opens all five free training choices");
            Click(app,"5 MEYDAN OKUMAYI GÖR");Check(app.Tab=="Görevler"&&AllTitles(app,ModernChallenges.All),"Training opens all five offline challenges");
            foreach(string tab in new[]{"Merkez","Antrenman","Görevler"})
            {
                app.SwitchTab(tab);Capture(app,tab+"-430");Capture(app,tab+"-360",360,640);Capture(app,tab+"-notched",390,844,true);
            }
            PracticeFlow(app,career);
            ChallengeFlows(app,career);
            StoryFlows(app);
            ShopFlows(app);
            DefenseAndPreview(app);
            ReboundFrames(app);
            File.WriteAllText(Path.Combine(Root,"Tools/modern-modules-ui-results.json"),JsonUtility.ToJson(new Results{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=passed.ToArray(),screenshots=frames.ToArray()},true));
        }
        private static bool AllTitles(ModernApplication app,ModernChallenge[] definitions)
        {foreach(var definition in definitions)if(!G03ClubChecks.HasButton(app,definition.Title))return false;return true;}
        private static string CareerFile(ModernApplication app){return Path.Combine(app.Store.DirectoryPath,"g03-modern-career-v2.json");}
        private static void AssertCareer(ModernApplication app,ModernMatch career,string json,string disk,string label)
        {Check(ReferenceEquals(app.Match,career)&&JsonUtility.ToJson(career.Capture())==json&&File.ReadAllText(CareerFile(app))==disk,label);}
        private static void PracticeFlow(ModernApplication app,ModernMatch career)
        {
            app.SwitchTab("Antrenman");string json=JsonUtility.ToJson(career.Capture());
            Click(app,ModernChallenges.Practice[0].Title);G03ClubChecks.EnterPreparedMatch(app);var first=app.Match;string disk=File.ReadAllText(CareerFile(app));
            Check(first.IsFixture&&!ReferenceEquals(first,career)&&first.ActiveFixture.Id==ModernChallenges.Practice[0].ScenarioId,"Training click starts an independent fixture");
            PlayStandalone(app,ModernChallenges.Practice[0]);Capture(app,"practice-result-430");Capture(app,"practice-result-360",360,640);
            string id=first.MatchId;Click(app,"TEKRAR DENE");
            Check(app.Match.IsFixture&&app.Match.Phase==ModernPhase.Receive&&app.Match.MatchId!=id&&File.ReadAllText(CareerFile(app))==disk,"Practice retry replaces only the drill and leaves career save unchanged");
            Click(app,"II");Check(app.Match.Paused&&File.ReadAllText(CareerFile(app))==disk,"Standalone pause cannot overwrite career save");
            Click(app,"ÇALIŞMAYA DÖN");AssertCareer(app,career,json,disk,"Pause exit restores original career object and byte-identical save");
            Check(!File.Exists(Path.Combine(app.Store.DirectoryPath,"g03-offline-challenges-v1.json")),"Free practice does not create ranked challenge attempts");
        }
        private static void ChallengeFlows(ModernApplication app,ModernMatch career)
        {
            string json=JsonUtility.ToJson(career.Capture());string disk=File.ReadAllText(CareerFile(app));
            for(int i=0;i<ModernChallenges.All.Length;i++)
            {
                var definition=ModernChallenges.All[i];app.SwitchTab("Görevler");Click(app,definition.Title);G03ClubChecks.EnterPreparedMatch(app);
                Check(app.Match.IsFixture&&app.Match.ActiveFixture.Seed==definition.Seed&&app.Match.Weather==definition.Weather,"Challenge menu starts fixed fixture "+definition.Id);
                PlayStandalone(app,definition);Click(app,"GÖREV SONUCU");
                Check(app.Match.Phase==ModernPhase.Summary&&ModernChallenges.Completed(definition,app.Match),"Legal pointer actions complete challenge "+definition.Id);
                var scores=new ChallengeStore(app.Store.DirectoryPath);int score=ModernChallenges.Score(definition,app.Match);
                Check(scores.Attempts(definition.Id)==1&&scores.Best(definition.Id)==score&&scores.IsCompleted(definition.Id),"Successful challenge score persists separately "+definition.Id);
                app.Render();app.Render();scores=new ChallengeStore(app.Store.DirectoryPath);
                Check(scores.Attempts(definition.Id)==1,"Repeated result render cannot duplicate challenge attempt "+definition.Id);
                Capture(app,"challenge-"+definition.Id);if(i==0)Capture(app,"challenge-result-360",360,640);
                if(i==0)
                {
                    string oldId=app.Match.MatchId;Click(app,"YENİDEN DENE");
                    Check(app.Match.Phase==ModernPhase.Receive&&app.Match.MatchId!=oldId&&File.ReadAllText(CareerFile(app))==disk,"Challenge retry starts a new run without career mutation");
                    PlayStandalone(app,definition);Click(app,"GÖREV SONUCU");
                    Check(new ChallengeStore(app.Store.DirectoryPath).Attempts(definition.Id)==2,"A genuinely new retry records exactly one additional attempt");
                }
                Click(app,"ÇALIŞMAYA DÖN");AssertCareer(app,career,json,disk,"Challenge exit preserves career progress and disk bytes "+definition.Id);
            }
        }
        private static void PlayStandalone(ModernApplication app,ModernChallenge definition)
        {
            var match=app.Match;match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);
            double contactX=definition.Id=="snow-control"?-.3:-.6;
            double contactY=definition.Id=="snow-control"?-.45:definition.Id=="tight-angle"?-.65:0;
            for(int tick=0;tick<2400&&match.Phase!=ModernPhase.Result;tick++)
            {
                if(match.Phase==ModernPhase.Aim&&!match.Controlling)
                {
                    app.Render();bool pass=definition.Id=="one-two"&&match.CompletedPasses==0&&match.CanPass;
                    Click(app,pass?"PAS":"ŞUT");double target=pass?match.TeammateX:-.6;
                    double ratio=(match.BallX-target)*(1-match.BallZ)/(1.35*(match.AimDepth-match.BallZ));double y=.23/Math.Sqrt(1+ratio*ratio);
                    Pull(app.Pitch,match,ratio*y,y);
                    if(match.Phase!=ModernPhase.Contact)throw new Exception("Pointer aim did not reach contact: "+definition.Id+" / "+match.Result);
                    Contact(app.Pitch,pass?0:contactX,pass?0:contactY);
                    if(match.Phase!=ModernPhase.Kick)throw new Exception("Pointer contact did not strike: "+definition.Id);
                }
                match.Advance(ModernMatch.Step);
            }
            Check(match.Phase==ModernPhase.Result,"Standalone pointer sequence reaches a resolved result "+definition.Id);app.Render();
        }
        private static void Pull(ModernPitch pitch,ModernMatch match,double x,double y)
        {
            Canvas.ForceUpdateCanvases();Vector2 origin=pitch.World(match.BallX,match.BallZ);
            var evt=Event(pitch,origin);pitch.OnPointerDown(evt);
            evt.position=ScreenPoint(pitch,origin+new Vector2((float)x,-(float)y)*pitch.rectTransform.rect.width);
            pitch.OnDrag(evt);pitch.OnPointerUp(evt);
        }
        private static void Contact(ModernPitch pitch,double x,double y)
        {Canvas.ForceUpdateCanvases();var evt=Event(pitch,pitch.ContactCenter+new Vector2((float)x,(float)y)*pitch.ContactRadius);pitch.OnPointerDown(evt);pitch.OnPointerUp(evt);}
        private static Vector2 ScreenPoint(ModernPitch pitch,Vector2 point){return RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(point));}
        private static PointerEventData Event(ModernPitch pitch,Vector2 point){return new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=ScreenPoint(pitch,point)};}
        private static void StoryFlows(ModernApplication app)
        {
            for(int option=0;option<2;option++)
            {
                var match=new ModernMatch(new ModernProfile{matches=1,lastGoals=0});app.SetFixture(match,"Telefon");var story=ModernStories.Current(match.Profile);
                app.OpenPhoneApp("Chat");
                Capture(app,"story-ready-"+option,option==0?430:360,option==0?860:640);if(option==0)Capture(app,"story-notched",390,844,true);
                var stale=G03ClubChecks.Find(app,option==0?story.OptionA:story.OptionB);Click(app,option==0?story.OptionA:story.OptionB);
                string chosen=JsonUtility.ToJson(match.Profile);stale.onClick.Invoke();
                Check(!ModernStories.CanChoose(match.Profile)&&match.Profile.storyChosenOption==option+1&&JsonUtility.ToJson(match.Profile)==chosen,"Story choice is stored and old callback cannot reward again "+option);
                app.SetFixture(app.Store.Load(),"Telefon");
                app.OpenPhoneApp("Chat");
                Check(app.Match.Profile.storyChosenId==story.Id&&app.Match.Profile.storyChosenOption==option+1&&G03ClubChecks.HasTextContaining(app,ModernStories.Response(app.Match.Profile))&&G03ClubChecks.HasTextContaining(app,ModernStories.LastChoice(app.Match.Profile)),"Story response and identity survive actual JSON reload "+option);
                Capture(app,"story-reply-"+option+"-430");Capture(app,"story-reply-"+option+"-360",360,640);
            }
        }
        private static void ShopFlows(ModernApplication app)
        {
            var blocked=new ModernMatch(new ModernProfile{coins=1000,followers=299});app.SetFixture(blocked,"Stil");
            Check(!G03ClubChecks.Find(app,ModernCosmetics.All[3].Name).interactable,"Paid cosmetic is disabled before sponsor follower threshold");
            Capture(app,"shop-locked-360",360,640);
            var buyer=new ModernMatch(new ModernProfile{coins=1200,followers=1200});app.SetFixture(buyer,"Stil");
            Capture(app,"shop-ready-430");Capture(app,"shop-ready-notched",390,844,true);
            for(int id=3;id<5;id++)
            {
                int coins=buyer.Profile.coins;var stale=G03ClubChecks.Find(app,ModernCosmetics.All[id].Name);Click(app,ModernCosmetics.All[id].Name);stale.onClick.Invoke();
                Check(ModernCosmetics.Owns(buyer.Profile,id)&&buyer.Profile.coins==coins-ModernCosmetics.All[id].Price&&buyer.Profile.outfit==id,"Cosmetic purchase charges once and equips item "+id);
            }
            var reload=app.Store.Load();app.SetFixture(reload,"Stil");
            Check(reload.Profile.coins==250&&reload.Profile.outfit==4&&ModernCosmetics.Owns(reload.Profile,3)&&ModernCosmetics.Owns(reload.Profile,4),"Both paid cosmetics and remaining balance survive actual save reload");
            Capture(app,"shop-bought-430");Capture(app,"shop-bought-360",360,640);
            app.SwitchTab("Merkez");Check(HasTextContaining(app,ModernCareer.Sponsor(reload.Profile)),"Purchased cosmetics retain visible earned sponsor milestone");Capture(app,"sponsor-360",360,640);
        }
        private static bool HasTextContaining(ModernApplication app,string value)
        {foreach(var label in app.GetComponentsInChildren<UnityEngine.UI.Text>())if(label.isActiveAndEnabled&&label.text.Contains(value))return true;return false;}
        private static void DefenseAndPreview(ModernApplication app)
        {
            var defend=new ModernMatch(new ModernProfile{matches=1});defend.StartFixture(new ScenarioFixture{Id="intercept-lane",Seed=1,Weather=WeatherKind.Sunny});
            defend.Advance(1.65);app.SetFixture(defend);Canvas.ForceUpdateCanvases();var pitch=app.Pitch;
            var evt=Event(pitch,pitch.World(.07,.48));pitch.OnPointerDown(evt);pitch.OnPointerUp(evt);
            Check(defend.Phase==ModernPhase.Defend,"Non-tutorial defensive tap cannot replace directional swipe");
            Capture(app,"defense-ready-430");Capture(app,"defense-ready-360",360,640);Canvas.ForceUpdateCanvases();
            Vector2 origin=pitch.World(.07,.48);evt=Event(pitch,origin);pitch.OnPointerDown(evt);
            evt.position=ScreenPoint(pitch,origin+new Vector2((float)defend.DefenseDirectionX,-(float)defend.DefenseDirectionY)*pitch.rectTransform.rect.width*.12f);
            pitch.OnDrag(evt);pitch.OnPointerUp(evt);
            Check(defend.Phase==ModernPhase.Result&&defend.Defended,"Directional defense resolves through actual pointer release");Capture(app,"defense-won-360",360,640);
            app.SetFixture(new ModernMatch());Click(app,"Ayarlar");Click(app,"YARDIM");Click(app,"TAMAM");
            var shot=new ModernMatch();shot.Start();shot.Advance(1.6);shot.FirstTouch(0);shot.Advance(.16);shot.Fire(-.05,.23);app.SetFixture(shot);
            string before=JsonUtility.ToJson(shot.Capture());bool first=app.Pitch.FullPreview;
            Capture(app,"preview-mode-a-360",360,640);
            app.SetFixture(new ModernMatch());Click(app,"Ayarlar");Click(app,"YARDIM");Click(app,"TAMAM");app.SetFixture(shot);
            Check(app.Pitch.FullPreview!=first&&JsonUtility.ToJson(shot.Capture())==before,"Preview help setting changes rendering without changing match or shot data");Capture(app,"preview-mode-b-360",360,640);
        }
        private static void ReboundFrames(ModernApplication app)
        {
            var match=new ModernMatch();match.StartFixture(new ScenarioFixture{Id="free-kick",Seed=0,Weather=WeatherKind.Sunny});
            match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);app.SetFixture(match);
            double ratio=(match.BallX-.14)/1.35,y=.23/Math.Sqrt(1+ratio*ratio);Pull(app.Pitch,match,ratio*y,y);Contact(app.Pitch,0,0);
            for(int tick=0;tick<720&&match.Phase!=ModernPhase.Rebound&&match.Phase!=ModernPhase.Result;tick++)match.Advance(ModernMatch.Step);
            Check(match.Phase==ModernPhase.Rebound,"Physical wall block enters playable second-ball state");app.Render();Capture(app,"rebound-start-430");Capture(app,"rebound-start-360",360,640);
            match.Advance(.25);app.Render();Capture(app,"rebound-moving-430");
            for(int tick=0;tick<360&&match.Phase==ModernPhase.Rebound;tick++)match.Advance(ModernMatch.Step);
            Check(match.Phase==ModernPhase.Aim&&match.WonBalls==1&&match.ReboundUsed,"Second ball returns once to player-controlled aim");app.Render();Capture(app,"rebound-recovered-360",360,640);
        }
        [Serializable]private sealed class Results{public bool success;public string timestampUtc;public string[] checks,screenshots;}
    }
}
