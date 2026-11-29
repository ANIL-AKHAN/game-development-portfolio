using System.Linq;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool NotebookOpen => notebookOverlay && notebookOverlay.gameObject.activeSelf;
        public bool ReadingOverlayOpen => NotebookOpen;
        public RectTransform NotebookReader { get; private set; }
        public Button NotebookButton { get; private set; }
        public Button NotebookCloseButton { get; private set; }
        public Button NotebookFileButton { get; private set; }
        public string CurrentQuestionText { get; private set; } = "";
        public string CurrentAnswerText { get; private set; } = "";
        public string NotebookVisibleText => NotebookOpen ? VisibleReadingText(notebookReaderContent) : "";
        RectTransform notebookOverlay,notebookReaderContent,notebookReaderViewport,interviewBubble,interviewBubbleContent,deskOcclusion;
        Button interviewFollowUpButton;
        Text notebookIdentity,notebookCountLabel,bubbleHeading;
        string notebookPersonId;
        Evidence interviewFollowUp;
        Image interrogationDesk;
        float rosterFocusWidth=-1;
        bool rosterFocusPending=true;

        void KeepSelectedSuspectVisible(bool selectionChanged=false)
        {
            if(!roster||Selected<0||Selected>=suspectButtons.Count)return;
            float width=roster.rect.width;
            if(width<=0)return;
            bool resized=Mathf.Abs(width-rosterFocusWidth)>.5f;
            if(!selectionChanged&&!rosterFocusPending&&!resized)return;
            rosterFocusWidth=width;rosterFocusPending=false;
            var scroll=roster.GetComponent<ScrollRect>();var content=scroll.content;
            var card=(RectTransform)suspectButtons[Selected].transform;
            float left=card.anchoredPosition.x-card.pivot.x*card.rect.width;
            float right=left+card.rect.width,x=content.anchoredPosition.x;
            if(left+x<4)x=4-left;
            else if(right+x>width-4)x=width-4-right;
            x=Mathf.Clamp(x,Mathf.Min(0,width-content.rect.width),0);
            scroll.StopMovement();content.anchoredPosition=new Vector2(x,content.anchoredPosition.y);
        }

        void InitializeInterrogation()
        {
            if(NotebookButton)return;
            background.sprite=PresentationArt("K2Room");
            notebook.gameObject.SetActive(false); // Existing serialized references remain valid for old scenes.
            portrait.color=Color.white;
            deskOcclusion=Rect(interrogation,"Desk foreground — same room pixels");
            interrogationDesk=deskOcclusion.gameObject.AddComponent<Image>();
            interrogationDesk.sprite=PresentationCrop(background.sprite,0,0,1,.373f);interrogationDesk.raycastTarget=false;
            deskOcclusion.SetSiblingIndex(portraitRect.GetSiblingIndex()+1);
            // K2's physical desk stays between the viewer and the selected character.
            NotebookButton=Button(interrogation,"Desk notebook","",170,112);
            NotebookButton.image.sprite=PresentationArt("Notebook");NotebookButton.image.type=Image.Type.Simple;NotebookButton.image.preserveAspect=true;NotebookButton.image.color=Color.white;
            NotebookButton.onClick.AddListener(OpenNotebook);
            notebookCountLabel=Text(NotebookButton.transform,"Notebook label","NOTLAR",13,new Color32(246,223,178,255));
            notebookCountLabel.fontStyle=FontStyle.Bold;
            interviewBubble=Rect(interrogation,"Conversation bubble");Panel(interviewBubble,new Color32(247,236,211,250));
            var tail=Rect(interviewBubble,"Speech pointer",18,26);tail.anchorMin=tail.anchorMax=new Vector2(0,.70f);tail.anchoredPosition=new Vector2(-8,0);
            var tailGraphic=tail.gameObject.AddComponent<InterviewBubbleTail>();tailGraphic.color=new Color32(247,236,211,250);tailGraphic.raycastTarget=false;
            bubbleHeading=Text(interviewBubble,"Speaker","",14,PageAccent);bubbleHeading.fontStyle=FontStyle.Bold;
            interviewBubbleContent=ReadingScroll(interviewBubble,"Scrollable conversation",out var bubbleViewport);
            var bubbleRoot=(RectTransform)bubbleViewport.parent;Stretch(bubbleRoot);bubbleRoot.offsetMin=new Vector2(12,52);bubbleRoot.offsetMax=new Vector2(-12,-42);
            interviewFollowUpButton=Button(interviewBubble,"Follow up","Ek soru sor",150,44,true);
            interviewFollowUpButton.onClick.AddListener(()=>{if(interviewFollowUp!=null)AskFollowUp(interviewFollowUp);});
            notebookOverlay=Rect(shell,"Notebook reader overlay");Stretch(notebookOverlay);var dim=notebookOverlay.gameObject.AddComponent<Image>();dim.color=new Color(0,.02f,.04f,.82f);
            NotebookReader=Rect(notebookOverlay,"Open interrogation notebook");Panel(NotebookReader,new Color32(242,224,187,255));
            // A clear paper reader is used at small widths; no text is baked into artwork.
            notebookIdentity=Text(NotebookReader,"Notebook identity","",21,PageInk);notebookIdentity.alignment=TextAnchor.MiddleLeft;
            notebookReaderContent=ReadingScroll(NotebookReader,"Notebook pages",out var viewport);notebookReaderViewport=(RectTransform)viewport.parent;
            NotebookCloseButton=Button(NotebookReader,"Close notebook","Kapat",88,46);NotebookCloseButton.onClick.AddListener(CloseNotebook);
            NotebookFileButton=Button(NotebookReader,"Open person file","Kişinin dosyasını aç",220,48,true);
            NotebookFileButton.onClick.AddListener(()=>OpenPersonPage(notebookPersonId));
            notebookOverlay.gameObject.SetActive(false);
            ClearInterviewBubble();
        }
        public void OpenNotebook()
        {
            if(Case==null||FrontEndOpen||Page!=DossierPage.Interrogation)return;
            notebookPersonId=Case.suspects[Selected].id;notebookOverlay.gameObject.SetActive(true);notebookOverlay.SetAsLastSibling();RenderNotebook();LayoutInterrogation();
        }
        public void CloseNotebook(){if(notebookOverlay)notebookOverlay.gameObject.SetActive(false);}
        void RenderNotebook()
        {
            if(!NotebookReader||Case==null)return;
            var person=Array.Find(Case.suspects,p=>p.id==notebookPersonId);if(person==null){CloseNotebook();return;}
            notebookIdentity.text="Sorgu defteri\n"+person.name;
            Clear(notebookReaderContent);notebookReaderContent.anchoredPosition=Vector2.zero;
            ReadingPhoto(notebookReaderContent,CharacterCatalog.Head(person.id),100,person.name);
            ReadingText(notebookReaderContent,person.role,false,PageMuted);AppendPersonNotes(notebookReaderContent,person.id);
            ReadingText(notebookReaderContent,"Bu kayıtlar kişinin dosya sayfasıyla aynıdır.",false,PageMuted);
            if(!LastSaveSucceeded)ReadingText(notebookReaderContent,"Disk kaydı tamamlanamadı. Bu notlar şu an yalnız açık oturumda duruyor.",false,PageAccent);
        }
        void ClearInterviewBubble()
        {
            CurrentQuestionText="";CurrentAnswerText="";interviewFollowUp=null;
            RenderInterviewBubble();
        }
        void ShowInterviewResponse(string question,string answer,Evidence followUp=null)
        {
            CloseModal();CurrentQuestionText=question;CurrentAnswerText=answer;interviewFollowUp=followUp;
            RenderInterviewBubble();RenderSuspect();if(NotebookOpen)RenderNotebook();
        }
        void RenderInterviewBubble()
        {
            if(!interviewBubble||Case==null)return;
            bubbleHeading.text=Case.suspects[Selected].name;
            Clear(interviewBubbleContent);interviewBubbleContent.anchoredPosition=Vector2.zero;
            if(string.IsNullOrEmpty(CurrentAnswerText))
            {
                ReadingText(interviewBubbleContent,"İlk ifade",true);
                ReadingText(interviewBubbleContent,Case.suspects[Selected].openingStatement);
            }
            else
            {
                ReadingText(interviewBubbleContent,"Sen: "+CurrentQuestionText,true);
                ReadingText(interviewBubbleContent,CurrentAnswerText);
                ReadingText(interviewBubbleContent,LastSaveSucceeded?"✓ Deftere ve dosyaya kaydedildi.":"Oturumda kayıtlı · disk kaydı tamamlanamadı.",false,PageMuted);
            }
            bool follow=interviewFollowUp!=null&&FollowUpAvailable(interviewFollowUp);
            interviewFollowUpButton.gameObject.SetActive(follow);
            var scrollRoot=(RectTransform)interviewBubbleContent.parent.parent;
            scrollRoot.offsetMin=new Vector2(12,follow?54:12);
        }
        void LayoutInterrogation()
        {
            if(!NotebookButton)return;
            float w=shell.rect.width,h=shell.rect.height;bool narrow=w<700;
            // Fit the complete room width on landscape; portrait retains the central desk/chair.
            var bg=background.rectTransform;bg.anchorMin=bg.anchorMax=new Vector2(.5f,.5f);bg.pivot=new Vector2(.5f,.5f);bg.anchoredPosition=Vector2.zero;
            float aspect=background.sprite.rect.width/background.sprite.rect.height;
            float bh=Mathf.Max(h,w/aspect),bw=bh*aspect;bg.sizeDelta=new Vector2(bw,bh);
            deskOcclusion.anchorMin=deskOcclusion.anchorMax=new Vector2(.5f,.5f);deskOcclusion.pivot=new Vector2(.5f,0);
            deskOcclusion.sizeDelta=new Vector2(bw,bh*.373f);deskOcclusion.anchoredPosition=new Vector2(0,-bh*.5f);
            float rosterW=Mathf.Min(w-24,650);Top(roster,80,rosterW,68);KeepSelectedSuspectVisible();
            Top(selectedName.rectTransform,152,Mathf.Min(w-24,650),26);selectedName.color=new Color32(250,228,189,255);
            // Keep the head below the roster; the bust ends just behind the desk's back edge.
            float personH=Mathf.Clamp(h*.5f+bh*.14f-184,170,390);
            portraitRect.anchorMin=portraitRect.anchorMax=new Vector2(.5f,.5f);portraitRect.pivot=new Vector2(.5f,0);
            portraitRect.sizeDelta=new Vector2(narrow?w*.48f:personH*.92f,personH);portraitRect.anchoredPosition=new Vector2(narrow?-w*.25f:0,-bh*.14f);
            // All frequent actions sit above bottom navigation; no action overlaps the roster.
            float actionW=Mathf.Min(w-24,560);Bottom(questions,128,actionW,50);
            var buttons=new[]{roleButton,timeButton,evidenceButton};
            for(int i=0;i<buttons.Length;i++){var r=(RectTransform)buttons[i].transform;Bottom(r,0,(actionW-12)/3,48);r.anchoredPosition=new Vector2((i-1)*(actionW+6)/3,0);buttons[i].GetComponentInChildren<Text>().fontSize=13;}
            Bottom(accuseRect,74,Mathf.Min(actionW,340),46);
            float bubbleW=narrow?Mathf.Max(154,w*.48f):Mathf.Clamp(w*.29f,245,370);
            float bubbleH=narrow?Mathf.Clamp(h*.28f,165,230):Mathf.Clamp(h*.34f,170,270);
            Top(interviewBubble,186,bubbleW,bubbleH);interviewBubble.anchoredPosition+=new Vector2(narrow?w*.235f:Mathf.Min(w*.32f,470),0);
            Top(bubbleHeading.rectTransform,6,bubbleW-24,30);Bottom((RectTransform)interviewFollowUpButton.transform,7,bubbleW-24,42);
            float notebookW=narrow?112:170;Bottom((RectTransform)NotebookButton.transform,190,notebookW,notebookW*.68f);
            NotebookButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(narrow?-w*.29f:Mathf.Min(w*.31f,440),0);
            Bottom(notebookCountLabel.rectTransform,0,notebookW,23);
            int count=0;string prefix=Case.suspects[Selected].id+"|";foreach(var note in notes)if(note.StartsWith(prefix,StringComparison.Ordinal))count++;
            if(DepthDefinition!=null)count+=DepthDefinition.contradictions.Count(q=>q.suspectId==Case.suspects[Selected].id && (depthProgress?.recordedContradictions??System.Array.Empty<string>()).Contains(q.id));
            notebookCountLabel.text="NOTLAR · "+count;
            NotebookReader.sizeDelta=new Vector2(Mathf.Min(660,w-24),Mathf.Min(680,h-28));
            float nw=NotebookReader.rect.width;
            Top(notebookIdentity.rectTransform,16,nw-126,64);notebookIdentity.rectTransform.anchoredPosition+=new Vector2(-42,0);
            Top((RectTransform)NotebookCloseButton.transform,18,88,46);NotebookCloseButton.GetComponent<RectTransform>().anchoredPosition+=new Vector2(nw*.5f-56,0);
            Stretch(notebookReaderViewport);notebookReaderViewport.offsetMin=new Vector2(24,82);notebookReaderViewport.offsetMax=new Vector2(-24,-94);
            Bottom((RectTransform)NotebookFileButton.transform,18,Mathf.Min(nw-40,320),48);
        }
    }

    // Geometry only: keeps a crisp speech pointer without adding a raster overlay to the room.
    sealed class InterviewBubbleTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            vh.AddVert(new Vector3(r.xMax,r.yMax,0),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,r.yMin,0),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMin+5,0),color,Vector2.zero);
            vh.AddTriangle(0,1,2);
        }
    }
}
