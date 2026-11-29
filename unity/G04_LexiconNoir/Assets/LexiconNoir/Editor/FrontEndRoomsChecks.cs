using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    // Runs against the saved scene, with a mandatory isolated save directory.
    [InitializeOnLoad] public static class FrontEndRoomsChecks
    {
        const string Key="LexiconNoir.FrontEndRoomsQA";
        sealed class Step { public string name; public Action action; public double delay; }
        [Serializable] sealed class Report { public bool success; public string editor,environment,isolatedSave; public string[] checks,errors,warnings,motionSamples; }
        static readonly Queue<Step> steps=new Queue<Step>();
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static readonly List<string> warnings=new List<string>(),motionSamples=new List<string>();
        static readonly Dictionary<Behaviour,bool> frozen=new Dictionary<Behaviour,bool>();
        static DossierShell shell; static RoomApplication app; static double began,next;
        static RenderTexture target; static int captureFrames; static string picture,currentStep;
        static RoomProp chair,lamp; static Vector3 chairPosition,lampPosition; static Quaternion chairRotation;
        static SceneProp movingProp; static Vector3 propPosition,propScale; static Quaternion propRotation;
        static FrontEndMotionProbe motionProbe; static bool probePending; static double probeDeadline;
        static string sessionBefore,caseBefore; static int foundBefore,notesBefore; static DossierPage pageBefore;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static string Output=>Path.Combine(Root,"Tools/FrontEndRoomsQA");
        static FrontEndRoomsChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void Run()
        {
            string isolated=Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");
            if(string.IsNullOrWhiteSpace(isolated)||Path.GetFullPath(isolated)==Path.GetFullPath(Application.persistentDataPath))
                throw new InvalidOperationException("FrontEndRoomsChecks requires an isolated LEXICON_QA_SAVE_DIR.");
            if(File.Exists(Path.Combine(isolated,"lexicon-dossier-v01.json")))
                throw new InvalidOperationException("Use a fresh QA directory; existing player/save files are never deleted by this runner.");
            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;BuildSteps();}
        static void Log(string message,string stack,LogType type)
        {
            stack=stack??string.Empty;
            if((type==LogType.Error||type==LogType.Exception||type==LogType.Assert)&&errors.Count<25)errors.Add(message+"\n"+stack);
            if(type!=LogType.Warning)return;
            warnings.Add(message+"\n"+stack);
            if((stack.Contains("DossierShell")&&stack.Contains("Save"))||(stack.Contains("GamePreferences")&&stack.Contains("Write")))
                errors.Add("Persistence warning: "+message+"\n"+stack);
        }
        static void Expect(bool ok,string label){if(!ok)throw new Exception("FAIL: "+label);checks.Add(label);}
        static void Add(string name,Action action,double delay=.15)=>steps.Enqueue(new Step{name=name,action=action,delay=delay});
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-began>300){errors.Add("Timeout: "+currentStep);Finish(false);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<10||EditorApplication.timeSinceStartup<next)return;
            try
            {
                shell=UnityEngine.Object.FindAnyObjectByType<DossierShell>();if(!shell||shell.Session==null||!shell.FrontEndRoot)return;
                app=shell.GetComponent<RoomApplication>();
                if(target){if(++captureFrames>=8)WriteCapture();return;}
                if(probePending)
                {
                    if(!motionProbe.ObservedMotion&&EditorApplication.timeSinceStartup<probeDeadline)return;
                    probePending=false;
                }
                if(steps.Count==0){Expect(errors.Count==0,"Unity Play Mode error/exception yok");Finish(true);return;}
                var step=steps.Dequeue();currentStep=step.name;step.action();next=EditorApplication.timeSinceStartup+step.delay;
            }
            catch(Exception error){errors.Add(currentStep+": "+error);Finish(false);}
        }
        static void BuildSteps()
        {
            Add("Fresh menu",()=>{
                Expect(shell.FrontEndOpen&&shell.FrontEndPage==FrontEndView.Main,"Açılış gerçek ana menü");
                Expect(shell.FrontEndPlayButton.GetComponentInChildren<Text>().text=="OYNA","Yeni kayıtta OYNA");
                Expect(!File.Exists(shell.SavePath)&&shell.Session.AttemptsLeft==2,"Menü açılışı vaka kaydı/can üretmez");
                Expect(!app.gesture.gameObject.activeInHierarchy,"Menüde oda girdisi kapalı");
                CheckMenuBlocker();Capture(1280,720,"01-menu-desktop.png");
            });
            Add("Wide menu",()=>Capture(2340,1080,"02-menu-wide.png"));
            Add("Portrait menu",()=>Capture(390,844,"03-menu-portrait.png"));
            Add("Settings buttons",()=>{
                RayClick((RectTransform)shell.FrontEndSettingsButton.transform,shell.FrontEndSettingsButton.gameObject);
                Expect(shell.FrontEndPage==FrontEndView.Settings,"AYARLAR gerçek raycast tıklamasıyla açıldı");
                shell.SetSoundEnabled(false);shell.SetLargeReadingText(true);
                var saved=GamePreferences.Read(shell.SettingsPath);
                Expect(!saved.soundEnabled&&saved.largeReadingText&&AudioListener.volume==0,"Ses ve metin tercihleri diskte ve oturumda");
                Expect(Path.GetDirectoryName(shell.SettingsPath)==Path.GetDirectoryName(shell.SavePath),"Ayar kaydı da QA klasöründe");
                Expect(!File.Exists(shell.SavePath)&&shell.Session.AttemptsLeft==2,"Ayarlar yeni oyunu başlatmaz");
                Capture(1280,720,"04-settings.png");
            });
            Add("Open help",()=>{
                shell.CloseFrontEndOverlay();shell.ShowHowToPlay();Expect(shell.FrontEndPage==FrontEndView.Help,"Nasıl oynanır ayrı içerik");
            });
            Add("Return from help",()=>{
                shell.CloseFrontEndOverlay();shell.SetSoundEnabled(true);shell.SetLargeReadingText(false);
            },.3);
            Add("Play from menu",()=>{
                RayClick((RectTransform)shell.FrontEndPlayButton.transform,shell.FrontEndPlayButton.gameObject);
                Expect(!shell.FrontEndOpen&&app.gesture.gameObject.activeInHierarchy&&app.gesture.enabled,"OYNA oda ve hareket girdisini açar");
                Expect(shell.CurrentRoomId=="study"&&shell.Case.id=="LN-01-A"&&app.props.Length==19,"İlk vaka ve mevcut 19 eşya korunur");
                Expect(File.Exists(shell.SavePath),"Oyun açıldığında kayıt oluşur");
                lamp=app.Find("lamp");chair=app.Find("chair");chairPosition=chair.moving.anchoredPosition3D;chairRotation=chair.moving.localRotation;
                lampPosition=lamp.transform.Find("Painted surface").GetComponent<RectTransform>().anchoredPosition3D;
                BeginMotion(chair.moving);lamp.Activate();chair.Activate();
            },.08);
            Add("Original motions",()=>{
                Expect(lamp.active&&lamp.effect.gameObject.activeSelf,"Eski lamba ışık efekti açılır");
                Expect(lamp.transform.Find("Painted surface").GetComponent<RectTransform>().anchoredPosition3D==lampPosition,"Eski lamba gövdesi hareketten etkilenmez");
                AssertMotion("Eski sandalye gerçek karelerde hareket eder");
                Capture(1280,720,"05-study-motion.png");
            },.5);
            Add("Original settle",()=>{
                Expect(!chair.Moving&&Vector3.Distance(chair.moving.anchoredPosition3D,chairPosition)<.01f&&Quaternion.Angle(chairRotation,chair.moving.localRotation)<.01f,"Eski sandalye başlangıç pozuna döner");
                lamp.Activate();Expect(!lamp.active&&!lamp.effect.gameObject.activeSelf,"Eski lamba ikinci dokunmada kapanır");
                app.gesture.OnBeginDrag(new PointerEventData(EventSystem.current));shell.ShowMainMenu();shell.PlayOrContinue();
                Expect(!app.gesture.IsDragging,"Yarım sürükleme sırasında menüye dönüş girdiyi kilitlemez");
                GuessWrong(0);Expect(shell.Session.AttemptsLeft==1,"İlk yanlış tek hak tüketir");
                shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(1);shell.Question(true);Remember();
                shell.ShowMainMenu();CheckRemembered("Menüye dönüş");
                Expect(shell.FrontEndPlayButton.GetComponentInChildren<Text>().text=="DEVAM ET","Kayıtlı oturumda DEVAM ET");
                shell.ShowSettings();shell.SetSoundEnabled(false);shell.CloseFrontEndOverlay();shell.PlayOrContinue();CheckRemembered("Ayarlar ve devam");
                Expect(shell.Page==DossierPage.Interrogation&&!app.gesture.gameObject.activeSelf,"Devam Et önceki Sorgu sayfasını korur");
                shell.SetSoundEnabled(true);GuessWrong(1);Expect(shell.Session.Outcome==CaseOutcome.Lost&&shell.Session.AttemptsLeft==0,"İkinci yanlış yenilgi");
                shell.ContinueCampaign();Expect(shell.Case.id=="LN-01-B"&&shell.CurrentRoomId=="cinema","Yenilgi sinema alternatifine geçirir");
            });
            Add("Locked backup commits",CheckLockedBackups);
            AddRoom("LN-01-B","cinema","06-cinema.png",1);
            Add("Cinema win",()=>{WinAndContinue();Expect(shell.Case.id=="LN-02-A"&&shell.CurrentRoomId=="notary","Alternatif zaferi noterliğe ilerler");});
            AddRoom("LN-02-A","notary","09-notary.png",2);
            Add("Notary portrait",()=>Capture(390,844,"12-notary-portrait.png"));
            Add("Notary win",()=>{WinAndContinue();Expect(shell.Case.id=="LN-03-A"&&shell.CurrentRoomId=="theatre","İkinci bölüm zaferi tiyatroya ilerler");});
            AddRoom("LN-03-A","theatre","13-theatre.png",2);
            Add("Theatre win and study return",()=>{
                WinAndContinue();Expect(shell.Case.level==4&&shell.CurrentRoomId=="study","Üçüncü bölümden mevcut oda sistemine dönüş");
                Expect(app.Find("lamp").gameObject.activeInHierarchy&&app.Find("chair").gameObject.activeInHierarchy&&app.props.Length==19,"Oda geçişleri eski eşya nesnelerini korur");
                Remember();shell.ShowMainMenu();shell.PlayOrContinue();CheckRemembered("Dördüncü bölüm devam");
                Expect(Time.timeScale==1,"Menü geçişleri zaman ölçeğini bozmaz");
            });
        }
        static void AddRoom(string caseId,string roomId,string screenshot,int required)
        {
            Add(roomId+" identity",()=>{
                Expect(shell.Case.id==caseId&&shell.CurrentRoomId==roomId,"Vaka-oda eşleşmesi: "+caseId);
                Expect(shell.Case.evidence.Length==4&&shell.Found.Count==0,"Dört delil ve temiz vaka dosyası: "+caseId);
                Expect(shell.Case.requiredEvidenceIds.Length==required&&!shell.Case.requiredEvidenceIds.Contains(caseId+"-E4"),"Eski zorunlu delil eşiği korunur: "+caseId);
                Expect(CampaignRules.ConsistentSuspects(shell.Case,shell.Case.requiredEvidenceIds).SequenceEqual(new[]{shell.Case.culpritId}),"E4 olmadan tek çözüm korunur: "+caseId);
                Expect(shell.SceneProps.Count>=3&&shell.SceneProps.All(p=>p.gameObject.activeInHierarchy),"Yeni odanın hareketli parçaları var: "+caseId);
                Expect(shell.ActiveRoomRoot==app.gesture.world&&shell.ActiveRoomRoot.gameObject.activeInHierarchy,"Kamera doğru oda köküne bağlı: "+caseId);
                for(int i=0;i<4;i++)Expect(shell.GetEvidenceArt(i)&&shell.GetEvidenceTarget(i),"Delil görseli ve dokunma hedefi: "+caseId+" / "+i);
                CheckPanZoom();Capture(1280,720,screenshot);
            });
            Add(roomId+" start motion",()=>{
                movingProp=shell.SceneProps.First(p=>p.motion==SceneMotion.Rock);propPosition=movingProp.moving.anchoredPosition3D;propScale=movingProp.moving.localScale;propRotation=movingProp.moving.localRotation;
                app.gesture.Focus(movingProp.moving);BeginMotion(movingProp.moving);movingProp.Activate();
            },.07);
            Add(roomId+" running motion",()=>{
                AssertMotion("Yeni eşya gerçek karelerde hareket eder: "+roomId);
                Expect(movingProp.moving.localScale==propScale,"Sallanma eşya ölçeğini bozmaz: "+roomId);
                Capture(1280,720,roomId+"-motion.png");
            },.6);
            Add(roomId+" settle and rapid taps",()=>{
                Expect(!movingProp.Moving&&Vector3.Distance(propPosition,movingProp.moving.anchoredPosition3D)<.01f&&Quaternion.Angle(propRotation,movingProp.moving.localRotation)<.01f,"Yeni eşya başlangıç pozuna döner: "+roomId);
                for(int i=0;i<10;i++)movingProp.Activate();
            },.65);
            Add(roomId+" rapid settle",()=>{
                Expect(!movingProp.Moving&&Vector3.Distance(propPosition,movingProp.moving.anchoredPosition3D)<.01f,"Hızlı tekrarlar sürüklenme yaratmaz: "+roomId);
                Expect(shell.Found.Count==0&&shell.Session.AttemptsLeft==2,"Dekor hareketi delil/can değiştirmez: "+roomId);
            });
            var extraProps=roomId=="cinema"?new[]{"ticketRoll","invitationLid"}:roomId=="notary"?new[]{"notaryFolder","notaryCup"}:new[]{"stageCurtain","serviceDrawer"};
            foreach(var propId in extraProps)AddPropMotion(roomId,propId);
            for(int n=0;n<4;n++)
            {
                int i=n;
                Add(roomId+" focus clue "+i,()=>{shell.CloseModal();app.gesture.SetZoom(1.25f);app.gesture.Focus(shell.GetEvidenceTarget(i));Canvas.ForceUpdateCanvases();});
                Add(roomId+" inspect clue "+i,()=>{
                    int count=shell.Found.Count;RayClick(shell.GetEvidenceTarget(i),shell.GetEvidenceTarget(i).gameObject);
                    Expect(shell.ModalOpen&&shell.modalTitle.text==shell.Case.evidence[i].title&&shell.Found.Count==count,"Gerçek dokunma doğru delili yalnız inceler: "+caseId+" / "+i);
                    if(i==3)
                    {
                        float zoom=app.gesture.zoom;var position=app.gesture.world.anchoredPosition;
                        app.gesture.OnScroll(new PointerEventData(EventSystem.current){scrollDelta=Vector2.up});
                        app.gesture.OnBeginDrag(new PointerEventData(EventSystem.current));app.gesture.OnDrag(new PointerEventData(EventSystem.current){delta=new Vector2(90,40)});
                        Expect(app.gesture.zoom==zoom&&app.gesture.world.anchoredPosition==position&&!app.gesture.IsDragging,"İnceleme açıkken arka oda kaymaz/yakınlaşmaz: "+caseId);
                        var paragraph=shell.modalBody.GetComponentsInChildren<Text>().First(t=>t.text==shell.Case.evidence[i].observation);
                        int original=paragraph.fontSize;shell.SetLargeReadingText(true);
                        Expect(paragraph.fontSize>original,"Okuma ayarı yeni ipucu metnini gerçekten büyütür: "+caseId);
                        shell.SetLargeReadingText(false);Expect(paragraph.fontSize==original,"Okuma ayarı özgün boyuta döner: "+caseId);
                        Capture(1280,720,roomId+"-new-clue.png");
                    }
                });
                Add(roomId+" collect clue "+i,()=>{
                    ClickModal(i==2?"Kaydı dosyaya ekle":"Delili dosyaya ekle");shell.CloseModal();
                    int count=shell.Found.Count;shell.Collect(i);shell.CloseModal();
                    Expect(shell.Found.Count==count&&shell.Found.Contains(shell.Case.evidence[i].id),"Delil kaydı tek kez: "+caseId+" / "+i);
                    Expect(shell.Session.AttemptsLeft==2,"Delil toplamak hak tüketmez: "+caseId+" / "+i);
                });
            }
            Add(roomId+" new clue interview",()=>{
                Expect(shell.drawerLabel.text.Contains("4/4"),"Çekmece dört delili gösterir: "+caseId);
                shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(0);shell.Question(true);shell.ShowEvidencePicker();ClickModal(shell.Case.evidence[3].title);
                Expect(shell.Notes.Any(n=>n.EndsWith("|"+caseId+"-E4",StringComparison.Ordinal)),"Yeni delilin sorgu yanıtı dosyaya kaydolur: "+caseId);
                shell.CloseModal();shell.Navigate(DossierPage.File);
                Expect(shell.fileContent.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(shell.Case.evidence[3].title)),"Yeni ipucu vaka dosyasında görünür: "+caseId);
                Remember();Call("Load");CheckRemembered("Diskten E4 ve sorgu yükleme: "+caseId);
                var saved=JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath));Expect(saved.evidence.Length==4&&saved.notes.Any(n=>n.EndsWith("|"+caseId+"-E4",StringComparison.Ordinal)),"Dört delil ve E4 yanıtı diskte: "+caseId);
                shell.Navigate(DossierPage.CrimeScene);app.gesture.ResetView();
            });
        }
        static void AddPropMotion(string roomId,string propId)
        {
            Add(propId+" activate",()=>{
                movingProp=shell.SceneProps.Single(p=>p.id==propId);propPosition=movingProp.moving.anchoredPosition3D;propScale=movingProp.moving.localScale;propRotation=movingProp.moving.localRotation;
                app.gesture.ResetView();BeginMotion(movingProp.moving);movingProp.Activate();
            },.09);
            Add(propId+" moving",()=>{
                Expect(motionProbe.Samples>=3,"Hareket motoru en az üç gerçek karede gözlendi: "+propId);
                AssertMotion("Eşyanın kendi çizimi hareket eder: "+propId);
                if(movingProp.motion==SceneMotion.Rock||movingProp.motion==SceneMotion.Roll)Capture(1280,720,roomId+"-"+propId+"-moving.png");
            },.55);
            Add(propId+" open",()=>{
                Expect(!movingProp.Moving&&Mathf.Abs(movingProp.Phase-1)<.001f,"İlk hareket tamamlanır: "+propId);
                if(movingProp.motion==SceneMotion.Hinge||movingProp.motion==SceneMotion.Slide||movingProp.motion==SceneMotion.Cloth)Capture(1280,720,roomId+"-"+propId+"-open.png");
            });
            Add(propId+" close",()=>movingProp.Activate(),.6);
            Add(propId+" closed",()=>{
                Expect(!movingProp.Moving&&Mathf.Abs(movingProp.Phase)<.001f,"İkinci dokunma başlangıç durumuna döner: "+propId);
                Expect(Vector3.Distance(propPosition,movingProp.moving.anchoredPosition3D)<.01f&&Vector3.Distance(propScale,movingProp.moving.localScale)<.001f&&Quaternion.Angle(propRotation,movingProp.moving.localRotation)<.01f,"Parça hizası ve ölçeği korunur: "+propId);
                if(movingProp.motion==SceneMotion.Hinge||movingProp.motion==SceneMotion.Slide||movingProp.motion==SceneMotion.Cloth)Capture(1280,720,roomId+"-"+propId+"-closed.png");
            });
        }
        static void BeginMotion(RectTransform subject)
        {
            if(!motionProbe)motionProbe=new GameObject("QA — actual-frame motion observer").AddComponent<FrontEndMotionProbe>();
            motionProbe.Begin(subject);probePending=true;probeDeadline=EditorApplication.timeSinceStartup+2;
        }
        static void CheckLockedBackups()
        {
            shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(0);shell.Question(false);
            string note=shell.Case.suspects[0].id+"|time",directory=Path.GetDirectoryName(shell.SavePath);
            Expect(!shell.Notes.Contains(note)&&File.Exists(shell.SavePath+".bak"),"Kilit testi için henüz kaydedilmemiş sorgu ve geçerli önceki yedek");
            string previous=File.ReadAllText(shell.SavePath);
            var prior=Directory.GetFiles(directory,Path.GetFileName(shell.SavePath)+".*.bak");
            using(var heldBackup=new FileStream(shell.SavePath+".bak",FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                shell.Question(true);
                var committed=JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath));
                Expect(committed.caseId==shell.Case.id&&committed.notes.Contains(note),"Eski .bak kilitliyken yeni sorgu notu ana kayda commit edilir");
                var retained=Directory.GetFiles(directory,Path.GetFileName(shell.SavePath)+".*.bak").Except(prior).ToArray();
                Expect(retained.Length==1&&File.ReadAllText(retained[0])==previous,"Kilitli yedekte önceki oturum benzersiz dosyada korunur");
            }
            bool soundBefore=shell.Preferences.soundEnabled;shell.SetSoundEnabled(soundBefore);
            Expect(File.Exists(shell.SettingsPath+".bak"),"Ayarların önceki yedeği mevcut");
            string oldSettings=File.ReadAllText(shell.SettingsPath);
            var oldSettingBackups=Directory.GetFiles(directory,Path.GetFileName(shell.SettingsPath)+".*.bak");
            using(var heldBackup=new FileStream(shell.SettingsPath+".bak",FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                shell.SetSoundEnabled(!soundBefore);
                Expect(GamePreferences.Read(shell.SettingsPath).soundEnabled==!soundBefore,"Eski ayar .bak kilitliyken yeni tercih ana kayda commit edilir");
                var retained=Directory.GetFiles(directory,Path.GetFileName(shell.SettingsPath)+".*.bak").Except(oldSettingBackups).ToArray();
                Expect(retained.Length==1&&File.ReadAllText(retained[0])==oldSettings,"Kilitli ayar yedeğinde önceki tercih benzersiz dosyada korunur");
            }
            shell.SetSoundEnabled(soundBefore);shell.Navigate(DossierPage.CrimeScene);
        }
        static void AssertMotion(string label)
        {
            string metrics="samples="+motionProbe.Samples+", changedFrames="+motionProbe.ChangedSamples+", maxPosition="+motionProbe.MaxPosition.ToString("F5")+", maxScale="+motionProbe.MaxScale.ToString("F5")+", maxAngle="+motionProbe.MaxAngle.ToString("F5");
            motionSamples.Add(label+": "+metrics);motionProbe.Stop();
            Expect(motionProbe.ObservedMotion,label+" (çok kare gözlemi; "+metrics+")");
        }
        static void Remember(){sessionBefore=shell.Session.Serialize();caseBefore=shell.Case.id;foundBefore=shell.Found.Count;notesBefore=shell.Notes.Count;pageBefore=shell.Page;}
        static void CheckRemembered(string message)=>Expect(shell.Case.id==caseBefore&&shell.Session.Serialize()==sessionBefore&&shell.Found.Count==foundBefore&&shell.Notes.Count==notesBefore&&shell.Page==pageBefore,message+" vaka/hak/delil/not/sayfa korunur");
        static void GuessWrong(int index){var wrong=shell.Case.suspects.Where(s=>s.id!=shell.Case.culpritId).ToArray();Guess(wrong[index].id);}
        static void Guess(string id){shell.SelectSuspect(Array.FindIndex(shell.Case.suspects,s=>s.id==id));shell.RequestAccusation();shell.ConfirmAccusation();shell.CloseModal();}
        static void WinAndContinue(){Guess(shell.Case.culpritId);Expect(shell.Session.Outcome==CaseOutcome.Won,"Doğru suçlama kazandırır: "+shell.Case.id);shell.ContinueCampaign();}
        static void Call(string name)=>typeof(DossierShell).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(shell,null);
        static void ClickModal(string label)
        {
            Canvas.ForceUpdateCanvases();shell.LayoutNow();Canvas.ForceUpdateCanvases();
            var button=shell.modal.GetComponentsInChildren<Button>().First(b=>b.isActiveAndEnabled&&b.interactable&&b.GetComponentInChildren<Text>()?.text==label);
            // Scrollable evidence-picker rows can be outside the viewport; bring the row into view.
            var scroll=button.GetComponentInParent<ScrollRect>();if(scroll){Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();}
            if(label=="Delili dosyaya ekle"||label=="Kaydı dosyaya ekle")RayClick((RectTransform)button.transform,button.gameObject);
            else button.onClick.Invoke();
        }
        static Vector2 ScreenPoint(RectTransform rect)=>RectTransformUtility.WorldToScreenPoint(app.GetComponent<Canvas>().worldCamera,rect.TransformPoint(rect.rect.center));
        static List<RaycastResult> Hits(Vector2 point)
        {
            var results=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},results);return results;
        }
        static void RayClick(RectTransform rect,GameObject expected)
        {
            Canvas.ForceUpdateCanvases();var point=ScreenPoint(rect);var hits=Hits(point);
            if(hits.Count==0)throw new Exception("No UI raycast for "+expected.name+" at "+point);
            var receiver=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            if(!receiver||receiver!=expected)throw new Exception("UI raycast expected "+expected.name+" but got "+(receiver?receiver.name:hits[0].gameObject.name)+" at "+point+"; target active="+expected.activeInHierarchy+"; hits="+string.Join(", ",hits.Take(8).Select(h=>h.gameObject.name+" depth="+h.depth)));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left,clickCount=1};
            ExecuteEvents.Execute(receiver,data,ExecuteEvents.pointerClickHandler);
        }
        static void CheckMenuBlocker()
        {
            Canvas.ForceUpdateCanvases();var hits=Hits(new Vector2(Screen.width*.15f,Screen.height*.5f));
            Expect(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(shell.FrontEndRoot),"Menü gerçek raycast sırasını kaplıyor");
            Expect(hits.All(h=>!h.gameObject.GetComponentInParent<RoomProp>()&&!h.gameObject.GetComponentInParent<SceneProp>()&&!h.gameObject.GetComponentInParent<SceneEvidenceTarget>()),"Menü arkasındaki eşya/delil raycast almıyor");
        }
        static void CheckPanZoom()
        {
            app.gesture.ResetView();app.gesture.SetZoom(1.7f);Expect(Mathf.Abs(app.gesture.zoom-1.7f)<.001f,"Yakınlaşma: "+shell.CurrentRoomId);
            var before=app.gesture.world.anchoredPosition;var data=new PointerEventData(EventSystem.current){delta=new Vector2(-120,25)};
            app.gesture.OnBeginDrag(data);app.gesture.OnDrag(data);app.gesture.OnEndDrag(data);
            Expect(!app.gesture.IsDragging&&app.gesture.world.anchoredPosition!=before,"Oda kaydırma ve sürükleme bitişi: "+shell.CurrentRoomId);
            var target= shell.GetEvidenceTarget(0);ExecuteEvents.Execute(target.gameObject,new PointerEventData(EventSystem.current){dragging=true},ExecuteEvents.pointerClickHandler);
            Expect(!shell.ModalOpen&&shell.Found.Count==0,"Sürükleme delil dokunması sayılmaz: "+shell.CurrentRoomId);
            app.gesture.world.anchoredPosition=new Vector2(99999,-99999);app.gesture.Clamp();CheckCoverage();
            app.gesture.world.anchoredPosition=new Vector2(-99999,99999);app.gesture.Clamp();CheckCoverage();app.gesture.ResetView();
        }
        static void CheckCoverage()
        {
            var room=new Vector3[4];var view=new Vector3[4];app.gesture.world.GetWorldCorners(room);((RectTransform)app.gesture.transform).GetWorldCorners(view);
            Expect(room[0].x<=view[0].x+.1f&&room[2].x>=view[2].x-.1f&&room[0].y<=view[0].y+.1f&&room[2].y>=view[2].y-.1f,"Pan sınırında oda boş kenar açmaz: "+shell.CurrentRoomId);
        }
        static void Capture(int width,int height,string name)
        {
            target=new RenderTexture(width,height,24);target.Create();captureFrames=0;picture=name;frozen.Clear();
            foreach(var behaviour in new Behaviour[]{app,app.gesture,shell})Freeze(behaviour);
            foreach(var prop in app.props)Freeze(prop);foreach(var prop in shell.SceneProps)Freeze(prop);
            var canvas=app.GetComponent<Canvas>();Freeze(canvas.GetComponent<CanvasScaler>());canvas.scaleFactor=height/720f;Camera.main.targetTexture=target;
        }
        static void Freeze(Behaviour behaviour){if(behaviour&&!frozen.ContainsKey(behaviour)){frozen.Add(behaviour,behaviour.enabled);behaviour.enabled=false;}}
        static void WriteCapture()
        {
            Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();shell.LayoutNow();shell.LayoutFrontEnd();
            if(app.gesture.gameObject.activeInHierarchy)app.gesture.ResetView();
            Canvas.ForceUpdateCanvases();
            if(shell.FrontEndOpen&&shell.FrontEndPage==FrontEndView.Main)
                foreach(var button in new[]{shell.FrontEndPlayButton,shell.FrontEndSettingsButton})
                {
                    var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(shell.FrontEndRoot,button.transform);var area=shell.FrontEndRoot.rect;
                    Expect(bounds.min.x>=area.xMin-.1f&&bounds.max.x<=area.xMax+.1f&&bounds.min.y>=area.yMin-.1f&&bounds.max.y<=area.yMax+.1f,"Menü düğmesi ekrana sığıyor: "+button.name+" / "+picture);
                }
            shell.toast.gameObject.SetActive(false);Camera.main.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(Output,picture),texture.EncodeToPNG());
            RenderTexture.active=old;Camera.main.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);target=null;
            foreach(var entry in frozen)if(entry.Key)entry.Key.enabled=entry.Value;frozen.Clear();
            Canvas.ForceUpdateCanvases();app.RefreshLayout();shell.LayoutNow();Canvas.ForceUpdateCanvases();
            // Captures freeze moving parts, so give resumed animations real elapsed time before the next assertion.
            checks.Add("Native Unity render: "+picture);next=EditorApplication.timeSinceStartup+.65;
        }
        static void Finish(bool success)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"results.json"),JsonUtility.ToJson(new Report{success=success,editor=Application.unityVersion,environment="Unity Play Mode, native Canvas renders, EventSystem raycasts and actual-frame LateUpdate motion probes; no physical-device/performance claim",isolatedSave=Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR"),checks=checks.ToArray(),errors=errors.ToArray(),warnings=warnings.ToArray(),motionSamples=motionSamples.ToArray()},true));
            EditorApplication.Exit(success?0:1);
        }
    }

    // The Editor update loop may sample at a sine zero-crossing or after a hitch. Observe
    // the actual rendered-frame lifecycle instead, without advancing or editing game motion.
    [DefaultExecutionOrder(10000)]
    public sealed class FrontEndMotionProbe:MonoBehaviour
    {
        RectTransform subject; Vector3 position,scale; Quaternion rotation; bool recording;
        public int Samples{get;private set;} public int ChangedSamples{get;private set;}
        public float MaxPosition{get;private set;} public float MaxScale{get;private set;} public float MaxAngle{get;private set;}
        public bool ObservedMotion=>Samples>=3&&ChangedSamples>=2;
        public void Begin(RectTransform target)
        {
            subject=target;position=target.anchoredPosition3D;scale=target.localScale;rotation=target.localRotation;
            Samples=ChangedSamples=0;MaxPosition=MaxScale=MaxAngle=0;recording=true;
        }
        public void Stop()=>recording=false;
        void LateUpdate()
        {
            if(!recording||!subject)return;Samples++;
            float p=Vector3.Distance(position,subject.anchoredPosition3D),s=Vector3.Distance(scale,subject.localScale),r=Quaternion.Angle(rotation,subject.localRotation);
            MaxPosition=Mathf.Max(MaxPosition,p);MaxScale=Mathf.Max(MaxScale,s);MaxAngle=Mathf.Max(MaxAngle,r);
            if(p>.001f||s>.001f||r>.001f)ChangedSamples++;
        }
    }
}
