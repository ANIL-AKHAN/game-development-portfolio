using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject DailyScreen;
        public Button HomeDailyButton,DailyStartButton,DailyBackButton;
        public Text DailyDateLabel,DailyStatusLabel,DailyBestLabel;
        int shownDailyDay=-1,shownDailyAttempts=-1,shownDailyBest=-1;
        bool dailyDirty=true;
        public void BuildDailyUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(!DailyScreen)
            {
                Move(HomeGhostButton.transform,.08f,.435f,.48f,.505f);HomeGhostButton.GetComponentInChildren<Text>().fontSize=13;
                HomeDailyButton=Action(HomeScreen.transform,"Daily route entry","GÜNLÜK ROTA",.52f,.435f,.92f,.505f,false);HomeDailyButton.GetComponentInChildren<Text>().fontSize=13;
                DailyScreen=Screen("Offline daily route");
                Label(DailyScreen.transform,"Daily title","GÜNLÜK\nGECE ROTASI",34,.08f,.79f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
                DailyDateLabel=Label(DailyScreen.transform,"Daily date","",15,.08f,.70f,.92f,.78f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                Label(DailyScreen.transform,"Daily route rules","1440 METRE / 12 PARÇA\nHER GÜN AYNI ROTA · ÜÇ DENEME",15,.08f,.56f,.92f,.68f,Color.white,true,TextAnchor.MiddleLeft);
                DailyStatusLabel=Label(DailyScreen.transform,"Daily attempts","",17,.08f,.47f,.92f,.55f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
                DailyBestLabel=Label(DailyScreen.transform,"Daily local best","",17,.08f,.35f,.92f,.46f,Color.white,true,TextAnchor.MiddleLeft);
                DailyStartButton=Action(DailyScreen.transform,"Start daily route","ROTA TEKRARLANMAYI BEKLİYOR →",.08f,.22f,.92f,.31f,true);DailyStartButton.GetComponentInChildren<Text>().fontSize=16;
                Label(DailyScreen.transform,"Offline daily identity","ÇEVRİMDIŞI / YEREL REKOR",11,.08f,.155f,.92f,.21f,Hex("beb5d0"),false,TextAnchor.MiddleLeft);
                DailyBackButton=Action(DailyScreen.transform,"Daily home","← ANA MENÜ",.08f,.055f,.92f,.135f,false);DailyScreen.SetActive(false);
            }
            Wire(HomeDailyButton,OpenDaily);Wire(DailyBackButton,PublicOpenHome);Wire(DailyStartButton,()=>StartDaily());dailyDirty=true;
        }
        public void OpenDaily(){if(!BetweenRuns())return;legacy=false;page=ProductPage.Daily;dirty=dailyDirty=true;MenuSound();Render();}
        void RenderDailyUI()
        {
            if(!DailyScreen||Profile==null)return;bool visible=!legacy&&page==ProductPage.Daily;DailyScreen.SetActive(visible);
            int day=MetroDailyRoute.DayKey(DateTime.UtcNow);
            if(page==ProductPage.Result&&LastSummary!=null&&LastSummary.Mode==MetroMode.Daily)
            {
                RetryButton.interactable=SaveConfirmed&&Profile.DailyAttemptsLeft(day)>0;
                if(!ResultDetails.text.Contains("GÜNLÜK REKOR"))ResultDetails.text+="\nGÜNLÜK REKOR "+Profile.DailyBestScoreFor(Profile.DailyDay,MetroDailyRoute.Revision);
            }
            if(!visible)return;
            int attempts=Profile.DailyAttemptsLeft(day),best=day==Profile.DailyDay?Profile.DailyBestScoreFor(Profile.DailyDay,MetroDailyRoute.Revision):0;
            DailyStartButton.interactable=attempts>0&&BetweenRuns()&&ticket==0;
            if(!dailyDirty&&shownDailyDay==day&&shownDailyAttempts==attempts&&shownDailyBest==best)return;
            dailyDirty=false;shownDailyDay=day;shownDailyAttempts=attempts;shownDailyBest=best;
            var date=new DateTime(day/10000,day/100%100,day%100,0,0,0,DateTimeKind.Utc);
            DailyDateLabel.text=date.ToString("dd MMMM yyyy",new CultureInfo("tr-TR")).ToUpperInvariant()+" / UTC";
            DailyStatusLabel.text="KALAN DENEME  "+attempts+" / "+MetroDailyRoute.AttemptsPerDay;
            DailyBestLabel.text="YEREL REKOR  "+best+" SKOR\n"+(day==Profile.DailyDay?Mathf.FloorToInt(Profile.DailyBestDistanceFor(day,MetroDailyRoute.Revision)):0)+" METRE";
            DailyStartButton.GetComponentInChildren<Text>().text=attempts>0?"GÜNLÜK ROTA →":"BUGÜNKÜ DENEMELER TAMAMLANDI";
        }
    }
}
