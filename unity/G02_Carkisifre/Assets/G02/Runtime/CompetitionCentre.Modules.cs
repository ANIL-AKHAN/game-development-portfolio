using System;
using System.IO;
using UnityEngine;
namespace G02
{
    public sealed partial class CompetitionCentre
    {
        // Batch suites opt into an isolated store explicitly; never touch a player's save.
        private bool? persistenceOverride,preferencesOverride;
        public bool PersistenceEnabled {get{return persistenceOverride??!Application.isBatchMode;}set{persistenceOverride=value;}}
        public string SavePath;
        public bool PreferencesEnabled {get{return preferencesOverride??!Application.isBatchMode;}set{preferencesOverride=value;}}
        private MatchStore store;private SavedGame saved;
        private bool confirmReturnsToResults, warnCareerDiscard;
        private BotDifficulty difficulty=BotDifficulty.Normal;private StudioAudio audioCues;
        private float saveClock,audioClock;private string lastBoard;private Phase lastPhase;private int lastSeat,lastSlice=-1;private bool saveError;
        private void SetupModules()
        {
            audioCues=gameObject.AddComponent<StudioAudio>();
            if(FindAnyObjectByType<AudioListener>()==null&&Camera.main!=null)Camera.main.gameObject.AddComponent<AudioListener>();
            SetupCareer();
            if(!PersistenceEnabled)return;
            difficulty=(BotDifficulty)Mathf.Clamp(PreferencesEnabled?PlayerPrefs.GetInt("G02.Difficulty",1):1,0,2);audioCues.Enabled=!PreferencesEnabled||PlayerPrefs.GetInt("G02.Sound",1)!=0;
            store=new MatchStore(String.IsNullOrEmpty(SavePath)?Path.Combine(Application.persistentDataPath,"g02-match-v1.json"):SavePath);saved=store.Read();
        }
        private void UpdateModules()
        {
            UpdateRoom();
            TickCareer();
            if(Match==null||Match.Stopped)return;
            var r=Match.Session;audioClock+=Time.unscaledDeltaTime;
            if(!Match.Paused){
                if(r.State==Phase.Spinning){int segment=(int)(Match.SpinProgress*20);if(segment!=lastSlice){audioCues.Cue("tick");lastSlice=segment;}}
                else lastSlice=-1;
                if(lastBoard!=null&&r.State==Phase.Result&&lastPhase!=Phase.Result)audioCues.Cue("win");
                else if(lastBoard!=null&&r.Board!=lastBoard)audioCues.Cue("reveal");
                else if(lastSeat!=r.CurrentPlayer)audioCues.Cue("turn");
            }
            lastBoard=r.Board;lastPhase=r.State;lastSeat=r.CurrentPlayer;
            saveClock+=Time.unscaledDeltaTime;if(saveClock>=1){saveClock=0;SaveProgress();}
        }
        public void SaveProgress()
        {
            if(Career!=null&&Match!=null&&Match.Session.MatchComplete&&!careerFailure)SettleCareer();
            if(!PersistenceEnabled||store==null||Match==null||Match.Stopped)return;
            try{saved=new SavedGame{match=Match.Capture(),mainDraft=GameView.SolutionDraft,finalDraft=finalDraft,category=finalCategory,finalSequence=finalHumanSequence};store.Write(saved);saveError=false;}
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){if(!saveError)Debug.LogWarning("G02 kayıt başarısız: "+e.Message);saveError=true;}
        }
        private void OnApplicationQuit(){SaveProgress();CloseRoom();}
        public void ContinueSaved()
        {
            if(ScreenState!=CentreScreen.Lobby||saved==null)return;
            try{
                var restored = MatchController.Restore(saved.match);
                restored.PrepareFinal();
                ReleaseMatch();var root=new GameObject("Centre Restored Match");root.transform.SetParent(transform,false);root.SetActive(false);GameView=root.AddComponent<BotGameView>();GameView.CentreHosted=true;root.SetActive(true);GameView.AttachMatch(restored);GameView.SolutionDraft=saved.mainDraft;
                finalDraft=saved.finalDraft??"";finalCategory=saved.category??"";finalHumanSequence=saved.finalSequence;lastFinal=restored.Final;finalVersion=-1;
                pausedFrom=restored.Session.MatchComplete?(restored.Final==null?CentreScreen.Results:CentreScreen.Final):CentreScreen.Playing;
                if(pausedFrom!=CentreScreen.Playing)GameView.gameObject.SetActive(false);
                GameView.SetMenuPaused(true);Show(CentreScreen.Paused);
            }catch(Exception e){Debug.LogWarning("G02 devam açılamadı: "+e.Message);}
        }
        private void DrawOptions(float w,float h)
        {
            Header(w,false);
            if (ScreenState == CentreScreen.ConfirmNew)
            {
                string warning = warnCareerDiscard
                    ? "Bitmiş maçın kariyer kaydı bekliyor.\nYeni maç açarsan bu maçın XP ve kariyer ilerlemesi kaybolacak."
                    : "Yeni maç mevcut kaydın yerini alır.\nDevam etmek istiyor musun?";
                var notice = Box("Save Replacement Notice", 24, 200, w - 48, 132,
                    MatchTheme.Raised, MatchTheme.Surface, MatchTheme.Edge, 16);
                TextAt(notice, warning, 4, 0, w - 56, 132, 22, MatchTheme.Text, true);
                Footer(w, h, "YENİ MAÇ", () => StartMatchFromScreen(true), "Vazgeç",
                    () => Show(confirmReturnsToResults ? CentreScreen.Results : CentreScreen.Lobby));
                return;
            }
            TextAt(content,"Deneme ayarları",24,145,w-48,48,28,MatchTheme.Lavender,true);
            string[] names={"Kolay","Normal","Zor"};
            ActionButton("Botlar: "+names[(int)difficulty],24,220,w-48,62,()=>{difficulty=(BotDifficulty)(((int)difficulty+1)%3);if(PreferencesEnabled){PlayerPrefs.SetInt("G02.Difficulty",(int)difficulty);PlayerPrefs.Save();}Draw();},true,23);
            ActionButton("Ses: "+(audioCues.Enabled?"Açık":"Kapalı"),24,304,w-48,62,()=>{audioCues.Enabled=!audioCues.Enabled;if(PreferencesEnabled){PlayerPrefs.SetInt("G02.Sound",audioCues.Enabled?1:0);PlayerPrefs.Save();}audioCues.Cue("reveal");Draw();},false,23);
            ActionButton("Arkadaş odası · Yerel ağ",24,388,w-48,62,()=>Show(CentreScreen.Room),false,20);
            ActionButton("Hareket: "+(reducedMotion?"Az":"Normal"),24,472,w-48,54,()=>{reducedMotion=!reducedMotion;if(PreferencesEnabled){PlayerPrefs.SetInt("G02.ReducedMotion",reducedMotion?1:0);PlayerPrefs.Save();}Draw();},false,20);
            TextAt(content,saveError?"Kayıt yazılamadı; disk durumunu kontrol et.":"Bot seviyesi yeni maçta uygulanır.\nArkadaş odası deneysel; internet eşleştirmesi yok.",28,540,w-56,76,17,MatchTheme.Muted);
            if(store!=null&&h>800)TextAt(content,store.Notice,24,h-200,w-48,40,15,MatchTheme.Muted);
            ActionButton("Ana menü",24,h-100,w-48,62,()=>Show(CentreScreen.Lobby),false,23);
        }
    }
}
