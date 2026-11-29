// School navigation and lesson results stay separate from financial settlement.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject TrainingScreen,TrainingResultScreen;
        public Button HomeTrainingButton,TrainingBackButton,TrainingRetryButton,TrainingSchoolButton;
        public Button[] TrainingLessonButtons=Array.Empty<Button>();
        public Text TrainingResultTitle,TrainingResultFeedback;
        public int SelectedTrainingLesson {get;private set;}
        public bool TrainingSucceeded {get;private set;}
        public string TrainingFeedback {get;private set;}="";
        public MetroRunSummary TrainingSummary {get;private set;}
        // Only a live session ticket owns this session. A recovered profile's old
        // reservation is preserved byte-for-byte; school never consumes or clears it.
        public bool CanStartTraining=>game&&Profile!=null&&ticket==0&&
            page!=ProductPage.Replay&&(!HighlightView||!HighlightView.Playing)&&
            (game.Run==null||game.Run.Phase==RunPhase.Ready||
                game.Run.Phase==RunPhase.Result&&game.Run.Paid);

        public void BuildTrainingUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(!TrainingScreen)
            {
                // Split the existing bottom menu row; no extra gameplay control row.
                Move(HomeSettingsButton.transform,.08f,.045f,.48f,.115f);
                HomeSettingsButton.GetComponentInChildren<Text>().fontSize=12;
                HomeTrainingButton=Action(HomeScreen.transform,"Skate school entry","KAYKAY OKULU",.52f,.045f,.92f,.115f,false);
                HomeTrainingButton.GetComponentInChildren<Text>().fontSize=12;
                TrainingScreen=Screen("Skate school");TrainingResultScreen=Screen("Training result");
                Label(TrainingScreen.transform,"School title","KAYKAY\nOKULU",34,.08f,.80f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
                Label(TrainingScreen.transform,"School identity","ALTI HAREKET · SINIRSIZ ANTRENMAN",11,.08f,.735f,.92f,.80f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                TrainingLessonButtons=new Button[MetroTrainingCatalog.Count];
                for(int i=0;i<TrainingLessonButtons.Length;i++)
                {
                    float top=.705f-i*.088f;
                    var button=Action(TrainingScreen.transform,"School lesson "+i,(i+1).ToString("00")+" / "+MetroTrainingCatalog.At(i).Title,
                        .08f,top-.075f,.92f,top,false);
                    button.GetComponentInChildren<Text>().fontSize=15;TrainingLessonButtons[i]=button;
                }
                TrainingBackButton=Action(TrainingScreen.transform,"School home","← ANA MENÜ",.08f,.055f,.92f,.135f,false);
                TrainingResultTitle=Label(TrainingResultScreen.transform,"Training result title","",34,.08f,.67f,.92f,.91f,Color.white,true,TextAnchor.MiddleLeft);
                TrainingResultFeedback=Label(TrainingResultScreen.transform,"Training feedback","",18,.08f,.37f,.92f,.64f,Hex("d3cce4"),false,TextAnchor.MiddleLeft);
                TrainingRetryButton=Action(TrainingResultScreen.transform,"Training retry","AYNI PARKURU TEKRARLA",.08f,.22f,.92f,.31f,true);
                TrainingRetryButton.GetComponentInChildren<Text>().fontSize=15;
                TrainingSchoolButton=Action(TrainingResultScreen.transform,"Training school","← KAYKAY OKULU",.08f,.085f,.92f,.175f,false);
                TrainingScreen.SetActive(false);TrainingResultScreen.SetActive(false);
            }
            Wire(HomeTrainingButton,OpenTraining);Wire(TrainingBackButton,PublicOpenHome);
            Wire(TrainingRetryButton,()=>StartTraining(SelectedTrainingLesson));Wire(TrainingSchoolButton,OpenTraining);
            for(int i=0;i<TrainingLessonButtons.Length;i++){int lesson=i;Wire(TrainingLessonButtons[i],()=>StartTraining(lesson));}
        }
        public void OpenTraining()
        {if(!CanStartTraining)return;legacy=false;page=ProductPage.Training;dirty=true;MenuSound();Render();}
        public bool StartTraining(int lesson)
        {if(!CanStartTraining||lesson<0||lesson>=MetroTrainingCatalog.Count)return false;return game.StartTrainingRun(lesson);}
        public void BeginTrainingAttempt(int lesson)
        {
            if(!CanStartTraining)throw new InvalidOperationException("An active run owns this session");
            MetroTrainingCatalog.At(lesson);SelectedTrainingLesson=lesson;
            TrainingSucceeded=false;TrainingFeedback="";TrainingSummary=null;
            LastSummary=null;LastSettlement=null;displaySettlement=null;SaveConfirmed=false;
            memorySettledRun="";status="";legacy=false;dirty=true;
            // Discard, do not load, a pending real ghost selection.
            pendingGhostReference=null;
        }
        public void CompleteTraining(MetroRun run)
        {
            if(run==null||!game||game.Run!=run||run.Mode!=MetroMode.Training||run.Phase!=RunPhase.Result||
                MetroTrainingCatalog.Index(run.Definition)!=SelectedTrainingLesson||ticket!=0)
                throw new InvalidOperationException("Invalid training completion");
            if(TrainingSummary!=null&&TrainingSummary.RunId==run.Id)return;
            TrainingSummary=run.CreateSummary();TrainingSucceeded=MetroTrainingCatalog.Succeeded(run,SelectedTrainingLesson);
            TrainingFeedback=MetroTrainingCatalog.Feedback(run,SelectedTrainingLesson);
            // No Complete(summary), SaveProfile, Profile.Settle or mission preview.
            page=ProductPage.TrainingResult;dirty=true;
        }
        void RenderTrainingUI()
        {
            if(!TrainingScreen||!game)return;
            bool available=CanStartTraining;
            if(HomeTrainingButton)HomeTrainingButton.interactable=available;
            foreach(var button in TrainingLessonButtons)if(button)button.interactable=available;
            if(TrainingRetryButton)TrainingRetryButton.interactable=available;
            TrainingScreen.SetActive(!legacy&&page==ProductPage.Training);
            TrainingResultScreen.SetActive(!legacy&&page==ProductPage.TrainingResult);
            if(page==ProductPage.TrainingResult)
            {
                TrainingResultTitle.text=TrainingSucceeded?"HAREKET\nTAMAMLANDI.":"BİR KEZ\nDAHA DENE.";
                TrainingResultFeedback.text=MetroTrainingCatalog.At(SelectedTrainingLesson).Title+"\n\n"+TrainingFeedback;
            }
            bool training=game.Run!=null&&game.Run.Mode==MetroMode.Training;
            if(!training)return;
            if(MissionHud)MissionHud.SetActive(false);
            if(GhostComparison)GhostComparison.gameObject.SetActive(false);
            if(ExpansionFeedback)ExpansionFeedback.gameObject.SetActive(false);
            if(StreetActionSurface)StreetActionSurface.gameObject.SetActive(false);
            if(ExpansionMeter)ExpansionMeter.gameObject.SetActive(false);
            if(game.pickupText)game.pickupText.gameObject.SetActive(false);
            bool live=page==ProductPage.Hidden&&game.Run.Phase!=RunPhase.Result;
            if(CareerObjectiveLabel)
            {
                CareerObjectiveLabel.gameObject.SetActive(live);
                if(live)CareerObjectiveLabel.text=MetroTrainingCatalog.Cue(game.Run,SelectedTrainingLesson);
            }
            if(live)
            {
                game.journeyText.text="DERS SONUNA\n"+Mathf.CeilToInt(Mathf.Max(0,game.Run.FinishDistance-game.Run.Distance))+" m";
                if(game.stationText)game.stationText.text="KAYKAY OKULU / "+MetroTrainingCatalog.At(SelectedTrainingLesson).Title;
            }
        }
    }
}
