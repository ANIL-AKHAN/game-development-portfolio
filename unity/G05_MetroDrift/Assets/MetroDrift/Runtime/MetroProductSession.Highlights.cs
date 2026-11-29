using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject HighlightScreen;
        public Button ResultHighlightButton,HighlightCloseButton;
        public RawImage HighlightImage;
        public Text HighlightTitle,HighlightTimeLabel;
        public MetroHighlightView HighlightView {get;private set;}
        string builtHighlightRun="";
        public void BuildHighlightUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(!HighlightScreen)
            {
                Move(RetryButton.transform,.08f,.17f,.48f,.25f);RetryButton.GetComponentInChildren<Text>().fontSize=14;
                ResultHighlightButton=Action(ResultScreen.transform,"Actual movement replay","HAREKET ÖZETİ",.52f,.17f,.92f,.25f,false);ResultHighlightButton.GetComponentInChildren<Text>().fontSize=13;
                HighlightScreen=Screen("Local movement replay");
                Label(HighlightScreen.transform,"Replay label","TEKRAR",34,.08f,.85f,.92f,.95f,Color.white,true,TextAnchor.MiddleLeft);
                HighlightTitle=Label(HighlightScreen.transform,"Highlight action","",15,.08f,.78f,.92f,.85f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                var frame=Rect("Replay image frame",HighlightScreen.transform,.06f,.21f,.94f,.77f);
                var raw=Rect("Actual pose replay",frame,0,0,1,1);HighlightImage=raw.gameObject.AddComponent<RawImage>();HighlightImage.raycastTarget=false;
                var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=MetroHighlightView.TextureWidth/(float)MetroHighlightView.TextureHeight;
                HighlightTimeLabel=Label(HighlightScreen.transform,"Replay time","",12,.08f,.15f,.92f,.205f,Hex("beb5d0"));
                HighlightCloseButton=Action(HighlightScreen.transform,"Replay result","← SONUCA DÖN",.08f,.055f,.92f,.135f,false);HighlightScreen.SetActive(false);
            }
            Wire(ResultHighlightButton,OpenHighlight);Wire(HighlightCloseButton,CloseHighlight);
            if(Application.isPlaying&&!HighlightView){HighlightView=game.GetComponent<MetroHighlightView>();if(!HighlightView)HighlightView=game.gameObject.AddComponent<MetroHighlightView>();HighlightView.Closed+=OnHighlightClosed;}
        }
        public void OpenHighlight()
        {
            if(!game||game.Run==null||(game.Run.Mode!=MetroMode.Career&&game.Run.Mode!=MetroMode.Endless&&game.Run.Mode!=MetroMode.Daily))return;
            if(page!=ProductPage.Result||game.Run.Phase!=RunPhase.Result||!game.Highlights||!game.Highlights.Available||!SaveConfirmed||!HighlightView)return;
            if(builtHighlightRun!=game.Run.Id){if(!HighlightView.Build(game.presentation))return;builtHighlightRun=game.Run.Id;}
            if(!HighlightView.Play(game.Highlights))return;
            HighlightImage.texture=HighlightView.Texture;HighlightView.RenderNow();
            HighlightTitle.text=game.Highlights.BestAction==MetroPulseAction.TransferLanding?"DUVAR → RAY / TEMİZ TRANSFER":
                game.Highlights.BestAction==MetroPulseAction.City180Landing?"180° / SWITCH İNİŞ":
                game.Highlights.BestAction==MetroPulseAction.BoardslideLanding?"BOARDSLIDE / TEMİZ İNİŞ":
                game.Highlights.BestAction==MetroPulseAction.WallRideLanding?"DUVAR SÜRÜŞÜ":game.Highlights.BestAction==MetroPulseAction.GrindLanding?"GRIND / TEMİZ İNİŞ":game.Highlights.BestAction==MetroPulseAction.ManualCompleted?"MANUAL / DENGE":"TEMİZ İNİŞ";
            page=ProductPage.Replay;dirty=true;Render();
        }
        void OnHighlightClosed(){if(page!=ProductPage.Replay)return;page=ProductPage.Result;dirty=true;Render();}
        public void CloseHighlight(){if(HighlightView&&HighlightView.Playing)HighlightView.Close();else OnHighlightClosed();}
        public void TickHighlight(float delta){if(page!=ProductPage.Replay||!HighlightView)return;HighlightView.Tick(delta);UpdateHighlightTime();}
        void Update(){if(game&&!game.QaMode)TickHighlight(Time.unscaledDeltaTime);}
        void UpdateHighlightTime()
        {if(HighlightView&&game.Highlights)HighlightTimeLabel.text=Mathf.Max(0,HighlightView.PlaybackTime-game.Highlights.StartTime).ToString("0.0")+" / "+(game.Highlights.EndTime-game.Highlights.StartTime).ToString("0.0")+" sn · YEREL HAREKET ÖZETİ";}
        void RenderHighlightUI()
        {
            if(!HighlightScreen)return;bool visible=!legacy&&page==ProductPage.Replay;HighlightScreen.SetActive(visible);
            if(ResultHighlightButton)ResultHighlightButton.interactable=SaveConfirmed&&game.Highlights&&game.Highlights.Available&&game.Run.Phase==RunPhase.Result;
            if(!visible&&HighlightView&&HighlightView.Playing)HighlightView.Close();
            if(visible)UpdateHighlightTime();
        }
    }
}
