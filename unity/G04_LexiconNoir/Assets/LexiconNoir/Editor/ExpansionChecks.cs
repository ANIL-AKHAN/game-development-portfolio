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
    // Isolated acceptance runner. Reflection at the new presentation boundary keeps
    // this editor-only harness compilable while independently owned modules arrive.
    [InitializeOnLoad]
    public static class ExpansionChecks
    {
        const string RunKey = "LexiconNoir.ExpansionQA.Running";
        const string ModeKey = "LexiconNoir.ExpansionQA.Mode";
        const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
        sealed class Step { public string name; public Action action; public double delay; }
        [Serializable] sealed class Report
        {
            public bool success;
            public string editor, environment, isolatedSave, mode, lastStep, generatedUtc;
            public string[] checks, errors, warnings, screenshots, motionSamples;
            public ArtCoverage artCoverage;
        }
        [Serializable] sealed class ArtCoverage
        {
            public int cases, people, portraits, heads, uniquePortraitRegions;
            public string limitation = "Distinct sprite regions and stable identity mappings; not a facial-similarity or physical-device measurement.";
        }
        [Serializable] sealed class LegacySave
        {
            public int version, selected, page, hintsUsed;
            public string caseId, session, campaign;
            public string[] evidence, notes, links;
        }
        [Serializable] sealed class ResumeExpected
        {
            public string marker = "LexiconNoir.ExpansionQA";
            public string caseId, session, characterRegion, bookSection;
            public string[] evidence, notes, forensic;
            public int selected, page, bookPage;
            public bool bookOpen;
        }
        static readonly Queue<Step> steps = new Queue<Step>();
        static readonly List<string> checks = new List<string>(), errors = new List<string>(), warnings = new List<string>();
        static readonly List<string> screenshots = new List<string>(), motionSamples = new List<string>();
        static readonly Dictionary<Behaviour, bool> frozen = new Dictionary<Behaviour, bool>();
        static DossierShell shell;
        static RoomApplication app;
        static CaseCatalog catalog;
        static ArtCoverage art = new ArtCoverage();
        static double began, next, motionDeadline;
        static string mode, currentStep, screenshot;
        static RenderTexture render;
        static int captureFrames;
        static ExpansionMotionProbe probe;
        static readonly List<SceneMotionObservation> roomMotions = new List<SceneMotionObservation>();
        sealed class SceneMotionObservation { public SceneProp prop; public ExpansionMotionProbe observer; public Vector3 position, scale; public int taps; public bool wasOpen; }
        static SceneProp prop;
        static Vector3 propPosition, propScale;
        static Quaternion propRotation;
        static bool waitMotion, expectedSaveFailure;
        static string answer, personId, previousCase, previousCulprit;
        static ResumeExpected remembered;
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string Output => Path.Combine(Root, "Tools/ExpansionQA");
        static string Isolated => Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");
        static string ResumePath => Path.Combine(Isolated, "expansion-resume-expectations.json");
        static string CorruptFixture => File.ReadAllText(Path.Combine(Isolated, "expansion-invalid-original.json"));

        static ExpansionChecks()
        {
            if (SessionState.GetBool(RunKey, false)) EditorApplication.delayCall += Attach;
        }
        public static void Run() { Start("fresh"); }
        public static void Resume() { Start("resume"); }
        public static void CorruptSave() { Start("corrupt"); }
        public static void RunUi() { Start("ui"); }
        public static void RunLateCase() { Start("late"); }
        static void Start(string runMode)
        {
            if (string.IsNullOrWhiteSpace(Isolated) || Path.GetFullPath(Isolated) == Path.GetFullPath(Application.persistentDataPath))
                throw new InvalidOperationException("ExpansionChecks requires an isolated LEXICON_QA_SAVE_DIR.");
            if (runMode != "resume" && File.Exists(Path.Combine(Isolated, "lexicon-dossier-v01.json")))
                throw new InvalidOperationException("Fresh QA requires a new directory; the runner never deletes existing saves.");
            if (runMode == "resume" && (!File.Exists(ResumePath) || JsonUtility.FromJson<ResumeExpected>(File.ReadAllText(ResumePath)).marker != "LexiconNoir.ExpansionQA"))
                throw new InvalidOperationException("Resume requires the QA-owned expectations fixture from the fresh run.");
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Start QA from Edit Mode in an isolated project.");
            Directory.CreateDirectory(Isolated); Directory.CreateDirectory(Output);
            if (runMode == "corrupt")
            {
                var cases = CaseCatalog.LoadAll().cases; var definition = cases.Single(c => c.id == "LN-01-A");
                var invalid = new DossierSave { version = 3, caseId = definition.id, session = new CaseSession(definition).Serialize(), campaign = new CampaignProgress(cases, definition.id).Serialize(), evidence = Array.Empty<string>(), notes = Array.Empty<string>(), links = Array.Empty<string>(), forensicObservations = new[] { "LN-02-A-UV-P" }, bookOpen = true, bookSection = 0, bookPageIndex = 0 };
                string bytes = JsonUtility.ToJson(invalid, true);
                File.WriteAllText(Path.Combine(Isolated, "expansion-invalid-original.json"), bytes);
                File.WriteAllText(Path.Combine(Isolated, "lexicon-dossier-v01.json"), bytes);
            }
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            SessionState.SetString(ModeKey, runMode); SessionState.SetBool(RunKey, true);
            EditorApplication.isPlaying = true;
        }
        static void Attach()
        {
            mode = SessionState.GetString(ModeKey, "fresh"); began = EditorApplication.timeSinceStartup;
            Application.logMessageReceived += Log; EditorApplication.update += Tick;
            if (mode == "resume") BuildResumeSteps(); else if (mode == "corrupt") BuildCorruptSteps(); else if (mode == "late") BuildLateSteps(); else BuildSteps();
        }
        static void Log(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && errors.Count < 50) errors.Add(message + "\n" + stack);
            if (type == LogType.Warning) warnings.Add((expectedSaveFailure ? "EXPECTED QA disk-write rejection: " : "") + message + "\n" + stack);
        }
        static void Expect(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("FAIL: " + label);
            checks.Add(label);
        }
        static void Add(string label, Action action, double delay = .2) => steps.Enqueue(new Step { name = label, action = action, delay = delay });
        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - began > 660) { errors.Add("Timeout at " + currentStep); Finish(false); return; }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < 10 || EditorApplication.timeSinceStartup < next) return;
            try
            {
                shell = UnityEngine.Object.FindAnyObjectByType<DossierShell>();
                if (!shell || shell.Session == null || !shell.FrontEndRoot) return;
                app = shell.GetComponent<RoomApplication>();
                if (render) { if (++captureFrames >= 8) WriteCapture(); return; }
                if (waitMotion)
                {
                    if (!probe.ObservedMotion && EditorApplication.timeSinceStartup < motionDeadline) return;
                    waitMotion = false;
                }
                if (steps.Count == 0) { Expect(errors.Count == 0, "No Unity errors/exceptions"); Finish(true); return; }
                var step = steps.Dequeue(); currentStep = step.name; step.action(); next = EditorApplication.timeSinceStartup + step.delay;
            }
            catch (Exception e) { errors.Add(currentStep + ": " + e); Finish(false); }
        }

        static void BuildSteps()
        {
            if (mode == "ui") warnings.Add("DIAGNOSTIC UI RUN: artwork validation limited to four pilot cases; late six-person case is skipped. A strict fresh run is required after all 610 artwork regions arrive.");
            Add("Fresh menu", () =>
            {
                Expect(shell.FrontEndOpen && !File.Exists(shell.SavePath), "Fresh menu does not create or reset a case save");
                Expect(shell.Session.AttemptsLeft == 2 && !app.gesture.gameObject.activeInHierarchy, "Fresh menu preserves two guesses and blocks the room");
                catalog = CaseCatalog.LoadAll(); ValidateCharacters(); Capture(1280, 720, "01-menu.png");
            });
            Add("Play", () => { RayClick(shell.FrontEndPlayButton); Expect(!shell.FrontEndOpen && shell.Case.id == "LN-01-A", "Real OYNA raycast opens chapter one"); });
            AddRoom("LN-01-A", "study", false);
            AddRoom("LN-02-A", "notary", true);
            AddRoom("LN-03-A", "theatre", true);
            AddRoom("LN-01-B", "cinema", true);
            Add("Legacy v1", () => CheckLegacy(1));
            Add("Legacy v2", () => CheckLegacy(2));
            Add("Prepare interview", () => { EnterFixture("LN-01-A"); CollectRequired(); RayClick(shell.interrogationTab); shell.SelectSuspect(0); personId = shell.Case.suspects[0].id; });
            Add("Question response", () =>
            {
                RayClick(shell.roleButton); answer = Value<string>("CurrentAnswerText");
                Expect(!string.IsNullOrWhiteSpace(answer) && !string.IsNullOrWhiteSpace(Value<string>("CurrentQuestionText")), "Role question produces separate nonempty speech text");
                Expect(shell.Notes.Contains(personId + "|role") && shell.Session.AttemptsLeft == 2, "Question creates correct person's note without spending a guess");
                int count = shell.Notes.Count; RayClick(shell.roleButton); Expect(shell.Notes.Count == count, "Repeated question is idempotent");
                Capture(1280, 720, "06-interrogation-k2.png");
            });
            Add("Notebook open", () =>
            {
                RayClick(Value<Button>("NotebookButton"));
                Expect(Value<bool>("NotebookOpen") && Value<string>("NotebookVisibleText").Contains(answer), "Desk notebook opens the recorded answer");
                Expect(Value<RectTransform>("NotebookReader").GetComponentsInChildren<Text>().Any(t => t.text.Contains(shell.Case.suspects[0].name)), "Notebook has the correct person identity");
                CheckRoomInputBlocked(); Capture(1280, 720, "07-notebook-open.png");
            });
            Add("Notebook to person file", () =>
            {
                RayClick(Value<Button>("NotebookFileButton"));
                Expect(shell.Page == DossierPage.File && Value<bool>("BookOpen") && !Value<bool>("NotebookOpen"), "Notebook link opens the real file and closes the reader");
                Expect(Value<string>("BookVisibleText").Contains(answer) && Value<string>("BookVisibleText").Contains(shell.Case.suspects[0].name), "Person file displays the same source answer and identity");
                Expect(shell.filePage.GetComponentsInChildren<Image>().Any(i => i.isActiveAndEnabled && i.sprite && Region(i.sprite) == Region(shell.portrait.sprite)), "Person file contains selected person's portrait");
                Capture(1280, 720, "08-dossier-person.png");
            });
            Add("File navigation", () =>
            {
                SelectSection("People");
                int page = Value<int>("BookPageIndex"), count = Value<int>("BookPageCount");
                Expect(count > 1, "Physical file has multiple logical pages");
                Expect(Value<Button>("BookNextButton").interactable, "First book spread offers a next-page action");
                RayClick(Value<Button>("BookNextButton")); Expect(Value<int>("BookPageIndex") > page, "Next-page raycast advances the logical page"); RayClick(Value<Button>("BookPreviousButton")); Expect(Value<int>("BookPageIndex") == page, "Previous-page raycast returns to the original page");
                SelectSection("Evidence"); Expect(Value<string>("BookVisibleText").Length > 0, "Evidence section contains readable collected information");
                Invoke("CloseBook"); Expect(!Value<bool>("BookOpen"), "File cover closes independently of the navigation page");
                Capture(1280, 720, "09-dossier-cover.png");
            });
            Add("Open file through cover", () => { RayClick(Value<Button>("BookOpenButton")); Expect(Value<bool>("BookOpen"), "Cover opens by real raycast"); Capture(2340, 1080, "10-dossier-wide.png"); });
            Add("Large reading", () => { shell.SetLargeReadingText(true); Capture(390, 844, "11-dossier-portrait-large-text.png"); });
            Add("Different suspect", () =>
            {
                shell.SetLargeReadingText(false); RayClick(shell.interrogationTab); shell.SelectSuspect(1);
                Expect(string.IsNullOrEmpty(Value<string>("CurrentAnswerText")) || Value<string>("CurrentAnswerText") != answer, "Changing suspect does not retain the prior speech answer");
            });
            Add("Different suspect notebook", () =>
            {
                RayClick(Value<Button>("NotebookButton"));
                Expect(!Value<string>("NotebookVisibleText").Contains(answer), "Another person's notebook does not receive Ada's answer");
            });
            Add("Close different suspect notebook", () =>
            {
                RayClick(Value<Button>("NotebookCloseButton")); Expect(!Value<bool>("NotebookOpen"), "Notebook returns to interrogation");
                Capture(390, 844, "12-interrogation-portrait.png");
            });
            if (mode != "ui")
            {
                Add("Six suspects prepare", () =>
                {
                    EnterFixture("LN-50-A"); shell.Navigate(DossierPage.Interrogation);
                    shell.roster.GetComponent<ScrollRect>().horizontalNormalizedPosition = 1;
                });
                Add("Six suspects select", () =>
                {
                    var last = shell.roster.GetComponentsInChildren<Button>().Single(b => b.gameObject.activeInHierarchy && b.name == "Suspect 5"); RayClick(last);
                    Expect(shell.Case.suspects.Length == 6 && shell.Selected == 5 && shell.selectedName.text.Contains(shell.Case.suspects[5].name), "Late case's sixth unique suspect is selectable through actual raycast");
                    Capture(1280, 720, "13-six-suspects.png");
                });
                Add("Six suspects portrait", () => Capture(390, 844, "13-six-suspects-portrait.png"));
                Add("Isolated disk write failure", CheckSaveFailure);
            }
            Add("First wrong", () => { EnterFixture("LN-01-A"); CollectRequired(); previousCase = shell.Case.id; previousCulprit = shell.Case.culpritId; GuessWrong(0); Expect(shell.Session.AttemptsLeft == 1 && shell.Session.Outcome == CaseOutcome.Active, "First wrong accusation leaves one guess"); Remember(); Call("Load"); ExpectRemembered("Reload after first wrong"); });
            Add("Second correct", () => { Guess(shell.Case.culpritId); Expect(shell.Session.Outcome == CaseOutcome.Won, "Second guess correct wins"); });
            Add("Two wrong", () => { EnterFixture("LN-01-A"); CollectRequired(); GuessWrong(0); GuessWrong(1); Expect(shell.Session.Outcome == CaseOutcome.Lost && shell.Session.DefeatMessage == "Zanlı kaçtı", "Second wrong yields exact defeat message"); });
            Add("Actual alternative", () => { shell.ContinueCampaign(); Expect(shell.Case.id != previousCase && shell.Case.culpritId != previousCulprit && shell.Case.level == 1, "Real loss ContinueCampaign changes case and culprit at the same level"); Expect(shell.Found.Count == 0 && shell.Notes.Count == 0 && Strings("FoundForensicIds").Length == 0, "New case does not inherit prior observations or notes"); });
            Add("Create process resume fixture", () =>
            {
                shell.Navigate(DossierPage.CrimeScene); Invoke("SetForensicMode", true); Invoke("CollectForensicTrace", 0); shell.CloseModal(); Invoke("SetForensicMode", false);
                CollectRequired(); shell.Navigate(DossierPage.Interrogation); shell.SelectSuspect(2); shell.Question(false); GuessWrong(0);
                shell.SelectSuspect(2); Invoke("OpenPersonPage", shell.Case.suspects[2].id); Remember();
                File.WriteAllText(ResumePath, JsonUtility.ToJson(remembered, true));
                Expect(remembered.forensic.Length > 0 && remembered.notes.Length > 0 && shell.Session.AttemptsLeft == 1, "Process restart fixture has evidence, trace, note, page and reduced guesses");
            });
        }

        static void AddRoom(string caseId, string roomId, bool fixture)
        {
            Add(roomId + " setup", () =>
            {
                if (fixture) EnterFixture(caseId);
                shell.Navigate(DossierPage.CrimeScene); app.gesture.ResetView();
                Expect(shell.Case.id == caseId && shell.CurrentRoomId == roomId, "Correct case-room binding: " + caseId);
                Expect(!Value<bool>("ForensicMode"), "Room starts in normal lighting: " + roomId);
                int required = shell.Case.requiredEvidenceIds.Length;
                RayClick(Value<Button>("ForensicButton"));
                Expect(Value<bool>("ForensicMode") && shell.Case.requiredEvidenceIds.Length == required, "Forensic toggle preserves accusation threshold: " + roomId);
                Expect(Components("ForensicTraces").Length >= 2, "Authored finger and foot trace targets exist: " + roomId);
                Capture(1280, 720, "02-" + roomId + "-forensic.png");
            });
            for (int index = 0; index < 2; index++)
            {
                int i = index;
                Add(roomId + " trace inspect " + i, () =>
                {
                    int before = Strings("FoundForensicIds").Length;
                    Component trace = Components("ForensicTraces")[i];
                    app.gesture.Focus((RectTransform)trace.transform);
                    RayClick((RectTransform)trace.transform, trace.gameObject);
                    Expect(shell.ModalOpen && Strings("FoundForensicIds").Length == before, "Trace raycast inspects without automatic collection: " + roomId + "/" + i);
                    CheckRoomInputBlocked();
                    if (i == 0) Capture(1280, 720, "05-" + roomId + "-trace-inspection.png");
                });
                Add(roomId + " trace collect " + i, () =>
                {
                    var buttons = shell.modal.GetComponentsInChildren<Button>().Where(b => b.isActiveAndEnabled && b.interactable && b != shell.closeModal).ToArray();
                    var collect = buttons.FirstOrDefault(b => (b.GetComponentInChildren<Text>()?.text ?? "").IndexOf("kaydet", StringComparison.OrdinalIgnoreCase) >= 0 || (b.GetComponentInChildren<Text>()?.text ?? "").IndexOf("ekle", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!collect) throw new Exception("Trace collection action not found");
                    RayClick(collect); shell.CloseModal(); int count = Strings("FoundForensicIds").Length;
                    Invoke("CollectForensicTrace", i); shell.CloseModal();
                    Expect(count == i + 1 && Strings("FoundForensicIds").Length == count, "Trace collection is idempotent: " + roomId + "/" + i);
                    Expect(shell.Session.AttemptsLeft == 2, "Trace does not consume a guess: " + roomId + "/" + i);
                });
            }
            Add(roomId + " trace file", () =>
            {
                var observations = Objects("ForensicObservations");
                Expect(observations.Length == 2 && observations.All(o => ReadMember<Sprite>(o, "art")), "Found traces have inspection art: " + roomId);
                Invoke("SetForensicMode", false); Expect(!Value<bool>("ForensicMode"), "Normal lighting is recoverable: " + roomId);
                shell.Navigate(DossierPage.File); Invoke("OpenBook"); SelectSection("Evidence");
                string pages = AllBookText();
                Expect(observations.All(o => pages.Contains(ReadMember<string>(o, "title"))), "Collected forensic observations appear in file: " + roomId);
                shell.Navigate(DossierPage.CrimeScene); Remember(); Call("Load"); ExpectRemembered("Trace save reload " + roomId);
                if (roomId != "study") Expect(shell.SceneProps.Count > 3, "Room interactions expanded beyond the old three: " + roomId);
                CheckPanZoom(); Capture(1280, 720, "03-" + roomId + "-normal.png");
            });
            Add(roomId + " motion begin", () =>
            {
                if (roomId == "study")
                {
                    var chair = app.Find("chair"); BeginMotion(chair.moving); chair.Activate();
                }
                else
                {
                    prop = shell.SceneProps.First(p => p.moving && p.motion != SceneMotion.Switch); propPosition = prop.moving.anchoredPosition3D; propScale = prop.moving.localScale; propRotation = prop.moving.localRotation;
                    BeginMotion(prop.moving); prop.Activate();
                    foreach (var observation in roomMotions) if (observation.observer) UnityEngine.Object.Destroy(observation.observer.gameObject);
                    roomMotions.Clear();
                    foreach (var target in shell.SceneProps.Where(p => p.moving && p != prop))
                    {
                        var observer = new GameObject("QA motion " + target.id).AddComponent<ExpansionMotionProbe>();
                        var record = new SceneMotionObservation { prop = target, observer = observer, position = target.moving.anchoredPosition3D, scale = target.moving.localScale, taps = target.Taps, wasOpen = target.IsOpen };
                        observer.Begin(target.moving); target.Activate(); roomMotions.Add(record);
                    }
                }
            }, .08);
            Add(roomId + " observed motion", () =>
            {
                Expect(probe.ObservedMotion, "Own rendered object moves over multiple actual frames: " + roomId);
                motionSamples.Add(roomId + ": " + probe.Metrics); probe.Stop();
                if (roomId != "study") foreach (var observation in roomMotions)
                {
                    var target = observation.prop;
                    Expect(target.Taps == observation.taps + 1, "Decor action is counted once: " + roomId + "/" + target.id);
                    if (target.motion == SceneMotion.Switch) Expect(target.effect && target.effect.activeSelf == target.IsOpen && target.IsOpen != observation.wasOpen, "Switch toggles its local effect: " + roomId + "/" + target.id);
                    else Expect(observation.observer.ObservedMotion, "Decor's own transform changes over actual frames: " + roomId + "/" + target.id);
                    motionSamples.Add(roomId + "/" + target.id + ": " + observation.observer.Metrics); observation.observer.Stop();
                }
            }, .8);
            Add(roomId + " rapid taps", () =>
            {
                if (roomId == "study") { for (int i = 0; i < 12; i++) app.Find("chair").Activate(); }
                else for (int i = 0; i < 12; i++) { prop.Activate(); foreach (var observation in roomMotions) observation.prop.Activate(); }
            }, 1.1);
            Add(roomId + " motion bounds", () =>
            {
                if (roomId == "study") Expect(!app.Find("chair").Moving, "Original chair settles after rapid taps");
                else Expect(!prop.Moving && Vector3.Distance(prop.moving.anchoredPosition3D, propPosition) < 120 && Vector3.Distance(prop.moving.localScale, propScale) < 1, "Rapid taps settle inside the object's motion bounds: " + roomId);
                if (roomId != "study") foreach (var observation in roomMotions)
                    Expect(!observation.prop.Moving && Vector3.Distance(observation.prop.moving.anchoredPosition3D, observation.position) < 120 && Vector3.Distance(observation.prop.moving.localScale, observation.scale) < 1, "Rapid decor taps settle without unbounded drift: " + roomId + "/" + observation.prop.id);
            });
            if (roomId != "study") Add(roomId + " decor raycast coverage", () =>
            {
                int found = shell.Found.Count; app.gesture.SetZoom(1.45f);
                foreach (var target in shell.SceneProps)
                {
                    int taps = target.Taps; bool inspection = RayClickProp(target);
                    Expect(target.Taps == taps + 1 && shell.ModalOpen == inspection && shell.Found.Count == found, "Actual polygon raycast reaches its decor action" + (inspection ? " and evidence inspection" : "") + ": " + roomId + "/" + target.id);
                    if (inspection) shell.CloseModal();
                }
                app.gesture.ResetView();
            }, 1.1);
            if (roomId == "notary" || roomId == "cinema")
            {
                Add(roomId + " chair motion capture begin", () =>
                {
                    var chair = shell.SceneProps.Single(p => p.id == (roomId == "notary" ? "notaryChair" : "cinemaChair"));
                    BeginMotion(chair.moving); chair.Activate();
                }, .12);
                Add(roomId + " chair motion capture", () =>
                {
                    Expect(probe.ObservedMotion, "Chair has actual moving-frame evidence: " + roomId);
                    motionSamples.Add(roomId + " chair snapshot: " + probe.Metrics); probe.Stop();
                    Capture(1280, 720, "04-" + roomId + "-chair-in-motion.png");
                });
            }
        }

        static void BuildResumeSteps()
        {
            Add("Process resume menu", () =>
            {
                remembered = JsonUtility.FromJson<ResumeExpected>(File.ReadAllText(ResumePath));
                Expect(shell.FrontEndOpen && shell.FrontEndPlayButton.GetComponentInChildren<Text>().text == "DEVAM ET", "New Unity process detects the prior isolated save");
                ExpectRemembered("New process initial load");
            });
            Add("Process continue", () =>
            {
                RayClick(shell.FrontEndPlayButton); ExpectRemembered("DEVAM ET across process restart");
                Expect(!Value<bool>("ForensicMode"), "Transient forensic view does not unexpectedly reopen on restart");
                Capture(1280, 720, "14-resumed-file.png");
            });
        }
        static void BuildCorruptSteps()
        {
            Add("Malformed save protected", () =>
            {
                Expect(shell.FrontEndOpen && shell.FrontEndPlayButton.GetComponentInChildren<Text>().text == "ODAYI İNCELE", "Cross-case forensic ID in v3 save produces the protected recovery menu");
                Expect(File.ReadAllText(shell.SavePath) == CorruptFixture, "Invalid save is not silently overwritten on launch");
                RayClick(shell.FrontEndPlayButton);
                Expect(shell.ModalOpen && shell.modalTitle.text == "Kayıt okunamadı", "Protected recovery explains unreadable save");
                shell.CloseModal(); shell.Navigate(DossierPage.Interrogation); shell.SelectSuspect(0);
                string session = shell.Session.Serialize(); shell.RequestAccusation(); shell.ConfirmAccusation();
                Expect(shell.Session.Serialize() == session && !shell.ModalOpen && !shell.accuseButton.interactable, "Unverified save cannot consume guesses or accept an accusation");
                shell.ShowMainMenu();
                Expect(File.ReadAllText(shell.SavePath) == CorruptFixture, "Page changes and return to menu preserve the unreadable save bytes");
                Capture(1280, 720, "15-protected-save.png");
            });
        }
        static void BuildLateSteps()
        {
            warnings.Add("TARGETED LATE-CASE RUN: LN-50-B six-suspect UI only; not the full 610-artwork acceptance.");
            Add("Late case prepare", () =>
            {
                RayClick(shell.FrontEndPlayButton); EnterFixture("LN-50-B"); shell.Navigate(DossierPage.Interrogation);
                shell.roster.GetComponent<ScrollRect>().horizontalNormalizedPosition = 1;
            });
            Add("Late case sixth person", () =>
            {
                var last = shell.roster.GetComponentsInChildren<Button>().Single(b => b.gameObject.activeInHierarchy && b.name == "Suspect 5"); RayClick(last);
                Expect(shell.Selected == 5 && shell.Case.suspects.Length == 6 && shell.selectedName.text.Contains(shell.Case.suspects[5].name), "Late-case sixth suspect is selected with real EventSystem raycast");
                RayClick(shell.roleButton); answer = Value<string>("CurrentAnswerText"); personId = shell.Case.suspects[5].id;
                Expect(shell.Notes.Contains(personId + "|role") && !string.IsNullOrEmpty(answer), "Sixth person's own question and note are linked");
                Capture(1280, 720, "21-late-six-suspects.png");
            });
            Add("Late portrait layout", () => Capture(390, 844, "22-late-six-suspects-portrait.png"));
            Add("Late notebook", () =>
            {
                RayClick(Value<Button>("NotebookButton")); Expect(Value<bool>("NotebookOpen") && Value<string>("NotebookVisibleText").Contains(answer), "Sixth person's answer is readable in notebook");
            });
            Add("Late person dossier", () =>
            {
                RayClick(Value<Button>("NotebookFileButton"));
                Expect(Value<int>("BookPageIndex") == 5 && Value<string>("BookVisibleText").Contains(answer) && Value<string>("BookVisibleText").Contains(shell.Case.suspects[5].name), "Sixth person's photo page receives the same note");
                Capture(1280, 720, "23-late-sixth-person-file.png");
            });
        }
        static void ValidateCharacters()
        {
            var type = typeof(DossierShell).Assembly.GetType("LexiconNoir.V01.CharacterCatalog", true);
            var portrait = type.GetMethod("Portrait", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            var head = type.GetMethod("Head", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            var retain = type.GetMethod("RetainCase", BindingFlags.Public | BindingFlags.Static);
            var get = type.GetMethod("Get", BindingFlags.Public | BindingFlags.Static);
            Expect(portrait != null && head != null && retain != null && get != null, "Character catalog exposes stable person-ID lookups and bounded case cache");
            var ids = catalog.cases.SelectMany(c => c.suspects.Select(s => s.id).Concat(new[] { c.subject.id })).ToArray();
            var regions = new HashSet<string>(StringComparer.Ordinal); var keys = new HashSet<string>(StringComparer.Ordinal);
            var scope = mode == "ui" ? catalog.cases.Where(c => c.id == "LN-01-A" || c.id == "LN-02-A" || c.id == "LN-03-A" || c.id == "LN-01-B").ToArray() : catalog.cases;
            foreach (var definition in scope)
            {
                retain.Invoke(null, new object[] { definition.id });
                foreach (string id in definition.suspects.Select(s => s.id).Concat(new[] { definition.subject.id }))
                {
                    var record = get.Invoke(null, new object[] { id });
                    if (ReadMember<string>(record, "caseId") != definition.id || !keys.Add(ReadMember<string>(record, "ArtKey"))) throw new Exception("Wrong case binding or repeated artwork key: " + id);
                    var p = portrait.Invoke(null, new object[] { id }) as Sprite; var h = head.Invoke(null, new object[] { id }) as Sprite;
                    if (!p || !h) throw new Exception("Missing character art: " + id);
                    if (Region(p) != Region(portrait.Invoke(null, new object[] { id }) as Sprite)) throw new Exception("Unstable portrait mapping: " + id);
                    if (p.texture != h.texture || !p.rect.Contains(h.rect.min) || !p.rect.Contains(h.rect.max)) throw new Exception("Portrait/head identity uses different source cells: " + id);
                    if (p.rect.xMin < 0 || p.rect.yMin < 0 || p.rect.xMax > p.texture.width || p.rect.yMax > p.texture.height) throw new Exception("Atlas bounds invalid: " + id);
                    if (!regions.Add(Region(p))) throw new Exception("Repeated portrait region: " + id + " / " + Region(p));
                    art.portraits++; art.heads++;
                }
                if ((int)type.GetProperty("LoadedAtlasCount").GetValue(null) > 2) throw new Exception("Character cache retained unrelated cases: " + definition.id);
            }
            retain.Invoke(null, new object[] { shell.Case.id }); Call("BuildRoster"); shell.Refresh();
            art.cases = catalog.cases.Length; art.people = ids.Length; art.uniquePortraitRegions = regions.Count;
            Expect(art.cases == 100 && art.people == 610 && ids.Distinct().Count() == 610, "100 cases and 610 distinct people in the visual mapping");
            int expected = mode == "ui" ? 16 : 610;
            Expect(art.portraits == expected && art.heads == expected && art.uniquePortraitRegions == expected, mode == "ui" ? "DIAGNOSTIC: only 16 people in four pilot cases have verified portrait/head assets" : "All 610 IDs have unique portrait regions and matching head sources");
        }
        static string Region(Sprite sprite) => sprite ? sprite.texture.name + ":" + sprite.rect.x + "," + sprite.rect.y + "," + sprite.rect.width + "," + sprite.rect.height : "missing";
        static void CheckSaveFailure()
        {
            EnterFixture("LN-01-A"); string original = shell.SavePath, originalBytes = File.ReadAllText(original);
            string blocker = Path.Combine(Isolated, "qa-save-path-is-a-file"); File.WriteAllText(blocker, "QA-owned regular file; intentionally cannot contain a save directory.");
            var field = typeof(DossierShell).GetField("savePath", BindingFlags.Instance | BindingFlags.NonPublic);
            expectedSaveFailure = true;
            try
            {
                field.SetValue(shell, Path.Combine(blocker, "lexicon-dossier-v01.json"));
                shell.Navigate(DossierPage.Interrogation); shell.SelectSuspect(0); shell.Question(false);
                Expect(!shell.LastSaveSucceeded && shell.Notes.Contains(shell.Case.suspects[0].id + "|role"), "Failed disk write keeps the question note only in the active session");
                string bubble = string.Join("\n", shell.interrogation.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy).Select(t => t.text));
                Expect(bubble.Contains("disk kaydı tamamlanamadı") && !bubble.Contains("✓ Deftere ve dosyaya kaydedildi."), "Speech feedback does not claim a failed disk save succeeded");
                Invoke("OpenNotebook"); Expect(Value<string>("NotebookVisibleText").Contains("Disk kaydı tamamlanamadı"), "Notebook visibly distinguishes session-only notes after disk failure"); Invoke("CloseNotebook");
                shell.Navigate(DossierPage.CrimeScene); shell.Collect(0);
                string inspection = string.Join("\n", shell.modalBody.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy).Select(t => t.text));
                Expect(!shell.LastSaveSucceeded && shell.Found.Contains(shell.Case.evidence[0].id) && inspection.Contains("diske kaydedilemedi") && !inspection.Contains("✓ Dosyaya kaydedildi"), "Evidence inspection does not claim a failed disk save succeeded");
                shell.CloseModal(); Invoke("SetForensicMode", true); Invoke("CollectForensicTrace", 0);
                inspection = string.Join("\n", shell.modalBody.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy).Select(t => t.text));
                Expect(!shell.LastSaveSucceeded && Strings("FoundForensicIds").Length == 1 && inspection.Contains("diske kaydedilemedi") && !inspection.Contains("✓ Kriminal gözlem dosyada kayıtlı"), "Forensic inspection distinguishes an unsaved session observation");
                Expect(File.ReadAllText(original) == originalBytes, "Injected failure does not overwrite the last valid QA save");
                shell.CloseModal(); Invoke("SetForensicMode", false);
            }
            finally { field.SetValue(shell, original); expectedSaveFailure = false; }
            Call("Save");
            var restored = JsonUtility.FromJson<DossierSave>(File.ReadAllText(original));
            Expect(shell.LastSaveSucceeded && restored.notes.Length == 1 && restored.evidence.Length == 1 && restored.forensicObservations.Length == 1, "Restoring the valid path persists the retained note, evidence and forensic observation");
        }
        static void CheckLegacy(int version)
        {
            EnterFixture("LN-02-A", version, true);
            Expect(shell.Case.id == "LN-02-A" && shell.Session.AttemptsLeft == 1 && shell.Notes.Contains("LN-02-A-S1|role"), "Legacy v" + version + " preserves case, reduced guesses and note");
            shell.Navigate(DossierPage.Interrogation); shell.SelectSuspect(0); Invoke("OpenNotebook");
            Expect(Value<string>("NotebookVisibleText").Length > 0, "Legacy v" + version + " note is readable in the desk notebook");
            Invoke("CloseNotebook");
            string saved = File.ReadAllText(shell.SavePath);
            Expect(JsonUtility.FromJson<DossierSave>(saved).version >= 3, "Legacy v" + version + " upgrades to new version when saved");
        }
        static void EnterFixture(string caseId, int version = 2, bool withProgress = false)
        {
            if (catalog == null) catalog = CaseCatalog.LoadAll();
            var definition = catalog.cases.Single(c => c.id == caseId);
            var session = new CaseSession(definition);
            if (withProgress) session.Submit(definition.suspects.First(s => s.id != definition.culpritId).id, "qa-legacy-wrong");
            var state = new LegacySave { version = version, caseId = caseId, session = session.Serialize(), campaign = new CampaignProgress(catalog.cases, caseId).Serialize(), evidence = withProgress ? definition.requiredEvidenceIds : Array.Empty<string>(), notes = withProgress ? new[] { definition.suspects[0].id + "|role" } : Array.Empty<string>(), links = Array.Empty<string>(), selected = 0, page = 0 };
            File.WriteAllText(shell.SavePath, JsonUtility.ToJson(state, true));
            shell.CloseModal(); Call("Load");
            typeof(DossierShell).Assembly.GetType("LexiconNoir.V01.CharacterCatalog", true).GetMethod("RetainCase").Invoke(null, new object[] { shell.Case.id });
            Call("SetupTargets"); Call("BuildRoster"); shell.Refresh(); shell.Navigate(DossierPage.CrimeScene); app.gesture.ResetView();
        }
        static void CollectRequired()
        {
            foreach (string id in shell.Case.requiredEvidenceIds) shell.Collect(Array.FindIndex(shell.Case.evidence, e => e.id == id));
            shell.CloseModal();
        }
        static void GuessWrong(int index) => Guess(shell.Case.suspects.Where(s => s.id != shell.Case.culpritId).ElementAt(index).id);
        static void Guess(string id) { shell.SelectSuspect(Array.FindIndex(shell.Case.suspects, s => s.id == id)); shell.RequestAccusation(); shell.ConfirmAccusation(); shell.CloseModal(); }
        static void Remember()
        {
            remembered = new ResumeExpected { caseId = shell.Case.id, session = shell.Session.Serialize(), evidence = shell.Found.OrderBy(x => x).ToArray(), notes = shell.Notes.OrderBy(x => x).ToArray(), forensic = Strings("FoundForensicIds").OrderBy(x => x).ToArray(), selected = shell.Selected, page = (int)shell.Page, characterRegion = Region(shell.portrait.sprite), bookOpen = Value<bool>("BookOpen"), bookPage = Value<int>("BookPageIndex"), bookSection = ReadProperty("BookSection").ToString() };
        }
        static void ExpectRemembered(string label)
        {
            Expect(shell.Case.id == remembered.caseId && shell.Session.Serialize() == remembered.session && shell.Selected == remembered.selected && (int)shell.Page == remembered.page, label + ": case/session/selection/navigation");
            Expect(shell.Found.OrderBy(x => x).SequenceEqual(remembered.evidence) && shell.Notes.OrderBy(x => x).SequenceEqual(remembered.notes) && Strings("FoundForensicIds").OrderBy(x => x).SequenceEqual(remembered.forensic), label + ": evidence/notes/forensic observations");
            // The saved book state is observed independently from raw save JSON.
            Expect(Value<bool>("BookOpen") == remembered.bookOpen && Value<int>("BookPageIndex") == remembered.bookPage && ReadProperty("BookSection").ToString() == remembered.bookSection, label + ": physical file reading state");
            Expect(Region(shell.portrait.sprite) == remembered.characterRegion, label + ": selected portrait identity");
        }
        static void CheckRoomInputBlocked()
        {
            var position = app.gesture.world.anchoredPosition; float zoom = app.gesture.zoom;
            app.gesture.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.up });
            app.gesture.OnBeginDrag(new PointerEventData(EventSystem.current)); app.gesture.OnDrag(new PointerEventData(EventSystem.current) { delta = new Vector2(100, 20) });
            Expect(app.gesture.world.anchoredPosition == position && app.gesture.zoom == zoom && !app.gesture.IsDragging, "Reading/modal view blocks background pan and zoom");
        }
        static void CheckPanZoom()
        {
            app.gesture.ResetView(); app.gesture.SetZoom(1.7f); var before = app.gesture.world.anchoredPosition;
            var data = new PointerEventData(EventSystem.current) { delta = new Vector2(-120, 20) };
            app.gesture.OnBeginDrag(data); app.gesture.OnDrag(data); app.gesture.OnEndDrag(data);
            Expect(app.gesture.world.anchoredPosition != before && !app.gesture.IsDragging, "Room pan works with expanded targets: " + shell.CurrentRoomId);
            int found = Strings("FoundForensicIds").Length;
            Invoke("SetForensicMode", true);
            var trace = Components("ForensicTraces").First();
            ExecuteEvents.Execute(trace.gameObject, new PointerEventData(EventSystem.current) { dragging = true }, ExecuteEvents.pointerClickHandler);
            Expect(!shell.ModalOpen && Strings("FoundForensicIds").Length == found, "Drag does not inspect or collect a forensic target");
            Invoke("SetForensicMode", false);
            app.gesture.ResetView();
        }
        static void BeginMotion(RectTransform transform)
        {
            if (!probe) probe = new GameObject("QA actual-frame observer").AddComponent<ExpansionMotionProbe>();
            probe.Begin(transform); waitMotion = true; motionDeadline = EditorApplication.timeSinceStartup + 2;
        }

        static object ReadProperty(string name)
        {
            var p = typeof(DossierShell).GetProperty(name, PublicInstance);
            if (p == null) throw new MissingMemberException("DossierShell." + name);
            return p.GetValue(shell);
        }
        static T Value<T>(string name) => (T)ReadProperty(name);
        static string[] Strings(string name) => ((IEnumerable)ReadProperty(name)).Cast<string>().ToArray();
        static object[] Objects(string name) => ((IEnumerable)ReadProperty(name)).Cast<object>().ToArray();
        static Component[] Components(string name) => Objects(name).Cast<Component>().ToArray();
        static T ReadMember<T>(object value, string name)
        {
            var t = value.GetType(); var f = t.GetField(name); if (f != null) return (T)f.GetValue(value);
            var p = t.GetProperty(name); if (p != null) return (T)p.GetValue(value);
            throw new MissingMemberException(t.Name + "." + name);
        }
        static object Invoke(string name, params object[] args)
        {
            var method = typeof(DossierShell).GetMethods(PublicInstance).SingleOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length);
            if (method == null) throw new MissingMethodException("DossierShell." + name);
            return method.Invoke(shell, args);
        }
        static void Call(string name) => typeof(DossierShell).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shell, null);
        static void SelectSection(string name)
        {
            var method = typeof(DossierShell).GetMethod("SelectBookSection", PublicInstance);
            method.Invoke(shell, new[] { Enum.Parse(method.GetParameters()[0].ParameterType, name) });
        }
        static string AllBookText()
        {
            var seen = new List<string>(); int count = Value<int>("BookPageCount"), start = Value<int>("BookPageIndex");
            for (int i = 0; i < count; i++) Invoke("PreviousBookPage");
            for (int i = 0; i < count; i++) { seen.Add(Value<string>("BookVisibleText")); Invoke("NextBookPage"); }
            for (int i = 0; i < count; i++) Invoke("PreviousBookPage");
            for (int i = 0; i < start; i++) Invoke("NextBookPage");
            return string.Join("\n", seen);
        }
        static void RayClick(Button button) { if (!button || !button.interactable) throw new Exception("Missing/disabled button"); RayClick((RectTransform)button.transform, button.gameObject); }
        static bool RayClickProp(SceneProp target)
        {
            var camera = app.GetComponent<Canvas>().worldCamera;
            var blockers = new HashSet<string>();
            foreach (var piece in target.GetComponentsInChildren<ScenePieceGraphic>())
            {
                if (!piece.raycastTarget || piece.outline == null || piece.outline.Length < 3) continue;
                float minX = piece.outline.Min(p => p.x), maxX = piece.outline.Max(p => p.x), minY = piece.outline.Min(p => p.y), maxY = piece.outline.Max(p => p.y);
                var center = new Vector3((minX + maxX) * .5f - piece.origin.x, piece.origin.y - (minY + maxY) * .5f);
                var local = app.gesture.world.InverseTransformPoint(piece.transform.TransformPoint(center));
                var view = (RectTransform)app.gesture.transform; float scale = app.gesture.world.localScale.x;
                app.gesture.world.anchoredPosition = new Vector2(view.rect.width * .5f - local.x * scale, -view.rect.height * .45f - local.y * scale);
                app.gesture.Clamp(); Canvas.ForceUpdateCanvases(); shell.LayoutNow(); Canvas.ForceUpdateCanvases();
                for (int y = 1; y < 12; y++) for (int x = 1; x < 12; x++)
                {
                    var vertex = new Vector3(Mathf.Lerp(minX, maxX, x / 12f) - piece.origin.x, piece.origin.y - Mathf.Lerp(minY, maxY, y / 12f));
                    var point = RectTransformUtility.WorldToScreenPoint(camera, piece.transform.TransformPoint(vertex));
                    if (point.x < 0 || point.y < 0 || point.x >= Screen.width || point.y >= Screen.height || !piece.IsRaycastLocationValid(point, camera)) continue;
                    var data = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left, clickCount = 1 };
                    var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
                    if (hits.Count == 0) continue;
                    var receiver = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                    var evidenceTarget = receiver ? receiver.GetComponent<SceneEvidenceTarget>() : null;
                    bool inspection = evidenceTarget && evidenceTarget.GetComponentInParent<SceneProp>() == target;
                    if (receiver != target.gameObject && !inspection) { blockers.Add(hits[0].gameObject.name); continue; }
                    ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerUpHandler); ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerClickHandler); return inspection;
                }
            }
            throw new Exception("No accessible polygon tap for decor " + target.id + "; blockers=" + string.Join(",", blockers));
        }
        static void RayClick(RectTransform rect, GameObject expected)
        {
            Canvas.ForceUpdateCanvases(); shell.LayoutNow(); Canvas.ForceUpdateCanvases();
            var camera = app.GetComponent<Canvas>().worldCamera;
            var locations = new List<Vector2> { rect.rect.center };
            var diagnostics = new HashSet<string>();
            for (int y = 1; y < 5; y++) for (int x = 1; x < 5; x++) locations.Add(new Vector2(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, x / 5f), Mathf.Lerp(rect.rect.yMin, rect.rect.yMax, y / 5f)));
            foreach (var location in locations)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(location));
                if (point.x < 0 || point.y < 0 || point.x > Screen.width || point.y > Screen.height) { diagnostics.Add("outside screen " + point); continue; }
                var data = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left, clickCount = 1 };
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
                if (hits.Count == 0) { diagnostics.Add("no hit"); continue; }
                var receiver = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                if (receiver != expected) { diagnostics.Add(hits[0].gameObject.name + " -> " + (receiver ? receiver.name : "no pointer handler")); continue; }
                ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(receiver, data, ExecuteEvents.pointerClickHandler);
                return;
            }
            throw new Exception("No unobstructed EventSystem tap for " + expected.name + "; active=" + expected.activeInHierarchy + "; screen=" + Screen.width + "x" + Screen.height + "; blockers=" + string.Join(";", diagnostics));
        }
        static void Capture(int width, int height, string name)
        {
            render = new RenderTexture(width, height, 24); render.Create(); screenshot = name; captureFrames = 0; frozen.Clear();
            Freeze(app); Freeze(app.gesture); Freeze(shell);
            foreach (var p in app.props) Freeze(p); foreach (var p in shell.SceneProps) Freeze(p);
            var canvas = app.GetComponent<Canvas>(); Freeze(canvas.GetComponent<CanvasScaler>()); canvas.scaleFactor = height / 720f; Camera.main.targetTexture = render;
        }
        static void Freeze(Behaviour component) { if (component && !frozen.ContainsKey(component)) { frozen.Add(component, component.enabled); component.enabled = false; } }
        static void WriteCapture()
        {
            Canvas.ForceUpdateCanvases(); app.RefreshLayout(); Canvas.ForceUpdateCanvases(); shell.LayoutNow(); shell.LayoutFrontEnd(); Canvas.ForceUpdateCanvases();
            if (app.gesture.gameObject.activeInHierarchy) app.gesture.ResetView();
            if (!shell.FrontEndOpen)
                foreach (var button in new[] { shell.crimeTab, shell.interrogationTab, shell.fileTab })
                {
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(shell.shell, button.transform); var area = shell.shell.rect;
                    Expect(bounds.min.x >= area.xMin - .5f && bounds.max.x <= area.xMax + .5f && bounds.min.y >= area.yMin - .5f && bounds.max.y <= area.yMax + .5f, "Navigation stays in the safe layout: " + screenshot + "/" + button.name);
                }
            if (!shell.FrontEndOpen && shell.Page == DossierPage.Interrogation)
            {
                var selected = shell.roster.GetComponentsInChildren<Button>().Single(b => b.gameObject.activeInHierarchy && b.name == "Suspect " + shell.Selected);
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(shell.roster, selected.transform);
                Expect(bounds.min.x >= shell.roster.rect.xMin - .5f && bounds.max.x <= shell.roster.rect.xMax + .5f, "Selected suspect card stays visible after aspect-ratio change: " + screenshot);
            }
            Camera.main.Render(); var old = RenderTexture.active; RenderTexture.active = render;
            var texture = new Texture2D(render.width, render.height, TextureFormat.RGB24, false); texture.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, screenshot), texture.EncodeToPNG());
            if (shell.Page == DossierPage.Interrogation && shell.Case.suspects.Length == 6 && render.width < render.height)
            {
                var scroll = shell.roster.GetComponent<ScrollRect>(); int selected = shell.Selected;
                scroll.horizontalNormalizedPosition = 0; shell.LayoutNow(); Canvas.ForceUpdateCanvases(); shell.LayoutNow();
                Expect(scroll.horizontalNormalizedPosition < .01f && shell.Selected == selected, "Manual roster scroll is preserved on unchanged layout; selection is not forced every frame");
                scroll.horizontalNormalizedPosition = 1;
            }
            RenderTexture.active = old; Camera.main.targetTexture = null; render.Release(); UnityEngine.Object.DestroyImmediate(render); UnityEngine.Object.DestroyImmediate(texture); render = null;
            screenshots.Add(screenshot);
            foreach (var pair in frozen) if (pair.Key) pair.Key.enabled = pair.Value; frozen.Clear();
            Canvas.ForceUpdateCanvases(); app.RefreshLayout(); shell.LayoutNow(); Canvas.ForceUpdateCanvases(); next = EditorApplication.timeSinceStartup + .7;
        }
        static void Finish(bool success)
        {
            SessionState.SetBool(RunKey, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
            Directory.CreateDirectory(Output);
            var report = new Report { success = success, generatedUtc = DateTime.UtcNow.ToString("O"), editor = Application.unityVersion, environment = "Isolated Unity Play Mode, EventSystem raycasts and native Canvas captures; not a device/performance test", isolatedSave = Isolated, mode = mode, lastStep = currentStep, checks = checks.ToArray(), errors = errors.ToArray(), warnings = warnings.ToArray(), screenshots = screenshots.ToArray(), motionSamples = motionSamples.ToArray(), artCoverage = art };
            File.WriteAllText(Path.Combine(Output, mode == "fresh" ? "results.json" : mode + "-results.json"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(success ? 0 : 1);
        }
    }

    [DefaultExecutionOrder(10000)]
    public sealed class ExpansionMotionProbe : MonoBehaviour
    {
        RectTransform subject; Vector3 position, scale; Quaternion rotation; bool recording;
        int samples, changed; float distance, scaleDelta, angle;
        public bool ObservedMotion => samples >= 3 && changed >= 2;
        public string Metrics => "samples=" + samples + ", changed=" + changed + ", position=" + distance.ToString("F4") + ", scale=" + scaleDelta.ToString("F4") + ", angle=" + angle.ToString("F4");
        public void Begin(RectTransform target) { subject = target; position = target.anchoredPosition3D; scale = target.localScale; rotation = target.localRotation; samples = changed = 0; distance = scaleDelta = angle = 0; recording = true; }
        public void Stop() { recording = false; }
        void LateUpdate()
        {
            if (!recording || !subject) return; samples++;
            float p = Vector3.Distance(position, subject.anchoredPosition3D), s = Vector3.Distance(scale, subject.localScale), r = Quaternion.Angle(rotation, subject.localRotation);
            distance = Mathf.Max(distance, p); scaleDelta = Mathf.Max(scaleDelta, s); angle = Mathf.Max(angle, r);
            if (p > .001f || s > .001f || r > .001f) changed++;
        }
    }
}
