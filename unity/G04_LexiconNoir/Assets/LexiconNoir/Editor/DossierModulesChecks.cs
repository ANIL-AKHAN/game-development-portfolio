using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    [InitializeOnLoad] public static class DossierModulesChecks
    {
        const string Key="LexiconNoir.ModulesQA";
        static double began,next;static int stage;static DossierShell shell;static RoomApplication app;
        static RenderTexture captureTarget;static int captureFrames;static string captureName;static bool captureBottom;static Action afterCapture;
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        [Serializable] sealed class Report{public bool success;public string editor;public string[] checks,errors;}
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static DossierModulesChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void Run(){EditorSceneManager.OpenScene(ProjectSetup.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static void Log(string m,string stack,LogType t){if((t==LogType.Error||t==LogType.Exception||t==LogType.Assert)&&errors.Count<20)errors.Add(m+"\n"+stack);}
        static void Expect(bool condition,string message){if(!condition)throw new Exception(message);checks.Add(message);}
        static void Click(string label){var buttons=shell.ModalOpen?shell.modal.GetComponentsInChildren<Button>():UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);buttons.First(b=>b.isActiveAndEnabled&&b.interactable&&b.GetComponentInChildren<Text>()?.text==label).onClick.Invoke();}
        static void Guess(string id,bool close=true){shell.SelectSuspect(Array.FindIndex(shell.Case.suspects,s=>s.id==id));shell.RequestAccusation();shell.ConfirmAccusation();if(close)shell.CloseModal();}
        static void Call(string method)=>typeof(DossierShell).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(shell,null);
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup-began>180){errors.Add("Timeout stage "+stage);Finish(false);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<8||EditorApplication.timeSinceStartup<next)return;
            next=EditorApplication.timeSinceStartup+.22;
            try
            {
                shell=UnityEngine.Object.FindAnyObjectByType<DossierShell>();if(!shell||shell.Session==null)return;app=shell.GetComponent<RoomApplication>();
                if(captureTarget){if(++captureFrames>=8){WriteCapture();var continuation=afterCapture;afterCapture=null;continuation?.Invoke();}return;}
                switch(stage++)
                {
                    case 0:
                        shell.PlayOrContinue(); // The approved title menu is now the launch entry point.
                        Expect(shell.Case.id=="LN-01-A"&&shell.Session.AttemptsLeft==2,"İlk vaka ve iki hak");
                        Expect(shell.VisibleTimeline.Length==0&&shell.Links.Count==0,"Keşiften önce zaman ve bağlantı sızmıyor");
                        Expect(!shell.ToggleLink(shell.Case.evidence[0].id,shell.Case.suspects[0].id),"Bulunmayan delil bağlanamıyor");
                        Expect(!shell.ShowResolution(),"Aktif vakada çözüm kapalı");
                        Expect(!shell.FollowUpAvailable(shell.Case.evidence[0]),"Delilsiz ek soru kapalı");
                        app.Find("clueNote").OnPointerClick(new PointerEventData(EventSystem.current));
                        Expect(shell.ModalOpen&&shell.Found.Count==0,"Nesne dokunması yalnız inceleme açar");
                        Click("Delili dosyaya ekle");shell.CloseModal();
                        shell.Collect(0);shell.CloseModal();Expect(shell.Found.Count==1,"Çift toplama tek delil");
                        Expect(shell.VisibleTimeline.All(t=>t.sourceEvidenceIds.All(shell.Found.Contains)),"Çizelgede yalnız keşfedilmiş kaynaklar");
                        Expect(shell.ToggleLink(shell.Case.evidence[0].id,shell.Case.suspects[0].id)&&shell.Links.Count==1,"Oyuncu bağlantı kurabilir");
                        shell.ShowHints();var hintButton=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.isActiveAndEnabled&&b.GetComponentInChildren<Text>()?.text=="Bir ipucu aç");hintButton.onClick.Invoke();hintButton.onClick.Invoke();shell.CloseModal();Expect(shell.HintsUsed==1&&shell.Session.AttemptsLeft==2,"Hızlı çift yardım tıklaması bir basamak ve ücretsiz");
                        break;
                    case 1:
                        for(int i=1;i<3;i++){shell.Collect(i);shell.CloseModal();}
                        shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(Array.FindIndex(shell.Case.suspects,s=>s.id==shell.Case.culpritId));shell.Question(false);shell.Question(true);
                        Expect(shell.FollowUpAvailable(shell.Case.evidence[2]),"Üç kayıt ve alibiyle ek soru açılır");
                        shell.AskFollowUp(shell.Case.evidence[2]);Expect(shell.Notes.Any(n=>n.Contains("|follow:")),"Ek soru kaydedilir");shell.CloseModal();
                        Expect(shell.Session.AttemptsLeft==2,"Keşif ve sorgu hak tüketmez");
                        shell.Navigate(DossierPage.File);Capture(390,844,"modules-file-mobile.png",true);break;
                    case 2:
                        var wrong=shell.Case.suspects.Where(s=>s.id!=shell.Case.culpritId).ToArray();Guess(wrong[0].id);
                        Expect(shell.Session.AttemptsLeft==1&&!shell.ShowResolution(),"İlk yanlış çözümü açmaz");
                        string disk=File.ReadAllText(shell.SavePath);var saved=JsonUtility.FromJson<DossierSave>(disk);
                        Expect(saved.version==2&&saved.hintsUsed==1&&saved.links.Length==1,"Yeni dosya kayıt alanları");
                        Call("Load");Expect(shell.Session.AttemptsLeft==1&&shell.Found.Count==3&&shell.HintsUsed==1,"Diskten yükleme hak ve keşfi korur");
                        Guess(wrong[1].id,false);Expect(shell.Session.Outcome==CaseOutcome.Lost&&shell.Campaign.AwaitingTransition,"İkinci yanlış yenilgi ve bekleyen geçiş");
                        Click("Başka vakaya geç");Expect(shell.Case.id=="LN-01-B"&&shell.Session.AttemptsLeft==2&&shell.Found.Count==0&&shell.Notes.Count==0&&shell.Links.Count==0&&shell.HintsUsed==0,"Yenilgi düğmesi farklı vaka ve temiz vaka verisi");
                        break;
                    case 3:
                        string altCulprit=shell.Case.culpritId;
                        var misses=shell.Case.suspects.Where(s=>s.id!=altCulprit).ToArray();Guess(misses[0].id);Guess(misses[1].id);
                        shell.ContinueCampaign();Expect(shell.Campaign.PoolExhausted&&shell.Case.id=="LN-01-B"&&shell.ModalOpen,"Havuz tükenince sessiz tekrar yok");
                        Click("Dosyada kal");Expect(shell.Session.Outcome==CaseOutcome.Lost,"Tekrar iptalinde haklar değişmez");
                        shell.ContinueCampaign();Click("Diğer vakayı tekrar oyna");Expect(shell.Case.id=="LN-01-A"&&shell.Case.culpritId!=altCulprit,"Açık tekrar seçimi diğer vakaya geçer");
                        Guess(shell.Case.culpritId);Expect(shell.ShowResolution(),"Kapanan vakada gerekçe açılır");Capture(390,844,"modules-resolution-mobile.png",false,()=>{shell.CloseModal();shell.ContinueCampaign();});break;
                    case 4:
                        Expect(shell.Case.level==2&&shell.Session.AttemptsLeft==2,"İkinci öğretici bölüme ilerleme");
                        for(int i=0;i<3;i++){shell.InspectEvidence(i);shell.Collect(i);shell.CloseModal();}
                        shell.SelectSuspect(0);shell.Question(true);Expect(shell.notebookText.text.Contains(shell.Narrative.interviews[0].timeAnswer),"İkinci vaka kendine ait sorguyu kullanıyor");
                        Guess(shell.Case.culpritId,false);Click("Sonraki bölüme geç");Expect(shell.Case.level==3,"Zafer düğmesi üçüncü öğretici bölüme ilerletir");
                        break;
                    case 5:
                        for(int i=0;i<3;i++){shell.Collect(i);shell.CloseModal();}
                        shell.Navigate(DossierPage.Interrogation);shell.SelectSuspect(0);shell.Question(true);shell.AskFollowUp(shell.Case.evidence[2]);shell.CloseModal();
                        Expect(shell.VisibleTimeline.Length==shell.Narrative.timeline.Length,"Üçüncü vaka zaman çizelgesi tamamlanır");
                        shell.Navigate(DossierPage.CrimeScene);Capture(1280,720,"modules-room-desktop.png",false,()=>{Guess(shell.Case.culpritId);shell.ContinueCampaign();Expect(shell.Case.level==4,"İlk üç vakanın tam döngüsü");});
                        break;
                    case 6:
                        var state=JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath));state.version=1;state.campaign=null;state.links=null;state.hintsUsed=0;File.WriteAllText(shell.SavePath,JsonUtility.ToJson(state));
                        Call("Load");Expect(File.Exists(shell.SavePath+".v1.bak")&&shell.Case.level==4&&shell.Session.AttemptsLeft==2,"v1 kayıt yedekli taşınır");
                        shell.Navigate(DossierPage.File);Expect(JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath)).version==2,"Göç sonrası v2 yazılır");
                        File.WriteAllText(shell.SavePath,"{broken");Call("Load");shell.RequestAccusation();
                        Expect(!shell.ModalOpen&&File.ReadAllText(shell.SavePath)=="{broken","Bozuk kayıt üzerine yazılmaz ve suçlama engellenir");
                        Expect(errors.Count==0,"Unity Play Mode exception yok");Finish(true);break;
                }
            }
            catch(Exception e){errors.Add(e.ToString());Finish(false);}
        }
        static void Capture(int w,int h,string name,bool bottom,Action continuation=null)
        {
            captureTarget=new RenderTexture(w,h,24);captureTarget.Create();captureFrames=0;captureName=name;captureBottom=bottom;afterCapture=continuation;
            app.enabled=false;app.gesture.enabled=false;shell.enabled=false;var canvas=app.GetComponent<Canvas>();canvas.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=h/720f;Camera.main.targetTexture=captureTarget;
        }
        static void WriteCapture()
        {
            var canvas=app.GetComponent<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var target=captureTarget;int w=target.width,h=target.height;string name=captureName;
            Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();shell.LayoutNow();Canvas.ForceUpdateCanvases();
            if(captureBottom){shell.fileContent.GetComponentInParent<ScrollRect>().verticalNormalizedPosition=.02f;Canvas.ForceUpdateCanvases();}
            foreach(var button in new[]{shell.crimeTab,shell.interrogationTab,shell.fileTab}){var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(app.safeArea,button.transform);Expect(bounds.min.x>=app.safeArea.rect.xMin-.1f&&bounds.max.x<=app.safeArea.rect.xMax+.1f,"Sekme genişliğe sığıyor: "+button.name+" / "+name);}
            shell.toast.gameObject.SetActive(false);Camera.main.Render();var old=RenderTexture.active;RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            string dir=Path.Combine(Root,"Tools/ModulesQA");Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,name),tex.EncodeToPNG());RenderTexture.active=old;Camera.main.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(tex);scaler.enabled=true;captureTarget=null;app.enabled=true;app.gesture.enabled=true;shell.enabled=true;
            checks.Add("Unity render: "+name);
        }
        static void Finish(bool success){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(Root,"Tools/modules-ui-results.json"),JsonUtility.ToJson(new Report{success=success,editor=Application.unityVersion,checks=checks.ToArray(),errors=errors.ToArray()},true));EditorApplication.Exit(success?0:1);}
    }
}
