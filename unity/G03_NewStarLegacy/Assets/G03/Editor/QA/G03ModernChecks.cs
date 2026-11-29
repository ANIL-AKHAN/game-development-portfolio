using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    [InitializeOnLoad]
    public static class G03ModernChecks
    {
        private const string Key="G03.Modern.QA";
        private static double started;
        private static readonly List<string> passed=new List<string>();
        private static string Root { get { return Path.GetFullPath(Path.Combine(Application.dataPath,"..")); } }
        static G03ModernChecks(){if(SessionState.GetBool(Key,false))Attach();}
        private static void Check(bool ok,string name){if(!ok)throw new Exception("G03 modern check failed: "+name);passed.Add(name);}
        public static void Core()
        {
            passed.Clear();
            var m=new ModernMatch();Check(m.Message(true)&&m.Profile.chemistry==62,"Message unlocks chemistry 60 duo threshold");
            Check(!m.Message(true)&&m.Profile.chemistry==62,"Same message cannot reward twice");
            Check(m.Start()&&m.Duo,"Duo fixed at match start");
            m.Advance(1.6);m.FirstTouch(.2);m.Advance(.16);Check(m.TouchQuality>.98&&m.BallX>.19,"Timed first touch completes a physical lateral control");
            Check(!m.Fire(0,-.2)&&!m.Fire(0,0),"Invalid/backward gesture cannot fire");
            Check(m.Fire(-.07,.23)&&m.Phase==ModernPhase.Contact,"Valid pull enters separate ball contact stage");
            Check(m.Strike(0,0)&&m.Phase==ModernPhase.Kick,"Center contact starts shot windup");
            var alternate=new ModernMatch(new ModernProfile{chemistry=62,trust=52});alternate.Start();alternate.Advance(1.6);alternate.FirstTouch(.2);alternate.Advance(.16);alternate.Fire(.07,.23);alternate.Strike(0,0);
            m.Advance(.40);alternate.Advance(.40);Check(Math.Abs(m.KeeperX-alternate.KeeperX)<1e-8,"Keeper preparation cannot read opposite aim before flight reaction delay");
            m.Advance(4);Check(m.Phase==ModernPhase.Result,"Shot resolves once");
            int goals=m.Goals;m.Advance(10);Check(m.Goals==goals,"Resolved shot cannot score twice");
            m.Next();Check(m.Phase==ModernPhase.Receive&&m.Duo,"Second opportunity retains duo");
            m.Advance(3);Check(m.Phase==ModernPhase.Aim&&m.TouchQuality==.4,"No gesture receives safe automatic first touch");
            Check(m.CanPass,"Duo second opportunity offers a player-controlled pass");
            m.Advance(16);m.Next();Check(m.Phase==ModernPhase.Defend,"Third highlight is defense");
            m.Advance(1.65);m.Intercept();Check(m.Defended&&m.OpponentGoals==1,"Timed intercept preserves score");
            m.Next();int coins=m.Profile.coins;int reward=m.Reward;Check(m.Finish()&&!m.Finish()&&m.Profile.coins==coins+reward,"Match reward commits exactly once");
            Check(m.Weather==WeatherKind.Rain,"Completed match advances weather");
            for(int w=0;w<4;w++)
            {
                var shot=CreateShot(w,60);Check(shot.Weather==(WeatherKind)w,"Weather schedule "+w);
                var unfinished=shot.Capture();
                Check(shot.Phase==ModernPhase.Kick,"Restart fixture captures a shot before physical resolution "+w);
                var resumed=ModernMatch.Restore(unfinished);Check(resumed.Weather==shot.Weather&&resumed.Phase==ModernPhase.Receive,"Restart replays uncommitted shot with same weather "+w);
                double k=shot.KeeperX;shot.Advance(.5);Check(Math.Abs(shot.KeeperX-k)<=shot.KeeperSpeed*.5+1e-6,"Keeper speed bound "+w);
                var baseline=CreateShot(w,30);var fast=CreateShot(w,120);
                for(int i=0;i<120;i++)baseline.Advance(1.0/30);
                for(int i=0;i<480;i++)fast.Advance(1.0/120);
                Check(baseline.Result==fast.Result&&baseline.Goals==fast.Goals&&Math.Abs(baseline.BallX-fast.BallX)<1e-8,"30/120 fps outcome equivalence "+w);
            }
            var paused=new ModernMatch();paused.Start();paused.Paused=true;paused.Advance(5);Check(paused.Time==0&&!paused.FirstTouch(.1),"Pause blocks simulation and gestures");
            var coarse=new ModernMatch();coarse.Start();coarse.Advance(20);
            var fine=new ModernMatch();fine.Start();for(int i=0;i<2400;i++)fine.Advance(1.0/120);
            Check(coarse.Phase==ModernPhase.Result&&coarse.Result==fine.Result,"Automatic receive preserves elapsed time across phase transition");
            var store=new ModernStore(Path.Combine(Root,"Library/G03QA/modern-store-"+Guid.NewGuid().ToString("N")));
            Check(store.Save(m)&&store.Load().Profile.matches==m.Profile.matches,"Modern profile JSON round trip");
            LegacySocialSave();
            var corrupt=m.Capture();corrupt.weather=9;Check(!ModernMatch.Valid(corrupt),"Invalid weather rejected");
            foreach(var name in G03GameplayChecks.Run())Check(true,name);
            foreach(var name in G03SocialShotChecks.Run())Check(true,name);
            foreach(var name in G03ModulesCoreChecks.Run())Check(true,name);
            foreach(var name in G03CareerModuleChecks.Run())Check(true,name);
            File.WriteAllText(Path.Combine(Root,"Tools/modern-core-results.json"),JsonUtility.ToJson(new CheckResult{success=true,checks=passed.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o")},true));
            Debug.Log("G03 modern core PASS: "+passed.Count);
        }
        private static ModernMatch CreateShot(int weather,int fps)
        {
            var s=new ModernMatch(new ModernProfile{matches=weather});s.Start();
            for(int i=0;i<fps*2;i++)s.Advance(1.0/fps);
            s.FirstTouch(.12);s.Advance(.16);s.Fire(-.065,.23);s.Strike(0,0);return s;
        }
        private static void LegacySocialSave()
        {
            // Serialize the actual old schema, not a new record with only selected fields removed.
            string payload=JsonUtility.ToJson(new LegacyRecord());
            string hash;
            using(var sha=System.Security.Cryptography.SHA256.Create())
                hash=Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            string directory=Path.Combine(Root,"Library/G03QA/legacy-social-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"g03-modern-career-v2.json"),JsonUtility.ToJson(new SaveEnvelope{payload=payload,hash=hash}),System.Text.Encoding.UTF8);
            var store=new ModernStore(directory);var loaded=store.Load();
            Check(!payload.Contains("lastSocialMatch")&&!payload.Contains("contentVersion")&&!payload.Contains("schemaVersion")&&loaded.Profile.coins==321&&loaded.Profile.trust==63&&loaded.Profile.followers==137&&loaded.Profile.lastSocialMatch==-1&&loaded.Profile.socialChoice==0&&loaded.CanPostSocial&&loaded.Profile.cosmeticMask==7&&loaded.Profile.contentVersion==1&&loaded.Profile.storyChosenWeek==-1,
                "Raw legacy v2 JSON without module fields retains progress and initializes social story and cosmetic data");
            bool posted=loaded.PostSocial(true)&&store.Save(loaded);var reloaded=store.Load();
            Check(posted&&reloaded.Profile.socialChoice==1&&reloaded.Profile.lastSocialMatch==0&&reloaded.Profile.followers==162&&!reloaded.CanPostSocial,
                "Migrated career preserves a new social post lock through JSON save and reload");
            payload=JsonUtility.ToJson(new LegacyRecord{profile=new LegacyProfile{matches=3,goals=2,lastMessageMatch=2}});
            using(var sha=System.Security.Cryptography.SHA256.Create())
                hash=Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            directory=Path.Combine(Root,"Library/G03QA/legacy-season-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"g03-modern-career-v2.json"),JsonUtility.ToJson(new SaveEnvelope{payload=payload,hash=hash}),System.Text.Encoding.UTF8);
            loaded=new ModernStore(directory).Load();
            Check(!payload.Contains("seasonStartMatch")&&loaded.Profile.matches==3&&loaded.Profile.goals==2&&loaded.Profile.coins==321&&loaded.Profile.seasonStartMatch==3&&ModernCareer.Played(loaded.Profile)==0&&ModernCareer.Week(loaded.Profile)==1&&ModernCareer.LastMatchSummary(loaded.Profile)=="Kariyerin korundu. Yeni maç seni bekliyor.",
                "Raw three-match legacy career starts a full new season without losing history or inventing a last-match score");
        }
        public static void RunVisual()
        {
            G03FootballerImporter.Prepare();
            G03ProAssets.Prepare();
            Core();EditorSceneManager.OpenScene("Assets/G03/Scenes/G03ModernDemo.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;Attach();
        }
        public static void RunKeeperDiagnostic(){SessionState.SetBool("G03.Modern.KeeperDiagnostic",true);RunVisual();}
        public static void RunPhoneVisual(){SessionState.SetBool("G03.Modern.PhoneOnly",true);RunVisual();}
        public static void RunPolishVisual(){SessionState.SetBool("G03.Modern.PolishOnly",true);RunVisual();}
        public static void RunDepthVisual(){SessionState.SetBool("G03.Modern.DepthOnly",true);RunVisual();}
        public static void RunExpansionVisual()
        {
            Core();EditorSceneManager.OpenScene("Assets/G03/Scenes/G03ModernDemo.unity");
            SessionState.SetBool("G03.Modern.ExpansionOnly",true);SessionState.SetBool(Key,true);
            EditorApplication.isPlaying=true;Attach();
        }
        public static void RunStationaryPresentation(){SessionState.SetBool("G03.Modern.StationaryOnly",true);RunExpansionVisual();}
        public static void RunVisualFlow(){SessionState.SetBool("G03.Modern.VisualFlowOnly",true);RunVisual();}
        public static void RunFlowRegression(){SessionState.SetBool("G03.Modern.VisualFlowRegression",true);RunVisual();}
        public static void RunFinalPresentation(){SessionState.SetBool("G03.Modern.FinalPresentation",true);RunVisual();}
        private static void Attach(){started=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            var app=UnityEngine.Object.FindAnyObjectByType<ModernApplication>();
            if(!app&&EditorApplication.timeSinceStartup-started<60)return;
            EditorApplication.update-=Tick;SessionState.SetBool(Key,false);
            try
            {
                if(!app)throw new Exception("Modern runtime bootstrap missing");
                if(SessionState.GetBool("G03.Modern.KeeperDiagnostic",false))
                {SessionState.SetBool("G03.Modern.KeeperDiagnostic",false);G03BRebuildChecks.DebugKeeper(app);EditorApplication.Exit(0);return;}
                var storeField=typeof(ModernApplication).GetField("<Store>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                storeField.SetValue(app,new ModernStore(Path.Combine(Root,"Library/G03QA/modern-ui-"+Guid.NewGuid().ToString("N"))));
                if(SessionState.GetBool("G03.Modern.FinalPresentation",false))
                {SessionState.SetBool("G03.Modern.FinalPresentation",false);G03VisualFlowRegression.FinalPresentation(app);Debug.Log("G03 final presentation regression PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.VisualFlowRegression",false))
                {SessionState.SetBool("G03.Modern.VisualFlowRegression",false);G03VisualFlowRegression.Run(app);Debug.Log("G03 grouped visual flow regression PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.VisualFlowOnly",false))
                {SessionState.SetBool("G03.Modern.VisualFlowOnly",false);G03VisualFlowChecks.Run(app);Debug.Log("G03 visual flow Unity PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.StationaryOnly",false))
                {SessionState.SetBool("G03.Modern.StationaryOnly",false);SessionState.SetBool("G03.Modern.ExpansionOnly",false);G03ExpansionChecks.RunStationaryUI(app);EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.ExpansionOnly",false))
                {SessionState.SetBool("G03.Modern.ExpansionOnly",false);G03ExpansionChecks.Run(app);Debug.Log("G03 expansion Unity PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.DepthOnly",false))
                {SessionState.SetBool("G03.Modern.DepthOnly",false);G03DepthChecks.Run(app);Debug.Log("G03 Depth QA PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.PolishOnly",false))
                {SessionState.SetBool("G03.Modern.PolishOnly",false);G03PolishChecks.Run(app);Debug.Log("G03 Polish QA PASS");EditorApplication.Exit(0);return;}
                if(SessionState.GetBool("G03.Modern.PhoneOnly",false))
                {SessionState.SetBool("G03.Modern.PhoneOnly",false);G03PhoneChecks.Run(app);Debug.Log("G03 Phone QA PASS");EditorApplication.Exit(0);return;}
                G03Pro3DChecks.Run(app);
                G03BRebuildChecks.Run(app);
                for(int w=0;w<4;w++)
                {
                    var fixture=new ModernMatch(new ModernProfile{matches=w});fixture.Paused=true;app.SetFixture(fixture);
                    Capture(app,"home-"+(WeatherKind)w,430,860);
                    fixture.Paused=false;fixture.Start();fixture.Advance(1.3);fixture.Paused=true;app.Render();
                    Capture(app,"pitch-"+(WeatherKind)w,430,860);
                    if(w==1)Capture(app,"pitch-small",360,640);
                }
                var sample=new ModernMatch();sample.Paused=true;app.SetFixture(sample,"Telefon");Capture(app,"phone",430,860);
                app.OpenPhoneApp("Chat");
                sample.Paused=false;
                ButtonClick(app,ModernStories.Current(sample.Profile).OptionA);Check(sample.Profile.chemistry==58&&sample.Profile.focus==52&&!ModernStories.CanChoose(sample.Profile),"Real UI story choice applies disclosed chemistry and focus once");Capture(app,"phone-answered",430,860);
                app.SwitchTab("Stil");ButtonClick(app,"Deplasman Forması");Check(sample.Profile.outfit==1,"Real wardrobe button changes cosmetic");Capture(app,"style",430,860);
                sample.Paused=false;sample.Start();sample.Advance(1.6);sample.FirstTouch(.1);sample.Advance(.16);app.SetFixture(sample);
                Capture(app,"aim",430,860);
                // Exercise the actual pointer handlers using the visual ball position.
                var pitch=app.Pitch;var persistentPitch=pitch;pitch.VisualTime=2.75f;Canvas.ForceUpdateCanvases();
                Vector2 local=pitch.World(sample.BallX,sample.BallZ);
                Vector2 screen=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local));
                var evt=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=screen};
                pitch.OnPointerDown(evt);evt.position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local+new Vector2(-pitch.rectTransform.rect.width*.06f,-pitch.rectTransform.rect.width*.24f)));pitch.OnDrag(evt);pitch.OnPointerUp(evt);
                Check(sample.Phase==ModernPhase.Contact,"Real pitch drag selects aim then waits for ball contact");
                Check(app.Pitch==persistentPitch&&Mathf.Abs(app.Pitch.VisualTime-2.75f)<.0001f,"Aim to Contact preserves pitch instance and visual clock");
                sample.Paused=true;app.Render();Capture(app,"contact",430,860);Capture(app,"contact-small",360,640);
                sample.Paused=false;app.Render();pitch=app.Pitch;Canvas.ForceUpdateCanvases();
                ContactPreviewFrames(app);
                Vector2 contact=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(pitch.ContactCenter));
                Vector2 outsideContact=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(pitch.ContactCenter+new Vector2(pitch.ContactRadius*1.4f,0)));
                var strike=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=outsideContact};
                pitch.OnPointerDown(strike);pitch.OnPointerUp(strike);Check(sample.Phase==ModernPhase.Contact,"Tap outside contact ball cannot shoot");
                strike.position=contact;pitch.OnPointerDown(strike);
                var otherPointer=new PointerEventData(EventSystem.current){pointerId=3,button=PointerEventData.InputButton.Left,position=contact};
                pitch.OnPointerUp(otherPointer);Check(sample.Phase==ModernPhase.Contact,"Uncaptured pointer cannot release contact strike");
                pitch.OnPointerUp(strike);Check(sample.Phase==ModernPhase.Kick,"Real contact pointer handlers strike the ball");
                Check(app.Pitch==persistentPitch&&Mathf.Abs(app.Pitch.VisualTime-2.75f)<.0001f,"Contact to Kick preserves pitch instance and visual clock");
                sample.Paused=true;app.Render();Capture(app,"kick",430,860);
                sample.Paused=false;sample.Advance(.75);sample.Paused=true;app.Render();Capture(app,"flight",430,860);
                sample.Paused=false;sample.Advance(3);sample.Paused=true;app.Render();Capture(app,"result",430,860);
                sample.Paused=false;sample.Next();sample.Advance(1.6);sample.FirstTouch(0);sample.Advance(.16);app.Render();
                ButtonClick(app,"PAS");Check(sample.PassSelected&&sample.CanPass,"Second opportunity lets player choose Efe pass");
                double ratio=(sample.BallX-sample.TeammateX)*(1-sample.BallZ)/(1.35*(sample.AimDepth-sample.BallZ));
                double pullY=.23/Math.Sqrt(1+ratio*ratio),pullX=ratio*pullY;
                Pull(app.Pitch,sample,pullX,pullY);Check(sample.Phase==ModernPhase.Contact,"Real pass drag also requires separate ball contact");
                pitch=app.Pitch;Canvas.ForceUpdateCanvases();
                contact=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(pitch.ContactCenter));
                var passStrike=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=contact};
                pitch.OnPointerDown(passStrike);pitch.OnPointerUp(passStrike);Check(sample.Phase==ModernPhase.Kick,"Contact pointer launches chosen pass");
                sample.Advance(.45);sample.Paused=true;app.Render();Capture(app,"pass-flight",430,860);sample.Paused=false;
                for(int i=0;i<360&&sample.Phase!=ModernPhase.ReturnPass&&sample.Phase!=ModernPhase.Result;i++)sample.Advance(1.0/120);
                Check(sample.Phase==ModernPhase.ReturnPass,"Aimed pass physically reaches Efe and triggers return");
                sample.Paused=true;app.Render();Capture(app,"duo",430,860);sample.Paused=false;
                for(int i=0;i<360&&sample.Phase!=ModernPhase.Aim&&sample.Phase!=ModernPhase.Result;i++)sample.Advance(1.0/120);
                Check(sample.Phase==ModernPhase.Aim&&sample.PassCompleted,"Duo return restores player-controlled shooting");
                sample.Paused=true;app.Render();Capture(app,"duo-completed",430,860);
                sample.Paused=false;sample.Advance(20);sample.Next();sample.Advance(1.65);sample.Intercept();sample.Next();sample.Paused=true;app.Render();Capture(app,"summary",430,860);
                ButtonClick(app,"TELEFONA DÖN");Check(sample.Phase==ModernPhase.Home&&sample.Weather==WeatherKind.Rain&&app.Tab=="Telefon","UI summary commits once and opens phone while next weather advances");
                PointerPhaseRace(app);
                MovementFrames(app);
                KeeperSaveFrames(app);
                G03ClubChecks.Run(app);
                G03ModulesUIChecks.Run(app);
                G03PhoneChecks.Run(app);
                G03PolishChecks.Run(app);
                G03DepthChecks.Run(app);
                G03ExpansionChecks.Run(app);
                G03VisualFlowChecks.Run(app);
                File.WriteAllText(Path.Combine(Root,"Tools/modern-unity-results.json"),JsonUtility.ToJson(new CheckResult{success=true,checks=passed.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o")},true));
                Debug.Log("G03 modern Unity PASS");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(Root,"Tools/modern-unity-results.json"),JsonUtility.ToJson(new CheckResult{success=false,checks=new[]{e.ToString()},timestampUtc=DateTime.UtcNow.ToString("o")},true));EditorApplication.Exit(1);}
        }
        private static void ButtonClick(ModernApplication app,string prefix)
        {
            foreach(var button in app.GetComponentsInChildren<Button>())
            {var text=button.GetComponentInChildren<Text>();if(text&&text.text.StartsWith(prefix)){button.onClick.Invoke();return;}}
            throw new Exception("Missing button: "+prefix);
        }
        private static void Pull(ModernPitch pitch,ModernMatch match,double x,double y)
        {
            Canvas.ForceUpdateCanvases();Vector2 origin=pitch.World(match.BallX,match.BallZ);
            Vector2 start=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(origin));
            Vector2 end=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(origin+new Vector2((float)x,-(float)y)*pitch.rectTransform.rect.width));
            var evt=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=start};
            pitch.OnPointerDown(evt);evt.position=end;pitch.OnDrag(evt);pitch.OnPointerUp(evt);
        }
        private static void ContactPreviewFrames(ModernApplication app)
        {
            var pitch=app.Pitch;float[] sides={.45f,-.45f};string[] names={"right","left"};
            for(int i=0;i<sides.Length;i++)
            {
                Canvas.ForceUpdateCanvases();Vector2 local=pitch.ContactCenter+new Vector2(sides[i],-.55f)*pitch.ContactRadius;
                var evt=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,
                    position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local))};
                pitch.OnPointerDown(evt);pitch.OnDrag(evt);
                Capture(app,"contact-curve-"+names[i],430,860);Capture(app,"contact-curve-"+names[i]+"-small",360,640);
                // End the held preview without releasing a strike into the model.
                pitch.OnEndDrag(evt);
            }
            Canvas.ForceUpdateCanvases();
        }
        private static void PointerPhaseRace(ModernApplication app)
        {
            var match=new ModernMatch();match.Start();match.Advance(1.3);app.SetFixture(match);
            var pitch=app.Pitch;Canvas.ForceUpdateCanvases();
            Vector2 local=pitch.World(match.BallX,match.BallZ);
            var evt=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,
                position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local))};
            pitch.OnPointerDown(evt);
            evt.position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local+new Vector2(-.06f,-.24f)*pitch.rectTransform.rect.width));
            pitch.OnDrag(evt);
            // A held receive gesture must not become a shot after automatic first touch.
            match.Advance(2);app.Render();pitch.OnPointerUp(evt);
            Check(app.Pitch==pitch&&match.Phase==ModernPhase.Aim&&!match.Controlling&&!pitch.Dragging,
                "Receive gesture released after automatic control cannot become an aim shot");
            Canvas.ForceUpdateCanvases();local=pitch.World(match.BallX,match.BallZ);
            evt.position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(local));
            pitch.OnPointerDown(evt);
            bool selected=match.Fire(-.06,.24);app.Render();Canvas.ForceUpdateCanvases();
            evt.position=RectTransformUtility.WorldToScreenPoint(null,pitch.rectTransform.TransformPoint(pitch.ContactCenter));
            pitch.OnPointerUp(evt);
            bool ignoredOldGesture=selected&&app.Pitch==pitch&&match.Phase==ModernPhase.Contact&&!pitch.Dragging;
            pitch.OnPointerDown(evt);pitch.OnPointerUp(evt);
            Check(ignoredOldGesture&&match.Phase==ModernPhase.Kick,
                "Entering contact requires a fresh pointer press rather than an inherited aim gesture");
        }
        private static void MovementFrames(ModernApplication app)
        {
            var match=new ModernMatch();match.Start();app.SetFixture(match);
            var pitch=app.Pitch;pitch.SendMessage("Update",SendMessageOptions.RequireReceiver);
            var frames=new List<MotionFrame>();bool retained=true;
            Action<string> frame=name=>
            {
                app.Render();retained&=app.Pitch==pitch;
                // Drive presentation once per sampled model step. No video or frame-rate claim.
                app.Pitch.SendMessage("Update",SendMessageOptions.RequireReceiver);
                Capture(app,"motion-"+name,430,860);
                frames.Add(new MotionFrame{name=name,phase=match.Phase.ToString(),motionTime=match.MotionTime,phaseTime=match.Time,
                    playerX=match.PlayerX,playerZ=match.PlayerZ,ballX=match.BallX,ballZ=match.BallZ,ballHeight=match.BallHeight});
            };
            match.Advance(.2);frame("receive-020");
            match.Advance(.4);frame("receive-060");
            match.Advance(.6);frame("receive-120");
            match.Advance(.4);match.FirstTouch(.1);match.Advance(.16);match.Fire(-.05,.22);match.Strike(0,-.35);
            frame("kick-000");match.Advance(.18);frame("kick-018");match.Advance(.12);frame("kick-030");
            match.Advance(.5);frame("flight-050");match.Advance(.25);frame("flight-075");
            Check(retained,"Motion evidence retains one pitch across receiving kicking and flight");
            File.WriteAllText(Path.Combine(Root,"Tools/modern-motion-results.json"),JsonUtility.ToJson(new MotionResults{success=retained,timestampUtc=DateTime.UtcNow.ToString("o"),frames=frames.ToArray()},true));
        }
        private static void KeeperSaveFrames(ModernApplication app)
        {
            var match=new ModernMatch();match.Start();match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);
            match.Fire(0,.23);match.Strike(0,0);match.Advance(5);
            Check(match.Phase==ModernPhase.Result&&match.Result.StartsWith("KURTARIŞ"),
                "Keeper pose evidence uses a physically resolved save");
            match.Paused=true;app.SetFixture(match);var pitch=app.Pitch;
            pitch.SendMessage("Update",SendMessageOptions.RequireReceiver);
            var poseTime=typeof(ModernPitch).GetField("resultPoseTime",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            // Sample presentation time only; keep the resolved match and ball coordinates unchanged.
            float[] times={0,.5f,1};string[] names={"000","050","100"};
            for(int i=0;i<times.Length;i++)
            {
                poseTime.SetValue(pitch,times[i]);pitch.SetVerticesDirty();
                Capture(app,"keeper-save-"+names[i],430,860);
            }
        }
        private static void Capture(ModernApplication app,string name,int width,int height)
        {
            var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldTarget=camera.targetTexture;int mask=camera.cullingMask;float scale=canvas.scaleFactor;bool enabled=scaler.enabled;
            Texture2D texture=null;
            try
            {
                target.Create();camera.targetTexture=target;camera.cullingMask=-1;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.enabled=false;canvas.scaleFactor=Mathf.Sqrt(width/430f*height/860f);
                foreach(var fade in app.GetComponentsInChildren<ModernPanelFade>())fade.Advance(1);Canvas.ForceUpdateCanvases();foreach(var view in app.GetComponentsInChildren<ModernPitch>())view.Prepare3D();foreach(var portrait in app.GetComponentsInChildren<ModernPortrait>())portrait.Prepare3D();foreach(var backdrop in app.GetComponentsInChildren<ModernClubBackdrop>())backdrop.Prepare3D();camera.Render();RenderTexture.active=target;texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(Root,"Tools/modern-"+name+".png"),texture.EncodeToPNG());
            }
            finally {RenderTexture.active=previous;canvas.renderMode=mode;canvas.worldCamera=oldCamera;camera.targetTexture=oldTarget;camera.cullingMask=mask;scaler.enabled=enabled;canvas.scaleFactor=scale;if(texture)UnityEngine.Object.DestroyImmediate(texture);target.Release();UnityEngine.Object.DestroyImmediate(target);}
        }
        [Serializable]private sealed class CheckResult{public bool success;public string timestampUtc;public string[] checks;}
        [Serializable]private sealed class SaveEnvelope{public string payload,hash;}
        [Serializable]private sealed class LegacyRecord
        {
            public int version=2,phase,position,homeGoals,awayGoals=1,weather;
            public string matchId="",result="";public bool duo,defended;
            public LegacyProfile profile=new LegacyProfile();
        }
        [Serializable]private sealed class LegacyProfile
        {
            public int version=2,matches,goals,coins=321,trust=63,chemistry=54,focus=50,followers=137,outfit,lastMessageMatch=-1;
            public string lastReward="";
        }
        [Serializable]private sealed class MotionFrame{public string name,phase;public double motionTime,phaseTime,playerX,playerZ,ballX,ballZ,ballHeight;}
        [Serializable]private sealed class MotionResults{public bool success;public string timestampUtc;public MotionFrame[] frames;}
    }
}


