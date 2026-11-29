using System;
using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private bool expansionTournament;
        private bool tournamentSavePending;
        private int signatureSlot;
        private bool HomeReady => Match!=null&&Match.Phase==ModernPhase.Home&&!Match.Paused&&!standalone&&!transitionActive&&!resultCommitPending;
        private RectTransform ExpansionModal(string title,string subtitle)
        {
            CloseModal();modal=Rect(title,safe,0,0,1,1);
            Panel(modal,"Expansion backdrop",0,0,1,1,new Color(0,0,0,.94f));
            Card(modal,"Expansion club panel",.035f,.09f,.93f,.84f);
            Label(modal,title,.08f,.12f,.84f,.055f,25,Gold,TextAnchor.MiddleLeft);
            Label(modal,subtitle,.08f,.185f,.84f,.07f,15,Muted,TextAnchor.MiddleLeft);
            return modal;
        }
        private void ExpansionButton(string text,float y,Action action,bool primary=false,int size=18)
        {
            var generation=modal;var owner=Match;int week=owner.Profile.matches;
            Button(modal,text,.08f,y,.84f,.078f,()=>
            {
                if(generation!=modal||!ReferenceEquals(owner,Match)||week!=owner.Profile.matches||!HomeReady)return;
                action();
            },primary,size);
        }
        public void ExpansionHub()
        {
            if(!HomeReady)return;
            var p=Match.Profile;
            ExpansionModal("FUTBOLCU YOLU",p.expansionEnabled?"Futbol, rekabet ve kısa kupa yolculukları.":"Yeni kariyer paketi · Mevcut ilerlemen korunur.");
            var progress=Card(modal,"Football path progress",.08f,.28f,.84f,.10f,Raised);
            Label(progress,"İLK 11 HAZIRLIĞI",.05f,.10f,.62f,.28f,14,Muted,TextAnchor.MiddleLeft);
            Label(progress,p.firstTeamConfidence+" / 100",.05f,.48f,.9f,.39f,24,Ink,TextAnchor.MiddleLeft);
            Label(modal,"GELİŞİM VE İLİŞKİLER",.08f,.407f,.84f,.030f,13,Muted,TextAnchor.MiddleLeft);
            Button(modal,"SAHA ATÖLYESİ",.08f,.455f,.405f,.09f,ExpansionPracticePanel,false,17);
            Button(modal,"İMZA YETENEKLERİ",.515f,.455f,.405f,.09f,()=>SignaturePanel(0),false,15);
            Button(modal,"RAKİP / FORMA",.08f,.562f,.405f,.09f,RivalPanel,false,17);
            Button(modal,"ANTRENÖR NOTLARI",.515f,.562f,.405f,.09f,CoachPanel,false,15);
            ExpansionButton("KUPA / MİLLÎ TAKIM",.671f,TournamentPanel,false,18);
            ExpansionButton(p.expansionEnabled?"MAÇ HAZIRLIĞI":"YENİ KARİYER PAKETİNİ AÇ",.766f,()=>
            {if(!p.expansionEnabled){ModernExpansionCareer.Activate(p);Save();ExpansionHub();}else BeginMatchPreparation(Tab);},true,20);
            ExpansionButton("KULÜBE DÖN",.858f,()=>{CloseModal();SwitchTab("Merkez");},false,16);
        }
        public void ExpansionPracticePanel()
        {
            if(!HomeReady)return;
            ExpansionModal("SAHA ATÖLYESİ","Ücretsiz tekrar · Kariyer haftası ve para değişmez.");
            var scenarios=ModernScenarioCatalog.ExpansionScenarios;
            for(int i=0;i<scenarios.Length;i++)
            {
                var s=scenarios[i];
                ExpansionButton(s.Name,.28f+i*.103f,()=>
                {
                    dribbleChoosing=false;
                    StartStandalone(new ModernChallenge("practice-expansion-"+s.Id,s.Name,s.Objective,s.Id,2,Match.Weather,s.FailureHint,true),true);
                },i==0,18);
            }
            ExpansionButton("FUTBOLCU YOLUNA DÖN",.825f,ExpansionHub);
        }
        private void StartCareerWithPreparation() { BeginMatchPreparation(Tab); }
        private void StartPreparedMatch()
        {
            if(PreparationContext==null)BeginMatchPreparation(Tab);
            StartMatchTransition();
        }
        public void MatchPreparationPanel()
        {
            if(PreparationContext!=null&&ReferenceEquals(preparationOwner,Match)&&!transitionActive)RenderMatchPreparation();
            else BeginMatchPreparation(Tab);
        }
        public void SignaturePanel(int slot)
        {
            if(!HomeReady)return;signatureSlot=Mathf.Clamp(slot,0,1);var p=Match.Profile;
            ExpansionModal("İMZA YETENEKLERİ","İki yuva · Yetenekler kariyer başarısıyla açılır.");
            for(int i=0;i<2;i++)
            {
                int index=i;var generation=modal;
                Button(modal,(i+1)+" · "+ModernSignatureSkills.Name((SignatureSkill)(i==0?p.signatureSlotA:p.signatureSlotB)),.08f+i*.435f,.275f,.405f,.078f,()=>{if(generation==modal&&HomeReady)SignaturePanel(index);},signatureSlot==i,16);
            }
            for(int i=1;i<=3;i++)
            {
                var skill=(SignatureSkill)i;bool unlocked=ModernSignatureSkills.Unlocked(p,skill);
                float y=.385f+(i-1)*.121f;
                ExpansionButton((unlocked?"SEÇ · ":"KİLİTLİ · ")+ModernSignatureSkills.Name(skill),y,()=>{if(ModernSignatureSkills.Equip(p,signatureSlot,skill))Save();SignaturePanel(signatureSlot);},false,17);
                Label(modal,unlocked?ModernSignatureSkills.Effect(skill):ModernSignatureSkills.Requirement(skill),.09f,y+.080f,.82f,.032f,13,Muted,TextAnchor.MiddleLeft);
            }
            ExpansionButton("SEÇİLİ YUVAYI BOŞALT",.755f,()=>{if(ModernSignatureSkills.Equip(p,signatureSlot,SignatureSkill.None))Save();SignaturePanel(signatureSlot);},false,17);
            ExpansionButton("GERİ",.84f,ExpansionHub);
        }
        public void RivalPanel()
        {
            if(!HomeReady)return;var p=Match.Profile;
            ExpansionModal("REKABET",ModernExpansionCareer.RivalName(p));
            Label(modal,ModernExpansionCareer.RivalBody(p),.08f,.28f,.84f,.18f,21,Ink,TextAnchor.MiddleLeft);
            Label(modal,String.IsNullOrEmpty(p.lastRivalReport)?"Gerçek maç sonuçların bu hikâyeye eklenecek.":p.lastRivalReport,.08f,.48f,.84f,.10f,16,Muted,TextAnchor.MiddleLeft);
            ExpansionButton(p.rivalReplyMatch==p.matches?"BU HAFTA YANITLANDI":"SAHADA CEVAP VER · ODAK +3 / KİMYA +2",.625f,()=>{if(ModernExpansionCareer.ReplyRival(p,true))Save();RivalPanel();},true,14);
            ExpansionButton("SORUMLULUK AL · HAZIRLIK +4 / ODAK −2",.72f,()=>{if(ModernExpansionCareer.ReplyRival(p,false))Save();RivalPanel();},false,14);
            ExpansionButton("GERİ",.825f,ExpansionHub);
        }
        public void TournamentPanel()
        {
            if(!HomeReady)return;var p=Match.Profile;
            ExpansionModal("KUPA / MİLLÎ TAKIM","Üç tek pozisyonlu eleme maçı · Beraberlikte elenirsin.");
            Label(modal,"KUPALAR  "+p.cupTitles+"    MİLLÎ ZAFER  "+p.nationalTitles,.08f,.28f,.84f,.05f,20,Gold);
            Label(modal,p.tournamentStatus==0?"Kısa kupa yolculuğunu başlat.":ModernExpansionCareer.TournamentName(p)+"\n"+ModernExpansionCareer.TournamentRound(p),.08f,.35f,.84f,.09f,23,Ink);
            Label(modal,p.tournamentReport,.08f,.455f,.84f,.09f,16,Muted);
            if(p.tournamentStatus==1)ExpansionButton("TUR MAÇINA ÇIK",.575f,StartTournamentMatch,true,21);
            else ExpansionButton("KIYI KUPASINA KATIL",.575f,()=>{if(ModernExpansionCareer.EnterTournament(p,0))Save();TournamentPanel();},true,19);
            if(p.tournamentStatus!=1)ExpansionButton(ModernExpansionCareer.NationalEligible(p)?"MİLLÎ TAKIMA KATIL":"MİLLÎ: 4 MAÇ / 3 GOL / 65 GÜVEN",.675f,()=>{if(ModernExpansionCareer.EnterTournament(p,1))Save();TournamentPanel();},false,16);
            Label(modal,"İlk şampiyonluk: kupa +150 / millî +200 ve forma.\nLig haftası ve lig golleri değişmez.",.08f,.755f,.84f,.065f,14,Muted);
            ExpansionButton("GERİ",.84f,ExpansionHub);
        }
        public void StartTournamentMatch()
        {
            if(!HomeReady)return;BeginCupPreparation();
        }
        private void TournamentSummary()
        {
            if(careerSession==null){ReturnToCareer();return;}
            var p=careerSession.Profile;
            if(!standaloneRecorded){standaloneRecorded=ModernExpansionCareer.CompleteTournament(p,Match);tournamentSavePending=standaloneRecorded;}
            if(standaloneRecorded&&(!ModernPresentationResult.Valid(careerSession.LastPresentationResult)||careerSession.LastPresentationResult.matchId!=Match.MatchId))
                careerSession.LastPresentationResult=ModernPresentationResult.Create(Match,PreparationContext,"KUPA");
            if(tournamentSavePending&&Store.Save(careerSession))tournamentSavePending=false;
            Header("LİG İLERLEMENDEN AYRI","KUPA SONUCU",ClubIcon.Trophy,p.coins);
            var card=Card(page,"Tournament result",.04f,.15f,.92f,.42f);
            Label(card,ModernExpansionCareer.TournamentName(p),.05f,.06f,.9f,.13f,23,Gold);
            Label(card,Match.TeamHomeScore+" : "+Match.OpponentGoals,.05f,.25f,.9f,.24f,46,Ink);
            Label(card,ModernExpansionCareer.TournamentRound(p),.05f,.56f,.9f,.12f,24,Gold);
            Label(card,p.tournamentReport,.05f,.73f,.9f,.21f,16,Muted);
            Button(page,tournamentSavePending?"KAYDI YENİDEN DENE":"TELEFONA DÖN",.04f,.66f,.92f,.085f,()=>{if(tournamentSavePending){Render();return;}ContinueMatchResult();},true,21);
            Button(page,"FUTBOLCU YOLUNA DÖN",.04f,.88f,.92f,.078f,()=>{if(tournamentSavePending){Render();return;}ContinueMatchResult(false);if(!resultCommitPending)ExpansionHub();},false,17);
            Label(page,tournamentSavePending?Store.Notice:standaloneRecorded?"Sonuç bir kez kaydedildi. Lig haftan ilerlemedi.":"Tur sonucu doğrulanamadı. Lig ilerlemen korunuyor.",.05f,.78f,.90f,.08f,15,Muted);
        }
        private void SettleTournamentBeforeExit()
        {
            if(!expansionTournament||careerSession==null)return;
            // A resolved loss is still a loss when leaving through pause or quitting.
            // Unfinished physics keeps the existing restart-the-opportunity policy.
            if(Match.Phase==ModernPhase.Result)Match.Next();
            if(Match.Phase==ModernPhase.Summary&&!standaloneRecorded)
            {standaloneRecorded=ModernExpansionCareer.CompleteTournament(careerSession.Profile,Match);tournamentSavePending=standaloneRecorded;}
            if(standaloneRecorded&&Match.Phase==ModernPhase.Summary)careerSession.LastPresentationResult=ModernPresentationResult.Create(Match,PreparationContext,"KUPA");
            if(tournamentSavePending&&Store.Save(careerSession))tournamentSavePending=false;
        }
        public void CoachPanel()
        {
            if(!HomeReady)return;var p=Match.Profile;
            ExpansionModal("ANTRENÖR NOTLARI","Gerçek temas ve sonuç verileri · Son 20 vuruş.");
            var history=p.coachHistory;
            if(history==null||history.Length==0)Label(modal,"Yeni kariyer paketinde oynadığın maçlardan sonra zamanlama, temas ve sonuçlarını burada göreceksin.",.08f,.29f,.84f,.20f,22,Ink);
            else
            {
                int count=Math.Min(2,history.Length);
                for(int i=0;i<count;i++)
                {
                    var a=history[history.Length-1-i];float y=.275f+i*.17f;
                    Label(modal,a.feedback,.08f,y,.84f,.085f,18,i==0?Ink:Muted,TextAnchor.MiddleLeft);
                    Label(modal,"Zaman Δ "+a.touchTimingError.ToString("0.00")+" sn · Temas "+a.contactX.ToString("0.00")+" / "+a.contactY.ToString("0.00"),.08f,y+.088f,.84f,.035f,13,Muted,TextAnchor.MiddleLeft);
                }
                float recent=0,older=0;int n=Math.Min(5,history.Length/2);
                for(int i=0;i<n;i++){recent+=(float)Math.Abs(history[history.Length-1-i].touchTimingError);older+=(float)Math.Abs(history[i].touchTimingError);}
                var chart=Rect("Measured timing history",modal,.09f,.64f,.82f,.12f).gameObject.AddComponent<ModernCoachTrend>();chart.Attempts=history;chart.raycastTarget=false;
                Label(modal,history.Length<4?"Karşılaştırma için en az 4 deneme gerekiyor.":"İLK → SON · ZAMAN SAPMASI  "+(older/n).ToString("0.00")+" → "+(recent/n).ToString("0.00")+" sn",.08f,.78f,.84f,.04f,13,Gold);
            }
            ExpansionButton("GERİ",.85f,ExpansionHub);
        }
        private bool ExpansionFieldControls()
        {
            if(expansionTournament&&Match.Phase==ModernPhase.Result)
            {Button(fieldControls,"TUR SONUCU →",.055f,.47f,.89f,.45f,()=>{if(Match.Next())Render();},true,21);return true;}
            if(Match.IsStationarySetPiece&&Match.Phase==ModernPhase.Receive)
            {
                fieldReady=Button(fieldControls,"HAZIRIM",.055f,.47f,.89f,.45f,()=>{if(Match.FirstTouch(0)){Pitch.Cancel();Save();Render();}},true,22);
                fieldReady.interactable=Match.Time>=1.2&&!Match.Paused;return true;
            }
            if(!Match.IsExpansion||Match.Phase!=ModernPhase.Aim)return false;
            if(Match.Dribbling){Label(fieldControls,"YÖN DEĞİŞTİRİYORSUN · TOP OYUNDA",.055f,.50f,.89f,.32f,15,Gold);return true;}
            if(dribbleChoosing&&Match.CanDribble)
            {
                Button(fieldControls,"← SOLA",.045f,.39f,.29f,.43f,()=>DoDribble(-1),true,18);
                Button(fieldControls,"SAĞA →",.355f,.39f,.29f,.43f,()=>DoDribble(1),true,18);
                Button(fieldControls,"VAZGEÇ",.665f,.39f,.29f,.43f,()=>{dribbleChoosing=false;Render();},false,15);
            }
            else
            {
                fieldShot=Button(fieldControls,"ŞUT",.045f,.39f,.29f,.43f,()=>{Match.SelectPass(false);Pitch.Cancel();Render();},!Match.PassSelected,18);
                fieldPass=Button(fieldControls,"PAS",.355f,.39f,.29f,.43f,()=>{Match.SelectPass(true);Pitch.Cancel();Render();},Match.PassSelected,18);fieldPass.interactable=Match.CanPass;
                var d=Button(fieldControls,"ÇALIM",.665f,.39f,.29f,.43f,()=>{if(!Match.CanDribble)return;dribbleChoosing=true;Pitch.Cancel();Render();},false,17);d.interactable=Match.CanDribble;
            }
            powerLabel=Label(fieldControls,"GÜÇ  0%",.06f,.84f,.30f,.13f,10,Gold,TextAnchor.MiddleLeft);
            var track=Panel(fieldControls,"Power",.37f,.875f,.56f,.065f,Bg);powerBar=Panel(track.transform,"Power fill",0,0,0,1,Gold);
            return true;
        }
        private void DoDribble(int side)
        {if(!Match.CanDribble)return;if(Match.Dribble(side)){dribbleChoosing=false;Pitch.Cancel();Render();}}
    }
}
