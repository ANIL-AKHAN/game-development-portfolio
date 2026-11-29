using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private bool fullPreview=true,standalone,standalonePractice,standaloneRecorded;
        private ModernMatch careerSession;
        private ModernChallenge activeChallenge;
        private ChallengeStore challengeStore;

        private ChallengeStore Challenges
        {
            get
            {
                if(challengeStore==null)challengeStore=new ChallengeStore(Store.DirectoryPath);
                return challengeStore;
            }
        }

        private void ClubHub()
        {
            Header("SEZON "+ModernCareer.SeasonNumber(Match.Profile)+" / MAÇ "+ModernCareer.Week(Match.Profile)+"–8","KULÜP MERKEZİ",ClubIcon.Trophy);
            var season=Rect("Season progress",page,.025f,.12f,.95f,.23f);
            Artwork(season,"Club tunnel banner",0,0,1,1,"tunnel");Shade(season,0,0,1,1,.44f,.98f);
            Label(season,ModernPlayerDevelopment.Club(Match.Profile)+" · #"+Match.Profile.shirtNumber+" · SÖZLEŞME "+Match.Profile.contractWeeks,.04f,.07f,.92f,.16f,15,Gold,TextAnchor.MiddleLeft);
            Label(season,"PUAN  "+ModernCareer.Points(Match.Profile)+"  ·  "+ModernCareer.Role(Match.Profile),.04f,.29f,.92f,.19f,20,Ink,TextAnchor.MiddleLeft);
            Label(season,ModernCareer.SeasonSummary(Match.Profile)+"\n"+ModernCareer.Sponsor(Match.Profile),.04f,.54f,.92f,.37f,14,Muted,TextAnchor.MiddleLeft);
            var goals=Card(page,"Personal goals",.025f,.37f,.95f,.16f);
            Label(goals,"KİŞİSEL HEDEFLER",.04f,.06f,.92f,.18f,12,Gold,TextAnchor.MiddleLeft);
            Label(goals,ModernCareer.GoalTarget(Match.Profile)+"\n"+ModernCareer.PassTarget(Match.Profile),.04f,.32f,.92f,.54f,17,Ink,TextAnchor.MiddleLeft);
            Button(page,"KİMLİK / GELİŞİM",.025f,.55f,.465f,.08f,DevelopmentPanel,false,17);
            Button(page,"SÖZLEŞME / KARAR",.51f,.55f,.465f,.08f,CareerDecisionPanel,false,16);
            Button(page,"ANTRENMAN",.025f,.645f,.465f,.075f,()=>SwitchTab("Antrenman"),false,17);
            Button(page,"FUTBOLCU YOLU",.51f,.645f,.465f,.075f,ExpansionHub,false,17);
            Button(page,"MEYDAN OKUMALAR · HAFTALIK",.025f,.73f,.95f,.075f,()=>SwitchTab("Görevler"),false,17);
            Button(page,"MAÇ HAZIRLIĞI",.025f,.815f,.95f,.075f,()=>BeginMatchPreparation(Tab),true,22);
        }

        private void TrainingMenu()
        {
            Header("ÜCRETSİZ / KARİYERDEN AYRI","ANTRENMAN",ClubIcon.Football);
            Button(page,"YENİ SAHA ANLARI",.025f,.115f,.465f,.075f,FootballMomentsPanel,true,15);
            Button(page,"SAHA ATÖLYESİ",.51f,.115f,.465f,.075f,ExpansionPracticePanel,false,16);
            var drills=ModernChallenges.Practice;
            for(int i=0;i<drills.Length;i++)
            {
                ModernChallenge drill=drills[i];
                var button=Button(page,drill.Title,.025f,.205f+i*.115f,.95f,.10f,()=>StartStandalone(drill,true),false,20);
                PlaceButtonLabel(button,.15f,.10f,.80f,.37f,TextAnchor.MiddleLeft);
                Label(button.transform,(i+1).ToString("00"),.025f,.16f,.10f,.43f,23,Gold);
                Label(button.transform,drill.Objective,.15f,.57f,.80f,.27f,13,Muted,TextAnchor.MiddleLeft);
            }
            Button(page,"EFE / GELİŞİM",.025f,.794f,.46f,.080f,DevelopmentPanel,false,16);
            Button(page,"5 MEYDAN OKUMAYI GÖR",.51f,.794f,.465f,.080f,()=>SwitchTab("Görevler"),false,13);
        }

        private void ChallengeMenu()
        {
            Header("ÇEVRİMDIŞI / KİŞİSEL REKORLAR","MEYDAN OKUMA",ClubIcon.Trophy);
            var weekly=ModernChallenges.Weekly(System.DateTime.UtcNow);
            Button(page,"HAFTALIK · ★"+ModernChallenges.Stars(Challenges.Best(weekly.Id))+" · REKOR "+Challenges.Best(weekly.Id),.025f,.119f,.95f,.075f,()=>StartStandalone(weekly,false),true,16);
            var tasks=ModernChallenges.All;
            for(int i=0;i<tasks.Length;i++)
            {
                ModernChallenge task=tasks[i];
                var button=Button(page,task.Title,.025f,.205f+i*.117f,.95f,.104f,()=>StartStandalone(task,false),false,19);
                PlaceButtonLabel(button,.04f,.09f,.83f,.36f,TextAnchor.MiddleLeft);
                var weather=Rect("Challenge weather",button.transform,.88f,.13f,.075f,.30f).gameObject.AddComponent<WeatherIcon>();weather.Kind=task.Weather;weather.raycastTarget=false;
                Label(button.transform,task.Objective+" · Rekor "+Challenges.Best(task.Id),.04f,.56f,.92f,.28f,12,Muted,TextAnchor.MiddleLeft);
            }
            Button(page,"ANTRENMANA DÖN",.025f,.801f,.95f,.078f,()=>SwitchTab("Antrenman"),false,19);
        }

        public bool StartStandalone(ModernChallenge definition,bool practice)
        {
            if(!HomeReady||definition==null)return false;
            BeginFixturePreparation(definition,practice);return true;
        }
        private void RetryStandalone()
        {
            if(!standalone||activeChallenge==null)return;
            Match=ModernChallenges.Create(activeChallenge);if(careerSession!=null){Match.Profile.outfit=careerSession.Profile.outfit;Match.Profile.shirtNumber=careerSession.Profile.shirtNumber;Match.Profile.clubId=careerSession.Profile.clubId;Match.Profile.strongFoot=careerSession.Profile.strongFoot;}standaloneRecorded=false;CloseModal();Render();
        }
        public void ReturnToCareer()
        {
            if(!standalone||resultCommitPending)return;
            SettleTournamentBeforeExit();ClearMatchPreparation();
            Match=careerSession??Store.Load();standalone=standalonePractice=standaloneRecorded=false;careerSession=null;
            expansionTournament=false;dribbleChoosing=false;
            CloseModal();Tab="Antrenman";Render();
        }
        private void StandaloneSummary()
        {
            if(expansionTournament){TournamentSummary();return;}
            if(!standaloneRecorded)
            {
                if(!standalonePractice)Challenges.Record(activeChallenge,Match);
                if(!standalonePractice&&careerSession!=null)
                {
                    // One cosmetic entitlement, stored with the career profile; no repeat coins or stats.
                    if(ModernChallenges.ClaimWeeklyReward(careerSession.Profile,activeChallenge,Match))Store.Save(careerSession);
                }
                standaloneRecorded=true;
            }
            Header((standalonePractice?"ANTRENMAN":"MEYDAN OKUMA")+" / LİG İLERLEMENDEN AYRI","SONUÇ",ClubIcon.Trophy,careerSession?.Profile.coins);
            var result=Card(page,"Challenge result",.025f,.14f,.95f,.39f);
            Label(result,activeChallenge.Title,.04f,.06f,.92f,.15f,24,Gold);
            Label(result,Match.Goals+" : "+Match.OpponentGoals,.04f,.27f,.92f,.26f,46,Ink);
            Label(result,"Pas "+Match.CompletedPasses+" · Top kazanma "+Match.WonBalls,.04f,.60f,.92f,.12f,18,Ink);
            Label(result,"Skor "+ModernChallenges.Score(activeChallenge,Match)+" · ★"+ModernChallenges.Stars(ModernChallenges.Score(activeChallenge,Match))+" · Rekor "+Challenges.Best(activeChallenge.Id),.04f,.80f,.92f,.12f,17,Muted);
            PositionAnalysisSummary(page,.55f,.10f);
            Button(page,"TELEFONA DÖN",.025f,.67f,.95f,.09f,()=>ContinueMatchResult(),true,23);
            Button(page,"ÇALIŞMAYA DÖN",.025f,.77f,.95f,.075f,ReturnToCareer,false,22);
            Button(page,"YENİDEN DENE",.025f,.855f,.95f,.075f,RetryStandalone,false,19);
            Label(page,activeChallenge.Id.StartsWith("weekly-")?"2 yıldız: tek Altın On Numara ödülü. Kariyer istatistiği değişmez.":"Kariyer haftan, paran ve gollerin aynı kalır.",.04f,.94f,.92f,.04f,12,Muted);
        }

        private void Phone()
        {
            RenderPhone();
        }
        private void StoryPhone(){RenderPhoneConversation();}
        private void ChooseStory(bool first)
        {
            if(Match.Phase!=ModernPhase.Home||Match.Paused)return;
            if(!ModernStories.Choose(Match.Profile,first))return;
            Play(touchSound);Save();Render();
        }
    }
}
