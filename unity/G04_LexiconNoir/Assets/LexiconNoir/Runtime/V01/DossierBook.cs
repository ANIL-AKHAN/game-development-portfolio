using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public enum DossierBookSection { Overview, People, Evidence, Notes, Timeline }

    // Presentation reads the same collected evidence and note keys as the game rules.
    // No uncollected record, private concern or solution is exposed here.
    public sealed partial class DossierShell
    {
        public bool BookOpen { get; private set; }
        public int BookPageIndex { get; private set; }
        public DossierBookSection BookSection { get; private set; }
        public int BookPageCount => Case == null ? 1 : BookSection == DossierBookSection.People ? Case.suspects.Length + 1 :
            BookSection == DossierBookSection.Evidence ? Mathf.Max(1, found.Count + FoundForensicIds.Count) :
            BookSection == DossierBookSection.Notes ? Case.suspects.Length : 1;
        public RectTransform BookRoot { get; private set; }
        public Button BookOpenButton { get; private set; }
        public Button BookNextButton { get; private set; }
        public Button BookPreviousButton { get; private set; }
        public IReadOnlyList<Button> BookSectionButtons => bookSectionButtons;
        public string BookVisibleText => BookOpen ? VisibleReadingText(bookLeftContent, bookRightContent) : bookCoverTitle ? bookCoverTitle.text : "";
        readonly List<Button> bookSectionButtons = new List<Button>();
        readonly List<Sprite> presentationSprites = new List<Sprite>();
        RectTransform bookCover, bookSpread, bookTabs, bookLeftViewport, bookRightViewport, bookLeftContent, bookRightContent;
        Text bookCoverTitle, bookPageLabel;
        Button bookCloseButton;
        Image bookPaper;
        Sprite openFileArt, singleFileArt;
        bool bookNarrow, presentationLargeText;
        static readonly Color PageInk = new Color32(32, 49, 58, 255);
        static readonly Color PageMuted = new Color32(92, 83, 70, 255);
        static readonly Color PageAccent = new Color32(144, 58, 42, 255);

        Sprite PresentationArt(string name)
        {
            var sprite = Resources.Load<Sprite>("DossierPresentation/" + name);
            if (sprite) return sprite;
            var texture = Resources.Load<Texture2D>("DossierPresentation/" + name);
            if (!texture) throw new InvalidOperationException("Dosya sunum görseli eksik: " + name);
            sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height), new Vector2(.5f,.5f), 100);
            sprite.name = name; presentationSprites.Add(sprite); return sprite;
        }
        Sprite PresentationCrop(Sprite source, float x, float y, float w, float h)
        {
            var r = source.rect;
            var result = Sprite.Create(source.texture, new UnityEngine.Rect(r.x + x*r.width, r.y + y*r.height, w*r.width, h*r.height), new Vector2(.5f,.5f),100);
            presentationSprites.Add(result); return result;
        }
        void InitializeDossierPresentation()
        {
            CharacterCatalog.RetainCase(Case.id);
            InitializeBook(); InitializeInterrogation();
        }
        void DisposeDossierPresentation() { foreach (var sprite in presentationSprites) if (sprite) Destroy(sprite); CharacterCatalog.ReleaseAll(); }
        void UpdateDossierPresentation()
        {
            bool large = Preferences != null && Preferences.largeReadingText;
            if (large == presentationLargeText) return;
            presentationLargeText = large;
            if (Page == DossierPage.File) RenderBook();
            RenderInterviewBubble();
            if (NotebookOpen) RenderNotebook();
        }
        int ReadingSize(int size) => Preferences != null && Preferences.largeReadingText ? Mathf.RoundToInt(size*1.25f) : size;
        RectTransform ReadingScroll(Transform parent, string name, out RectTransform viewport)
        {
            var root = Rect(parent,name); Stretch(root);
            var scroll = root.gameObject.AddComponent<ScrollRect>(); scroll.horizontal=false; scroll.movementType=ScrollRect.MovementType.Clamped;
            viewport = Rect(root,"Viewport"); Stretch(viewport);
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect(viewport,"Content"); content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
            Vertical(content); scroll.viewport=viewport;scroll.content=content; scroll.scrollSensitivity=24;
            return content;
        }
        Text ReadingText(Transform parent, string value, bool heading=false, Color? color=null)
        {
            var rt=Rect(parent,heading?"Page heading":"Page text");
            var text=rt.gameObject.AddComponent<Text>();text.font=RoomApplication.Font;text.text=value;
            text.fontSize=ReadingSize(heading?21:17);text.color=color??(heading?PageAccent:PageInk);
            text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
            text.alignment=TextAnchor.UpperLeft;rt.gameObject.AddComponent<LayoutElement>().minHeight=heading?30:24;
            return text;
        }
        Button ReadingAction(Transform parent,string label,UnityEngine.Events.UnityAction action)
        {
            var button=Button(parent,"Page action",label,100,46,true);
            button.gameObject.AddComponent<LayoutElement>().minHeight=46;
            button.onClick.AddListener(action);return button;
        }
        Image ReadingPhoto(Transform parent,Sprite art,float height,string caption)
        {
            var rt=Rect(parent,"Photograph — "+caption);rt.gameObject.AddComponent<LayoutElement>().preferredHeight=height;
            var mat=Panel(rt,new Color32(246,237,213,255),false);
            var p=Rect(rt,"Image");Stretch(p);p.offsetMin=new Vector2(8,8);p.offsetMax=new Vector2(-8,-8);
            var image=p.gameObject.AddComponent<Image>();image.sprite=art;image.preserveAspect=true;image.raycastTarget=false;
            var button=rt.gameObject.AddComponent<Button>();mat.raycastTarget=true;button.targetGraphic=mat;
            button.onClick.AddListener(()=>ShowBookPhoto(art,caption));return image;
        }
        void ShowBookPhoto(Sprite art,string caption)
        {
            Dialog(caption);dialogHeight=620;
            var rt=Rect(modalBody,"Full photograph");rt.gameObject.AddComponent<LayoutElement>().preferredHeight=320;
            var photo=rt.gameObject.AddComponent<Image>();photo.sprite=art;photo.preserveAspect=true;photo.raycastTarget=false;
            Action("Fotoğrafı kapat",CloseModal);
        }
        static string VisibleReadingText(params RectTransform[] roots)
        {
            return string.Join("\n",roots.Where(r=>r&&r.gameObject.activeInHierarchy).SelectMany(r=>r.GetComponentsInChildren<Text>()).Where(t=>t.gameObject.activeInHierarchy).Select(t=>t.text));
        }
        void InitializeBook()
        {
            if(BookRoot)return;
            if(fileContent)fileContent.transform.parent.parent.gameObject.SetActive(false);
            filePage.GetComponent<Image>().color=new Color32(21,43,52,255);
            BookRoot=Rect(filePage,"Physical case file");Stretch(BookRoot);
            openFileArt=PresentationArt("OpenFile");singleFileArt=PresentationCrop(openFileArt,.06f,.10f,.425f,.79f);
            bookCover=Rect(BookRoot,"Folder cover");var cover=bookCover.gameObject.AddComponent<Image>();cover.sprite=PresentationArt("FileCover");cover.raycastTarget=false;
            bookCoverTitle=Text(bookCover,"Case label","",25,PageInk);bookCoverTitle.fontStyle=FontStyle.Bold;
            BookOpenButton=Button(bookCover,"Open case folder","DOSYAYI AÇ",180,52,true);BookOpenButton.onClick.AddListener(OpenBook);
            bookSpread=Rect(BookRoot,"Open pages");bookPaper=bookSpread.gameObject.AddComponent<Image>();bookPaper.sprite=openFileArt;bookPaper.raycastTarget=false;
            bookLeftContent=ReadingScroll(bookSpread,"Left page",out var lv);bookLeftViewport=(RectTransform)lv.parent;
            bookRightContent=ReadingScroll(bookSpread,"Right page",out var rv);bookRightViewport=(RectTransform)rv.parent;
            bookTabs=Rect(BookRoot,"Chapter tabs");
            string[] names={"Özet","Kişiler","Deliller","Notlar","Zaman"};
            for(int i=0;i<names.Length;i++){var section=(DossierBookSection)i;var b=Button(bookTabs,"Chapter "+section,names[i]);b.onClick.AddListener(()=>SelectBookSection(section));bookSectionButtons.Add(b);}
            BookPreviousButton=Button(BookRoot,"Previous page","‹ Önceki",112,46);BookPreviousButton.onClick.AddListener(PreviousBookPage);
            BookNextButton=Button(BookRoot,"Next page","Sonraki ›",112,46);BookNextButton.onClick.AddListener(NextBookPage);
            bookPageLabel=Text(BookRoot,"Page counter","",14,new Color32(231,211,177,255));
            bookCloseButton=Button(BookRoot,"Close folder","Kapat",64,46);bookCloseButton.onClick.AddListener(CloseBook);
        }
        public void OpenBook(){BookOpen=true;RenderBook();Save();}
        public void CloseBook(){BookOpen=false;RenderBook();Save();}
        public void NextBookPage(){if(BookPageIndex+1>=BookPageCount)return;BookPageIndex++;RenderBook();Save();}
        public void PreviousBookPage(){if(BookPageIndex<=0)return;BookPageIndex--;RenderBook();Save();}
        public void SelectBookSection(DossierBookSection section){if(!Enum.IsDefined(typeof(DossierBookSection),section))return;BookOpen=true;BookSection=section;BookPageIndex=0;RenderBook();Save();}
        public void OpenPersonPage(string personId)
        {
            int index=Array.FindIndex(Case.suspects,p=>p.id==personId);
            if(index<0&&Case.subject.id!=personId)return;
            CloseNotebook();BookOpen=true;BookSection=DossierBookSection.People;BookPageIndex=index<0?Case.suspects.Length:index;Navigate(DossierPage.File);
        }
        void ResetBook(){BookOpen=false;BookSection=DossierBookSection.Overview;BookPageIndex=0;CloseNotebook();ClearInterviewBubble();}
        void LayoutBook()
        {
            if(!BookRoot)return;float w=shell.rect.width,h=shell.rect.height;
            bool narrow=w<700;bool changed=narrow!=bookNarrow;bookNarrow=narrow;
            float bw=Mathf.Min(1160,w-20),bookTop=narrow?184:134,bookBottom=narrow?132:92;
            float bh=Mathf.Max(120,h-bookTop-bookBottom);
            Top(bookSpread,bookTop,bw,bh);
            bookPaper.sprite=narrow?singleFileArt:openFileArt;
            if(narrow){SetNormalized(bookLeftViewport,.07f,.07f,.93f,.94f);bookRightViewport.gameObject.SetActive(false);}
            else{SetNormalized(bookLeftViewport,.085f,.13f,.46f,.85f);SetNormalized(bookRightViewport,.545f,.13f,.91f,.85f);bookRightViewport.gameObject.SetActive(true);}
            float tw=Mathf.Min(780,w-24);Top(bookTabs,79,tw,46);
            for(int i=0;i<bookSectionButtons.Count;i++)
            {
                var r=(RectTransform)bookSectionButtons[i].transform;Top(r,0,(tw-24)/5,46);r.anchoredPosition=new Vector2((i-2)*(tw+6)/5,0);
                var label=bookSectionButtons[i].GetComponentInChildren<Text>();label.fontSize=narrow?12:14;
                label.horizontalOverflow=HorizontalWrapMode.Overflow;
                label.rectTransform.offsetMin=new Vector2(narrow?3:10,4);label.rectTransform.offsetMax=new Vector2(narrow?-3:-10,-4);
            }
            float cw=Mathf.Min(580,w-32),ch=Mathf.Min(h-182,cw*.75f);Top(bookCover,94,cw,ch);
            SetNormalized(bookCoverTitle.rectTransform,.15f,.34f,.85f,.78f);Bottom((RectTransform)BookOpenButton.transform,ch*.14f,Mathf.Min(220,cw*.65f),52);
            Bottom((RectTransform)BookPreviousButton.transform,76,104,46);BookPreviousButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(-Mathf.Min(w*.31f,260),0);
            Bottom((RectTransform)BookNextButton.transform,76,104,46);BookNextButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(Mathf.Min(w*.31f,260),0);
            if(narrow){Top(bookPageLabel.rectTransform,132,bw-100,44);bookPageLabel.rectTransform.anchoredPosition+=new Vector2(-42,0);bookPageLabel.alignment=TextAnchor.MiddleLeft;}
            else{Bottom(bookPageLabel.rectTransform,77,Mathf.Max(70,Mathf.Min(180,w-248)),44);bookPageLabel.alignment=TextAnchor.MiddleCenter;}
            Top((RectTransform)bookCloseButton.transform,narrow?132:135,64,44);bookCloseButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(bw*.5f-42,0);
            if(changed&&Page==DossierPage.File)RenderBook();
        }
        static void SetNormalized(RectTransform r,float x0,float y0,float x1,float y1){r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.pivot=new Vector2(.5f,.5f);r.offsetMin=r.offsetMax=Vector2.zero;}
        void RenderBook()
        {
            if(!BookRoot||Case==null)return;
            bookCover.gameObject.SetActive(!BookOpen);bookSpread.gameObject.SetActive(BookOpen);bookTabs.gameObject.SetActive(BookOpen);
            BookNextButton.gameObject.SetActive(BookOpen);BookPreviousButton.gameObject.SetActive(BookOpen);bookPageLabel.gameObject.SetActive(BookOpen);bookCloseButton.gameObject.SetActive(BookOpen);
            bookCoverTitle.text="LEXICON NOIR\n\nVAKA "+Case.level.ToString("00")+"\n"+Case.title+"\n\n"+Case.location;
            if(!BookOpen)return;
            BookPageIndex=Mathf.Clamp(BookPageIndex,0,BookPageCount-1);
            Clear(bookLeftContent);Clear(bookRightContent);
            bookLeftContent.anchoredPosition=bookRightContent.anchoredPosition=Vector2.zero;
            var left=bookLeftContent;var right=bookNarrow?bookLeftContent:bookRightContent;
            AppendReasoningEntrance(left,true);
            for(int i=0;i<bookSectionButtons.Count;i++)Tint(bookSectionButtons[i],i==(int)BookSection);
            switch(BookSection)
            {
                case DossierBookSection.Overview:RenderBookOverview(left,right);break;
                case DossierBookSection.People:RenderBookPerson(left,right);break;
                case DossierBookSection.Evidence:RenderBookEvidence(left,right);break;
                case DossierBookSection.Notes:RenderBookNotes(left,right);break;
                case DossierBookSection.Timeline:RenderBookTimeline(left,right);break;
            }
            BookPreviousButton.interactable=BookPageIndex>0;BookNextButton.interactable=BookPageIndex+1<BookPageCount;
            string[] chapterNames={"Özet","Kişiler","Deliller","Notlar","Zaman çizelgesi"};
            bookPageLabel.text=(bookNarrow?chapterNames[(int)BookSection]+" · ":"")+(BookPageIndex+1)+" / "+BookPageCount;
        }
        void RenderBookOverview(Transform left,Transform right)
        {
            ReadingText(left,"VAKA "+Case.level.ToString("00"),true);ReadingText(left,Case.title,true);ReadingText(left,Case.location+" · "+Case.crimeType,false,PageMuted);ReadingText(left,Case.summary);
            ReadingText(right,"İnceleme durumu",true);ReadingText(right,found.Count+" / "+Case.evidence.Length+" delil\n"+ForensicObservations.Count+" kriminal gözlem\n"+notes.Count+" sorgu notu\n"+Session.AttemptsLeft+" tahmin hakkı");
            if(Case.isTutorial)
            {
                ReadingText(right,"Dedektifin ilk adımları",true);ReadingText(right,Case.tutorialFocus);
                if(Case.level==1)ReadingText(right,"1. Olay yerinde bir nesneye dokun.\n2. Bulduğun delili dosyaya ekle.\n3. Sorguda bir soru sor; masadaki deftere dokunup yanıtı oku.");
                else if(Case.level==2)ReadingText(right,"1. Olay yerinde Mor ışık düğmesini aç.\n2. Belirginleşen izi inceleyip dosyaya kaydet.\n3. Mor ışığı kapat; gözlemi normal delille karşılaştır. İz tek başına kimlik kanıtı değildir.");
                else if(Case.level==3)ReadingText(right,"1. Sorguda bir ifade al.\n2. Masadaki defterden kişinin dosya sayfasına geç.\n3. Deliller sekmesinde bir delili kişiyle ilişkilendir; kendi bağlantını ifadeyle karşılaştır.");
            }
            AppendDepthBook(right);
            ReadingAction(right,"Kişi sayfalarını aç",()=>SelectBookSection(DossierBookSection.People));
            if(Session.Outcome==CaseOutcome.Active)ReadingAction(right,"İsteğe bağlı yardım",ShowHints);
            else{ReadingText(right,Session.Outcome==CaseOutcome.Won?"Vaka çözüldü":CampaignRules.DefeatText,true);ReadingAction(right,"Vakanın açıklaması",()=>ShowResolution());if(!Campaign.IsComplete)ReadingAction(right,OutcomeContinueLabel,ContinueCampaign);else ReadingText(right,"50 vaka tamamlandı",true);}
        }
        void RenderBookPerson(Transform left,Transform right)
        {
            bool subject=BookPageIndex>=Case.suspects.Length;string id=subject?Case.subject.id:Case.suspects[BookPageIndex].id;
            string name=subject?Case.subject.name:Case.suspects[BookPageIndex].name;string role=subject?Case.subject.role:Case.suspects[BookPageIndex].role;
            ReadingPhoto(left,CharacterCatalog.Portrait(id),bookNarrow?190:180,name);ReadingText(left,name,true);ReadingText(left,role,false,PageMuted);
            ReadingText(left,subject?"Vakayla ilgili kişi":"Zanlı · sorgu kaydı",true);
            if(subject){ReadingText(left,"Vaka özetiyle birlikte kayıt altına alındı.");ReadingText(right,Case.summary);return;}
            // Statements are deliberately beneath the matching photo, from the shared note store.
            AppendPersonNotes(left,id);
            ReadingText(right,"İlk ifade",true);ReadingText(right,Case.suspects[BookPageIndex].openingStatement);
            ReadingText(right,"Senin bağlantıların",true);bool any=false;
            foreach(var e in Case.evidence.Where(e=>found.Contains(e.id)&&links.Contains(e.id+"|"+id))){any=true;ReadingText(right,e.title);}
            if(!any)ReadingText(right,"Bu kişi için henüz bir delil bağlantısı kurmadın.");
            int index=BookPageIndex;ReadingAction(right,"Bu kişiyi sorgula",()=>{SelectSuspect(index);Navigate(DossierPage.Interrogation);});
        }
        void RenderBookEvidence(Transform left,Transform right)
        {
            var evidence=Case.evidence.Where(e=>found.Contains(e.id)).ToArray();
            if(evidence.Length+ForensicObservations.Count==0){ReadingText(left,"Delil sayfaları",true);ReadingText(left,"Kaydettiğin deliller, fotoğrafları ve inceleme notları burada görünür.");ReadingAction(left,"Olay yerini incele",()=>Navigate(DossierPage.CrimeScene));return;}
            if(BookPageIndex>=evidence.Length)
            {
                var observation=ForensicObservations[BookPageIndex-evidence.Length];
                if(observation.art)ReadingPhoto(left,observation.art,180,observation.title);
                ReadingText(left,observation.title,true);ReadingText(left,observation.location,false,PageMuted);ReadingText(right,"Kriminal gözlem",true);ReadingText(right,observation.description);
                ReadingText(right,"Bu gözlem tek başına bir kişinin kimliğini kanıtlamaz.");return;
            }
            var item=evidence[BookPageIndex];int index=Array.IndexOf(Case.evidence,item);
            ReadingPhoto(left,GetEvidenceArt(index),190,item.title);ReadingText(left,item.title,true);ReadingText(left,item.observation);
            AppendReasoningPinAction(left,item.id,true);
            AppendIdentificationEvidenceAction(left,item.id);
            ReadingText(right,"İnceleme notu",true);
            var readout=Narrative.evidenceReadouts?.FirstOrDefault(r=>r.evidenceId==item.id);
            if(readout!=null&&HasAll(readout.requiredEvidenceIds)){ReadingText(right,readout.recordTitle,true);ReadingText(right,readout.recordText);}else ReadingText(right,"Diğer delillerle ve ifadelerle karşılaştır. Henüz doğrulanmamış çıkarımlar dosyaya kesin bilgi olarak yazılmaz.");
            ReadingAction(right,"Kişiyle bağlantı kur",()=>ChooseLink(item));
            ReadingAction(right,"Sorguda göster",()=>{Navigate(DossierPage.Interrogation);ShowEvidenceAnswer(item);});
        }
        void RenderBookNotes(Transform left,Transform right)
        {
            var person=Case.suspects[BookPageIndex];ReadingPhoto(left,CharacterCatalog.Head(person.id),110,person.name);ReadingText(left,person.name,true);ReadingText(left,"İfade ve defter kayıtları",false,PageMuted);
            AppendPersonNotes(right,person.id);ReadingAction(right,"Kişinin dosya sayfası",()=>OpenPersonPage(person.id));
        }
        void RenderBookTimeline(Transform left,Transform right)
        {
            ReadingText(left,"Zaman çizelgesi",true);
            if(VisibleTimeline.Length==0)ReadingText(left,"Zaman bilgileri, ilgili delilleri kaydettiğinde burada açılır.");
            foreach(var entry in VisibleTimeline){ReadingText(left,entry.time,true);ReadingText(left,entry.label);}
            ReadingText(right,"Senin bağlantıların",true);ReadingText(right,"Bu işaretler senin çalışma notların; doğrulanmış suçlama değildir.");
            foreach(var e in Case.evidence.Where(e=>found.Contains(e.id))){var evidence=e;var names=Case.suspects.Where(p=>links.Contains(e.id+"|"+p.id)).Select(p=>p.name).ToArray();ReadingText(right,e.title+"\n"+(names.Length==0?"Henüz kişi bağlamadın.":string.Join(", ",names)));ReadingAction(right,"Bağlantıyı düzenle",()=>ChooseLink(evidence));}
        }
        // Pure projection: reading a different person's page never changes the selected suspect.
        void AppendPersonNotes(Transform parent,string personId)
        {
            var interview=Narrative.interviews.Single(i=>i.suspectId==personId);string prefix=personId+"|";bool any=false;
            if(notes.Contains(prefix+"role")){any=true;ReadingText(parent,"Görevi",true);ReadingText(parent,interview.roleAnswer);}
            if(notes.Contains(prefix+"time")){any=true;ReadingText(parent,"Olay saati",true);ReadingText(parent,interview.timeAnswer);}
            foreach(var e in Case.evidence)
            {
                var answer=interview.evidenceAnswers.Single(a=>a.evidenceId==e.id);
                if(notes.Contains(prefix+e.id)){any=true;ReadingText(parent,e.title,true);ReadingText(parent,answer.answer);}
                if(notes.Contains(prefix+"follow:"+e.id)){any=true;ReadingText(parent,answer.followUpQuestion,true);ReadingText(parent,answer.followUpAnswer);}
            }
            AppendDepthInterview(parent,personId);
            if(!any)ReadingText(parent,"Henüz ifade kaydı yok. Sorgu masasında sorduğun sorular ve yanıtları burada, bu kişinin fotoğrafı altında saklanır.");
        }
    }
}
