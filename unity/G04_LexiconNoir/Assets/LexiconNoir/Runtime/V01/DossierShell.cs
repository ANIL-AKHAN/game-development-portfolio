using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public enum DossierPage { CrimeScene,Interrogation,File }
    [Serializable]public sealed class DossierSave {public int version=1;public string caseId,session,campaign,depth,mechanics,reasoning;public string[] evidence,notes,links,forensicObservations;public int selected,page,hintsUsed,bookSection,bookPageIndex;public bool bookOpen;}
    [RequireComponent(typeof(RoomApplication))]
    public sealed partial class DossierShell:MonoBehaviour
    {
        public Sprite interrogationArt,sealBoxArt;public Sprite[] portraits,heads;
        public RectTransform shell,interrogation,filePage,header,tabBar,roster,portraitRect,notebook,questions,accuseRect,drawer,drawerContent,modal,modalPanel,modalBody,modalActions,fileContent;
        public Image background,portrait;public Text title,attempts,selectedName,notebookText,drawerLabel,modalTitle,toast;
        public Button crimeTab,interrogationTab,fileTab,drawerButton,accuseButton,roleButton,timeButton,evidenceButton,closeModal;
        public DossierPage Page{get;private set;}public CaseDefinition Case{get;private set;}public CaseSession Session{get;private set;}
        public int Selected{get;private set;} public IReadOnlyCollection<string> Notes=>notes;
        public bool ModalOpen=>(modal&&modal.gameObject.activeSelf)||ReadingOverlayOpen||GameMenuOpen||MechanicOpen||ReasoningOpen||ReasoningDetailOpen||ReasoningReplacementPending||HypothesesOpen||HypothesisSourcePickerOpen||ReconstructionOpen||ReconstructionEditorOpen||IdentificationOpen||LinkedRoomCardOpen;
        public string SavePath=>savePath;
        RoomApplication app;readonly HashSet<string> notes=new HashSet<string>();
        readonly List<Button> suspectButtons=new List<Button>();bool expanded,loadBlocked;float toastUntil,dialogHeight=420;string savePath,pendingCommand;int pendingSuspect;
        static readonly string[] Slots={"clueNote","clueCloth","clueFootprint"};
        static Color Paper=>new Color32(255,228,181,255);

        public static RectTransform Rect(Transform parent,string name,float w=0,float h=0){var go=new GameObject(name,typeof(RectTransform));var rt=(RectTransform)go.transform;rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.pivot=new Vector2(.5f,.5f);rt.sizeDelta=new Vector2(w,h);return rt;}
        static void Stretch(RectTransform rt){rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;}
        Image Panel(RectTransform rt,Color color,bool hit=true){var i=rt.gameObject.AddComponent<Image>();i.sprite=app.roundedPanel;i.type=Image.Type.Sliced;i.color=color;i.raycastTarget=hit;return i;}
        Text Text(Transform parent,string name,string value,int size=15,Color? color=null){var rt=Rect(parent,name);Stretch(rt);rt.offsetMin=new Vector2(10,4);rt.offsetMax=new Vector2(-10,-4);var t=rt.gameObject.AddComponent<Text>();t.font=RoomApplication.Font;t.fontSize=size;t.color=color??RoomApplication.Ink;t.text=value;t.raycastTarget=false;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
        Button Button(Transform parent,string name,string label,float w=100,float h=44,bool primary=false){var rt=Rect(parent,name,w,h);var image=Panel(rt,primary?RoomApplication.Accent:RoomApplication.Surface);var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=image;Text(rt,"Label",label,14,primary?RoomApplication.Surface:RoomApplication.Ink);return b;}
        static void Bottom(RectTransform r,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,y);r.sizeDelta=new Vector2(w,h);}
        static void Top(RectTransform r,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.pivot=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-y);r.sizeDelta=new Vector2(w,h);}
        public static void Vertical(RectTransform rt){var layout=rt.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=8;layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;layout.padding=new RectOffset(4,4,4,4);rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;}
        RectTransform Scroll(Transform parent,string name){var viewport=Rect(parent,name);Stretch(viewport);var image=viewport.gameObject.AddComponent<Image>();image.color=Color.clear;var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;viewport.gameObject.AddComponent<RectMask2D>();var content=Rect(viewport,"Content");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;Vertical(content);scroll.viewport=viewport;scroll.content=content;return content;}
        public void BuildInterface()
        {
            app=GetComponent<RoomApplication>();if(shell)return;
            shell=Rect(app.safeArea,"Dosya UI — Editable");Stretch(shell);
            interrogation=Rect(shell,"Interrogation room");Stretch(interrogation);background=Rect(interrogation,"Room painting").gameObject.AddComponent<Image>();background.sprite=interrogationArt;background.raycastTarget=false;
            portraitRect=Rect(interrogation,"Selected suspect",300,320);portrait=portraitRect.gameObject.AddComponent<Image>();portrait.preserveAspect=true;portrait.raycastTarget=false;
            roster=Rect(interrogation,"Suspect selector",300,68);var ri=roster.gameObject.AddComponent<Image>();ri.color=Color.clear;var sr=roster.gameObject.AddComponent<ScrollRect>();sr.vertical=false;sr.horizontal=true;sr.movementType=ScrollRect.MovementType.Clamped;roster.gameObject.AddComponent<RectMask2D>();var cards=Rect(roster,"Cards");cards.anchorMin=Vector2.zero;cards.anchorMax=new Vector2(0,1);cards.pivot=new Vector2(0,.5f);cards.anchoredPosition=Vector2.zero;cards.sizeDelta=new Vector2(280,0);sr.viewport=roster;sr.content=cards;
            selectedName=Text(interrogation,"Suspect identity","",14);notebook=Rect(interrogation,"Notebook",300,120);Panel(notebook,Paper);var notebookContent=Scroll(notebook,"Scrollable notes");notebookText=Text(notebookContent,"Notes","",14,RoomApplication.Surface);notebookText.gameObject.AddComponent<LayoutElement>().minHeight=80;notebookText.verticalOverflow=VerticalWrapMode.Overflow;notebookText.alignment=TextAnchor.UpperLeft;
            questions=Rect(interrogation,"Question buttons",300,144);roleButton=Button(questions,"Ask role","Görevini sor");timeButton=Button(questions,"Ask time","Olay saatini sor");evidenceButton=Button(questions,"Show evidence","Delil göster");
            accuseButton=Button(interrogation,"Accuse","Suçla",300,48,true);accuseRect=(RectTransform)accuseButton.transform;
            filePage=Rect(shell,"Case file");Stretch(filePage);Panel(filePage,RoomApplication.Surface);var fileViewport=Rect(filePage,"File viewport");Stretch(fileViewport);fileViewport.offsetMin=new Vector2(12,80);fileViewport.offsetMax=new Vector2(-12,-84);fileContent=Scroll(fileViewport,"Scrollable file");
            header=Rect(shell,"Case header",300,58);Panel(header,RoomApplication.Surface);title=Text(header,"Case title","",16);title.alignment=TextAnchor.MiddleLeft;attempts=Text(header,"Attempts","2 HAK",15,RoomApplication.Accent);attempts.alignment=TextAnchor.MiddleRight;
            drawer=Rect(shell,"Evidence drawer",300,270);Panel(drawer,RoomApplication.Surface);var dv=Rect(drawer,"Evidence list");Stretch(dv);dv.offsetMin=new Vector2(8,8);dv.offsetMax=new Vector2(-8,-8);drawerContent=Scroll(dv,"Scrollable evidence");
            drawerButton=Button(shell,"Drawer handle","Deliller (0/3)",300,40);drawerLabel=drawerButton.GetComponentInChildren<Text>();
            tabBar=Rect(shell,"Navigation",300,48);crimeTab=Button(tabBar,"Crime scene tab","Olay yeri");interrogationTab=Button(tabBar,"Interrogation tab","Sorgu");fileTab=Button(tabBar,"File tab","Dosya");
            toast=Text(shell,"Toast","",13);toast.gameObject.SetActive(false);
            modal=Rect(shell,"Dossier modal");Stretch(modal);var dim=modal.gameObject.AddComponent<Image>();dim.color=new Color(0,.04f,.07f,.72f);modalPanel=Rect(modal,"Dialog",360,480);Panel(modalPanel,RoomApplication.Surface);modalTitle=Text(modalPanel,"Dialog heading","",21);modalTitle.alignment=TextAnchor.MiddleLeft;closeModal=Button(modalPanel,"Close dialog","×",44,44);var bodyViewport=Rect(modalPanel,"Body");Stretch(bodyViewport);bodyViewport.offsetMin=new Vector2(14,178);bodyViewport.offsetMax=new Vector2(-14,-76);modalBody=Scroll(bodyViewport,"Scrollable body");modalActions=Rect(modalPanel,"Dialog actions");modalActions.anchorMin=new Vector2(0,0);modalActions.anchorMax=new Vector2(1,0);modalActions.pivot=new Vector2(.5f,0);modalActions.sizeDelta=new Vector2(-28,0);modalActions.anchoredPosition=new Vector2(0,14);Vertical(modalActions);modal.gameObject.SetActive(false);
        }
        void Start()
        {
            app=GetComponent<RoomApplication>();if(!shell)BuildInterface();InitializeCampaign();InitializeDepth();InitializeMechanics();InitializeCaseEvidenceArt();InitializeReasoning();Load();
            app.PropActivated+=OnDepthPropActivated;
            app.useDossier=true;app.InspectOverride=InspectSlot;app.NoticeRaised+=Notify;
            app.footer.gameObject.SetActive(false);app.goal.transform.parent.gameObject.SetActive(false);app.resetViewButton.gameObject.SetActive(false);app.status.gameObject.SetActive(false);
            crimeTab.onClick.AddListener(()=>Navigate(DossierPage.CrimeScene));interrogationTab.onClick.AddListener(()=>Navigate(DossierPage.Interrogation));fileTab.onClick.AddListener(()=>Navigate(DossierPage.File));drawerButton.onClick.AddListener(()=>{expanded=!expanded;RenderDrawer();});closeModal.onClick.AddListener(CloseModal);roleButton.onClick.AddListener(()=>Question(false));timeButton.onClick.AddListener(()=>Question(true));evidenceButton.onClick.AddListener(ShowEvidencePicker);accuseButton.onClick.AddListener(RequestAccusation);
            SetupTargets();InitializeForensics();InitializeDossierPresentation();InitializeReasoningUI();BuildRoster();Refresh();Navigate(Page,false);if(loadBlocked){Dialog("Kayıt okunamadı");Paragraph(modalBody,"Önceki oturum doğrulanamadı. Tahmin hakları değiştirilmedi; bu oturumda suçlama kapalı.");Action("Odaya dön",CloseModal);}InitializeFrontEnd();
        }
        void OnDestroy(){ReleaseLinkedWorldBindings();DisposeForensics();DisposeDossierPresentation();DisposeFrontEnd();ClearCaseEvidence();if(app){app.InspectOverride=null;app.NoticeRaised-=Notify;}}
        public void LayoutNow()
        {
            if(!shell)return;LayoutSceneRoom();float w=shell.rect.width,h=shell.rect.height,c=Mathf.Min(480,w-24),personW=Mathf.Min(340,w-20);
            Top(header,12,Mathf.Min(600,w-24),58);var a=attempts.rectTransform;a.anchorMin=new Vector2(1,0);a.anchorMax=Vector2.one;a.offsetMin=new Vector2(-80,0);a.offsetMax=new Vector2(-8,0);var t=title.rectTransform;t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;t.offsetMin=new Vector2(10,4);t.offsetMax=new Vector2(-88,-4);
            Bottom(tabBar,12,c,48);var tabs=new[]{crimeTab,interrogationTab,fileTab};for(int i=0;i<3;i++){var r=(RectTransform)tabs[i].transform;r.anchorMin=r.anchorMax=new Vector2(0,.5f);r.pivot=new Vector2(0,.5f);r.sizeDelta=new Vector2((c-12)/3,48);r.anchoredPosition=new Vector2(i*(c+6)/3,0);}
            LayoutInterrogation();LayoutBook();LayoutForensics();
            Bottom((RectTransform)drawerButton.transform,74,c,40);Bottom(drawer,120,c,Mathf.Min(260,h-230));
            Bottom(modalPanel,12,Mathf.Min(420,w-24),Mathf.Min(dialogHeight,h-24));var mt=modalTitle.rectTransform;Top(mt,10,modalPanel.rect.width-76,56);mt.anchoredPosition=new Vector2(-20,-10);var close=(RectTransform)closeModal.transform;close.anchorMin=close.anchorMax=Vector2.one;close.pivot=Vector2.one;close.anchoredPosition=new Vector2(-8,-8);close.sizeDelta=new Vector2(44,44);
            var bodyViewport=(RectTransform)modalPanel.Find("Body");if(bodyViewport){bodyViewport.offsetMin=new Vector2(14,modalActions.rect.height+26);bodyViewport.offsetMax=new Vector2(-14,-76);}Top(toast.rectTransform,77,Mathf.Min(470,w-24),40);app.zoomInButton.gameObject.SetActive(Page==DossierPage.CrimeScene);app.zoomOutButton.gameObject.SetActive(Page==DossierPage.CrimeScene);if(Page==DossierPage.CrimeScene){Bottom((RectTransform)app.zoomInButton.transform,126,44,44);Bottom((RectTransform)app.zoomOutButton.transform,126,44,44);app.zoomInButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(w/2-36,126);app.zoomOutButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(w/2-86,126);}LayoutFrontEnd();ApplyFullscreenHud();LayoutMechanicsUI();LayoutMechanicsUI();LayoutReasoningUI();LayoutHypothesesUI();LayoutReconstructionUI();LayoutIdentificationUI();LayoutLinkedRoomsUI();
        }
        void LateUpdate(){UpdateForensics();UpdateDossierPresentation();if(UpdateFrontEnd())return;LayoutNow();toast.gameObject.SetActive(Time.unscaledTime<toastUntil);if(Input.GetKeyDown(KeyCode.Escape))HandleNavigationBack();}
        public void Navigate(DossierPage page,bool save=true){CloseReasoningOverlays();CloseMechanicUI();CloseNotebook();Page=page;app.gesture.gameObject.SetActive(page==DossierPage.CrimeScene);interrogation.gameObject.SetActive(page==DossierPage.Interrogation);filePage.gameObject.SetActive(page==DossierPage.File);drawerButton.gameObject.SetActive(page==DossierPage.CrimeScene);drawer.gameObject.SetActive(page==DossierPage.CrimeScene&&expanded);if(page==DossierPage.File)RenderFile();Tint(crimeTab,page==DossierPage.CrimeScene);Tint(interrogationTab,page==DossierPage.Interrogation);Tint(fileTab,page==DossierPage.File);LayoutNow();OnForensicPageChanged();if(save)Save();}
        static void Tint(Button b,bool active){b.image.color=active?RoomApplication.Accent:RoomApplication.Surface;var t=b.GetComponentInChildren<Text>();t.color=active?RoomApplication.Surface:RoomApplication.Ink;}
        void Notify(string value){toast.text=value;toastUntil=Time.unscaledTime+2.3f;}
        static void Clear(Transform t){foreach(Transform c in t){c.gameObject.SetActive(false);Destroy(c.gameObject);}}
        void Paragraph(Transform parent,string value,bool heading=false){var go=new GameObject(heading?"Heading":"Paragraph",typeof(RectTransform),typeof(Text),typeof(LayoutElement));go.transform.SetParent(parent,false);var text=go.GetComponent<Text>();text.font=RoomApplication.Font;text.text=value;text.fontSize=heading?17:15;text.color=heading?RoomApplication.Accent:RoomApplication.Ink;text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;go.GetComponent<LayoutElement>().minHeight=heading?28:38;}
        Button Action(string text,UnityEngine.Events.UnityAction callback,bool primary=false)=>RoomApplication.Action(modalActions,text,callback,primary);
        void Dialog(string caption){CloseReasoningOverlays();dialogHeight=caption==CampaignRules.DefeatText||caption=="Yanlış tahmin"?280:caption=="Zanlıyı suçla"?340:caption=="Vaka çözüldü"?360:420;app.modal.SetActive(false);modal.gameObject.SetActive(true);modal.SetAsLastSibling();modalTitle.text=caption;Clear(modalBody);Clear(modalActions);}
        public void CloseModal(){CloseReasoningOverlays();modal.gameObject.SetActive(false);if(modal.parent!=shell){modal.SetParent(shell,false);Stretch(modal);}pendingCommand=null;}
        void SetupTargets()
        {
            ReleaseLinkedWorldBindings();
            ClearCaseEvidence();
            SetupSceneRoom();
            foreach (string slot in Slots)
            {
                var prop = app.Find(slot);
                if (!prop) continue;
                var group = prop.GetComponent<CanvasGroup>();
                if (!group) group = prop.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0;
                group.blocksRaycasts = false;
                prop.gameObject.SetActive(false);
            }
            BuildCaseEvidence();
            app.gesture.ResetView();
            RefreshForensicCase();
            RestoreDepthRoomFocus();
            PrepareLinkedRoomWorlds();
            RoomDecorMotion.Build(this, ActiveRoomRoot, CurrentRoomId);
            RoomPaletteGrade.Apply(ActiveRoomRoot);
        }
        public Sprite receiptArt;
        void BuildRoster(){var cards=(RectTransform)roster.GetComponent<ScrollRect>().content;Clear(cards);suspectButtons.Clear();cards.sizeDelta=new Vector2(Case.suspects.Length*94,0);for(int i=0;i<Case.suspects.Length;i++){int selected=i;var b=Button(cards,"Suspect "+i,"",88,68);var r=(RectTransform)b.transform;r.anchorMin=r.anchorMax=new Vector2(0,.5f);r.pivot=new Vector2(0,.5f);r.anchoredPosition=new Vector2(i*94,0);var icon=Rect(r,"Portrait",38,38).gameObject.AddComponent<Image>();icon.sprite=CharacterCatalog.Head(Case.suspects[i].id);icon.preserveAspect=true;icon.raycastTarget=false;Top(icon.rectTransform,2,38,38);var label=b.GetComponentInChildren<Text>();label.text=Case.suspects[i].name;Bottom(label.rectTransform,0,86,28);label.fontSize=10;b.onClick.AddListener(()=>SelectSuspect(selected));suspectButtons.Add(b);}rosterFocusPending=true;}
        public void SelectSuspect(int index){CloseNotebook();Selected=Mathf.Clamp(index,0,Case.suspects.Length-1);ClearInterviewBubble();RenderSuspect();KeepSelectedSuspectVisible(true);Save();}
        void RenderSuspect(){if(Case==null)return;portrait.sprite=CharacterCatalog.Portrait(Case.suspects[Selected].id);selectedName.text=Case.suspects[Selected].name+" · "+Case.suspects[Selected].role;for(int i=0;i<suspectButtons.Count;i++)Tint(suspectButtons[i],i==Selected);var lines=new List<string>();if(notes.Contains(NoteKey("role")))lines.Add("• "+RoleAnswer());if(notes.Contains(NoteKey("time")))lines.Add("• "+TimeAnswer());foreach(var e in Case.evidence)if(notes.Contains(NoteKey(e.id)))lines.Add("• "+EvidenceAnswer(e));foreach(var e in Case.evidence)if(notes.Contains(NoteKey("follow:"+e.id)))lines.Add("• "+Answer(e).followUpQuestion+"\n"+Answer(e).followUpAnswer);notebookText.text=lines.Count==0?"Zanlı notları\n\nHenüz soru sormadın.":"Zanlı notları\n"+string.Join("\n",lines);accuseButton.interactable=!loadBlocked&&Session.Outcome==CaseOutcome.Active&&!Session.Rejected(Case.suspects[Selected].id);}
        string NoteKey(string key)=>Case.suspects[Selected].id+"|"+key;
        string RoleAnswer()=>CurrentInterview.roleAnswer;
        string TimeAnswer()=>CurrentInterview.timeAnswer;
        string EvidenceAnswer(Evidence e)=>Answer(e).answer;
        public void Question(bool time){notes.Add(NoteKey(time?"time":"role"));Save();ShowInterviewResponse(time?"Olay saatinde neredeydin?":"Buradaki görevin ne?",time?TimeAnswer():RoleAnswer());}
        public void ShowEvidencePicker(){Dialog("Delil göster");if(found.Count==0)Paragraph(modalBody,"Önce olay yerinde delil bulup kaydet.");foreach(var e in Case.evidence.Where(e=>found.Contains(e.id))){var captured=e;RoomApplication.Action(modalBody,e.title,()=>{ShowEvidenceAnswer(captured);});}AppendDepthQuestionPicker();Action("Sorguya dön",CloseModal);}
        public void RequestAccusation(){if(loadBlocked||Session.Outcome!=CaseOutcome.Active)return;if(TryRequestDepthAccusation())return;pendingSuspect=Selected;pendingCommand=Guid.NewGuid().ToString("N");Dialog("Zanlıyı suçla");Paragraph(modalBody,Case.suspects[Selected].name+" için suçlama yapacaksın. Bu seçim 1 tahmin hakkı kullanır.");Action("Suçlamayı onayla",ConfirmAccusation,true);Action("Vazgeç",CloseModal);}
        public void ConfirmAccusation(){if(string.IsNullOrEmpty(pendingCommand))return;if(!CanConfirmDepthAccusation())return;var command=pendingCommand;pendingCommand=null;var result=Session.Submit(Case.suspects[pendingSuspect].id,command);Campaign.RecordOutcome(Session);Save();Refresh();if(result==GuessResult.Victory){Dialog("Vaka çözüldü");Paragraph(modalBody,Case.solution);Paragraph(modalBody,"Doğru zanlı: "+Case.suspects[pendingSuspect].name);OutcomeActions();}else if(result==GuessResult.Defeat){Dialog(CampaignRules.DefeatText);Paragraph(modalBody,"İki tahmin hakkın bitti.");OutcomeActions();}else if(result==GuessResult.Wrong){Dialog("Yanlış tahmin");Paragraph(modalBody,"Bir tahmin hakkın kaldı. Delilleri ve ifadeleri yeniden karşılaştır.");Action("Sorguya dön",CloseModal,true);}else{CloseModal();Notify("Bu zanlı için tahmin zaten işlendi.");}}
        void RenderFile(){RenderBook();}
        public void Refresh(){title.text="Vaka "+Case.level+"\n"+Case.title;attempts.text=Session.AttemptsLeft+" HAK";RenderSuspect();RenderDrawer();if(Page==DossierPage.File)RenderFile();}
    }
}
