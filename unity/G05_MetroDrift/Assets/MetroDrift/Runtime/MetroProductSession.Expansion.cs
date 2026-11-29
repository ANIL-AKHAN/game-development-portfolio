using UnityEngine;
using Text=UnityEngine.UI.Text;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Text ExpansionFeedback;
        public UnityEngine.UI.Image ExpansionMeter;
        string expansionRun="";
        int lastGrindBonus;
        int grindBonusDelta;
        float feedbackUntil=-1;
        int lastCity180,lastCitySlide;
        float cityFeedbackUntil=-1;
        string cityFeedback="";
        public void BuildExpansionUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(!ExpansionFeedback)ExpansionFeedback=Label(target.safeArea,"Pulse feedback","",14,.08f,.74f,.92f,.79f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
            if(!ExpansionMeter){ExpansionMeter=Panel("Pulse link window",target.safeArea,.08f,.735f,.82f,.739f,Hex("ffe184",.7f));ExpansionMeter.raycastTarget=false;}
            ExpansionFeedback.gameObject.SetActive(false);
            ExpansionMeter.gameObject.SetActive(false);
        }
        void RenderExpansionUI()
        {
            if(!game)return;
            var run=game.Run;
            if(run!=null&&expansionRun!=run.Id){expansionRun=run.Id;lastGrindBonus=lastCity180=lastCitySlide=0;feedbackUntil=cityFeedbackUntil=-1;cityFeedback="";}
            if(run!=null&&run.GrindBonusScore>lastGrindBonus){grindBonusDelta=run.GrindBonusScore-lastGrindBonus;lastGrindBonus=run.GrindBonusScore;feedbackUntil=run.Time+1.2f;}
            if(run!=null&&(run.CleanCity180s>lastCity180||run.CleanBoardslides>lastCitySlide))
            {
                cityFeedback=run.CleanCity180s>lastCity180?"180° +"+MetroRun.CleanCity180Score:"BOARDSLIDE +"+MetroRun.CleanBoardslideScore;
                cityFeedbackUntil=run.Time+1.2f;lastCity180=run.CleanCity180s;lastCitySlide=run.CleanBoardslides;
            }
            // Visibility and strings belong to the single contextual HUD writer.
        }
    }
}
