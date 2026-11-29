using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    [InitializeOnLoad]
    public static partial class NavigationChecks
    {
        [Serializable] sealed class RulesReport
        {
            public bool success;
            public string editor,environment,generatedUtc,isolatedSave;
            public int cases,levels;
            public string[] checks,errors;
        }
        public static void RunRules()
        {
            var checks=new List<string>();var errors=new List<string>();
            var isolated=Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");
            if(string.IsNullOrWhiteSpace(isolated)||Path.GetFullPath(isolated)==Path.GetFullPath(Application.persistentDataPath))throw new InvalidOperationException("Navigation rules require an isolated QA path.");
            var cases=CaseCatalog.LoadAll().cases;
            void Check(bool value,string label){if(!value)throw new InvalidOperationException("FAIL: "+label);checks.Add(label);}
            void RejectRestore(CampaignProgressSave save,string label)
            {
                bool rejected=false;try{CampaignProgress.Restore(cases,JsonUtility.ToJson(save));}catch(FormatException){rejected=true;}Check(rejected,label);
            }
            CaseSession Win(CampaignProgress c){var session=new CaseSession(c.Current);session.Submit(c.Current.culpritId,"qa-win");Check(c.RecordOutcome(session),"Completed session registered: "+c.CurrentCaseId);return session;}
            void Lose(CampaignProgress c){var session=new CaseSession(c.Current);int i=0;foreach(var p in c.Current.suspects.Where(p=>p.id!=c.Current.culpritId).Take(2))session.Submit(p.id,"qa-wrong-"+(i++));Check(session.Outcome==CaseOutcome.Lost&&c.RecordOutcome(session),"Two wrong guesses register one loss: "+c.CurrentCaseId);}
            try
            {
                Check(cases.Length==100&&cases.Select(c=>c.level).Distinct().Count()==50,"100 variants map to 50 selectable levels");
                DemoCaseAccess.Reload();Check(DemoCaseAccess.AllLevelsOpen,"Shipped demo configuration opens all levels");
                for(int level=1;level<=50;level++)
                {
                    var c=new CampaignProgress(cases);string initial=c.Serialize();
                    Check(c.CanSelectLevel(level,true),"Demo level is accessible: "+level);
                    Check(c.CanSelectLevel(level,false)==(level==1),"Release-mode access follows earned progress: "+level);
                    var result=c.SelectLevel(level,true);
                    Check(result.ToString()==(level==1?"Resumed":"Started")&&c.CurrentLevel==level&&c.CurrentCaseId=="LN-"+level.ToString("00")+"-A","Selection enters the requested main case: "+level);
                    Check(c.HighestUnlockedLevel==1&&!c.IsComplete&&c.IsDemoVisit==(level>1),"Demo visit does not unlock or complete campaign: "+level);
                    if(level==1)Check(c.Serialize()==initial,"Selecting current active level is a no-op");
                    var restored=CampaignProgress.Restore(cases,c.Serialize());
                    Check(restored.Serialize()==c.Serialize(),"Campaign v2 round-trip preserves demo selection: "+level);
                    var v2=JsonUtility.FromJson<CampaignProgressSave>(c.Serialize());Check(v2.version==2,"Campaign save writes version2: "+level);
                }
                var invalid=new CampaignProgress(cases);string invalidBefore=invalid.Serialize();
                foreach(int level in new[]{-1,0,51,100})Check(!invalid.CanSelectLevel(level,true)&&invalid.SelectLevel(level,true).ToString()=="Rejected"&&invalid.Serialize()==invalidBefore,"Invalid level is rejected without mutation: "+level);
                Check(invalid.SelectLevel(50,false).ToString()=="Rejected"&&invalid.Serialize()==invalidBefore,"Locked selection preserves current state");
                Check(invalid.RestartCurrentCase(false)==CampaignAdvanceResult.Rejected&&invalid.Serialize()==invalidBefore,"Unconfirmed restart preserves current state");
                Check(invalid.RestartCurrentCase(true)==CampaignAdvanceResult.Advanced&&invalid.CurrentLevel==1,"Confirmed active restart selects a fresh current-case session target");

                var late=new CampaignProgress(cases);late.SelectLevel(50,true);Win(late);
                Check(late.Continue().ToString()=="LevelSelection"&&!late.IsComplete&&late.HighestUnlockedLevel==1,"Winning demo level50 alone returns level selection without awarding full completion");
                Check(late.HasSolvedLevel(50)&&!late.HasSolvedLevel(1),"Solved level history is specific to the played level");
                var solvedBefore=late.SolvedCaseIds;var playedBefore=late.PlayedCaseIds;
                late.SelectLevel(2,true);Check(solvedBefore.All(late.SolvedCaseIds.Contains)&&playedBefore.All(late.PlayedCaseIds.Contains)&&late.HighestUnlockedLevel==1,"Changing demo level preserves earned/played history and actual unlock cap");
                Lose(late);var failedBefore=late.FailedCaseIds;string lostCase=late.CurrentCaseId,lostCulprit=late.Current.culpritId;
                Check(late.RestartCurrentCase(true)==CampaignAdvanceResult.Advanced&&late.CurrentLevel==2&&late.CurrentCaseId!=lostCase&&late.Current.culpritId!=lostCulprit,"Restart after defeat switches scenario and culprit within the same level");
                Check(failedBefore.All(late.FailedCaseIds.Contains)&&solvedBefore.All(late.SolvedCaseIds.Contains),"Restart preserves failed and solved campaign history");
                Lose(late);lostCase=late.CurrentCaseId;lostCulprit=late.Current.culpritId;
                Check(late.PoolExhausted,"Both variants produce a finite exhausted pool");
                Check(late.RestartCurrentCase(true)==CampaignAdvanceResult.Advanced&&late.CurrentCaseId!=lostCase&&late.Current.culpritId!=lostCulprit,"Explicit restart after pool exhaustion still changes case and culprit");
                var replay=new CampaignProgress(cases);Win(replay);var wins=replay.SolvedCaseIds;
                Check(replay.RestartCurrentCase(true)==CampaignAdvanceResult.Advanced&&!replay.AwaitingTransition&&wins.All(replay.SolvedCaseIds.Contains),"Restarting a won case clears pending outcome but preserves solved history");

                var normal=new CampaignProgress(cases);
                for(int level=1;level<=50;level++)
                {
                    Check(normal.CurrentLevel==level&&normal.CanSelectLevel(level,false),"Earned linear progression remains playable: "+level);Win(normal);
                    var next=normal.Continue();Check(next==(level==50?CampaignAdvanceResult.Completed:CampaignAdvanceResult.Advanced),"Linear victory advances/completes correctly: "+level);
                }
                Check(normal.IsComplete&&normal.AllLevelsSolved&&normal.HighestUnlockedLevel==50,"Only all50 solved levels produce full completion");
                Check(CampaignProgress.Restore(cases,normal.Serialize()).IsComplete,"Full completion survives process-independent serialization");

                var v1Source=new CampaignProgress(cases);Win(v1Source);v1Source.Continue();
                var legacy=JsonUtility.FromJson<CampaignProgressSave>(v1Source.Serialize());legacy.version=1;
                var migrated=CampaignProgress.Restore(cases,JsonUtility.ToJson(legacy));
                Check(migrated.CurrentLevel==2&&migrated.HighestUnlockedLevel==2&&migrated.HasSolvedLevel(1)&&!migrated.IsDemoVisit,"Legacy campaign v1 preserves genuine progress and solved history");
                Check(JsonUtility.FromJson<CampaignProgressSave>(migrated.Serialize()).version==2,"Legacy campaign serializes as version2 after migration");
                var broken=JsonUtility.FromJson<CampaignProgressSave>(new CampaignProgress(cases,"LN-50-A").Serialize());broken.highestUnlockedLevel=1;
                RejectRestore(broken,"Version2 rejects a beyond-cap case without a demo-visit marker");
                var oldFinal=new CampaignProgress(cases,"LN-50-A");Win(oldFinal);
                var oldFinalSave=JsonUtility.FromJson<CampaignProgressSave>(oldFinal.Serialize());oldFinalSave.version=1;oldFinalSave.isComplete=true;
                var safeLegacy=CampaignProgress.Restore(cases,JsonUtility.ToJson(oldFinalSave));
                Check(!safeLegacy.IsComplete&&safeLegacy.HasSolvedLevel(50),"Legacy final-only completion is normalized without discarding solved history");
                Check(!CampaignProgress.Restore(cases,safeLegacy.Serialize()).IsComplete,"Normalized legacy campaign has a valid version2 round-trip");
            }
            catch(Exception e){errors.Add(e.ToString());}
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/NavigationQA"));Directory.CreateDirectory(output);
            var report=new RulesReport{success=errors.Count==0,editor=Application.unityVersion,environment="Isolated Unity Edit Mode; pure campaign/config checks, not a UI or physical-device test",generatedUtc=DateTime.UtcNow.ToString("O"),isolatedSave=isolated,cases=cases.Length,levels=50,checks=checks.ToArray(),errors=errors.ToArray()};
            File.WriteAllText(Path.Combine(output,"rules-results.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.success?0:1);
        }

        const string RunKey="LexiconNoir.NavigationQA.Running",ModeKey="LexiconNoir.NavigationQA.Mode";
        const BindingFlags PublicInstance=BindingFlags.Instance|BindingFlags.Public;
        [Serializable] sealed class Coverage { public int levelButtons,nativeRatios;public bool realMenuRaycasts,atomicFailure,saveResume,lockedPolicy; }
        [Serializable] sealed class Report
        {
            public bool success;public string mode,environment,editor,generatedUtc,isolatedSave,lastStep;
            public string[] checks,errors,warnings,screenshots;public Coverage coverage;
        }
        [Serializable] sealed class ExpectedState
        {
            public string marker="LexiconNoir.NavigationQA",caseId,session,campaign;
            public string[] evidence,notes,forensic;
        }
        sealed class Step { public string label;public Action action;public double delay; }
        static readonly Queue<Step> steps=new Queue<Step>();
        static readonly List<string> checks=new List<string>(),errors=new List<string>(),warnings=new List<string>(),screenshots=new List<string>();
        static readonly HashSet<string> ratios=new HashSet<string>();
        static readonly Dictionary<Behaviour,bool> frozen=new Dictionary<Behaviour,bool>();
        static Coverage coverage=new Coverage();
        static DossierShell shell;static RoomApplication app;
        static ExpectedState remembered;
        static string mode,currentStep,screenshot,beforeCase,beforeCulprit,originalSave,originalBytes;
        static double began,next;static bool expectedDiskFailure;
        static RenderTexture render;static int captureFrames;static RoomProp tappedProp;static float priorAngle;
        static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/NavigationQA"));
        static string Isolated=>Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");
        static string ResumePath=>Path.Combine(Isolated,"navigation-resume-expectations.json");
        static NavigationChecks(){if(SessionState.GetBool(RunKey,false))EditorApplication.delayCall+=Attach;}
        public static void Run()=>Start("fresh");
        public static void Resume()=>Start("resume");
        public static void CorruptSave()=>Start("corrupt");
        static void Start(string selectedMode)
        {
            if(string.IsNullOrWhiteSpace(Isolated)||Path.GetFullPath(Isolated)==Path.GetFullPath(Application.persistentDataPath))throw new InvalidOperationException("NavigationQA requires an isolated save path.");
            string save=Path.Combine(Isolated,"lexicon-dossier-v01.json");
            if(selectedMode!="resume"&&File.Exists(save))throw new InvalidOperationException("Fresh QA never overwrites an existing save.");
            if(selectedMode=="resume"&&(!File.Exists(ResumePath)||JsonUtility.FromJson<ExpectedState>(File.ReadAllText(ResumePath)).marker!="LexiconNoir.NavigationQA"))throw new InvalidOperationException("Missing QA resume marker.");
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Start from isolated Edit Mode.");
            Directory.CreateDirectory(Isolated);Directory.CreateDirectory(Output);
            if(selectedMode=="corrupt")
            {
                var cases=CaseCatalog.LoadAll().cases;var c=cases.Single(x=>x.id=="LN-50-A");
                var invalid=JsonUtility.FromJson<CampaignProgressSave>(new CampaignProgress(cases,c.id).Serialize());invalid.highestUnlockedLevel=1;invalid.demoVisit=false;
                var state=new DossierSave{version=3,caseId=c.id,session=new CaseSession(c).Serialize(),campaign=JsonUtility.ToJson(invalid),evidence=Array.Empty<string>(),notes=Array.Empty<string>(),links=Array.Empty<string>(),forensicObservations=Array.Empty<string>()};
                string bytes=JsonUtility.ToJson(state,true);File.WriteAllText(save,bytes);File.WriteAllText(Path.Combine(Isolated,"navigation-invalid-original.json"),bytes);
            }
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);SessionState.SetString(ModeKey,selectedMode);SessionState.SetBool(RunKey,true);EditorApplication.isPlaying=true;
        }
        static void Attach()
        {
            mode=SessionState.GetString(ModeKey,"fresh");began=EditorApplication.timeSinceStartup;
            Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
            if(mode=="resume")BuildResume();else if(mode=="corrupt")BuildCorrupt();else BuildFresh();
        }
        static void Log(string message,string stack,LogType type)
        {
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);
            else if(type==LogType.Warning)warnings.Add((expectedDiskFailure?"EXPECTED QA write failure: ":"")+message);
        }
        static void Expect(bool condition,string label){if(!condition)throw new InvalidOperationException("FAIL: "+label);checks.Add(label);}
        static void Add(string label,Action action,double delay=.25)=>steps.Enqueue(new Step{label=label,action=action,delay=delay});
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-began>660){errors.Add("Timeout: "+currentStep);Finish(false);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<10||EditorApplication.timeSinceStartup<next)return;
            try
            {
                shell=UnityEngine.Object.FindAnyObjectByType<DossierShell>();if(!shell||shell.Session==null||!shell.FrontEndRoot)return;app=shell.GetComponent<RoomApplication>();
                if(render){if(++captureFrames>=8)WriteCapture();return;}
                if(steps.Count==0){Expect(errors.Count==0,"No Unity errors/exceptions");Finish(true);return;}
                var step=steps.Dequeue();currentStep=step.label;step.action();next=EditorApplication.timeSinceStartup+step.delay;
            }
            catch(Exception error){errors.Add(currentStep+": "+error);Finish(false);}
        }
        static void BuildFresh()
        {
            Add("Fresh main menu",()=>{Expect(shell.FrontEndOpen&&!Value<bool>("CaseSelectionOpen")&&!File.Exists(shell.SavePath),"Fresh start opens main menu without creating a save");Expect(shell.Session.AttemptsLeft==2,"Fresh session has two guesses");});
            Add("Start opens map",()=>
            {
                RayClick(shell.FrontEndPlayButton);Expect(Value<bool>("CaseSelectionOpen"),"Start opens the case map before gameplay");
                for(int i=1;i<=50;i++){var b=CaseButton(i);Expect(b&&b.interactable,"Demo map has an enabled case node: "+i);coverage.levelButtons++;}
                Expect(Value<bool>("DemoAllCasesOpen"),"Runtime reads all-open demo policy");Capture(1280,720,"01-case-map-landscape.png");
            });
            Add("Wide map",()=>Capture(2340,1080,"02-case-map-wide.png"));
            Add("Portrait map",()=>Capture(390,844,"03-case-map-portrait.png"));
            Add("Open first case",()=>{SelectPreview(1);RayClick(Value<Button>("CaseSelectionStartButton"));Expect(!Value<bool>("CaseSelectionOpen")&&!shell.FrontEndOpen&&shell.Case.id=="LN-01-A","Explicit Start enters case1");});
            Add("Seed investigation",()=>{SeedInvestigation();Remember();Expect(shell.Session.AttemptsLeft==1&&shell.Notes.Count>0&&shell.Found.Count>0&&shell.FoundForensicIds.Count>0,"Investigation fixture has one guess, evidence, notebook and UV observation");});
            Add("Dropdown",()=>
            {
                RayClick(Value<Button>("GameMenuButton"));Expect(Value<bool>("GameMenuOpen"),"Menu button opens dropdown by real raycast");
                foreach(string name in new[]{"GameMenuHomeButton","GameMenuRestartButton","GameMenuChaptersButton"}){var b=Value<Button>(name);Expect(b&&b.interactable&&b.gameObject.activeInHierarchy,"Dropdown exposes working action: "+name);}
                CheckRoomBlocked();Capture(1280,720,"04-game-menu.png");
            });
            Add("Outside dismiss",()=>{ClickOutsideMenu();Expect(!Value<bool>("GameMenuOpen"),"Outside pointer closes menu without passing through to room");ExpectRemembered("Outside menu dismissal");CheckRoomActive();});
            Add("Room object after closing menu",()=>{tappedProp=app.Find("globe");int taps=tappedProp.taps;priorAngle=tappedProp.globeAngle;RayTapProp(tappedProp);Expect(tappedProp.taps==taps+1&&tappedProp.Moving,"Visible globe accepts a real room tap after menu dismissal");});
            Add("Observe room movement",()=>Expect(tappedProp.globeAngle!=priorAngle,"Globe motor advances across frames after the restored room tap"));
            Add("Back handler",()=>{RayClick(Value<Button>("GameMenuButton"));Expect((bool)Invoke("HandleNavigationBack")&&!Value<bool>("GameMenuOpen"),"Escape/back action handler closes dropdown first");ExpectRemembered("Back handler dismissal");coverage.realMenuRaycasts=true;});
            Add("Open menu for Home",()=>RayClick(Value<Button>("GameMenuButton")));
            Add("Home preserves investigation",()=>{RayClick(Value<Button>("GameMenuHomeButton"));Expect(shell.FrontEndOpen&&!Value<bool>("GameMenuOpen"),"Main-menu action returns home");ExpectRemembered("Return home");});
            Add("Home Start opens map again",()=>{RayClick(shell.FrontEndPlayButton);Expect(Value<bool>("CaseSelectionOpen"),"Home Start returns to map");});
            Add("Home start resumes via map",()=>{SelectPreview(1);RayClick(Value<Button>("CaseSelectionStartButton"));Expect(!shell.FrontEndOpen&&!shell.ModalOpen,"Same active case resumes without destructive confirmation");ExpectRemembered("Same active case resume");});
            Add("Open menu for restart",()=>RayClick(Value<Button>("GameMenuButton")));
            Add("Request menu restart",()=>{RayClick(Value<Button>("GameMenuRestartButton"));Expect(shell.ModalOpen,"Restart requires confirmation");});
            Add("Restart cancelled",()=>{RayClick(ModalButton("Vazgeç"));ExpectRemembered("Cancelled restart");});
            BuildAtomicFailureSteps();
            Add("Request confirmed restart",()=>Invoke("RequestRestartCase"));
            Add("Restart confirmed",()=>{RayClick(ModalButton("Tekrar başlat"));Expect(shell.Case.id==remembered.caseId&&shell.Session.AttemptsLeft==2&&shell.Session.Outcome==CaseOutcome.Active,"Confirmed restart begins current case with two guesses");Expect(shell.Found.Count==0&&shell.Notes.Count==0&&shell.FoundForensicIds.Count==0,"Restart clears only active evidence, notes and forensic observations");Expect(shell.Campaign.PlayedCaseIds.Contains(remembered.caseId),"Restart preserves played history");});
            Add("Open menu for Chapters",()=>{SeedInvestigation();RayClick(Value<Button>("GameMenuButton"));});
            Add("Menu opens Chapters",()=>{RayClick(Value<Button>("GameMenuChaptersButton"));Expect(Value<bool>("CaseSelectionOpen"),"Dropdown Chapters opens map");beforeCase=shell.Case.id;});
            Add("Preview late case",()=>{SelectPreview(50);Expect(Value<int>("SelectedCaseLevel")==50&&shell.Case.id==beforeCase,"Case50 node previews without changing current investigation");Capture(1280,720,"05-case50-preview.png");});
            Add("Request late case",()=>{Remember();RayClick(Value<Button>("CaseSelectionStartButton"));Expect(shell.ModalOpen,"Starting a different case asks for confirmation");});
            Add("Cancel late case",()=>{RayClick(ModalButton("Vazgeç"));ExpectRemembered("Cancel different-case start");});
            Add("Request late case again",()=>RayClick(Value<Button>("CaseSelectionStartButton")));
            Add("Start late case",()=>{RayClick(ModalButton("Vakayı başlat"));Expect(shell.Case.id=="LN-50-A"&&shell.Session.AttemptsLeft==2&&shell.Case.suspects.Length==6,"Confirmed case50 start uses its own six suspects and fresh guesses");Expect(shell.Campaign.HighestUnlockedLevel==1&&!shell.Campaign.IsComplete&&shell.Campaign.IsDemoVisit,"Demo case50 visit preserves earned unlock progress");});
            Add("Open map for lock policy",()=>Invoke("ShowCaseSelection"));
            Add("Release lock policy",CheckLockedPolicy);
            Add("Open late interrogation",()=>{RayClick(shell.interrogationTab);shell.SelectSuspect(5);});
            Add("Late case regressions",()=>{RayClick(shell.roleButton);Expect(shell.Notes.Contains(shell.Case.suspects[5].id+"|role"),"Sixth suspect question is recorded");RayClick(shell.NotebookButton);Expect(shell.NotebookOpen&&shell.NotebookVisibleText.Length>0,"Desk notebook still opens and displays current-case notes");});
            Add("Notebook to physical file",()=>{RayClick(shell.NotebookFileButton);Expect(shell.Page==DossierPage.File&&shell.BookOpen&&!shell.NotebookOpen&&shell.BookVisibleText.Contains(shell.Case.suspects[5].name),"Notebook still transfers to the matching person in the physical file");});
            Add("File page regression",()=>{shell.SelectBookSection(DossierBookSection.People);int page=shell.BookPageIndex;RayClick(shell.BookNextButton);Expect(shell.BookPageIndex>page,"Physical file next page remains usable");RayClick(shell.BookPreviousButton);Expect(shell.BookPageIndex==page,"Physical file previous page remains usable");RayClick(shell.crimeTab);});
            Add("UV regression",()=>{RayClick(shell.ForensicButton);Expect(shell.ForensicMode&&shell.ForensicTraces.Count==2,"Mor light still reveals two forensic traces in selected case");shell.SetForensicMode(false);Capture(1280,720,"06-case50-room.png");});
            Add("Two guesses defeat",()=>{GuessWrong(0);Expect(shell.Session.AttemptsLeft==1&&shell.Session.Outcome==CaseOutcome.Active,"First wrong accusation consumes one guess");GuessWrong(1,false);Expect(shell.Session.AttemptsLeft==0&&shell.Session.Outcome==CaseOutcome.Lost&&shell.modalTitle.text==CampaignRules.DefeatText,"Second wrong accusation displays Zanlı kaçtı defeat");beforeCase=shell.Case.id;beforeCulprit=shell.Case.culpritId;shell.CloseModal();});
            Add("Request loss retry",()=>Invoke("RequestRestartCase"));
            Add("Retry loss",()=>{RayClick(ModalButton("Tekrar başlat"));Expect(shell.Case.id!=beforeCase&&shell.Case.culpritId!=beforeCulprit&&shell.Campaign.CurrentLevel==50&&shell.Session.AttemptsLeft==2,"Restarting defeat changes case and culprit within level50");Expect(shell.Campaign.FailedCaseIds.Contains(beforeCase),"Retry keeps loss history");});
            Add("Winning on last guess",()=>{GuessWrong(0);Guess(shell.Case.culpritId);Expect(shell.Session.Outcome==CaseOutcome.Won&&shell.Session.AttemptsLeft==0,"Correct second accusation wins with zero guesses remaining");beforeCase=shell.Case.id;shell.ContinueCampaign();Expect(Value<bool>("CaseSelectionOpen")&&!shell.Campaign.IsComplete,"Winning demo level50 returns to map without completing all50");Expect(shell.Campaign.HasSolvedLevel(50),"Map has solved history for level50");});
            Add("Request later selection",()=>{SelectPreview(2);RayClick(Value<Button>("CaseSelectionStartButton"));});
            Add("Later selection and progress",()=>{if(shell.ModalOpen)RayClick(ModalButton("Vakayı başlat"));Expect(shell.Case.id=="LN-02-A"&&shell.Campaign.HasSolvedLevel(50)&&shell.Campaign.HighestUnlockedLevel==1,"Selecting case2 keeps solved50 and earned progress distinct");});
            Add("Persist resumed investigation",()=>{SeedInvestigation();Remember();File.WriteAllText(ResumePath,JsonUtility.ToJson(remembered,true));Expect(File.Exists(shell.SavePath),"Navigation state persisted to isolated disk save");var disk=JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath));Expect(JsonUtility.FromJson<CampaignProgressSave>(disk.campaign).version==2,"Disk dossier contains campaign version2");RayClick(Value<Button>("GameMenuButton"));});
            Add("Finish at main menu",()=>{RayClick(Value<Button>("GameMenuHomeButton"));ExpectRemembered("Final home preserves active state");Capture(1280,720,"07-final-main-menu.png");});
        }
        static void BuildResume()
        {
            Add("Load isolated save",()=>{remembered=JsonUtility.FromJson<ExpectedState>(File.ReadAllText(ResumePath));Expect(shell.FrontEndOpen,"New process opens main menu with saved investigation");ExpectRemembered("Loaded disk state before entering game");});
            Add("Resume map",()=>{RayClick(shell.FrontEndPlayButton);Expect(Value<bool>("CaseSelectionOpen"),"Saved game Start opens map");});
            Add("Resume active case",()=>{SelectPreview(shell.Campaign.CurrentLevel);RayClick(Value<Button>("CaseSelectionStartButton"));Expect(!shell.FrontEndOpen&&!shell.ModalOpen,"Active saved case resumes without reset dialog");ExpectRemembered("New process resume");Expect(shell.Session.AttemptsLeft==1&&shell.Campaign.HasSolvedLevel(50)&&shell.Campaign.IsDemoVisit,"Reduced guesses, solved history and demo marker survive restart");coverage.saveResume=true;Capture(1280,720,"08-process-resume.png");});
        }
        static void BuildCorrupt()
        {
            Add("Corrupt protected",()=>{originalBytes=File.ReadAllText(Path.Combine(Isolated,"navigation-invalid-original.json"));Expect(shell.FrontEndOpen&&!shell.HasSavedProgress,"Invalid campaign save is not exposed as valid progress");Expect(File.ReadAllText(shell.SavePath)==originalBytes,"Invalid save remains byte-for-byte intact");});
            Add("Protected map",()=>{RayClick(shell.FrontEndPlayButton);Expect(Value<bool>("CaseSelectionOpen")&&File.ReadAllText(shell.SavePath)==originalBytes,"Protected save may preview the map without writing progress");});
            Add("Blocked case start",()=>{SelectPreview(50);Expect(!Value<Button>("CaseSelectionStartButton").interactable,"Protected save disables starting a different case");Invoke("RequestCaseSelection",50);Expect(shell.ModalOpen&&File.ReadAllText(shell.SavePath)==originalBytes,"Direct case selection displays protection without overwriting save");});
            Add("Blocked restart",()=>{RayClick(ModalButton("Vazgeç"));Invoke("RequestRestartCase");Expect(shell.ModalOpen&&File.ReadAllText(shell.SavePath)==originalBytes,"Direct restart cannot overwrite blocked save");Capture(1280,720,"09-protected-save.png");});
            Add("Readonly recovery",()=>{RayClick(ModalButton("Vazgeç"));SelectPreview(shell.Campaign.CurrentLevel);RayClick(Value<Button>("CaseSelectionStartButton"));Expect(!shell.FrontEndOpen&&File.ReadAllText(shell.SavePath)==originalBytes,"Read-only room inspection preserves the unreadable save");string session=shell.Session.Serialize();shell.RequestAccusation();shell.ConfirmAccusation();Expect(shell.Session.Serialize()==session&&!shell.accuseButton.interactable,"Read-only recovery cannot consume guesses or accuse");});
        }
        static void SeedInvestigation()
        {
            shell.Navigate(DossierPage.CrimeScene);shell.Collect(0);shell.CloseModal();shell.SetForensicMode(true);shell.CollectForensicTrace(0);shell.CloseModal();shell.SetForensicMode(false);
            shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(0);shell.Question(false);GuessWrong(0);shell.Navigate(DossierPage.CrimeScene);
        }
        static void BuildAtomicFailureSteps()
        {
            Add("Prepare failed case write",()=>
            {
                originalSave=shell.SavePath;originalBytes=File.ReadAllText(originalSave);Remember();string blocker=Path.Combine(Isolated,"qa-save-path-is-a-file");File.WriteAllText(blocker,"QA owned regular file, intentionally not a directory.");
                typeof(DossierShell).GetField("savePath",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(shell,Path.Combine(blocker,"lexicon-dossier-v01.json"));expectedDiskFailure=true;Invoke("RequestCaseSelection",50);
            });
            Add("Reject failed case write",()=>{RayClick(ModalButton("Vakayı başlat"));ExpectRemembered("Failed case transition keeps live investigation");Expect(File.ReadAllText(originalSave)==originalBytes,"Failed case transition leaves committed save unchanged");Expect(shell.ModalOpen&&ModalButton("Tekrar dene"),"Case write rejection offers explicit retry");});
            Add("Cancel write failure and request restart",()=>{RayClick(ModalButton("Vazgeç"));Invoke("RequestRestartCase");});
            Add("Reject failed restart write",()=>{RayClick(ModalButton("Tekrar başlat"));ExpectRemembered("Failed restart keeps live investigation");Expect(File.ReadAllText(originalSave)==originalBytes,"Failed restart leaves committed save unchanged");Expect(shell.ModalOpen&&ModalButton("Tekrar dene"),"Restart write rejection offers explicit retry");});
            Add("Retry after disk recovery",()=>{typeof(DossierShell).GetField("savePath",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(shell,originalSave);expectedDiskFailure=false;RayClick(ModalButton("Tekrar dene"));Expect(!shell.ModalOpen&&shell.LastSaveSucceeded&&shell.Case.id==remembered.caseId&&shell.Session.AttemptsLeft==2&&shell.Notes.Count==0,"Retry commits the restart after disk access recovers");coverage.atomicFailure=true;});
        }
        static void CheckLockedPolicy()
        {
            bool old=Value<bool>("DemoAllCasesOpen");var property=typeof(DossierShell).GetProperty("DemoAllCasesOpen",PublicInstance);
            Invoke("ShowCaseSelection");try
            {
                property.GetSetMethod(true).Invoke(shell,new object[]{false});Invoke("RefreshCaseSelection");
                Expect(CaseButton(1).interactable&&!CaseButton(2).interactable&&!CaseButton(50).interactable,"Release policy locks unearned levels even after a demo visit");
                var locked=CaseButton(50);int selected=Value<int>("SelectedCaseLevel");ExecuteEvents.Execute(locked.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);Expect(Value<int>("SelectedCaseLevel")==selected,"Disabled case node ignores a pointer event");
                string before=shell.Campaign.Serialize();Invoke("RequestCaseSelection",50);Expect(shell.Campaign.Serialize()==before,"Locked same-level request cannot award progress");shell.CloseModal();coverage.lockedPolicy=true;
            }
            finally{property.GetSetMethod(true).Invoke(shell,new object[]{old});Invoke("RefreshCaseSelection");}
            Expect(CaseButton(50).interactable,"Original all-open demo policy is restored");RayClick(Value<Button>("CaseSelectionBackButton"));
            if(shell.FrontEndOpen){RayClick(shell.FrontEndPlayButton);SelectPreview(50);RayClick(Value<Button>("CaseSelectionStartButton"));}
            Expect(!shell.FrontEndOpen&&shell.Case.id=="LN-50-A","Back/resume returns to active late case");
        }
        static void GuessWrong(int index,bool close=true)=>Guess(shell.Case.suspects.Where(s=>s.id!=shell.Case.culpritId).ElementAt(index).id,close);
        static void Guess(string id,bool close=true){shell.SelectSuspect(Array.FindIndex(shell.Case.suspects,s=>s.id==id));shell.RequestAccusation();shell.ConfirmAccusation();if(close)shell.CloseModal();}
        static ExpectedState Snapshot()=>new ExpectedState{caseId=shell.Case.id,session=shell.Session.Serialize(),campaign=shell.Campaign.Serialize(),evidence=shell.Found.OrderBy(x=>x).ToArray(),notes=shell.Notes.OrderBy(x=>x).ToArray(),forensic=shell.FoundForensicIds.OrderBy(x=>x).ToArray()};
        static void Remember()=>remembered=Snapshot();
        static void ExpectRemembered(string label)
        {
            var current=Snapshot();Expect(current.caseId==remembered.caseId&&current.session==remembered.session&&current.campaign==remembered.campaign,label+": case, guesses and campaign unchanged");
            Expect(current.evidence.SequenceEqual(remembered.evidence)&&current.notes.SequenceEqual(remembered.notes)&&current.forensic.SequenceEqual(remembered.forensic),label+": evidence, notebook and UV unchanged");
        }
        static T Value<T>(string name){var p=typeof(DossierShell).GetProperty(name,PublicInstance);if(p==null)throw new MissingMemberException(name);return (T)p.GetValue(shell);}
        static object Invoke(string name,params object[] args){var m=typeof(DossierShell).GetMethods(PublicInstance).SingleOrDefault(x=>x.Name==name&&x.GetParameters().Length==args.Length);if(m==null)throw new MissingMethodException(name);return m.Invoke(shell,args);}
        static Button CaseButton(int n)=>(Button)Invoke("GetCaseButton",n);
        static Button ModalButton(string label)=>shell.modalActions.GetComponentsInChildren<Button>().Single(b=>b.gameObject.activeInHierarchy&&b.GetComponentInChildren<Text>().text==label);
        static void SelectPreview(int level)
        {
            var group=typeof(DossierShell).GetMethod("GetCaseGroupButton",PublicInstance);
            if(group!=null){var shortcut=(Button)group.Invoke(shell,new object[]{((level-1)/10)*10+1});RayClick(shortcut);Expect(Value<bool>("CaseSelectionOpen"),"Map group shortcut stays in selector: "+level);}
            var button=CaseButton(level);var scroll=button.GetComponentInParent<ScrollRect>();
            if(scroll)
            {
                Canvas.ForceUpdateCanvases();shell.LayoutFrontEnd();Canvas.ForceUpdateCanvases();
                var delta=scroll.viewport.rect.center-(Vector2)scroll.viewport.InverseTransformPoint(button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
                if(!scroll.horizontal)delta.x=0;if(!scroll.vertical)delta.y=0;scroll.content.anchoredPosition+=delta;scroll.velocity=Vector2.zero;
            }
            RayClick(button);Expect(Value<int>("SelectedCaseLevel")==level,"Node raycast selects preview: "+level);
        }
        static void CheckRoomBlocked()
        {
            var position=app.gesture.world.anchoredPosition;float zoom=app.gesture.zoom;
            app.gesture.OnScroll(new PointerEventData(EventSystem.current){scrollDelta=Vector2.up});app.gesture.OnBeginDrag(new PointerEventData(EventSystem.current));app.gesture.OnDrag(new PointerEventData(EventSystem.current){delta=new Vector2(100,20)});
            Expect(app.gesture.world.anchoredPosition==position&&app.gesture.zoom==zoom&&!app.gesture.IsDragging,"Dropdown blocks background pan and zoom");
        }
        static void CheckRoomActive()
        {
            app.gesture.ResetView();app.gesture.SetZoom(1.7f);var before=app.gesture.world.anchoredPosition;
            var data=new PointerEventData(EventSystem.current){delta=new Vector2(-110,20)};app.gesture.OnBeginDrag(data);app.gesture.OnDrag(data);app.gesture.OnEndDrag(data);
            Expect(app.gesture.world.anchoredPosition!=before&&!app.gesture.IsDragging,"Closing dropdown restores room pan controls");app.gesture.ResetView();
        }
        static void ClickOutsideMenu()
        {
            var camera=app.GetComponent<Canvas>().worldCamera;
            foreach(var p in new[]{new Vector2(.2f,.3f),new Vector2(.5f,.3f),new Vector2(.1f,.7f)})
            {
                var data=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*p.x,Screen.height*p.y),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);if(hits.Count==0)continue;
                var receiver=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);if(!receiver)continue;
                Expect(!receiver.GetComponent<RoomProp>()&&!receiver.GetComponent<SceneProp>()&&!receiver.GetComponent<SceneEvidenceTarget>()&&!receiver.GetComponent<ForensicTrace>(),"Dropdown overlay intercepts outside tap before room objects");
                ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerClickHandler);if(!Value<bool>("GameMenuOpen"))return;
            }
            throw new Exception("No outside dropdown dismissal surface found.");
        }
        static void RayClick(Button button)
        {
            if(!button||!button.interactable)throw new Exception("Missing or disabled raycast target");
            Canvas.ForceUpdateCanvases();shell.LayoutNow();Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var camera=app.GetComponent<Canvas>().worldCamera;var locations=new List<Vector2>{rect.rect.center};var diagnostics=new HashSet<string>();
            for(int y=1;y<5;y++)for(int x=1;x<5;x++)locations.Add(new Vector2(Mathf.Lerp(rect.rect.xMin,rect.rect.xMax,x/5f),Mathf.Lerp(rect.rect.yMin,rect.rect.yMax,y/5f)));
            foreach(var location in locations)
            {
                var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(location));if(point.x<0||point.y<0||point.x>Screen.width||point.y>Screen.height)continue;
                var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left,clickCount=1};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);if(hits.Count==0)continue;
                var receiver=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);if(receiver!=button.gameObject){diagnostics.Add(hits[0].gameObject.name+"→"+(receiver?receiver.name:"none"));continue;}
                ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerClickHandler);return;
            }
            throw new Exception("No unobstructed EventSystem tap: "+button.name+"; blockers="+string.Join(",",diagnostics));
        }
        static void RayTapProp(RoomProp target)
        {
            Canvas.ForceUpdateCanvases();var camera=app.GetComponent<Canvas>().worldCamera;
            foreach(var graphic in target.GetComponentsInChildren<Image>())
            {
                if(!graphic.raycastTarget)continue;var rect=graphic.rectTransform;
                for(int y=1;y<5;y++)for(int x=1;x<5;x++)
                {
                    var location=new Vector2(Mathf.Lerp(rect.rect.xMin,rect.rect.xMax,x/5f),Mathf.Lerp(rect.rect.yMin,rect.rect.yMax,y/5f));var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(location));if(point.x<0||point.y<0||point.x>Screen.width||point.y>Screen.height)continue;
                    var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left,clickCount=1};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);if(hits.Count==0)continue;var receiver=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);if(receiver!=target.gameObject)continue;
                    ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerClickHandler);return;
                }
            }
            throw new Exception("No unobstructed room prop raycast: "+target.id);
        }
        static void Capture(int width,int height,string name)
        {
            render=new RenderTexture(width,height,24);render.Create();screenshot=name;captureFrames=0;frozen.Clear();Freeze(app);Freeze(app.gesture);Freeze(shell);foreach(var p in app.props)Freeze(p);foreach(var p in shell.SceneProps)Freeze(p);
            var canvas=app.GetComponent<Canvas>();Freeze(canvas.GetComponent<CanvasScaler>());canvas.scaleFactor=height/720f;Camera.main.targetTexture=render;
        }
        static void Freeze(Behaviour component){if(component&&!frozen.ContainsKey(component)){frozen.Add(component,component.enabled);component.enabled=false;}}
        static void Within(RectTransform area,Button button,string label)
        {
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(area,button.transform);Expect(bounds.min.x>=area.rect.xMin-.5f&&bounds.max.x<=area.rect.xMax+.5f&&bounds.min.y>=area.rect.yMin-.5f&&bounds.max.y<=area.rect.yMax+.5f,label+" stays within native screen: "+screenshot);
        }
        static void WriteCapture()
        {
            Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();shell.LayoutNow();shell.LayoutFrontEnd();Canvas.ForceUpdateCanvases();
            if(Value<bool>("CaseSelectionOpen")){Within((RectTransform)app.transform,Value<Button>("CaseSelectionStartButton"),"Map start");Within((RectTransform)app.transform,Value<Button>("CaseSelectionBackButton"),"Map back");}
            else if(!shell.FrontEndOpen)Within(shell.shell,Value<Button>("GameMenuButton"),"Game menu");
            Camera.main.Render();var old=RenderTexture.active;RenderTexture.active=render;var texture=new Texture2D(render.width,render.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,render.width,render.height),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(Output,screenshot),texture.EncodeToPNG());
            ratios.Add(render.width+"x"+render.height);coverage.nativeRatios=ratios.Count;RenderTexture.active=old;Camera.main.targetTexture=null;render.Release();UnityEngine.Object.DestroyImmediate(render);UnityEngine.Object.DestroyImmediate(texture);render=null;screenshots.Add(screenshot);
            foreach(var pair in frozen)if(pair.Key)pair.Key.enabled=pair.Value;frozen.Clear();Canvas.ForceUpdateCanvases();app.RefreshLayout();shell.LayoutNow();Canvas.ForceUpdateCanvases();next=EditorApplication.timeSinceStartup+.7;
        }
        static void Finish(bool success)
        {
            SessionState.SetBool(RunKey,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            var result=new Report{success=success,mode=mode,environment="Isolated Unity Play Mode; actual EventSystem raycasts and native Canvas captures. Back action handler, not physical Escape injection. Not physical-device or performance testing.",editor=Application.unityVersion,generatedUtc=DateTime.UtcNow.ToString("O"),isolatedSave=Isolated,lastStep=currentStep,checks=checks.ToArray(),errors=errors.ToArray(),warnings=warnings.ToArray(),screenshots=screenshots.ToArray(),coverage=coverage};
            Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,mode=="fresh"?"results.json":mode+"-results.json"),JsonUtility.ToJson(result,true));EditorApplication.Exit(success?0:1);
        }
    }
}
