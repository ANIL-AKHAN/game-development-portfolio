// One contextual target/action surface, with read-only throttled progression previews.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        enum ContextTarget { Mission, Mastery }
        ContextTarget contextTarget;
        int contextMissionSlot;
        MetroCityBranch contextMasteryBranch;
        public Button[] MissionPinButtons=Array.Empty<Button>();
        public Button CityPinButton;
        string contextRun="",contextCached="";
        float contextTime=-10;
        int contextFlags=-1;
        bool contextDirty=true;
        // Independent from contextRun, which is cleared when HUD hides on pause.
        // Reopening the same HUD must not turn one stage3 entry into another alert.
        string contextPursuitRun="";
        int contextPursuitStage;
        float contextPursuitUntil=-1;

        public void BuildContextHudUI(MetroGame target)
        {
            game=target;
            if(MissionHud)
            {
                Move(MissionHud.transform,.075f,.744f,.925f,.796f);
                MissionHud.GetComponent<Image>().color=Hex("100b20",.90f);
            }
            if(CareerObjectiveLabel)
            {
                Move(CareerObjectiveLabel.transform,.09f,.748f,.91f,.792f);
                CareerObjectiveLabel.fontSize=12;
                CareerObjectiveLabel.alignment=TextAnchor.MiddleLeft;
                CareerObjectiveLabel.horizontalOverflow=HorizontalWrapMode.Wrap;
                CareerObjectiveLabel.verticalOverflow=VerticalWrapMode.Truncate;
                CareerObjectiveLabel.raycastTarget=false;
            }
            if(MissionPinButtons.Length==0)
            {
                MissionPinButtons=new Button[3];
                for(int i=0;i<3;i++)
                {
                    var card=MissionTitles[i].transform.parent;
                    Move(MissionProgressLabels[i].transform,.30f,.12f,.65f,.50f);
                    MissionPinButtons[i]=Action(card,"Pin live mission "+i,"İZLE",.05f,.10f,.27f,.50f,false);
                    MissionPinButtons[i].GetComponentInChildren<Text>().fontSize=11;
                }
            }
            for(int i=0;i<3;i++){int slot=i;Wire(MissionPinButtons[i],()=>PinMissionTarget(slot));}
            if(!CityPinButton)
            {
                Move(CityMasteryBackButton.transform,.08f,.025f,.48f,.119f);
                CityPinButton=Action(CityMasteryScreen.transform,"Pin mastery target","HEDEFİ İZLE",.52f,.025f,.92f,.119f,false);
                CityPinButton.GetComponentInChildren<Text>().fontSize=12;
            }
            Wire(CityPinButton,PinSelectedCityTarget);contextDirty=true;
            cityMissionLayoutHeight=-1;
        }
        public void PinMissionTarget(int slot)
        {
            if(!BetweenRuns()||slot<0||slot>=3)return;
            contextTarget=ContextTarget.Mission;contextMissionSlot=slot;contextDirty=true;MenuSound();Render();
        }
        public void PinSelectedCityTarget()
        {
            if(!BetweenRuns())return;
            contextTarget=ContextTarget.Mastery;contextMasteryBranch=selectedCityBranch;
            contextDirty=true;MenuSound();Render();
        }
        bool TryContextContract(out MetroCityContract definition,out MetroCityContractState state)
        {
            for(int order=0;order<MetroMasteryContracts.PerBranch;order++)
            {
                definition=MetroMasteryContracts.At(contextMasteryBranch,order);state=Profile.CityState(definition.Id);
                if(state!=null&&!state.Claimed)return true;
            }
            definition=default;state=null;return false;
        }
        // Call LAST, after expansion/training render. The previous fields may still
        // compute timing, but can no longer display simultaneous goal/mission/action rows.
        void RenderContextHud()
        {
            ApplyCityMissionLayout();
            if(!game||!CareerObjectiveLabel)return;
            var run=game.Run;
            ObserveContextPursuit(run);
            if(ExpansionFeedback)ExpansionFeedback.gameObject.SetActive(false);
            if(StreetActionSurface)StreetActionSurface.gameObject.SetActive(false);
            if(ExpansionMeter)ExpansionMeter.gameObject.SetActive(false);
            foreach(var label in LiveMissionLabels)if(label)label.gameObject.SetActive(false);
            if(page==ProductPage.Missions)
                for(int i=0;i<MissionPinButtons.Length;i++)
                {
                    string value=contextTarget==ContextTarget.Mission&&contextMissionSlot==i?"SEÇİLİ":"İZLE";
                    var label=MissionPinButtons[i].GetComponentInChildren<Text>();if(label.text!=value)label.text=value;
                }
            if(page==ProductPage.CityMastery&&CityPinButton)
            {
                string value=contextTarget==ContextTarget.Mastery&&contextMasteryBranch==selectedCityBranch?"İZLENİYOR":"HEDEFİ İZLE";
                var label=CityPinButton.GetComponentInChildren<Text>();if(label.text!=value)label.text=value;
            }
            // Existing lesson renderer owns this same label and already hides other
            // targets. Do not overwrite the training cue or revive a mission preview.
            if(run!=null&&run.Mode==MetroMode.Training)
            {if(MissionHud)MissionHud.SetActive(false);return;}
            bool visible=!legacy&&page==ProductPage.Hidden&&run!=null&&
                MetroMasteryContracts.PayableMode(run.Mode)&&run.Phase==RunPhase.Running&&!run.Paid;
            if(MissionHud)MissionHud.SetActive(visible);
            CareerObjectiveLabel.gameObject.SetActive(visible);
            if(!visible){contextRun="";return;}
            int flags=(run.City180Active?1:0)|(run.Boardsliding?2:0)|(run.Manualing?4:0)|
                (run.ManualAvailable?8:0)|(run.WallRiding?16:0)|(run.Grinding?32:0)|
                (run.Time<cityFeedbackUntil?64:0)|(run.Time<feedbackUntil?128:0)|
                (run.PulseChain>0&&run.Time-run.PulseLastActionTime<.8f?256:0)|
                (run.PursuitWarningStage==3&&run.Time<contextPursuitUntil?512:0)|(run.TransferActive?1024:0);
            if(contextDirty||contextRun!=run.Id||contextFlags!=flags||run.Time-contextTime>=.10f)
            {
                contextDirty=false;contextRun=run.Id;contextFlags=flags;contextTime=run.Time;
                contextCached=ContextAction(run,flags);
                if(string.IsNullOrEmpty(contextCached))contextCached=ContextObjective(run);
            }
            if(CareerObjectiveLabel.text!=contextCached)CareerObjectiveLabel.text=contextCached;
        }
        void ObserveContextPursuit(MetroRun run)
        {
            if(run==null||!MetroMasteryContracts.PayableMode(run.Mode))
            {contextPursuitRun="";contextPursuitStage=0;contextPursuitUntil=-1;return;}
            int stage=run.PursuitWarningStage;
            if(contextPursuitRun!=run.Id)
            {
                contextPursuitRun=run.Id;contextPursuitStage=0;contextPursuitUntil=-1;
            }
            if(stage==contextPursuitStage)return;
            bool entered=stage==3;
            contextPursuitStage=stage;
            // Use the simulation clock only: it freezes during pause/countdown and
            // repeated Render at the same stage never extends this deadline.
            contextPursuitUntil=entered&&run.Phase!=RunPhase.Ready&&run.Phase!=RunPhase.Result
                ?run.Time+1.2f:-1;
            contextDirty=true;
        }
        string ContextAction(MetroRun run,int flags)
        {
            if((flags&512)!=0)return "◇ DRONE ■■■ · TEMİZ SÜR";
            if(run.TransferAirborne)return "TRANSFER · RAYA YÖNEL";
            if(run.TransferRailAttached)return "TRANSFER · RAY TEMASI";
            if(run.TransferActive)return "TRANSFER · İNİŞİ DENGELE";
            if((flags&256)!=0&&run.PulseLastAction==MetroPulseAction.TransferLanding)
                return "DUVAR → RAY · +"+MetroRun.CleanTransferScore+" · PULSE "+run.PulseChain;
            if(run.City180Active)return "180° · KONTROLLÜ DÖNÜŞ";
            if(run.Boardsliding)return "BOARDSLIDE · "+Mathf.FloorToInt(run.CurrentBoardslideDistance)+" m";
            if(run.Manualing)return "MANUAL · "+Mathf.FloorToInt(run.CurrentManualDistance)+" m";
            if(run.ManualAvailable)
            {
                string hint=Application.isMobilePlatform?"TUT → MANUAL":"M TUT → MANUAL";
                string pulse=run.PulseChain>0?" · PULSE "+run.PulseChain:"";
                if((flags&64)!=0)return cityFeedback+pulse+" · "+hint;
                if((flags&128)!=0)return "GRIND +"+grindBonusDelta+pulse+" · "+hint;
                if((flags&256)!=0)return "PULSE "+run.PulseChain+" · "+hint;
                return hint;
            }
            if(run.WallRiding)return "DUVAR SÜRÜŞÜ · "+Mathf.FloorToInt(run.CurrentWallRideDistance)+" m";
            if(run.Grinding)return "GRIND · "+Mathf.FloorToInt(run.CurrentGrindDistance)+" m";
            if((flags&64)!=0)return cityFeedback;
            if((flags&128)!=0)return "TEMİZ GRIND +"+grindBonusDelta;
            if((flags&256)!=0)return "PULSE "+run.PulseChain+" · +"+run.PulseLastAward;
            return "";
        }
        string ContextObjective(MetroRun run)
        {
            string prefix=run.ActiveBranchPath==2?"TEKNİK HAT · ":run.ActiveBranchPath==1?"GÜVENLİ HAT · ":"";
            return prefix+ContextObjectiveText(run);
        }
        string ContextObjectiveText(MetroRun run)
        {
            if(run.Mode==MetroMode.Career)
                return run.Definition.ObjectiveLabel+" · "+Mathf.FloorToInt(run.GoalProgress)+" / "+Mathf.CeilToInt(run.GoalTarget);
            // Exactly one provisional summary, at most10Hz; never Normalize/ToJson.
            var summary=run.CreateSummary();
            if(contextTarget==ContextTarget.Mastery&&TryContextContract(out var definition,out var state))
            {
                float measured=MetroMasteryContracts.Measure(definition.Metric,summary);
                float progress=Mathf.Clamp(definition.Maximum?Mathf.Max(state.Progress,measured):state.Progress+measured,0,definition.Target);
                return definition.Title+" · "+Mathf.FloorToInt(progress)+" / "+definition.Target.ToString("0");
            }
            if(Profile.ActiveMissions!=null&&Profile.ActiveMissions.Count>contextMissionSlot)
            {
                var mission=Profile.ActiveMissions[contextMissionSlot];
                if(mission!=null)
                {var template=MetroMissions.Template(mission.TemplateId);return template.Title+" · "+ProgressText(MetroMissions.Preview(mission,summary),template);}
            }
            return "TEMİZ SÜR · KENDİ REKORUNU GELİŞTİR";
        }
    }
}
