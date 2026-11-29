using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Image StreetActionSurface;
        public void ApplyStreetLayout()
        {
            if(MissionHud){Move(MissionHud.transform,.08f,.705f,.92f,.735f);MissionHud.GetComponent<Image>().color=Hex("100b20",.88f);}
            if(ExpansionFeedback&&!StreetActionSurface){StreetActionSurface=Panel("Street action readable surface",ExpansionFeedback.transform.parent,.075f,.745f,.925f,.785f,Hex("100b20",.88f));StreetActionSurface.raycastTarget=false;StreetActionSurface.transform.SetSiblingIndex(ExpansionFeedback.transform.GetSiblingIndex());StreetActionSurface.gameObject.SetActive(false);}
            for(int i=0;i<LiveMissionLabels.Length;i++){Move(LiveMissionLabels[i].transform,.025f,0,.975f,1);LiveMissionLabels[i].gameObject.SetActive(i==0);}
            if(game&&game.pickupText){Move(game.pickupText.transform,.08f,.625f,.92f,.655f);game.pickupText.fontSize=11;}
            if(MapListButton)Move(MapListButton.transform,.08f,.11f,.92f,.18f);
            for(int i=9;i<MapButtons.Length;i++){float x=.08f+(i-9)*.29f;Move(MapButtons[i].transform,x,.20f,x+.26f,.285f);}
            if(DailyScreen){var label=DailyScreen.transform.Find("Daily route rules").GetComponent<Text>();label.text="1440 METRE / 12 PARÇA\nBUGÜNÜN SABİT ROTASI · ÜÇ DENEME";}
            if(ResultScreen&&!ResultScreen.transform.Find("Result readable surface")){
                var panel=Panel("Result readable surface",ResultScreen.transform,.065f,.50f,.935f,.69f,Hex("100b20"));panel.raycastTarget=false;panel.transform.SetAsFirstSibling();
            }
        }
    }
}
