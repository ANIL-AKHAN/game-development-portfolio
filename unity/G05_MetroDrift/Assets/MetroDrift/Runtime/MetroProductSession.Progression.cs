using System;
using System.IO;
using UnityEngine;
using Button=UnityEngine.UI.Button;
using Text=UnityEngine.UI.Text;
using Image=UnityEngine.UI.Image;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Button HomeMissionsButton,HomeGarageButton,MissionBackButton,GarageBackButton;
        public Button[] MissionClaimButtons=Array.Empty<Button>(),GarageButtons=Array.Empty<Button>();
        public GameObject MissionScreen,GarageScreen,MissionHud;
        public Text[] MissionTitles=Array.Empty<Text>(),MissionProgressLabels=Array.Empty<Text>(),GarageLabels=Array.Empty<Text>(),LiveMissionLabels=Array.Empty<Text>();
        public Text GarageWalletLabel,CareerObjectiveLabel;
        public Image[] GaragePreviews=Array.Empty<Image>();
        MetroProfileV2 renderedProfile;
        long renderedSettlement=-1,renderedGeneration=-1;
        int renderedWallet=-1;
        string renderedBoard="";
        ProductPage renderedPage;
        bool progressionDirty=true;

        partial void OnProductUIBuilt(MetroGame target){BuildProgressionUI(target);}
        public void BuildProgressionUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            var score=target.safeArea.Find("Score");if(score){var image=score.GetComponent<Image>();if(image)panelSprite=image.sprite;}
            if(!ProductRoot)return;
            if(MissionScreen){BuildGaragePreviewImages();return;}
            MissionScreen=Screen("Missions");GarageScreen=Screen("Garage");
            Move(HomeScreen.transform.Find("Brand"),.08f,.61f,.92f,.86f);
            Move(HomeScreen.transform.Find("Home subtitle"),.08f,.54f,.92f,.60f);
            Move(WalletLabel.transform,.08f,.46f,.92f,.52f);
            Move(HomeCareerButton.transform,.08f,.33f,.92f,.415f);
            Move(HomeEndlessButton.transform,.08f,.23f,.92f,.315f);
            Move(HomeSettingsButton.transform,.08f,.045f,.92f,.115f);
            HomeMissionsButton=Action(HomeScreen.transform,"Missions button","GÖREVLER",.08f,.135f,.48f,.205f,false);
            HomeGarageButton=Action(HomeScreen.transform,"Garage button","GARAJ",.52f,.135f,.92f,.205f,false);
            Label(MissionScreen.transform,"Mission title","AKIŞ\nGÖREVLERİ",35,.08f,.80f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
            Label(MissionScreen.transform,"Mission subtitle","ÜÇ HEDEF / BİR SONRAKİ AKIŞ",11,.08f,.75f,.92f,.81f,Hex("66dfef"),false,TextAnchor.MiddleLeft);
            MissionClaimButtons=new Button[3];MissionTitles=new Text[3];MissionProgressLabels=new Text[3];
            for(int i=0;i<3;i++)
            {
                float top=.735f-i*.19f;
                var card=Panel("Mission slot "+i,MissionScreen.transform,.08f,top-.16f,.92f,top,Hex("2b2039"));card.raycastTarget=false;
                MissionTitles[i]=Label(card.transform,"Mission name","",14,.05f,.52f,.65f,.88f,Color.white,true,TextAnchor.MiddleLeft);
                MissionProgressLabels[i]=Label(card.transform,"Mission progress","",13,.05f,.12f,.65f,.50f,Hex("8debf1"),false,TextAnchor.MiddleLeft);
                MissionClaimButtons[i]=Action(card.transform,"Claim mission "+i,"",.66f,.19f,.96f,.81f,false);
                MissionClaimButtons[i].GetComponentInChildren<Text>().fontSize=13;
            }
            MissionBackButton=Action(MissionScreen.transform,"Missions home","← ANA MENÜ",.08f,.065f,.92f,.145f,false);
            Label(GarageScreen.transform,"Garage title","PULSE\nGARAJI",36,.08f,.80f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
            GarageWalletLabel=Label(GarageScreen.transform,"Garage wallet","",13,.08f,.745f,.92f,.80f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
            GarageButtons=new Button[3];GarageLabels=new Text[3];
            for(int i=0;i<3;i++)
            {
                float top=.725f-i*.185f;string id=MetroBoardCatalog.Id(i);
                var card=Panel("Pulse appearance "+i,GarageScreen.transform,.08f,top-.155f,.92f,top,Hex("2b2039"));card.raycastTarget=false;
                var swatch=Panel("Perimeter color preview",card.transform,.035f,.18f,.065f,.82f,MetroBoardCatalog.Accent(id));swatch.raycastTarget=false;
                GarageLabels[i]=Label(card.transform,"Appearance title",MetroBoardCatalog.Title(id),16,.10f,.46f,.62f,.86f,Color.white,true,TextAnchor.MiddleLeft);
                Label(card.transform,"Cosmetic identity","PULSE C / IŞIK DETAYI",10,.10f,.14f,.65f,.43f,Hex("beb5d0"),false,TextAnchor.MiddleLeft);
                GarageButtons[i]=Action(card.transform,"Appearance action "+i,"",.66f,.18f,.96f,.82f,false);
                GarageButtons[i].GetComponentInChildren<Text>().fontSize=12;
            }
            GarageBackButton=Action(GarageScreen.transform,"Garage home","← ANA MENÜ",.08f,.065f,.92f,.145f,false);
            var hud=Panel("Live mission progress",target.safeArea,.08f,.70f,.82f,.795f,Hex("100b20",.55f));hud.raycastTarget=false;MissionHud=hud.gameObject;
            LiveMissionLabels=new Text[3];
            for(int i=0;i<3;i++)LiveMissionLabels[i]=Label(hud.transform,"Live mission "+i,"",11,.025f,1-(i+1)/3f,.975f,1-i/3f,Hex("d5d0e4"),false,TextAnchor.MiddleLeft);
            CareerObjectiveLabel=Label(target.safeArea,"Career objective","",11,.08f,.80f,.92f,.84f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
            MissionScreen.SetActive(false);GarageScreen.SetActive(false);MissionHud.SetActive(false);CareerObjectiveLabel.gameObject.SetActive(false);progressionDirty=true;
            BuildGaragePreviewImages();
        }
        public void BuildGaragePreviewImages()
        {
            if(GarageButtons==null||GarageButtons.Length!=MetroBoardCatalog.Count)return;
            if(GaragePreviews==null||GaragePreviews.Length!=MetroBoardCatalog.Count)GaragePreviews=new Image[MetroBoardCatalog.Count];
            for(int i=0;i<GaragePreviews.Length;i++)
            {
                if(!GarageButtons[i])continue;
                var card=GarageButtons[i].transform.parent;
                if(!GaragePreviews[i])
                {
                    var existing=card.Find("Board preview");
                    GaragePreviews[i]=existing?existing.GetComponent<Image>():Panel("Board preview",card,.075f,.055f,.63f,.73f,Color.white);
                }
                var image=GaragePreviews[i];image.raycastTarget=false;image.preserveAspect=true;image.color=Color.white;
                if(GarageLabels!=null&&i<GarageLabels.Length&&GarageLabels[i])
                {Move(GarageLabels[i].transform,.10f,.73f,.63f,.97f);GarageLabels[i].fontSize=14;}
                var identity=card.Find("Cosmetic identity");if(identity)identity.gameObject.SetActive(false);
            }
        }
        static void Move(Transform transform,float x,float y,float x2,float y2)
        {
            if(!transform)return;var rect=transform as RectTransform;if(!rect)return;
            rect.anchorMin=new Vector2(x,y);rect.anchorMax=new Vector2(x2,y2);rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        partial void BindExtraUI()
        {
            Wire(HomeMissionsButton,OpenMissions);Wire(HomeGarageButton,OpenGarage);Wire(MissionBackButton,PublicOpenHome);Wire(GarageBackButton,PublicOpenHome);
            for(int i=0;i<GarageButtons.Length;i++){string id=MetroBoardCatalog.Id(i);Wire(GarageButtons[i],()=>BuyOrEquipBoard(id));}
            progressionDirty=true;
        }
        public void OpenMissions(){if(!BetweenRuns())return;legacy=false;page=ProductPage.Missions;dirty=progressionDirty=true;MenuSound();Render();}
        public void OpenGarage(){if(!BetweenRuns())return;legacy=false;page=ProductPage.Garage;dirty=progressionDirty=true;MenuSound();Render();}
        bool BetweenRuns()=>!game||game.Run==null||game.Run.Mode==MetroMode.Legacy||game.Run.Phase==RunPhase.Ready||game.Run.Phase==RunPhase.Result;
        public bool ClaimMissionFromUI(int slot,long expectedInstanceId)=>ProgressionTransaction(()=>Profile.ClaimMission(slot,expectedInstanceId),"Görev ödülü cüzdana eklendi.");
        public bool BuyOrEquipBoard(string id)
        {
            if(!MetroBoardCatalog.Exists(id))return false;bool owned=Profile.OwnedBoards.Contains(id);
            return ProgressionTransaction(()=>owned?Profile.EquipBoard(id):Profile.BuyBoard(id),owned?"Işık görünümü kuşanıldı.":"Görünüm açıldı. Kuşanabilirsin.");
        }
        bool ProgressionTransaction(Func<bool> mutation,string success)
        {
            if(!BetweenRuns())return false;string snapshot=Profile.ToJson();
            try
            {
                if(!mutation())return false;SaveProfile();status=success;dirty=progressionDirty=true;ApplyCosmetic();MenuSound();Render();return true;
            }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException)
            {
                Profile=MetroProfileV2.FromJson(snapshot,null);status="İşlem kaydedilemedi. Tekrar dene.";dirty=progressionDirty=true;Render();return false;
            }
        }
        void ApplyCosmetic()
        {
            if(!Application.isPlaying||!game||Profile==null)return;
            var cosmetics=game.GetComponent<MetroBoardCosmetics>();if(!cosmetics)cosmetics=game.gameObject.AddComponent<MetroBoardCosmetics>();
            cosmetics.Apply(game.presentation,Profile.EquippedBoardId);
            var rider=game.presentation.GetComponent<MetroRiderCosmetics>();if(!rider)rider=game.presentation.gameObject.AddComponent<MetroRiderCosmetics>();rider.Apply(game.presentation,Profile);
        }
        partial void RenderExtraUI()
        {
            if(!MissionScreen||!game||Profile==null)return;
            MissionScreen.SetActive(!legacy&&page==ProductPage.Missions);GarageScreen.SetActive(!legacy&&page==ProductPage.Garage);
            if(game.Run!=null&&game.Run.Mode==MetroMode.Training&&
                (page==ProductPage.Hidden||page==ProductPage.Training||page==ProductPage.TrainingResult))
            {
                // Lesson play never configures/advances the persistent mission pool.
                MissionHud.SetActive(false);CareerObjectiveLabel.gameObject.SetActive(false);
                return;
            }
            bool changed=renderedProfile!=Profile||renderedSettlement!=Profile.SettledSequence||renderedGeneration!=Profile.MissionGeneration||renderedWallet!=Profile.Wallet||renderedBoard!=Profile.EquippedBoardId||renderedPage!=page;
            if(changed||progressionDirty)
            {
                if(renderedProfile!=Profile){Profile.ConfigureMissionPool(game.route);ApplyCosmetic();}
                RefreshProgressionUI();renderedProfile=Profile;renderedSettlement=Profile.SettledSequence;renderedGeneration=Profile.MissionGeneration;
                renderedWallet=Profile.Wallet;renderedBoard=Profile.EquippedBoardId;renderedPage=page;progressionDirty=false;
            }
            // The single context HUD owns live objective previews and visibility.
        }
        void RefreshProgressionUI()
        {
            for(int i=0;i<3;i++)
            {
                int slot=i;var mission=Profile.ActiveMissions[i];long instance=mission.InstanceId;var template=MetroMissions.Template(mission.TemplateId);bool complete=mission.Progress>=template.Target;
                MissionTitles[i].text=template.Title;MissionProgressLabels[i].text=ProgressText(mission.Progress,template);MissionClaimButtons[i].interactable=complete;
                MissionClaimButtons[i].GetComponentInChildren<Text>().text=complete?"AL\n+"+template.Reward:"+"+template.Reward+" ÇİP";
                Wire(MissionClaimButtons[i],()=>ClaimMissionFromUI(slot,instance));
                string id=MetroBoardCatalog.Id(i);bool owned=Profile.OwnedBoards.Contains(id),equipped=Profile.EquippedBoardId==id;
                GarageButtons[i].interactable=!equipped&&(owned||Profile.Wallet>=MetroBoardCatalog.Price(id));
                GarageButtons[i].GetComponentInChildren<Text>().text=equipped?"KUŞANILDI":owned?"KUŞAN":MetroBoardCatalog.Price(id)+" ÇİP\nSATIN AL";
            }
            GarageWalletLabel.text="ÇİP CÜZDANI  "+Profile.Wallet;
        }
        static string ProgressText(float value,MetroMissionTemplate template)=>Mathf.FloorToInt(value)+" / "+Mathf.RoundToInt(template.Target)+(string.IsNullOrEmpty(template.Unit)?"":" "+template.Unit);
    }
}
