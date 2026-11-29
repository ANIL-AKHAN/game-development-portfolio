using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03ExpansionChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static ModernMatch renderedMatch;
        private static ModernPhase renderedPhase;
        private static bool renderedDribble;
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static string Output=>Path.Combine(Root,"Tools/ExpansionQA");
        private static void Check(bool ok,string name){if(!ok)throw new Exception("Expansion integration: "+name);checks.Add(name);}
        private static void Invoke(ModernApplication app,string name){typeof(ModernApplication).GetMethod(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(app,null);}
        private static void Prepare(ModernApplication app)
        {
            if(!ReferenceEquals(renderedMatch,app.Match)||renderedPhase!=app.Match.Phase||renderedDribble!=app.Match.Dribbling)
            {app.Render();renderedMatch=app.Match;renderedPhase=app.Match.Phase;renderedDribble=app.Match.Dribbling;}
            else Invoke(app,"RefreshLabels");
            Canvas.ForceUpdateCanvases();if(app.Pitch)app.Pitch.Prepare3D();
        }
        private static void Capture(ModernApplication app,string name,int w=430,int h=860,bool notch=false)
        {
            string dimensions=w+"x"+h+(notch?"-notch":"");
            G03ClubChecks.Capture(app,"expansion-"+name+"-"+dimensions,w,h,notch,Check);
            string file="modern-club-expansion-"+name+"-"+dimensions+".png";
            File.Copy(Path.Combine(Root,"Tools",file),Path.Combine(Output,file),true);
        }
        public static void Run(ModernApplication app)
        {
            checks.Clear();Directory.CreateDirectory(Output);
            checks.AddRange(G03ExpansionFootballChecks.Run());checks.AddRange(G03ExpansionCareerChecks.Run());
            File.WriteAllText(Path.Combine(Output,"rules-results.json"),JsonUtility.ToJson(new Report{success=true,checks=checks.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o"),scope="Pure rules and isolated disk contracts; tournament winner contracts include serialized summaries, not rendered human play."},true));
            Menus(app);Football(app);ReplayAfterWait(app);Tournament(app,0);Tournament(app,1);TournamentExit(app);Coach(app);RunStationaryUI(app);
            File.WriteAllText(Path.Combine(Output,"results.json"),JsonUtility.ToJson(new Report{success=true,checks=checks.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o"),scope="Unity rules, actual uGUI raycasts, offscreen actual rig/camera. Not physical device, human play or FPS."},true));
            Debug.Log("G03 expansion PASS: "+checks.Count);
        }
        public static void RunStationaryUI(ModernApplication app)
        {
            var preceding=checks.ToArray();checks.Clear();Directory.CreateDirectory(Output);
            foreach(string id in new[]{"set-free-kick","set-penalty"})
            foreach(var weather in new[]{WeatherKind.Sunny,WeatherKind.Rain})
            {
                var m=NewFixture(id,weather,weather==WeatherKind.Rain?1:0);app.SetFixture(m);Prepare(app);
                Check(G03ClubChecks.HasButton(app,"HAZIRIM")&&!G03ClubChecks.Find(app,"HAZIRIM").interactable,"Stationary preparation has a timed ready button "+id+weather);
                m.Advance(1.6);Prepare(app);Capture(app,id+"-stationary-preparation-"+weather);Capture(app,id+"-stationary-preparation-"+weather,360,640);
                Check(G03DepthChecks.BallPixels(app.Pitch.Stadium,id+weather+"-stationary-ready",Output)>=8,"Actual stationary preparation ball remains depth-tested visible "+id+weather);
                double x=m.BallX,z=m.BallZ;G03ClubChecks.Click(app,"HAZIRIM");
                Check(m.Phase==ModernPhase.Aim&&m.BallX==x&&m.BallZ==z&&m.TouchQuality==1,"Actual ready button enters aim without moving awarded ball "+id+weather);
                // Capture configures the actual portrait viewport; a click raycast temporarily
                // uses the Editor window's dimensions, which can otherwise test a landscape camera.
                Capture(app,id+"-stationary-aim-"+weather);
                Check(G03DepthChecks.BallPixels(app.Pitch.Stadium,id+weather+"-stationary-aim",Output)>=8,"Actual stationary aiming ball remains depth-tested visible "+id+weather);
            }
            var duel=NewFixture("duel-dribble");app.SetFixture(duel);Prepare(app);Advance(app,1.6);duel.FirstTouch(0);Advance(app,.16);duel.Dribble(1);Prepare(app);
            var camera=app.Pitch.Stadium.SceneCamera;Vector3 previous=camera.transform.localPosition;Quaternion facing=camera.transform.localRotation;float fov=camera.fieldOfView,pan=0,turn=0,zoom=0;
            for(int i=0;i<90&&duel.Phase!=ModernPhase.Result;i++)
            {
                Advance(app,ModernMatch.Step);pan=Mathf.Max(pan,Vector3.Distance(previous,camera.transform.localPosition));turn=Mathf.Max(turn,Quaternion.Angle(facing,camera.transform.localRotation));zoom=Mathf.Max(zoom,Mathf.Abs(fov-camera.fieldOfView));
                previous=camera.transform.localPosition;facing=camera.transform.localRotation;fov=camera.fieldOfView;
            }
            Check(duel.Phase==ModernPhase.Result&&duel.Result.StartsWith("TOP KAYBI"),"Camera regression uses an actual occupied-side dribble loss");
            Check(pan<.25f&&turn<4&&zoom<3,"Dribble loss camera remains continuous through Result rather than focusing an unused launch point");
            Check(G03ClubChecks.HasTextContaining(app,"TOP KAYBI")&&!G03ClubChecks.HasTextContaining(app,"Bir vuruş yap"),"No-shot loss UI explains the actual turnover");Capture(app,"dribble-loss-continuity");
            var owner=new ModernMatch(new ModernProfile{coins=425});owner.Profile.clubId=1;ModernExpansionCareer.Activate(owner.Profile);ModernExpansionCareer.EnterTournament(owner.Profile,0);app.SetFixture(owner);app.StartTournamentMatch();G03ClubChecks.EnterPreparedMatch(app);
            Check(app.Match.Profile.clubId==owner.Profile.clubId,"Real cup fixture uses the career player's current club");
            app.Match.Advance(60);app.Match.Next();app.Render();
            Check(G03ClubChecks.HasText(app,"425")&&owner.Profile.coins==425,"Tournament header displays the owner's actual wallet rather than the cloned fixture wallet");Capture(app,"cup-owner-wallet");app.ReturnToCareer();
            File.WriteAllText(Path.Combine(Output,"stationary-ui-results.json"),JsonUtility.ToJson(new Report{success=true,checks=checks.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o"),scope="Targeted actual uGUI stationary preparation, depth-tested ball visibility, 430/360 renders and real dribble-loss camera continuity. No physical device or measured FPS."},true));
            Debug.Log("G03 stationary presentation PASS: "+checks.Count);
            var presentation=checks.ToArray();checks.Clear();checks.AddRange(preceding);checks.AddRange(presentation);
        }
        private static void Menus(ModernApplication app)
        {
            var m=new ModernMatch();app.SetFixture(m,"Merkez");G03ClubChecks.Click(app,"FUTBOLCU YOLU");
            Check(!m.Profile.expansionEnabled,"New package remains explicit opt-in for old career");
            G03ClubChecks.Click(app,"YENİ KARİYER PAKETİNİ AÇ");Check(m.Profile.expansionEnabled,"Actual activation button enables package");
            Check(app.Store.Load().Profile.expansionEnabled,"Activation survives actual isolated store reload");
            foreach(var size in new[]{new Vector2Int(360,640),new Vector2Int(430,860),new Vector2Int(430,932)})
            {
                app.ExpansionHub();Capture(app,"hub",size.x,size.y,size.y==932);
                app.MatchPreparationPanel();Capture(app,"preparation",size.x,size.y,size.y==932);
                app.SignaturePanel(0);Capture(app,"signature",size.x,size.y,size.y==932);
                app.RivalPanel();Capture(app,"rival",size.x,size.y,size.y==932);
                app.TournamentPanel();Capture(app,"tournament",size.x,size.y,size.y==932);
                app.CoachPanel();Capture(app,"coach-empty",size.x,size.y,size.y==932);
                app.ExpansionPracticePanel();Capture(app,"workshop",size.x,size.y,size.y==932);
            }
            foreach(var s in ModernScenarioCatalog.ExpansionScenarios)
            {
                app.ExpansionPracticePanel();string before=JsonUtility.ToJson(m.Capture());G03ClubChecks.Click(app,s.Name);G03ClubChecks.EnterPreparedMatch(app);
                Check(app.Match.ScenarioId==s.Id&&app.Match.IsFixture,"Workshop actual button starts "+s.Id);
                app.ReturnToCareer();Check(ReferenceEquals(app.Match,m)&&JsonUtility.ToJson(m.Capture())==before,"Practice exit preserves full career "+s.Id);
            }
            app.MatchPreparationPanel();G03ClubChecks.Click(app,"RİSK AL");
            Check(m.Profile.matchPlan==1&&m.Profile.planChosenMatch==m.Profile.matches,"Actual pre-match risk decision commits once");
            G03ClubChecks.Click(app,"SAHAYA ÇIK");app.SkipMatchTransition();Check(m.ScenarioId=="chain-attack"&&m.Phase==ModernPhase.Receive,"Prepared match starts real planned scenario");
            app.SetFixture(new ModernMatch());
        }
        private static ModernMatch NewFixture(string id,WeatherKind weather=WeatherKind.Sunny,int foot=0)
        {
            var m=new ModernMatch();ModernPlayerDevelopment.ChooseIdentity(m.Profile,foot,0);
            if(!m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=weather}))throw new Exception("Fixture rejected: "+id);return m;
        }
        private static void Advance(ModernApplication app,double seconds)
        {
            while(seconds>1e-8){double dt=Math.Min(ModernMatch.Step,seconds);app.Match.Advance(dt);if(app.Pitch){app.Pitch.VisualTime=(float)app.Match.MotionTime;app.Pitch.Prepare3D();}seconds-=dt;}
            Prepare(app);
        }
        private static double Pull(ModernMatch m,double target,double y=.23)
        {return (m.BallX-target)*y*(1-m.BallZ)/(1.35*Math.Max(.1,m.AimDepth-m.BallZ));}
        private static void Football(ModernApplication app)
        {
            foreach(var scenario in ModernScenarioCatalog.ExpansionScenarios)
            foreach(var weather in new[]{WeatherKind.Sunny,WeatherKind.Rain})
            {
                var m=NewFixture(scenario.Id,weather,weather==WeatherKind.Rain?1:0);app.SetFixture(m);Prepare(app);Advance(app,1.6);
                string tag=scenario.Id+"-"+weather;
                Capture(app,tag+"-ready");
                if(!m.FirstTimeAvailable){Check(m.FirstTouch(0),"Physical control accepted "+tag);Advance(app,.16);}
                if(m.CanDribble)
                {
                    Check(G03ClubChecks.HasButton(app,"ÇALIM"),"Context dribble control exists "+tag);
                    G03ClubChecks.Click(app,"ÇALIM");G03ClubChecks.Click(app,"← SOLA");
                    Check(m.Dribbling,"Actual dribble direction button starts action "+tag);Advance(app,.25);Capture(app,tag+"-dribble");Advance(app,.4);
                    Check(m.DribbleSuccess&&m.Phase==ModernPhase.Aim,"Dribble recovers a controllable live phase "+tag);
                }
                Check(m.Fire(Pull(m,.4),.23)&&m.Strike(.10,.35),"Legal aim/contact "+tag);Prepare(app);Advance(app,.2916666666667);
                Capture(app,tag+"-contact");
                var stadium=app.Pitch.Stadium;Vector3 ball=stadium.SceneCamera.WorldToViewportPoint(stadium.Ball.position);
                Check(ball.z>0&&ball.x>0&&ball.x<1&&ball.y>0&&ball.y<1,"Physical contact ball lies within camera "+tag);
                Check(G03DepthChecks.BallPixels(stadium,tag+"-contact",Output)>=8,"Actual depth-tested ball visible at new contact "+tag);
                if(scenario.Id=="set-corner")Check(Vector3.Distance(stadium.Player.Head.position,stadium.Ball.position)<.65,"Actual corner rig reaches elevated header ball "+tag);
                if(scenario.Id=="set-free-kick")Check(stadium.GetComponentsInChildren<ModernFootballer3D>().Length>=4&&m.WallJumpHeight>0,"Real defenders present during physical wall jump "+tag);
                Advance(app,.25);Capture(app,tag+"-flight");
                for(int i=0;i<2400&&m.Phase!=ModernPhase.Result;i++)
                {if(m.Phase==ModernPhase.Aim&&!m.Controlling){m.Fire(Pull(m,.4),.23);m.Strike(0,.35);}Advance(app,ModernMatch.Step);}
                Check(m.Phase==ModernPhase.Result&&m.LastAttempt!=null&&m.LastAttempt.resolved,"Real football action has coach result "+tag);
                Capture(app,tag+"-result");
            }
        }
        private static bool GoalInput(ModernMatch template,out double target,out double cx,out double cy)
        {
            target=cx=cy=0;
            foreach(double tx in new[]{-.55,-.4,-.25,.25,.4,.55})
            foreach(double contactX in new[]{0d,-.6,.6})
            foreach(double contactY in new[]{.4,.8,0,-.3})
            {
                var m=NewFixture(template.ScenarioId,template.Weather);
                m=new ModernMatch();m.StartFixture(template.ActiveFixture);m.Advance(1.6);if(!m.FirstTimeAvailable){m.FirstTouch(0);m.Advance(.16);}
                if(!m.Fire(Pull(m,tx),.23)||!m.Strike(contactX,contactY))continue;
                m.Advance(8);if(m.Goals>0){target=tx;cx=contactX;cy=contactY;return true;}
            }
            return false;
        }
        private static void Tournament(ModernApplication app,int kind)
        {
            var owner=kind==0?new ModernMatch():new ModernMatch(new ModernProfile{matches=4,goals=3,trust=65});ModernExpansionCareer.Activate(owner.Profile);app.SetFixture(owner);
            int oldMatches=owner.Profile.matches,oldGoals=owner.Profile.goals;
            app.TournamentPanel();G03ClubChecks.Click(app,kind==0?"KIYI KUPASINA KATIL":"MİLLÎ TAKIMA KATIL");
            for(int round=0;round<3;round++)
            {
                G03ClubChecks.Click(app,"TUR MAÇINA ÇIK");G03ClubChecks.EnterPreparedMatch(app);var m=app.Match;
                Check(m.IsFixture&&m.Phase==ModernPhase.Receive&&!ReferenceEquals(m.Profile,owner.Profile),"Real tournament starts isolated live fixture "+round);
                double x,cx,cy;Check(GoalInput(m,out x,out cx,out cy),"Legal scored input available for actual cup round "+round);
                m.Advance(1.6);if(!m.FirstTimeAvailable){m.FirstTouch(0);m.Advance(.16);}m.Fire(Pull(m,x),.23);m.Strike(cx,cy);m.Advance(8);Prepare(app);
                Check(m.Goals==1&&m.Phase==ModernPhase.Result,"Cup round physically scores rather than injecting a summary "+round);
                var goodStore=app.Store;
                var storeField=typeof(ModernApplication).GetField("<Store>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                if(round==0&&kind==0)
                {
                    string blockingFile=Path.Combine(Output,"qa-blocking-file-"+Guid.NewGuid().ToString("N"));File.WriteAllText(blockingFile,"Isolated disk failure fixture");
                    storeField.SetValue(app,new ModernStore(blockingFile));
                }
                G03ClubChecks.Click(app,"TUR SONUCU");Check(m.Phase==ModernPhase.Summary,"Cup result actual UI reaches summary "+round);
                if(round==0&&kind==0)
                {
                    Check(G03ClubChecks.HasButton(app,"KAYDI YENİDEN DENE")&&owner.Profile.tournamentStage==1,"Disk failure preserves committed result but offers an honest save retry");
                    app.Render();Check(owner.Profile.tournamentStage==1,"Disk failure rerender cannot apply tournament result twice");
                    storeField.SetValue(app,goodStore);G03ClubChecks.Click(app,"KAYDI YENİDEN DENE");
                    Check(!G03ClubChecks.HasButton(app,"KAYDI YENİDEN DENE")&&app.Store.Load().Profile.tournamentStage==1,"Save retry recovers the actual committed bracket without another reward");
                }
                Capture(app,(kind==0?"cup":"national")+"-result-"+round);
                Check(owner.Profile.tournamentStage==round+1,"Cup result persisted exactly once "+round);
                app.Render();Check(owner.Profile.tournamentStage==round+1,"Repeated rendering cannot advance cup twice "+round);
                G03ClubChecks.Click(app,"FUTBOLCU YOLUNA DÖN");
                if(round<2)G03ClubChecks.Click(app,"KUPA / MİLLÎ TAKIM");
            }
            Check((kind==0?owner.Profile.cupTitles:owner.Profile.nationalTitles)==1&&owner.Profile.matches==oldMatches&&owner.Profile.goals==oldGoals&&owner.Profile.coins==(kind==0?400:450),"Actual three-round title awards once without altering league totals kind "+kind);
            Check((kind==0?app.Store.Load().Profile.cupTitles:app.Store.Load().Profile.nationalTitles)==1,"Tournament progression survives actual disk reload kind "+kind);
        }
        private static ModernMatch ChainAfterWait()
        {
            var m=NewFixture("chain-attack");m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);
            m.SelectPass(true);m.Fire(Pull(m,m.TeammateX),.23);m.Strike(0,.9);
            for(int i=0;i<1000&&m.Phase!=ModernPhase.Aim&&m.Phase!=ModernPhase.Result;i++)m.Advance(ModernMatch.Step);
            m.Advance(5);return m;
        }
        private static void TournamentExit(ModernApplication app)
        {
            foreach(bool quit in new[]{false,true})
            {
                var owner=new ModernMatch();ModernExpansionCareer.Activate(owner.Profile);ModernExpansionCareer.EnterTournament(owner.Profile,0);app.SetFixture(owner);app.StartTournamentMatch();G03ClubChecks.EnterPreparedMatch(app);
                app.Match.Advance(60);Check(app.Match.Phase==ModernPhase.Result&&app.Match.Goals==0,"Exit fixture has a real resolved scoreless loss");
                if(quit)Invoke(app,"OnApplicationQuit");else app.ReturnToCareer();
                Check(owner.Profile.tournamentStatus==3&&app.Store.Load().Profile.tournamentStatus==3,"Resolved tournament loss persists when leaving or quitting: "+quit);
                if(quit)app.ReturnToCareer();
            }
        }
        private static void ReplayAfterWait(ModernApplication app)
        {
            double target=0,cx=0,cy=0;bool found=false;
            foreach(double x in new[]{-.55,-.4,-.25,.25,.4,.55})
            {
                foreach(double spin in new[]{0d,-.6,.6})
                {
                    foreach(double contact in new[]{.4,.8,0,-.3})
                    {
                        var p=ChainAfterWait();if(p.Phase!=ModernPhase.Aim)continue;
                        p.Fire(Pull(p,x),.23);p.Strike(spin,contact);p.Advance(8);
                        if(p.Goals>0){target=x;cx=spin;cy=contact;found=true;break;}
                    }
                    if(found)break;
                }
                if(found)break;
            }
            Check(found,"Actual chained pass and long Aim still admit a legal goal");
            var m=NewFixture("chain-attack");app.SetFixture(m);Prepare(app);Advance(app,1.6);m.FirstTouch(0);Advance(app,.16);
            m.SelectPass(true);m.Fire(Pull(m,m.TeammateX),.23);m.Strike(0,.9);
            for(int i=0;i<1000&&m.Phase!=ModernPhase.Aim&&m.Phase!=ModernPhase.Result;i++)Advance(app,ModernMatch.Step);
            Check(m.Phase==ModernPhase.Aim&&m.CompletedPasses==1,"Replay regression contains an actual completed pass");
            m.Advance(5);Prepare(app);m.Fire(Pull(m,target),.23);m.Strike(cx,cy);
            for(int i=0;i<1500&&m.Phase!=ModernPhase.Result;i++)Advance(app,ModernMatch.Step);
            var clip=app.Pitch.Stadium.LastGoalReplay;
            Check(m.Goals==1&&clip!=null&&clip.Valid()&&clip.Duration<=4.0001f,"Goal after five seconds of thinking yields a valid recent-window skeletal replay");
            Capture(app,"chain-goal-after-wait");
        }
        private static void Coach(ModernApplication app)
        {
            var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);m.Start();
            for(int i=0;i<6000&&m.Phase!=ModernPhase.Summary;i++)
            {
                if(m.Phase==ModernPhase.Receive&&m.Time>=1.6)m.FirstTouch(0);
                if(m.Phase==ModernPhase.Aim&&!m.Controlling){m.Fire(Pull(m,.4),.23);m.Strike(.2,.4);}
                if(m.Phase==ModernPhase.Defend&&m.Time>=1.65)m.DefendDirectional(m.DefenseDirectionX*.12,m.DefenseDirectionY*.12);
                if(m.Phase==ModernPhase.Result)m.Next();m.Advance(ModernMatch.Step);
            }
            Check(m.Phase==ModernPhase.Summary&&m.Finish()&&m.Profile.coachHistory.Length>=2,"Career actually commits real resolved coach measurements");
            app.SetFixture(m);app.CoachPanel();Capture(app,"coach-measured");Capture(app,"coach-measured-small",360,640);
            Check(app.GetComponentInChildren<ModernCoachTrend>()!=null,"Actual recorded coach data feeds UI chart");
            app.RivalPanel();G03ClubChecks.Click(app,"SAHADA CEVAP VER");int f=m.Profile.focus;
            G03ClubChecks.Click(app,"SORUMLULUK AL");Check(m.Profile.focus==f,"Rival UI cannot pay second response reward");
            Invoke(app,"CloseModal");app.SwitchTab("Telefon");app.OpenPhoneApp("Messages");
            Check(G03ClubChecks.HasButton(app,"REKABET MESAJI"),"Living phone exposes actual rivalry conversation");Capture(app,"phone-rival");
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;}
    }
}

