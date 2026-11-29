using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03MatchRoleChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static readonly List<MotionSample> motion=new List<MotionSample>();
        private static readonly ModernMatchRole[] roles={ModernMatchRole.Runner,ModernMatchRole.WallPasser,ModernMatchRole.Finisher};
        private static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/MatchRolesQA"));
        private static void Check(bool valid,string name){if(!valid)throw new Exception("Match roles: "+name);checks.Add(name);}
        public static List<string> Run(ModernApplication app)
        {
            checks.Clear();motion.Clear();Directory.CreateDirectory(Output);app.enabled=false;
            SelectionAndSaves();Trajectories();CareerWeighting();AuthoredFixtures();Coexistence();
            foreach(var role in roles)Contact(app,role);
            PreparationControls(app);RiskPlans(app);FixturePreparation(app);
            File.WriteAllText(Path.Combine(Output,"role-checks.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),motion=motion.ToArray()},true));
            return new List<string>(checks);
        }
        private static ModernMatch Fixture(ModernMatchRole role,string id="open-play",int chemistry=65)
        {
            var m=new ModernMatch();m.Profile.chemistry=chemistry;
            if(!m.SelectMatchRole(role)||!m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=WeatherKind.Sunny}))throw new Exception("Role fixture rejected: "+role+" / "+id);
            return m;
        }
        private static void SelectionAndSaves()
        {
            var m=new ModernMatch();
            Check(m.ActiveRole==ModernMatchRole.None&&m.SelectedRole==ModernMatchRole.None,"A legacy/new direct match starts with neutral additive role data");
            Check(!m.SelectMatchRole((ModernMatchRole)99)&&!m.SelectMatchRole((ModernMatchRole)(-1)),"Invalid enum selections are rejected");
            m.Paused=true;Check(!m.SelectMatchRole(ModernMatchRole.Runner),"Paused preparation cannot choose a role");m.Paused=false;
            string unchangedProfile=JsonUtility.ToJson(m.Profile);
            foreach(var role in roles)
            {
                Check(m.SelectMatchRole(role)&&m.SelectedRole==role&&m.ActiveRole==ModernMatchRole.None,"Home role is selected without activating match movement / "+role);
                Check(unchangedProfile==JsonUtility.ToJson(m.Profile),"Selecting a role does not grant attributes, currency or chemistry / "+role);
                var home=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(m.Capture())));
                Check(home.Phase==ModernPhase.Home&&home.SelectedRole==role&&home.ActiveRole==ModernMatchRole.None,"Home role survives actual JSON roundtrip / "+role);
            }
            Check(m.Start()&&m.ActiveRole==ModernMatchRole.Finisher,"Start freezes the actually selected role");
            Check(!m.SelectMatchRole(ModernMatchRole.Runner)&&m.ActiveRole==ModernMatchRole.Finisher,"Live match role cannot be switched");
            var legacy=new ModernMatch().Capture();legacy.roleVersion=legacy.selectedRole=legacy.activeRole=0;
            var old=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(legacy)));
            Check(old.SelectedRole==ModernMatchRole.None&&old.ActiveRole==ModernMatchRole.None&&old.Start(),"Old saves without role fields remain playable with neutral behavior");
            var bad=m.Capture();bad.activeRole=99;Check(!ModernMatch.Valid(bad),"Malformed active role is rejected before restore");
            bad=m.Capture();bad.activeRole=(int)ModernMatchRole.Runner;Check(!ModernMatch.Valid(bad),"Selected/active role mismatch in a live record is rejected");
            bad=m.Capture();bad.roleVersion=99;Check(!ModernMatch.Valid(bad),"Unknown role schema version is rejected");
            foreach(var role in roles)
            {
                var actual=Fixture(role);actual.Advance(.8);
                var restore=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(actual.Capture())));
                var fresh=Fixture(role);
                Check(restore.ActiveRole==role&&restore.SelectedRole==role&&restore.ScenarioId==actual.ScenarioId,"Restart retains the locked role and authored opportunity / "+role);
                Check(SameGeometry(restore,fresh),"Restart derives role geometry once from immutable content / "+role);
                var twice=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(restore.Capture())));
                Check(SameGeometry(twice,fresh),"Repeated restarts cannot compound role offsets / "+role);
                actual.Advance(40);Check(actual.Next()&&actual.Phase==ModernPhase.Summary,"Role fixture resolves and reaches summary / "+role);
                int coins=actual.Profile.coins;Check(actual.IsFixture&&actual.Finish()&&actual.Profile.coins==coins&&actual.ActiveRole==ModernMatchRole.None&&actual.SelectedRole==role,"Finishing a role fixture clears active role without granting league rewards / "+role);
                Check(!actual.Finish()&&actual.Profile.coins==coins,"Repeated fixture completion cannot grant a role reward / "+role);
            }
        }
        private static bool SameGeometry(ModernMatch a,ModernMatch b)=>Math.Abs(a.ReceiveX-b.ReceiveX)<1e-10&&Math.Abs(a.ReceiveZ-b.ReceiveZ)<1e-10&&Math.Abs(a.PlayerX-b.PlayerX)<1e-10&&Math.Abs(a.PlayerZ-b.PlayerZ)<1e-10&&Math.Abs(a.TeammateX-b.TeammateX)<1e-10&&Math.Abs(a.TeammateZ-b.TeammateZ)<1e-10;
        private static MotionSample Sample(ModernMatch m,string tag)=>new MotionSample{role=m.ActiveRole.ToString(),tag=tag,scenario=m.ScenarioId,time=m.MotionTime,playerX=m.PlayerX,playerZ=m.PlayerZ,mateX=m.TeammateX,mateZ=m.TeammateZ,receiveX=m.ReceiveX,receiveZ=m.ReceiveZ};
        private static void Trajectories()
        {
            var states=new List<ModernMatch>();
            foreach(var role in roles)
            {
                var m=Fixture(role);motion.Add(Sample(m,"start"));m.Advance(.8);motion.Add(Sample(m,"receive-0.8"));states.Add(m);
                var thirty=Fixture(role);var sixty=Fixture(role);var fast=Fixture(role);
                for(int i=0;i<24;i++)thirty.Advance(1d/30);for(int i=0;i<48;i++)sixty.Advance(1d/60);for(int i=0;i<96;i++)fast.Advance(1d/120);
                Check(SameGeometry(thirty,sixty)&&SameGeometry(sixty,fast),"Actual player and supporting runs are identical at 30/60/120 fps / "+role);
                m.Advance(.8);Check(m.FirstTouch(0),"Role player reaches a legal first-touch window / "+role);m.Advance(.16);motion.Add(Sample(m,"aim-1.76"));
                Check(m.CanPass&&m.SelectPass(true),"Role changes support without removing a legal open-play pass / "+role);
                double pullY=.23,pullX=(m.BallX-m.TeammateX)*pullY*(1-m.BallZ)/(1.35*Math.Max(.05,m.AimDepth-m.BallZ));
                Check(m.Fire(pullX,pullY)&&m.Strike(0,.1),"Role-specific support can launch a real pass / "+role);m.Advance(.45);motion.Add(Sample(m,"after-pass-0.45"));
            }
            for(int i=0;i<states.Count;i++)for(int j=i+1;j<states.Count;j++)
            {
                Check(Math.Abs(states[i].ReceiveZ-states[j].ReceiveZ)>.01,"Same authored fixture gives distinct actual receiving depth / "+roles[i]+" vs "+roles[j]);
                var a=motion.Find(s=>s.role==roles[i].ToString()&&s.tag=="receive-0.8");var b=motion.Find(s=>s.role==roles[j].ToString()&&s.tag=="receive-0.8");
                Check(Math.Abs(a.playerX-b.playerX)+Math.Abs(a.playerZ-b.playerZ)>.025&&Math.Abs(a.mateX-b.mateX)+Math.Abs(a.mateZ-b.mateZ)>.025,"Actual player and mate trajectories differ rather than labels only / "+roles[i]+" vs "+roles[j]);
            }
        }
        private static void CareerWeighting()
        {
            var schedules=new List<string>();
            foreach(var role in roles)
            {
                var ids=new List<string>();
                for(int week=0;week<8;week++)
                {
                    var a=new ModernMatch();a.Profile.matches=week;a.SelectMatchRole(role);a.Start();
                    var b=new ModernMatch();b.Profile.matches=week;b.SelectMatchRole(role);b.Start();
                    Check(a.ScenarioId==b.ScenarioId&&ModernScenarioCatalog.Find(a.ScenarioId,1)!=null,"Role schedule is repeatable and uses real catalog content / "+role+" week "+week);
                    ids.Add(a.ScenarioId);
                }
                schedules.Add(String.Join(",",ids));
            }
            Check(schedules[0]!=schedules[1]&&schedules[1]!=schedules[2]&&schedules[0]!=schedules[2],"A season's actual authored opportunities vary by the selected role");
            foreach(bool expansion in new[]{false,true})for(int week=0;week<16;week++)
            {
                var baseline=new ModernMatch();baseline.Profile.matches=week;if(expansion)ModernExpansionCareer.Activate(baseline.Profile);baseline.Start();
                foreach(var role in roles)
                {
                    var actual=new ModernMatch();actual.Profile.matches=week;if(expansion)ModernExpansionCareer.Activate(actual.Profile);actual.SelectMatchRole(role);actual.Start();
                    Check(actual.OpponentGoals==baseline.OpponentGoals&&actual.TeamHomeScore==baseline.TeamHomeScore&&actual.Weather==baseline.Weather&&actual.Reward==baseline.Reward,"Role weighting cannot change starting score, weather or reward formula / "+role+" week "+week+" expansion "+expansion);
                }
            }
        }
        private static void AuthoredFixtures()
        {
            foreach(string id in new[]{"set-penalty","set-free-kick","set-corner","free-kick","directional-tackle"})
            {
                if(ModernScenarioCatalog.Find(id,1)==null)continue;
                var neutral=Fixture(ModernMatchRole.None,id);
                foreach(var role in roles)
                {
                    var actual=Fixture(role,id);
                    Check(actual.ScenarioId==id&&SameGeometry(actual,neutral)&&!actual.RoleAffectsCurrentOpportunity,"Authored stationary/defense fixture keeps exact scenario and geometry / "+id+" / "+role);
                }
            }
            foreach(var role in roles)
            {
                var m=Fixture(role,"keeper-rush");Check(m.ScenarioId=="keeper-rush"&&m.RoleAffectsCurrentOpportunity,"Eligible cup-like fixed content keeps its ID while using the selected runs / "+role);
                var owner=new ModernMatch().Profile;ModernExpansionCareer.Activate(owner);owner.chemistry=65;
                Check(ModernExpansionCareer.EnterTournament(owner,0),"Real cup can be entered for role proof / "+role);
                var original=ModernExpansionCareer.Fixture(owner);var cup=ModernExpansionCareer.CreateTournamentMatch(owner,role);
                Check(cup!=null&&cup.IsFixture&&cup.ActiveRole==role&&cup.ScenarioId==original.Id&&cup.ActiveFixture.SingleOpportunity,"Real cup factory applies role without replacing its fixed single opportunity / "+role);
            }
        }
        private static void Coexistence()
        {
            foreach(var role in roles)
            {
                var low=Fixture(role,"open-play",30);var high=Fixture(role,"open-play",70);
                Check(!low.Duo&&high.Duo,"Personal role does not grant duo chemistry automatically / "+role);
                foreach(int plan in new[]{1,2})
                {
                    var baseline=new ModernMatch();ModernExpansionCareer.Activate(baseline.Profile);baseline.Profile.matchPlan=plan;baseline.Profile.planChosenMatch=baseline.Profile.matches;baseline.Start();
                    var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);m.Profile.matchPlan=plan;m.Profile.planChosenMatch=m.Profile.matches;m.SelectMatchRole(role);m.Start();
                    Check(m.ScenarioId==baseline.ScenarioId&&m.Profile.matchPlan==plan,"Explicit team risk/hold plan retains its content priority / "+role+" / "+plan);
                }
            }
        }
        private static void Prepare(ModernApplication app){app.Render();Canvas.ForceUpdateCanvases();if(app.Pitch)app.Pitch.Prepare3D();}
        private static void Contact(ModernApplication app,ModernMatchRole role)
        {
            var m=Fixture(role);app.SetFixture(m);Prepare(app);m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);Prepare(app);
            Check(m.Fire(.05,.23)&&m.Strike(-.3,-.25),"Role attack enters actual shot windup / "+role);
            int samples=0;
            for(int i=0;i<38;i++)
            {
                m.Advance(ModernMatch.Step);Prepare(app);
                if(m.Phase==ModernPhase.Kick&&m.Time>=.28||m.Phase==ModernPhase.Flight&&m.Time<.001)
                {
                    var stadium=app.Pitch.Stadium;float gap=Vector3.Distance(stadium.Player.KickContactPoint,stadium.Ball.position);
                    Check(gap>=.035f&&gap<=ModernStadium3D.BallRadius+.08f,"Actual rig toe reaches the physical ball at release / "+role+" / "+m.Time+" / "+gap);samples++;
                }
            }
            Check(samples>0,"Contact proof samples an actual release instant / "+role);
        }
        private static Button RoleButton(ModernApplication app,ModernMatchRole role)
        {
            string name=ModernMatchRoles.Name(role);
            foreach(var button in app.GetComponentsInChildren<Button>())foreach(var text in button.GetComponentsInChildren<Text>())if(text.text.Contains(name))return button;
            throw new Exception("Role choice control missing / "+name);
        }
        private static void ScrollIntoView(ModernApplication app,Button button)
        {
            Canvas.ForceUpdateCanvases();var scroll=app.PreparationScroll;if(!scroll)return;
            if(!button.transform.IsChildOf(scroll.content))return;
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,button.transform);
            var p=scroll.content.anchoredPosition;p.y+=scroll.viewport.rect.center.y-bounds.center.y;p.y=Mathf.Clamp(p.y,0,Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height));scroll.content.anchoredPosition=p;Canvas.ForceUpdateCanvases();
        }
        private static void ActualClick(ModernApplication app,Button button)
        {
            ScrollIntoView(app,button);foreach(var fade in app.GetComponentsInChildren<ModernPanelFade>())fade.Advance(1);Canvas.ForceUpdateCanvases();Camera.main.Render();
            var rect=(RectTransform)button.transform;var evt=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(Camera.main,rect.TransformPoint(rect.rect.center)),pointerId=-1,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(evt,hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Visible control is reachable through its actual raycast / "+button.name);
            ExecuteEvents.Execute(button.gameObject,evt,ExecuteEvents.pointerClickHandler);
        }
        private static void PreparationControls(ModernApplication app)
        {
            var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;
            var oldTarget=camera.targetTexture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldPlane=canvas.planeDistance,oldScale=canvas.scaleFactor;bool oldScaler=scaler.enabled;int mask=camera.cullingMask;
            var target=new RenderTexture(360,640,24,RenderTextureFormat.ARGB32);var originalFonts=new Dictionary<Text,int>();
            try
            {
                target.Create();camera.targetTexture=target;camera.cullingMask=-1;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.enabled=false;canvas.scaleFactor=Mathf.Sqrt(360f/430*640f/860);
                foreach(bool enlarged in new[]{false,true})
                {
                    var m=new ModernMatch();m.Profile.chemistry=65;app.SetFixture(m);string untouched=JsonUtility.ToJson(m.Capture());app.BeginMatchPreparation();
                    Check(app.PreparationRoleSelectionAvailable,"League preparation offers three role choices / text "+enlarged);
                    foreach(var role in roles)
                    {
                        var button=RoleButton(app,role);ActualClick(app,button);
                        Check(app.PendingMatchRole==role&&m.SelectedRole==ModernMatchRole.None&&m.ActiveRole==ModernMatchRole.None,"Actual role button changes only pending preparation / "+role+" / text "+enlarged);
                        var preparationModal=(RectTransform)typeof(ModernApplication).GetField("modal",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app);
                        foreach(var label in preparationModal.GetComponentsInChildren<Text>())if(enlarged){if(!originalFonts.ContainsKey(label))originalFonts[label]=label.fontSize;label.fontSize=Mathf.CeilToInt(originalFonts[label]*1.3f);}
                        Canvas.ForceUpdateCanvases();ScrollIntoView(app,RoleButton(app,role));
                        G03ClubChecks.Capture(app,"match-role-"+role+"-text"+(enlarged?130:100),360,640,false,Check);
                    }
                    ActualClick(app,G03ClubChecks.Find(app,"GERİ"));
                    Check(app.PreparationContext==null&&untouched==JsonUtility.ToJson(m.Capture()),"Cancelling role preparation leaves career and selected/active role untouched / text "+enlarged);
                }
                var selected=new ModernMatch();app.SetFixture(selected);app.BeginMatchPreparation();ActualClick(app,RoleButton(app,ModernMatchRole.Runner));
                ActualClick(app,G03ClubChecks.Find(app,"SAHAYA ÇIK"));
                Check(app.MatchTransitionActive&&selected.Phase==ModernPhase.Home&&selected.Time==0,"Role starts through the shared transition without consuming football time");
                Check(!app.SelectPreparationRole(ModernMatchRole.Finisher)&&app.PendingMatchRole==ModernMatchRole.Runner,"Transition locks its pending role against later callbacks");
                app.SkipMatchTransition();Check(selected.ActiveRole==ModernMatchRole.Runner&&selected.Phase==ModernPhase.Receive,"Real kickoff receives the role selected in preparation");
            }
            finally
            {
                foreach(var pair in originalFonts)if(pair.Key)pair.Key.fontSize=pair.Value;
                camera.targetTexture=oldTarget;camera.cullingMask=mask;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldPlane;canvas.scaleFactor=oldScale;scaler.enabled=oldScaler;target.Release();UnityEngine.Object.DestroyImmediate(target);
            }
        }
        private static void RiskPlans(ModernApplication app)
        {
            string[] plans={"DENGELİ","RİSK AL","OYUNU TUT"};
            for(int i=0;i<plans.Length;i++)
            {
                var m=new ModernMatch();ModernExpansionCareer.Activate(m.Profile);app.SetFixture(m);app.BeginMatchPreparation();
                Button button=null;foreach(var candidate in app.GetComponentsInChildren<Button>())foreach(var text in candidate.GetComponentsInChildren<Text>())if(text.text.Contains(plans[i]))button=candidate;
                Check(button!=null,"Existing team plan control is present / "+plans[i]);ScrollIntoView(app,button);G03ClubChecks.Click(app,button.name);
                Check(m.Profile.matchPlan==i&&m.Profile.planChosenMatch==m.Profile.matches,"Existing team plan remains separately reachable and actionable / "+plans[i]);app.CancelMatchPreparation();
            }
        }
        public static List<string> RunMaskPolicy(ModernApplication app)
        {
            checks.Clear();app.SetFixture(new ModernMatch());Canvas.ForceUpdateCanvases();
            var safe=(RectTransform)typeof(ModernApplication).GetField("safe",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app);
            var viewport=new GameObject("QA mask policy viewport",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();viewport.SetParent(safe,false);viewport.anchorMin=viewport.anchorMax=new Vector2(.5f,.5f);viewport.sizeDelta=new Vector2(100,100);
            var child=new GameObject("QA masked control",typeof(RectTransform)).GetComponent<RectTransform>();child.SetParent(viewport,false);child.anchorMin=child.anchorMax=new Vector2(.5f,.5f);child.sizeDelta=new Vector2(50,50);
            try
            {
                child.anchoredPosition=new Vector2(safe.rect.width+100,0);Canvas.ForceUpdateCanvases();var clipped=G03ClubChecks.VisibleSafeRect(child,safe);
                Check(clipped.width==0&&clipped.height==0,"A legitimately clipped offscreen scroll child has no visible unsafe area");
                viewport.GetComponent<RectMask2D>().enabled=false;var outside=G03ClubChecks.VisibleSafeRect(child,safe);
                Check(outside.width>0&&!safe.rect.Overlaps(outside),"An unmasked offscreen control remains detectable rather than blanket-exempt");
                viewport.GetComponent<RectMask2D>().enabled=true;child.anchoredPosition=Vector2.zero;viewport.anchoredPosition=new Vector2(safe.rect.width+100,0);Canvas.ForceUpdateCanvases();outside=G03ClubChecks.VisibleSafeRect(child,safe);
                Check(outside.width>0&&!safe.rect.Overlaps(outside),"A visible masked viewport outside the safe area remains detectable");
            }
            finally{UnityEngine.Object.DestroyImmediate(viewport.gameObject);}
            return new List<string>(checks);
        }
        public static List<string> RunEndings()
        {
            checks.Clear();
            foreach(var role in roles)
            {
                var career=new ModernMatch();career.SelectMatchRole(role);career.Start();
                for(int moment=0;moment<3;moment++)
                {
                    Check(career.ActiveRole==role&&!career.SelectMatchRole(ModernMatchRole.None),"Role stays locked through the actual three-moment career / "+role+" / "+moment);
                    if(moment==2)Check(career.Phase==ModernPhase.Defend&&!career.RoleAffectsCurrentOpportunity,"Third defensive moment preserves its fixed defensive geometry / "+role);
                    career.Advance(40);Check(career.Phase==ModernPhase.Result&&career.Next(),"Actual career opportunity resolves and advances / "+role+" / "+moment);
                }
                Check(career.Phase==ModernPhase.Summary&&career.ActiveRole==role,"Actual league summary retains the role played / "+role);
                int coins=career.Profile.coins,reward=career.Reward;Check(career.Finish()&&career.Profile.coins==coins+reward,"Role league result commits only its normal actual reward / "+role);
                var restored=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(career.Capture())));
                Check(restored.ActiveRole==ModernMatchRole.None&&restored.SelectedRole==role&&restored.Profile.coins==coins+reward&&!restored.Finish(),"Finished career reload keeps role preference without repeating reward / "+role);
                Check(restored.Start()&&restored.ActiveRole==role,"A new league match can reuse the remembered role preference / "+role);
            }
            return new List<string>(checks);
        }
        private static void FixturePreparation(ModernApplication app)
        {
            var owner=new ModernMatch();ModernExpansionCareer.Activate(owner.Profile);ModernExpansionCareer.EnterTournament(owner.Profile,0);app.SetFixture(owner);
            int coins=owner.Profile.coins,week=owner.Profile.matches;
            app.StartTournamentMatch();Check(app.PreparationRoleSelectionAvailable&&app.PreparationContext.Mode=="KUPA","Actual cup route offers personal roles separately from league preparation");
            ScrollIntoView(app,RoleButton(app,ModernMatchRole.WallPasser));G03ClubChecks.Click(app,RoleButton(app,ModernMatchRole.WallPasser).name);
            G03ClubChecks.EnterPreparedMatch(app);
            Check(app.Match.IsFixture&&app.Match.ActiveRole==ModernMatchRole.WallPasser&&app.Match.ActiveFixture.SingleOpportunity,"Actual cup kickoff carries the selected role to its isolated single opportunity");
            Check(owner.Profile.coins==coins&&owner.Profile.matches==week,"Cup role selection cannot advance the league owner or grant coins");
            var practice=new ModernMatch();app.SetFixture(practice);
            var definition=new ModernChallenge("practice-role-fixed","SABİT ANTRENMAN","Sabit pozisyon korunur.","keeper-rush",7,WeatherKind.Sunny,"",true);
            Check(app.StartStandalone(definition,true)&&!app.PreparationRoleSelectionAvailable&&!app.SelectPreparationRole(ModernMatchRole.Runner),"Authored practice preparation explicitly rejects role replacement");
            G03ClubChecks.EnterPreparedMatch(app);
            Check(app.Match.IsFixture&&app.Match.ScenarioId=="keeper-rush"&&app.Match.ActiveRole==ModernMatchRole.None,"Actual fixed practice kickoff remains neutral and preserves the authored scenario");
        }
        [Serializable]private sealed class MotionSample{public string role,tag,scenario;public double time,playerX,playerZ,mateX,mateZ,receiveX,receiveZ;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc;public string[] checks;public MotionSample[] motion;}
    }
}
