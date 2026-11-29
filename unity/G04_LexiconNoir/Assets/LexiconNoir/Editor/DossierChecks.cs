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
    [InitializeOnLoad]public static class DossierChecks
    {
        const string Key="LexiconNoir.DossierQA";static int stage,frames;static double began,next;static bool capturing;static RenderTexture target;static string picture;static DossierShell shell;static RoomApplication app;
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        [Serializable]sealed class Report{public bool success;public string editor;public string[] checks,errors;}
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static DossierChecks(){if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;}
        public static void Run(){EditorSceneManager.OpenScene(ProjectSetup.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Attach(){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static void Log(string message,string stack,LogType type){if((type==LogType.Error||type==LogType.Exception||type==LogType.Assert)&&errors.Count<20)errors.Add(message+"\n"+stack);}
        static void Expect(bool ok,string why){if(!ok)throw new Exception("FAIL: "+why);checks.Add(why);}
        static void Click(string label){var b=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(x=>x.gameObject.activeInHierarchy&&x.interactable&&x.GetComponentInChildren<Text>()?.text==label);b.onClick.Invoke();}
        static void HiddenCall(string method)=>typeof(DossierShell).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(shell,null);
        static void Tick(){if(EditorApplication.timeSinceStartup-began>120){errors.Add("Timeout, stage="+stage);Finish(false);return;}if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<5)return;if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.12;
            try{shell=UnityEngine.Object.FindAnyObjectByType<DossierShell>();if(!shell||shell.Session==null)return;app=shell.GetComponent<RoomApplication>();if(capturing){if(++frames>=7){WriteCapture();capturing=false;stage++;}return;}
                switch(stage){
                case 0:
                        shell.PlayOrContinue(); // The approved title menu is now the launch entry point.
                    Expect(shell.Case.level==1&&shell.Case.suspects.Length==3&&shell.Session.AttemptsLeft==2,"ilk vaka, üç ayrı zanlı ve iki hak");Expect(shell.portraits.Distinct().Count()==3&&shell.heads.Distinct().Count()==3,"ilk üç zanlı ayrı sprite varlıkları");Expect(shell.Page==DossierPage.CrimeScene,"olay yeri başlangıç ekranı");Expect(!app.footer.gameObject.activeSelf,"eski prova alt barı gizli");Capture(390,844,"dossier-crime-mobile.png");break;
                case 1:
                    shell.interrogationTab.onClick.Invoke();Expect(shell.Page==DossierPage.Interrogation&&!app.gesture.gameObject.activeSelf,"sekme ayrı sorgu odasına geçiyor");shell.SelectSuspect(1);shell.roleButton.onClick.Invoke();shell.timeButton.onClick.Invoke();Expect(shell.Notes.Count==2&&shell.Session.AttemptsLeft==2,"soru sormak can tüketmiyor ve not kaydediyor");Capture(390,844,"dossier-interrogation-mobile.png");break;
                case 2:
                    shell.fileTab.onClick.Invoke();Expect(shell.Page==DossierPage.File,"dosya sekmesi açılıyor");Expect(shell.Found.Count==0&&shell.Session.AttemptsLeft==2,"sekmeler delil veya hak uydurmuyor");shell.crimeTab.onClick.Invoke();var p=app.Find("clueNote");p.OnPointerClick(new PointerEventData(EventSystem.current));Expect(shell.ModalOpen&&shell.Found.Count==0,"native eşya dokunması yalnız inceleme açıyor");shell.CloseModal();Expect(shell.Found.Count==0,"incelemeyi kapatmak toplama değil");app.Find("clueNote").OnPointerClick(new PointerEventData(EventSystem.current));Click("Delili dosyaya ekle");shell.CloseModal();Expect(shell.Found.Count==1&&!app.Find("clueNote").gameObject.activeSelf,"kutunun izi vaka dosyasına ekleniyor");shell.InspectEvidence(1);Click("Delili dosyaya ekle");shell.CloseModal();shell.InspectEvidence(2);Click("Kaydı dosyaya ekle");shell.CloseModal();Expect(shell.Found.Count==3&&app.Find("clueFootprint").gameObject.activeSelf,"üç delil; yerinde kayıt hedefi görünür kalıyor");shell.fileTab.onClick.Invoke();Capture(390,844,"dossier-file-mobile.png");break;
                case 3:
                    shell.interrogationTab.onClick.Invoke();shell.evidenceButton.onClick.Invoke();Click(shell.Case.evidence[0].title);Expect(shell.Notes.Count==3&&shell.Session.AttemptsLeft==2,"delil göstermek not ekliyor, can tüketmiyor");shell.CloseModal();shell.SelectSuspect(0);shell.accuseButton.onClick.Invoke();Expect(shell.ModalOpen&&shell.Session.AttemptsLeft==2,"suçlama onayından önce hak harcanmıyor");Click("Vazgeç");Expect(shell.Session.AttemptsLeft==2,"suçlamadan vazgeçmek can tüketmiyor");shell.accuseButton.onClick.Invoke();shell.ConfirmAccusation();shell.ConfirmAccusation();Expect(shell.Session.AttemptsLeft==1&&shell.Session.Outcome==CaseOutcome.Active,"ilk yanlış ve duble onay tek hak tüketiyor");shell.CloseModal();Expect(!shell.accuseButton.interactable,"yanlış seçilen zanlı tekrar suçlanamıyor");var saved=JsonUtility.FromJson<DossierSave>(File.ReadAllText(shell.SavePath));Expect(CaseSession.Restore(shell.Case,saved.session).AttemptsLeft==1&&saved.evidence.Length==3&&saved.notes.Length==3,"gerçek diskte vaka, bir hak, deliller ve sorgu notları korunuyor");shell.SelectSuspect(2);shell.accuseButton.onClick.Invoke();shell.ConfirmAccusation();Expect(shell.Session.Outcome==CaseOutcome.Lost&&shell.modalTitle.text=="Zanlı kaçtı","ikinci yanlışta tam yenilgi metni");Capture(390,844,"dossier-defeat-mobile.png");break;
                case 4:
                    shell.CloseModal();typeof(DossierShell).GetProperty("Session").SetValue(shell,new CaseSession(shell.Case));typeof(DossierShell).GetProperty("Campaign").SetValue(shell,new CampaignProgress(CaseCatalog.LoadAll().cases,shell.Case.id));shell.Refresh();shell.SelectSuspect(0);shell.RequestAccusation();shell.ConfirmAccusation();shell.CloseModal();shell.SelectSuspect(1);shell.RequestAccusation();shell.ConfirmAccusation();Expect(shell.Session.Outcome==CaseOutcome.Won&&shell.Session.AttemptsLeft==0&&shell.modalTitle.text=="Vaka çözüldü","ikinci hakta doğru suçlama kazanıyor");Capture(1280,720,"dossier-victory-desktop.png");break;
                case 5:
                    shell.CloseModal();var six=CaseCatalog.Load().cases[25];typeof(DossierShell).GetProperty("Case").SetValue(shell,six);typeof(DossierShell).GetProperty("Session").SetValue(shell,new CaseSession(six));typeof(DossierShell).GetProperty("Campaign").SetValue(shell,new CampaignProgress(CaseCatalog.LoadAll().cases,six.id));HiddenCall("BuildRoster");shell.Navigate(DossierPage.Interrogation);shell.roster.GetComponent<ScrollRect>().horizontalNormalizedPosition=1;Canvas.ForceUpdateCanvases();shell.SelectSuspect(5);Expect(shell.Selected==5&&shell.roster.GetComponent<ScrollRect>().content.childCount>=6,"altı zanlı için kaydırılabilir seçici");var first=CaseCatalog.Load().cases[0];typeof(DossierShell).GetProperty("Case").SetValue(shell,first);typeof(DossierShell).GetProperty("Session").SetValue(shell,new CaseSession(first));typeof(DossierShell).GetProperty("Campaign").SetValue(shell,new CampaignProgress(CaseCatalog.LoadAll().cases,first.id));HiddenCall("BuildRoster");shell.SelectSuspect(1);shell.Refresh();shell.Navigate(DossierPage.Interrogation);Capture(1280,720,"dossier-interrogation-desktop.png");break;
                case 6:
                    Expect(errors.Count==0,"Unity Play Mode hata/exception kaydı yok");Finish(true);break;
                }
            }catch(Exception e){errors.Add(e.ToString());Finish(false);}}
        static void Capture(int w,int h,string name){picture=name;target=new RenderTexture(w,h,24);target.Create();app.enabled=false;app.gesture.enabled=false;shell.enabled=false;var canvas=app.GetComponent<Canvas>();canvas.GetComponent<CanvasScaler>().enabled=false;canvas.scaleFactor=h/720f;Camera.main.targetTexture=target;capturing=true;frames=0;}
        static void WriteCapture(){Canvas.ForceUpdateCanvases();app.RefreshLayout();Canvas.ForceUpdateCanvases();shell.LayoutNow();app.gesture.ResetView();Canvas.ForceUpdateCanvases();shell.toast.gameObject.SetActive(false);Camera.main.Render();foreach(var b in new[]{shell.crimeTab,shell.interrogationTab,shell.fileTab}){var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(app.safeArea,b.transform);Expect(bounds.min.x>=app.safeArea.rect.xMin-.1f&&bounds.max.x<=app.safeArea.rect.xMax+.1f,"sekme ekranda: "+b.name+" / "+picture);}var old=RenderTexture.active;RenderTexture.active=target;var tex=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);tex.Apply();Directory.CreateDirectory(Path.Combine(Root,"Tools/DossierQA"));File.WriteAllBytes(Path.Combine(Root,"Tools/DossierQA",picture),tex.EncodeToPNG());RenderTexture.active=old;Camera.main.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(tex);app.GetComponent<CanvasScaler>().enabled=true;app.enabled=true;app.gesture.enabled=true;shell.enabled=true;checks.Add("Native Unity render: "+picture);}
        static void Finish(bool success){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(Root,"Tools/dossier-results.json"),JsonUtility.ToJson(new Report{success=success,editor=Application.unityVersion,checks=checks.ToArray(),errors=errors.ToArray()},true));EditorApplication.Exit(success?0:1);}
    }
}
