using System;
using UnityEngine;
using Button=UnityEngine.UI.Button;
using Text=UnityEngine.UI.Text;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Button HomeGhostButton,GhostBackButton;
        public Button[] GhostRaceButtons=Array.Empty<Button>();
        public GameObject GhostScreen;
        public Text GhostStatus,GhostComparison;
        readonly MetroGhostData[] ghostSlots=new MetroGhostData[MetroProductCatalog.CareerCount+2];
        public const int PreviousEndlessGhostSlot=MetroProductCatalog.CareerCount+1;
        readonly int[] ghostSlotRevisions=new int[MetroProductCatalog.CareerCount+2];
        public UnityEngine.RectTransform GhostViewport,GhostContent;
        public UnityEngine.UI.ScrollRect GhostScroll;
        MetroGhostData pendingGhostReference;
        public string ProfileDirectory {get;private set;}
        public MetroGhostData ConsumeGhostReference(){var value=pendingGhostReference;pendingGhostReference=null;return value;}
        void ConfigureGhostStore(string directory,bool explicitTest)
        {ProfileDirectory=directory;if(game&&game.Ghost)game.Ghost.ConfigureDirectory(directory,explicitTest);}
        public void BuildGhostUI(MetroGame target)
        {
            game=target;font=target.titleText.font;if(!HomeScreen)return;
            if(HomeGhostButton){
                if(GhostRaceButtons.Length>0)
                {GhostContent=(RectTransform)GhostRaceButtons[0].transform.parent;GhostViewport=(RectTransform)GhostContent.parent;GhostScroll=GhostViewport.GetComponent<UnityEngine.UI.ScrollRect>();}
                if(GhostRaceButtons.Length<ghostSlots.Length){
                    var existingContent=(RectTransform)GhostRaceButtons[0].transform.parent;int old=GhostRaceButtons.Length;
                    System.Array.Resize(ref GhostRaceButtons,ghostSlots.Length);existingContent.sizeDelta=new Vector2(0,ghostSlots.Length*98);
                    for(int slot=old;slot<GhostRaceButtons.Length;slot++){
                        var button=Action(existingContent,"Record slot "+slot,"",0,1,1,1,false);var rect=(RectTransform)button.transform;
                        rect.offsetMin=new Vector2(2,-slot*98-90);rect.offsetMax=new Vector2(-2,-slot*98-4);button.GetComponentInChildren<Text>().fontSize=13;GhostRaceButtons[slot]=button;
                    }
                }
                BindGhostUI();return;
            }
            Move(HomeScreen.transform.Find("Brand"),.08f,.65f,.92f,.90f);
            Move(HomeScreen.transform.Find("Home subtitle"),.08f,.58f,.92f,.64f);
            Move(WalletLabel.transform,.08f,.52f,.92f,.58f);
            HomeGhostButton=Action(HomeScreen.transform,"Personal record mode","REKOR İZİ",.08f,.435f,.92f,.505f,false);
            HomeGhostButton.onClick.AddListener(OpenGhost);
            GhostScreen=Screen("Personal record races");
            Label(GhostScreen.transform,"Ghost title","REKOR\nİZİ",36,.08f,.79f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
            GhostStatus=Label(GhostScreen.transform,"Ghost subtitle","AYNI MESAFEDE SKOR DÜELLOSU",11,.08f,.705f,.92f,.79f,Hex("66dfef"),false,TextAnchor.MiddleLeft);
            var viewport=Rect("Record list viewport",GhostScreen.transform,.08f,.17f,.92f,.70f);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var content=Rect("Record list content",viewport,0,1,1,1);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,ghostSlots.Length*98);
            var scroll=viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
            GhostViewport=viewport;GhostContent=content;GhostScroll=scroll;
            GhostRaceButtons=new Button[ghostSlots.Length];
            for(int slot=0;slot<ghostSlots.Length;slot++)
            {
                int captured=slot;var button=Action(content,"Record slot "+slot,"",0,1,1,1,false);
                var rect=(RectTransform)button.transform;rect.offsetMin=new Vector2(2,-slot*98-90);rect.offsetMax=new Vector2(-2,-slot*98-4);
                button.GetComponentInChildren<Text>().fontSize=13;button.onClick.AddListener(()=>StartGhostRace(captured));GhostRaceButtons[slot]=button;
            }
            GhostBackButton=Action(GhostScreen.transform,"Ghost home","← ANA MENÜ",.08f,.065f,.92f,.145f,false);GhostBackButton.onClick.AddListener(PublicOpenHome);
            GhostComparison=Label(target.safeArea,"Ghost score comparison","",11,.08f,.665f,.92f,.695f,Hex("8debf1"),true,TextAnchor.MiddleLeft);
            GhostComparison.gameObject.SetActive(false);GhostScreen.SetActive(false);BindGhostUI();
        }
        void BindGhostUI()
        {
            HomeGhostButton.onClick.RemoveAllListeners();HomeGhostButton.onClick.AddListener(OpenGhost);
            if(GhostBackButton){GhostBackButton.onClick.RemoveAllListeners();GhostBackButton.onClick.AddListener(PublicOpenHome);}
            for(int i=0;i<GhostRaceButtons.Length;i++){int slot=i;GhostRaceButtons[i].onClick.RemoveAllListeners();GhostRaceButtons[i].onClick.AddListener(()=>StartGhostRace(slot));}
        }
        public void OpenGhost()
        {
            legacy=false;page=ProductPage.Ghost;dirty=true;MenuSound();
            int available=0;
            for(int slot=0;slot<ghostSlots.Length;slot++)
            {
                bool endless=slot==0||slot==PreviousEndlessGhostSlot;
                var mode=endless?MetroMode.Endless:MetroMode.Career;int career=endless?-1:slot-1;
                int revision=slot==0?MetroTransferChunks.Revision:MetroCityChunks.Revision;ghostSlotRevisions[slot]=revision;
                var data=game.Ghost?game.Ghost.LoadReference(mode,career,game.QaMode,revision):null;ghostSlots[slot]=data;
                bool unlocked=endless||Profile.IsUnlocked(career);GhostRaceButtons[slot].interactable=data!=null&&unlocked;
                string title=slot==0?"SONSUZ AKIŞ":slot==PreviousEndlessGhostSlot?"SONSUZ AKIŞ · ÖNCEKİ ROTA":MetroProductCatalog.Career(game.route,career).Title.ToUpperInvariant();
                GhostRaceButtons[slot].GetComponentInChildren<Text>().text=title+"\n"+(data==null?"Önce bir koşu tamamla":Mathf.FloorToInt(data.FinalDistance)+" m · "+data.FinalScore+" skor"+(data.Truncated?" · SINIRLI İZ":"")+" →");
                if(data!=null&&unlocked)available++;
            }
            GhostStatus.text=available>0?"KİŞİSEL SKOR DÜELLOSU\nİz, aynı mesafedeki kişisel koşunu gösterir.":"Henüz kayıt yok.\nKariyer veya sonsuz koşunu bitir.";
            if(GhostScroll)GhostScroll.verticalNormalizedPosition=1;
            Render();
        }
        public void StartGhostRace(int slot)
        {
            if(slot<0||slot>=ghostSlots.Length)return;var data=ghostSlots[slot];if(data==null)return;
            if(data.Mode==MetroMode.Career&&!Profile.IsUnlocked(data.CareerIndex))return;
            var definition=data.Mode==MetroMode.Endless?MetroProductCatalog.Endless(game.route,data.Seed,ghostSlotRevisions[slot]):MetroProductCatalog.Career(game.route,data.CareerIndex);
            var skin=MetroGhostController.FindSkin(game.presentation);
            if(!skin||MetroGhostFingerprint.Build(new MetroRun(game.route,definition),game.presentation,skin)!=data.Fingerprint){GhostStatus.text="Bu iz mevcut sürümle uyumsuz. Yeni bir koşuyla güncel iz oluştur.";return;}
            pendingGhostReference=data;
            try{game.StartProductRun(definition);}
            catch(Exception error)when(error is System.IO.IOException||error is UnauthorizedAccessException){pendingGhostReference=null;status="Koşu kaydı açılamadı.";dirty=true;Render();}
        }
        void RenderGhostUI()
        {
            if(GhostScreen)GhostScreen.SetActive(!legacy&&page==ProductPage.Ghost);
            ApplyGhostLayout();
            if(!GhostComparison||!game)return;
            var ghost=game.Ghost;var run=game.Run;
            if(page==ProductPage.Result&&ghost&&ghost.SavedNewBest&&LastSummary!=null&&run!=null&&LastSummary.RunId==run.Id&&!ResultDetails.text.Contains("YENİ REKOR İZİ"))ResultDetails.text+="\nYENİ REKOR İZİ";
            bool show=!legacy&&page==ProductPage.Hidden&&run!=null&&run.Phase==RunPhase.Running&&ghost&&ghost.Reference!=null;
            GhostComparison.gameObject.SetActive(show);if(!show)return;
            GhostComparison.text=ghost.ComparisonAvailable?"REKOR İZİ · SKOR FARKI "+(ghost.ScoreDelta>=0?"+":"")+ghost.ScoreDelta+" · "+Mathf.FloorToInt(ghost.Reference.FinalDistance)+" m":ghost.Reference.Truncated?"REKOR İZİ · KAYIT SINIRINA ULAŞILDI":"REKOR İZİ · "+Mathf.FloorToInt(ghost.Reference.FinalDistance)+" m GEÇİLDİ";
        }
    }
}
