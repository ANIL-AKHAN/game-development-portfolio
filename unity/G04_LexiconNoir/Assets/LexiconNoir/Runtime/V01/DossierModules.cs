using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        CaseCatalog catalog; CaseNarrativeCatalog narratives;
        public CampaignProgress Campaign{get;private set;}
        public CaseNarrative Narrative=>narratives.cases.Single(n=>n.caseId==Case.id);
        public int HintsUsed{get;private set;}
        public string OutcomeContinueLabel=>Session.Outcome==CaseOutcome.Won?(Case.level==50?(Campaign.AllLevelsSolved?"Kampanyayı tamamla":"Bölümlere dön"):"Sonraki vakaya geç"):"Başka vakaya geç";
        readonly HashSet<string> links=new HashSet<string>();
        public IReadOnlyCollection<string> Links=>links;
        public TimelineEntry[] VisibleTimeline=>Narrative.timeline.Where(t=>t.sourceEvidenceIds!=null&&t.sourceEvidenceIds.Length>0&&t.sourceEvidenceIds.All(found.Contains)).ToArray();
        Interview CurrentInterview=>Narrative.interviews.Single(i=>i.suspectId==Case.suspects[Selected].id);
        EvidenceAnswer Answer(Evidence e)=>CurrentInterview.evidenceAnswers.Single(a=>a.evidenceId==e.id);
        bool HasAll(string[] ids)=>ids!=null&&ids.Length>0&&ids.All(found.Contains);
        public bool FollowUpAvailable(Evidence e)=>found.Contains(e.id)&&HasAll(Answer(e).requiredEvidenceIds)&&notes.Contains(NoteKey("time"));

        void InitializeCampaign()
        {
            catalog=CaseCatalog.LoadAll();narratives=CaseNarrativeCatalog.Load();Campaign=new CampaignProgress(catalog.cases);
            Case=Campaign.Current;Session=new CaseSession(Case);
        }
        void ShowEvidenceAnswer(Evidence evidence)
        {
            if(!found.Contains(evidence.id))return;
            notes.Add(NoteKey(evidence.id));Save();
            ShowInterviewResponse(evidence.title+" hakkında ne söyleyeceksin?",EvidenceAnswer(evidence),evidence);
        }
        public void AskFollowUp(Evidence evidence)
        {
            if(!FollowUpAvailable(evidence))return;
            var answer=Answer(evidence);notes.Add(NoteKey("follow:"+evidence.id));Save();
            ShowInterviewResponse(answer.followUpQuestion,answer.followUpAnswer);
        }
        void AppendReadout(Transform parent,Evidence e)
        {
            var readout=Narrative.evidenceReadouts?.FirstOrDefault(r=>r.evidenceId==e.id);
            if(!found.Contains(e.id)||readout==null||!HasAll(readout.requiredEvidenceIds))return;
            Paragraph(parent,readout.recordTitle,true);Paragraph(parent,readout.recordText);
        }
        public bool ToggleLink(string evidenceId,string suspectId)
        {
            if(!found.Contains(evidenceId)||!Case.suspects.Any(s=>s.id==suspectId))return false;
            string key=evidenceId+"|"+suspectId;if(!links.Add(key))links.Remove(key);Save();return true;
        }
        void ChooseLink(Evidence e)
        {
            if(!found.Contains(e.id))return;Dialog("Kendi bağlantın");Paragraph(modalBody,e.title+" ile hangi kişiyi ilişkilendirmek istiyorsun? Bu işaret bir nottur; doğruluğu otomatik belirlenmez.");
            foreach(var suspect in Case.suspects){var person=suspect;RoomApplication.Action(modalBody,(links.Contains(e.id+"|"+person.id)?"✓ ":"")+person.name,()=>{ToggleLink(e.id,person.id);ChooseLink(e);});}
            Action("Dosyaya dön",()=>{CloseModal();RenderFile();});
        }
        public bool RevealHint()
        {
            if(Session.Outcome!=CaseOutcome.Active||HintsUsed>=Narrative.hints.Length)return false;
            HintsUsed++;Save();return true;
        }
        public void ShowHints()
        {
            Dialog("İsteğe bağlı yardım");Paragraph(modalBody,"Yardım tahmin hakkı tüketmez. İstediğinde bir sonraki ipucunu aç.");
            for(int i=0;i<HintsUsed;i++)Paragraph(modalBody,(i+1)+". "+Narrative.hints[i]);
            int expectedStep=HintsUsed;
            if(Session.Outcome==CaseOutcome.Active&&HintsUsed<Narrative.hints.Length)Action("Bir ipucu aç",()=>{if(HintsUsed==expectedStep)RevealHint();ShowHints();},true);
            Action("Kapat",CloseModal);
        }
        public bool ShowResolution()
        {
            if(Session.Outcome==CaseOutcome.Active)return false;
            Dialog("Vakanın açıklaması");dialogHeight=560;
            Paragraph(modalBody,Narrative.resolution.summary,true);
            foreach(var step in Narrative.resolution.steps){var e=Case.evidence.Single(x=>x.id==step.evidenceId);Paragraph(modalBody,e.title+(found.Contains(e.id)?" · buldun":" · bulamadın"),true);Paragraph(modalBody,step.explanation);}
            Paragraph(modalBody,"Amaç: "+Narrative.resolution.motive);Action("Dosyaya dön",()=>{CloseModal();Navigate(DossierPage.File);});return true;
        }
        void AppendModulesToFile()
        {
            Paragraph(fileContent,"Zaman çizelgesi",true);
            if(VisibleTimeline.Length==0)Paragraph(fileContent,"Zaman bilgileri, ilgili delilleri kaydettiğinde burada açılır.");
            foreach(var entry in VisibleTimeline)Paragraph(fileContent,entry.time+" — "+entry.label);
            Paragraph(fileContent,"Kendi bağlantıların",true);
            foreach(var e in Case.evidence.Where(e=>found.Contains(e.id)))
            {
                var evidence=e;var names=Case.suspects.Where(s=>links.Contains(e.id+"|"+s.id)).Select(s=>s.name).ToArray();
                Paragraph(fileContent,e.title+": "+(names.Length==0?"Henüz kişi bağlamadın.":string.Join(", ",names)));
                RoomApplication.Action(fileContent,"Bağlantıyı düzenle · "+e.title,()=>ChooseLink(evidence));
            }
            if(Session.Outcome==CaseOutcome.Active)RoomApplication.Action(fileContent,"İsteğe bağlı yardım",ShowHints);
            else
            {
                RoomApplication.Action(fileContent,"Vakanın açıklaması",()=>ShowResolution());
                string label=Campaign.IsComplete?"50 vaka tamamlandı":OutcomeContinueLabel;
                if(!Campaign.IsComplete)RoomApplication.Action(fileContent,label,ContinueCampaign);
                else Paragraph(fileContent,label,true);
            }
        }
        public void ContinueCampaign()
        {
            if(loadBlocked||Session.Outcome==CaseOutcome.Active)return;
            var candidate=CampaignProgress.Restore(catalog.cases,Campaign.Serialize());
            candidate.RecordOutcome(Session);var result=candidate.Continue();
            if(result==CampaignAdvanceResult.Advanced){CommitNewCase(candidate,ContinueCampaign);return;}
            if(result==CampaignAdvanceResult.PoolExhausted)
            {
                NavigationDialog("Bu bölümdeki vakalar bitti");Paragraph(modalBody,"Bu bölümün iki vakasını da oynadın. Tekrar seçersen daha önce gördüğün diğer vakaya döneceksin.");
                Action("Diğer vakayı tekrar oyna",ReplayCampaignAlternative,true);
                Action("Dosyada kal",CloseModal);return;
            }
            if(result==CampaignAdvanceResult.Rejected)return;
            if(!CommitCampaignOnly(candidate,ContinueCampaign))return;
            CloseModal();
            if(result==CampaignAdvanceResult.LevelSelection){ShowCaseSelection();return;}
            Navigate(DossierPage.File,false);
        }
        void ReplayCampaignAlternative()
        {
            if(loadBlocked)return;var candidate=CampaignProgress.Restore(catalog.cases,Campaign.Serialize());
            candidate.RecordOutcome(Session);
            if(candidate.ReplayExhaustedLevel(true)==CampaignAdvanceResult.Advanced)CommitNewCase(candidate,ReplayCampaignAlternative);
        }
        bool CommitCampaignOnly(CampaignProgress candidate,UnityEngine.Events.UnityAction retry)
        {
            if(loadBlocked)return false;
            try{AtomicGameFile.Write(savePath,JsonUtility.ToJson(CurrentSave(candidate),true));LastSaveSucceeded=true;HasSavedProgress=true;Campaign=candidate;return true;}
            catch(Exception e){LastSaveSucceeded=false;Debug.LogWarning("Kampanya geçişi kaydedilemedi: "+e.Message);ShowNavigationSaveFailure(retry);return false;}
        }
        void OutcomeActions()
        {
            dialogHeight=420;
            if(ReconstructionAvailable&&Session.Outcome!=CaseOutcome.Active){var compare=Action("Taslağı sonuçla karşılaştır",ShowClosedReconstruction);compare.name="M10OutcomeCompare";}
            Action(OutcomeContinueLabel,ContinueCampaign,true);
            Action("Dosyaya dön",()=>{CloseModal();Navigate(DossierPage.File);});
        }
        void EnterCurrentCase(bool save=true)
        {
            Case=Campaign.Current;Session=new CaseSession(Case);found.Clear();notes.Clear();links.Clear();HintsUsed=0;Selected=0;expanded=false;
            ClearForensicObservations();CharacterCatalog.RetainCase(Case.id);ResetBook();ResetDepthForCase();ResetMechanicsForCase();ResetReasoningForCase();
            CloseModal();SetupTargets();RefreshForensicCase();BuildRoster();app.gesture.ResetView();Refresh();Navigate(DossierPage.CrimeScene,save);
            Notify("Yeni vaka: "+Case.title);
        }
        void Load()
        {
            string dir=Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");savePath=Path.Combine(string.IsNullOrEmpty(dir)?Application.persistentDataPath:dir,"lexicon-dossier-v01.json");
            if(!File.Exists(savePath))return;
            try
            {
                var s=JsonUtility.FromJson<DossierSave>(File.ReadAllText(savePath));
                if(s==null||(s.version!=1&&s.version!=2&&s.version!=3)||s.evidence==null||s.notes==null)throw new FormatException("Kayıt şeması geçersiz.");
                if(s.version==1){s.hintsUsed=0;s.links=Array.Empty<string>();}
                if(s.version<3){s.forensicObservations=Array.Empty<string>();s.bookOpen=false;s.bookSection=0;s.bookPageIndex=0;}
                if(s.forensicObservations==null||!Enum.IsDefined(typeof(DossierBookSection),s.bookSection)||s.bookPageIndex<0)throw new FormatException("Dosya sayfaları geçersiz.");
                var definition=catalog.cases.SingleOrDefault(c=>c.id==s.caseId);if(definition==null)throw new FormatException("Kayıt vakası bulunamadı.");
                var session=CaseSession.Restore(definition,s.session);
                var campaign=s.version==1?new CampaignProgress(catalog.cases,s.caseId):CampaignProgress.Restore(catalog.cases,s.campaign);
                if(s.version==1)campaign.RecordOutcome(session);
                if(campaign.CurrentCaseId!=definition.id||campaign.AwaitingTransition!=(session.Outcome!=CaseOutcome.Active)||campaign.AwaitingTransition&&campaign.LastOutcome!=session.Outcome.ToString())throw new FormatException("Kampanya ile vaka sonucu uyuşmuyor.");
                if(s.evidence.Distinct().Count()!=s.evidence.Length||s.evidence.Any(id=>!definition.evidence.Any(e=>e.id==id)))throw new FormatException("Delil kaydı geçersiz.");
                var narrative=narratives.cases.Single(n=>n.caseId==definition.id);
                var validNotes=new HashSet<string>();foreach(var person in definition.suspects){validNotes.Add(person.id+"|role");validNotes.Add(person.id+"|time");foreach(var e in definition.evidence.Where(e=>s.evidence.Contains(e.id))){validNotes.Add(person.id+"|"+e.id);var response=narrative.interviews.Single(i=>i.suspectId==person.id).evidenceAnswers.Single(a=>a.evidenceId==e.id);if(s.notes.Contains(person.id+"|time")&&response.requiredEvidenceIds!=null&&response.requiredEvidenceIds.Length>0&&response.requiredEvidenceIds.All(s.evidence.Contains))validNotes.Add(person.id+"|follow:"+e.id);}}
                if(s.notes.Any(n=>!validNotes.Contains(n)))throw new FormatException("Sorgu kaydı geçersiz.");
                if(s.version>=2&&(s.links==null||s.hintsUsed<0||s.hintsUsed>narrative.hints.Length))throw new FormatException("Dosya ekleri geçersiz.");
                foreach(var link in s.links??Array.Empty<string>()){if(link==null)throw new FormatException("Boş bağlantı kaydı.");var pair=link.Split('|');if(pair.Length!=2||!s.evidence.Contains(pair[0])||!definition.suspects.Any(p=>p.id==pair[1]))throw new FormatException("Bağlantı kaydı geçersiz.");}
                var restoredReasoning=ReadReasoning(s.reasoning,definition,s.evidence);
                Case=definition;Session=session;Campaign=campaign;
                found.Clear();notes.Clear();links.Clear();
                foreach(var id in s.evidence)found.Add(id);foreach(var n in s.notes)notes.Add(n);foreach(var link in s.links??Array.Empty<string>())links.Add(link);
                RestoreForensicObservations(s.forensicObservations);
                RestoreMechanics(s.mechanics);
                if(!LastMechanicRestoreSucceeded)throw new FormatException("Mekanik ilerlemesi geçersiz.");
                RestoreDepth(s.depth);
                if(!LastDepthRestoreSucceeded)throw new FormatException("İnceleme ilerlemesi geçersiz.");
                reasoning=restoredReasoning;
                BookOpen=s.bookOpen;BookSection=(DossierBookSection)s.bookSection;BookPageIndex=Mathf.Clamp(s.bookPageIndex,0,BookPageCount-1);
                HintsUsed=s.hintsUsed;Selected=Mathf.Clamp(s.selected,0,Case.suspects.Length-1);Page=Enum.IsDefined(typeof(DossierPage),s.page)?(DossierPage)s.page:DossierPage.CrimeScene;
                if(s.version==1&&!File.Exists(savePath+".v1.bak"))File.Copy(savePath,savePath+".v1.bak");
            }
            catch(Exception e){loadBlocked=true;Debug.LogWarning("Dosya kaydı doğrulanamadı: "+e.Message);}
        }
        public bool LastSaveSucceeded {get;private set;}=true;
        DossierSave CurrentSave(CampaignProgress progress)=>new DossierSave{version=3,caseId=Case.id,depth=SerializeDepth(),mechanics=SerializeMechanics(),reasoning=SerializeReasoning(),session=Session.Serialize(),campaign=progress.Serialize(),evidence=found.OrderBy(x=>x).ToArray(),notes=notes.OrderBy(x=>x).ToArray(),links=links.OrderBy(x=>x).ToArray(),forensicObservations=FoundForensicIds.OrderBy(x=>x).ToArray(),hintsUsed=HintsUsed,selected=Selected,page=(int)Page,bookOpen=BookOpen,bookSection=(int)BookSection,bookPageIndex=BookPageIndex};
        bool Save()=>SaveWithReasoning(null);
        bool SaveWithReasoning(ReasoningSave reasoningCandidate)
        {
            if(loadBlocked||string.IsNullOrEmpty(savePath)){LastSaveSucceeded=false;return false;}
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));
                var data=CurrentSave(Campaign);
                if(reasoningCandidate!=null){ValidateReasoning(reasoningCandidate);data.reasoning=ReasoningRules.Serialize(reasoningCandidate);}
                AtomicGameFile.Write(savePath,JsonUtility.ToJson(data,true));
                LastSaveSucceeded=true;return true;
            }
            catch(Exception e){LastSaveSucceeded=false;Notify("Bu oturum kaydı diske yazılamadı.");Debug.LogWarning(e.Message);return false;}
        }
    }
}
