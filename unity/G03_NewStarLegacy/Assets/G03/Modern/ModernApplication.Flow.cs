using System;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private string preparationOrigin;
        private int preparationKind; // 0 league, 1 cup, 2 practice, 3 challenge; UI state, never persisted as a phase.
        private ModernChallenge preparationChallenge;
        private ModernMatch preparationOwner;
        private bool transitionActive, presentationSuspended, resultCommitPending;
        private float transitionElapsed;
        private CanvasGroup transitionAlpha;
        private Action preparationBack;
        public bool MatchTransitionActive => transitionActive;
        public ModernMatchPresentationContext PreparationContext {get;private set;}
        public ModernPresentationResult LastPresentationResult => (careerSession??Match)?.LastPresentationResult;

        public void BeginMatchPreparation(string origin=null)
        {
            if(!HomeReady||resultCommitPending)return;
            preparationKind=0;preparationChallenge=null;preparationOwner=Match;
            preparationOrigin=origin??Tab;preparationBack=null;ResetPreparationRole();
            PreparationContext=new ModernMatchPresentationContext(Match.Profile,"LİG",ModernCareer.Opponent(Match.Profile),Match.Weather,
                Match.Profile.expansionEnabled?ModernExpansionCareer.Context(Match.Profile):"Üç önemli an · İlk kontrol, pas ve bitiriş. Enerji sınırı yok.");
            RenderMatchPreparation();
        }
        private void BeginFixturePreparation(ModernChallenge definition,bool practice)
        {
            preparationKind=practice?2:3;preparationChallenge=definition;preparationOwner=Match;preparationOrigin=Tab;preparationBack=null;ResetPreparationRole();
            PreparationContext=new ModernMatchPresentationContext(Match.Profile,practice?"ANTRENMAN":"MEYDAN OKUMA",definition.Title,definition.Weather,definition.Objective);
            RenderMatchPreparation();
        }
        private void BeginCupPreparation()
        {
            var fixture=ModernExpansionCareer.Fixture(Match.Profile);if(fixture==null)return;
            preparationKind=1;preparationChallenge=null;preparationOwner=Match;preparationOrigin=Tab;preparationBack=TournamentPanel;ResetPreparationRole();
            PreparationContext=new ModernMatchPresentationContext(Match.Profile,"KUPA",ModernExpansionCareer.TournamentName(Match.Profile),fixture.Weather,
                ModernExpansionCareer.TournamentRound(Match.Profile)+" · Tek pozisyon. Beraberlikte elenirsin.");
            RenderMatchPreparation();
        }
        public void CancelMatchPreparation()
        {
            if(transitionActive||PreparationContext==null)return;
            var back=preparationBack;var origin=preparationOrigin;
            ClearMatchPreparation();CloseModal();Tab=String.IsNullOrEmpty(origin)?"Kariyer":origin;Render();back?.Invoke();
        }
        private void ClearMatchPreparation()
        {
            ClearPreparationRole();
            transitionActive=false;transitionAlpha=null;transitionElapsed=0;PreparationContext=null;preparationOwner=null;preparationChallenge=null;preparationBack=null;preparationOrigin=null;
        }
        private void RenderMatchPreparation()
        {
            if(PreparationContext==null||!ReferenceEquals(preparationOwner,Match)||Match.Phase!=ModernPhase.Home)return;
            PreparationContext=PreparationContext.WithRole(PendingMatchRole);var c=PreparationContext;
            string role=PreparationRoleSelectionAvailable?"\nROL: "+ModernMatchRoles.Name(PendingMatchRole):"\nSABİT POZİSYON ÇALIŞMASI";
            ExpansionModal("MAÇ HAZIRLIĞI",c.Mode+"  /  "+c.Week+". HAFTA"+(c.Mode=="LİG"?"":"  ·  LİGDEN AYRI")+role);
            RenderPreparationDetails();
            Button(modal,"SAHAYA ÇIK",.08f,.735f,.84f,.078f,StartPreparedMatch,true,23);
            Button(modal,"GERİ",.08f,.831f,.84f,.078f,CancelMatchPreparation,false,18);
            AnimatePresentationPanel(modal,motion?.18f:.10f);
        }
        private void StartMatchTransition()
        {
            if(transitionActive||PreparationContext==null||!ReferenceEquals(preparationOwner,Match)||!HomeReady)return;
            LockPreparationRole();transitionActive=true;transitionElapsed=0;CloseModal();
            modal=Rect("Match transition",safe,0,0,1,1);Panel(modal,"Transition backdrop",0,0,1,1,Bg);
            Artwork(modal,"Tunnel background",0,0,1,.80f,"tunnel");Shade(modal,0,0,1,.85f,.52f,1);
            Avatar(modal,.22f,.105f,.56f,.52f,Match.Profile.outfit,true);
            var c=PreparationContext;
            Label(modal,c.Mode+"  /  "+c.Week+". HAFTA",.06f,.61f,.88f,.035f,14,Gold);
            Label(modal,c.Club,.06f,.66f,.88f,.055f,30,Ink);
            Label(modal,c.Opponent,.06f,.723f,.88f,.045f,23,Ink);
            Label(modal,MatchWeather.Name(c.Weather)+" · "+MatchWeather.Temperature(c.Weather)+(c.Role==ModernMatchRole.None?"":"\n"+ModernMatchRoles.Name(c.Role)),.06f,.779f,.88f,.075f,15,Muted);
            Button(modal,"SUNUMU ATLA",.08f,.87f,.84f,.078f,SkipMatchTransition,false,19);
            transitionAlpha=modal.gameObject.AddComponent<CanvasGroup>();transitionAlpha.alpha=motion?0:1;
        }
        public void AdvanceMatchPresentation(float delta)
        {
            if(!transitionActive||presentationSuspended||float.IsNaN(delta)||float.IsInfinity(delta)||delta<0)return;
            transitionElapsed+=Mathf.Min(delta,1f);
            float duration=motion?.30f:.10f;
            if(transitionAlpha)transitionAlpha.alpha=motion?Mathf.Clamp01(transitionElapsed/.10f):1;
            if(transitionElapsed>=duration)SkipMatchTransition();
        }
        public void SkipMatchTransition()
        {
            if(!transitionActive||presentationSuspended||PreparationContext==null||!ReferenceEquals(preparationOwner,Match)||Match.Phase!=ModernPhase.Home)return;
            transitionActive=false;transitionAlpha=null;CloseModal();dribbleChoosing=false;
            if(preparationKind==0){if(!Match.SelectMatchRole(preparationLockedRole)&&Match.SelectedRole!=preparationLockedRole)return;if(Match.Start()){Save();Render();}return;}
            var owner=Match;
            ModernMatch fixture=preparationKind==1?ModernExpansionCareer.CreateTournamentMatch(owner.Profile,preparationLockedRole):ModernChallenges.Create(preparationChallenge);
            if(fixture==null){ClearMatchPreparation();Render();return;}
            Save();careerSession=owner;standalone=true;standalonePractice=preparationKind==2;standaloneRecorded=false;
            expansionTournament=preparationKind==1;tournamentSavePending=false;activeChallenge=preparationChallenge;
            // Every mode depicts the same career footballer; a fixture's rules remain isolated.
            fixture.Profile.outfit=owner.Profile.outfit;fixture.Profile.shirtNumber=owner.Profile.shirtNumber;fixture.Profile.clubId=owner.Profile.clubId;
            fixture.Profile.strongFoot=owner.Profile.strongFoot;Match=fixture;Render();
        }
        private void AnimatePresentationPanel(RectTransform panel,float duration)
        {
            if(panel)panel.gameObject.AddComponent<ModernPanelFade>().Initialize(duration);
        }
        public void ContinueMatchResult(bool toPhone=true)
        {
            if(transitionActive)return;
            if(resultCommitPending)
            {
                if(Store.Save(careerSession??Match)){resultCommitPending=false;CompleteResultNavigation(toPhone);}else RenderResultSaveError();
                return;
            }
            if(Match.Phase!=ModernPhase.Summary)return;
            var result=ModernPresentationResult.Create(Match,PreparationContext,expansionTournament?"KUPA":standalone?(standalonePractice?"ANTRENMAN":"MEYDAN OKUMA"):"LİG");
            if(!ModernPresentationResult.Valid(result))return;
            if(!standalone&&!Match.Finish())return;
            if(expansionTournament&&!standaloneRecorded)
            {
                standaloneRecorded=ModernExpansionCareer.CompleteTournament(careerSession.Profile,Match);
                if(!standaloneRecorded)return;
            }
            var owner=careerSession??Match;owner.LastPresentationResult=result;
            resultCommitPending=true;
            if(Store.Save(owner)){resultCommitPending=false;CompleteResultNavigation(toPhone);}else RenderResultSaveError();
        }
        private void CompleteResultNavigation(bool toPhone)
        {
            if(standalone){Match=careerSession??Store.Load();careerSession=null;standalone=standalonePractice=standaloneRecorded=false;expansionTournament=tournamentSavePending=false;activeChallenge=null;}
            ClearMatchPreparation();CloseModal();ResetPhoneNavigation();Tab=toPhone?"Telefon":"Kariyer";Render();
            AnimatePresentationPanel(page,motion?.20f:.10f);
        }
        private void RenderResultSaveError()
        {
            CloseModal();ExpansionModal("KAYIT BEKLİYOR","Sonuç açık oturumda korunuyor. Henüz kaydedildi demiyoruz.");
            var result=LastPresentationResult;
            Label(modal,result==null?"Sonuç kaydı bekliyor.":result.club+"  "+result.home+" : "+result.away+"  "+result.opponent,.08f,.31f,.84f,.13f,26,Ink);
            Label(modal,Store.Notice,.08f,.49f,.84f,.13f,18,Muted);
            Button(modal,"KAYDI YENİDEN DENE",.08f,.735f,.84f,.09f,()=>ContinueMatchResult(),true,21);
        }
        private void PhoneLastResult(ModernPresentationResult result,float y,float height)
        {
            var card=Card(page,"Phone verified match result",.05f,y,.90f,height);
            Label(card,"SON MAÇ  /  "+result.mode+(result.mode=="LİG"?" · "+result.week+". HAFTA":" · LİGDEN AYRI"),.05f,.05f,.9f,.13f,13,Gold,TextAnchor.MiddleLeft);
            Label(card,result.home+" : "+result.away,.05f,.21f,.38f,.25f,34,Ink,TextAnchor.MiddleLeft);
            Label(card,result.opponent+"\nOyuncu notu "+result.rating.ToString("0.0"),.46f,.21f,.49f,.27f,16,Ink,TextAnchor.MiddleLeft);
            var weather=Rect("Last result weather",card,.05f,.50f,.065f,.12f).gameObject.AddComponent<WeatherIcon>();weather.Kind=(WeatherKind)result.weather;weather.raycastTarget=false;
            Label(card,MatchWeather.Name((WeatherKind)result.weather)+(result.mode=="LİG"?" · Kazanç +"+result.reward:" · Lig haftan korunuyor"),.15f,.50f,.80f,.14f,13,Muted,TextAnchor.MiddleLeft);
            Button(card,"HOCA MESAJI",.04f,.66f,.44f,.32f,OpenLastMatchMessage,false,13);
            Button(card,"GOL / GALERİ",.52f,.66f,.44f,.32f,()=>{OpenPhoneApp("Gallery");SetPhoneGalleryFilter(3);},false,13);
        }
        public void OpenLastMatchMessage()
        {
            if(Match.Phase!=ModernPhase.Home||!ModernPresentationResult.Valid(LastPresentationResult))return;
            var r=LastPresentationResult;ExpansionModal("HOCA · MAÇ SONRASI",r.mode+" / "+r.opponent+" / "+r.home+":"+r.away+(r.matchRole==0?"":"\nROL: "+ModernMatchRoles.Name((ModernMatchRole)r.matchRole)));
            Label(modal,r.feedback,.08f,.30f,.84f,.25f,23,Ink,TextAnchor.MiddleLeft);
            Label(modal,"Not "+r.rating.ToString("0.0")+" · Pas "+r.passes+" · Top kazanma "+r.wonBalls,.08f,.59f,.84f,.07f,17,Muted,TextAnchor.MiddleLeft);
            var analysis=Button(modal,"POZİSYON ANALİZİ",.08f,.68f,.84f,.075f,()=>OpenPositionAnalysis(),false,18);
            analysis.interactable=r.positionAnalyses!=null&&r.positionAnalyses.Length>0;
            Button(modal,"TELEFONA DÖN",.08f,.78f,.84f,.09f,CloseModal,true,21);
        }
    }
    // A visual-only unscaled fade. It never drives rules, rewards, or save transactions.
    public sealed class ModernPanelFade : MonoBehaviour
    {
        private CanvasGroup group;private float elapsed,duration;
        public void Initialize(float seconds){duration=Mathf.Max(.01f,seconds);group=GetComponent<CanvasGroup>();if(!group)group=gameObject.AddComponent<CanvasGroup>();group.alpha=0;}
        public void Advance(float delta){if(!group||float.IsNaN(delta)||float.IsInfinity(delta)||delta<0)return;elapsed+=delta;group.alpha=Mathf.Clamp01(elapsed/duration);if(elapsed>=duration)Destroy(this);}
        private void Update(){Advance(Time.unscaledDeltaTime);}
    }
}
