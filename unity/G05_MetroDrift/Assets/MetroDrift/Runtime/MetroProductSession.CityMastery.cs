// Mastery navigation and claims reuse the profile transaction and product UI.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject CityMasteryScreen;
        public Button MissionMasteryButton,CityMasteryBackButton;
        public Button[] CityBranchButtons=Array.Empty<Button>(),CityClaimButtons=Array.Empty<Button>();
        public Text CityRankLabel;
        public Text[] CityContractLabels=Array.Empty<Text>();
        MetroCityBranch selectedCityBranch;
        MetroProfileV2 renderedCityProfile;
        long renderedCitySequence=-1;
        int renderedCityClaims=-1;
        MetroCityBranch renderedCityBranch;
        public void BuildCityMasteryUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(!CityMasteryScreen)
            {
                Move(MissionBackButton.transform,.08f,.065f,.48f,.145f);
                MissionMasteryButton=Action(MissionScreen.transform,"City mastery entry","USTALIK",.52f,.065f,.92f,.145f,false);
                CityMasteryScreen=Screen("City mastery contracts");
                Label(CityMasteryScreen.transform,"Mastery title","SÜRÜŞ USTALIĞI",29,.08f,.87f,.92f,.95f,Color.white,true,TextAnchor.MiddleLeft);
                CityRankLabel=Label(CityMasteryScreen.transform,"Mastery rank","",13,.08f,.805f,.92f,.865f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                string[] names={"AKIŞ","TEKNİK","CESARET"};CityBranchButtons=new Button[3];
                for(int i=0;i<3;i++)
                {float x=.08f+i*.29f;CityBranchButtons[i]=Action(CityMasteryScreen.transform,"Mastery branch "+i,names[i],x,.72f,x+.26f,.79f,false);CityBranchButtons[i].GetComponentInChildren<Text>().fontSize=12;}
                CityClaimButtons=new Button[6];CityContractLabels=new Text[6];
                for(int i=0;i<6;i++)
                {
                    float top=.695f-i*.083f;
                    var panel=Panel("Mastery contract "+i,CityMasteryScreen.transform,.08f,top-.073f,.92f,top,Hex("100b20",.90f));panel.raycastTarget=false;
                    CityContractLabels[i]=Label(panel.transform,"Contract title and progress","",12,.025f,.06f,.69f,.94f,Color.white,false,TextAnchor.MiddleLeft);
                    CityClaimButtons[i]=Action(panel.transform,"Claim contract "+i,"",.72f,.10f,.98f,.90f,false);CityClaimButtons[i].GetComponentInChildren<Text>().fontSize=10;
                }
                CityMasteryBackButton=Action(CityMasteryScreen.transform,"Mastery missions","← GÖREVLER",.08f,.055f,.92f,.135f,false);
                CityMasteryScreen.SetActive(false);
            }
            BuildCityMasteryLayout();
            Wire(MissionMasteryButton,OpenCityMastery);Wire(CityMasteryBackButton,OpenMissions);
            for(int i=0;i<3;i++){var branch=(MetroCityBranch)i;Wire(CityBranchButtons[i],()=>SelectCityBranch(branch));}
            for(int i=0;i<6;i++){int order=i;Wire(CityClaimButtons[i],()=>ClaimCityFromUI(MetroMasteryContracts.At(selectedCityBranch,order).Id));}
        }
        public void OpenCityMastery()
        {if(!BetweenRuns())return;legacy=false;page=ProductPage.CityMastery;dirty=true;MenuSound();Render();}
        public void SelectCityBranch(MetroCityBranch branch)
        {if((uint)branch>=3)return;selectedCityBranch=branch;MenuSound();Render();}
        public bool ClaimCityFromUI(string id)=>ProgressionTransaction(()=>Profile.ClaimCityContract(id),"Ustalık hedefi tamamlandı.");
        void RenderCityMasteryUI()
        {
            if(!CityMasteryScreen||Profile==null)return;bool visible=!legacy&&page==ProductPage.CityMastery;
            CityMasteryScreen.SetActive(visible);if(!visible)return;
            bool layoutChanged=ApplyCityMasteryLayout();
            int claimCount=0;
            if(Profile.CityContracts!=null)foreach(var state in Profile.CityContracts)
                if(state!=null&&state.Claimed&&MetroMasteryContracts.TryGet(state.Id,out _))claimCount++;
            if(!layoutChanged&&renderedCityProfile==Profile&&renderedCitySequence==Profile.CityAppliedSequence&&
                renderedCityClaims==claimCount&&renderedCityBranch==selectedCityBranch)return;
            renderedCityProfile=Profile;renderedCitySequence=Profile.CityAppliedSequence;
            renderedCityClaims=claimCount;renderedCityBranch=selectedCityBranch;
            CityRankLabel.text=Profile.CityRankTitle+" · "+Profile.CityClaims+" / 18"+(cityMasteryCompact?"":" HEDEF");
            for(int i=0;i<3;i++)CityBranchButtons[i].interactable=i!=(int)selectedCityBranch;
            for(int order=0;order<6;order++)
            {
                var definition=MetroMasteryContracts.At(selectedCityBranch,order);var state=Profile.CityState(definition.Id);
                if(state==null)
                {CityContractLabels[order].text=definition.Title+"\nKAYIT HAZIR DEĞİL";CityClaimButtons[order].interactable=false;continue;}
                bool unlocked=Profile.CityUnlocked(definition),ready=state.Progress+.0001f>=definition.Target;
                string progress=state.Claimed?"TAMAMLANDI":!unlocked?"KİLİTLİ":Mathf.FloorToInt(state.Progress)+" / "+definition.Target.ToString("0");
                if(!string.IsNullOrEmpty(definition.RewardId))progress+=" · KOZMETİK";
                CityContractLabels[order].text=(order+1).ToString("00")+" / "+definition.Title+"\n"+progress;
                var button=CityClaimButtons[order];button.interactable=unlocked&&ready&&!state.Claimed;
                button.GetComponentInChildren<Text>().text=state.Claimed?"ALINDI":!unlocked?"KİLİTLİ":ready?"TAMAMLA":"SÜR";
            }
        }
    }
}
