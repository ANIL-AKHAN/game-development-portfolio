using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject MoveStyleScreen;
        public Button GarageMoveStyleButton,MoveStyleBackButton;
        public Button[] MoveStyleButtons=Array.Empty<Button>();
        public RawImage MoveStyleImage;public Text MoveStyleSelectedLabel;
        public ScrollRect MoveStyleScroll;
        public RectTransform MoveStyleViewport,MoveStyleContent,MoveStylePreviewFrame;
        public MetroMoveStylePreview MoveStylePreview{get;private set;}
        bool moveStyleVisible;
        float moveStyleHeight=-1,moveStyleScale=-1,moveStyleWidth=-1;
        string renderedMoveStyle;MetroProfileV2 renderedMoveStyleProfile;
        public bool CanChooseMoveStyle=>Profile!=null&&ticket==0&&(!game||game.Run==null||
            game.Run.Phase==RunPhase.Ready||game.Run.Phase==RunPhase.Result&&(game.Run.Mode==MetroMode.Training||game.Run.Paid)||
            game.Run.Mode==MetroMode.Legacy&&!legacy&&page!=ProductPage.Hidden);
        public void BuildMoveStyleUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(Application.isPlaying&&!MoveStylePreview)
            {MoveStylePreview=game.gameObject.AddComponent<MetroMoveStylePreview>();MoveStylePreview.Initialize(target.presentation);}
            if(!MoveStyleScreen)
            {
                GarageMoveStyleButton=Action(GarageScreen.transform,"Movement style entry","HAREKET",.66f,.065f,.92f,.145f,false);
                MoveStyleScreen=Screen("Movement style selection");
                Label(MoveStyleScreen.transform,"Movement style title","HAREKET",32,.08f,.89f,.92f,.97f,Color.white,true,TextAnchor.MiddleLeft);
                MoveStyleSelectedLabel=Label(MoveStyleScreen.transform,"Selected movement style","",13,.08f,.83f,.92f,.88f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                // Fit relative to this bounded preview frame, never to the full
                // selection screen (which would cover status and choice rows).
                MoveStylePreviewFrame=Rect("Movement style preview frame",MoveStyleScreen.transform,.08f,.49f,.92f,.82f);
                MoveStylePreviewFrame.gameObject.AddComponent<RectMask2D>();
                var raw=Rect("Movement style actual 3D image",MoveStylePreviewFrame,0,0,1,1);
                MoveStyleImage=raw.gameObject.AddComponent<RawImage>();MoveStyleImage.raycastTarget=false;
                var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio=MetroWardrobePreview.TextureWidth/(float)MetroWardrobePreview.TextureHeight;
                var viewport=Panel("Movement styles scroll viewport",MoveStyleScreen.transform,.08f,.15f,.92f,.47f,new Color(0,0,0,.001f));
                MoveStyleViewport=viewport.rectTransform;MoveStyleViewport.gameObject.AddComponent<RectMask2D>();
                MoveStyleContent=Rect("Movement style choices",MoveStyleViewport,0,1,1,1);MoveStyleContent.pivot=new Vector2(.5f,1);
                MoveStyleScroll=viewport.gameObject.AddComponent<ScrollRect>();MoveStyleScroll.viewport=MoveStyleViewport;MoveStyleScroll.content=MoveStyleContent;
                MoveStyleScroll.horizontal=false;MoveStyleScroll.vertical=true;MoveStyleScroll.inertia=false;MoveStyleScroll.movementType=ScrollRect.MovementType.Clamped;
                MoveStyleButtons=new Button[4];
                for(int i=0;i<4;i++)
                {int index=i;MoveStyleButtons[i]=Action(MoveStyleContent,"Movement style choice "+i,"",0,0,1,1,false);Wire(MoveStyleButtons[i],()=>ChooseMoveStyle(MetroMoveStyleCatalog.Id(index)));}
                MoveStyleBackButton=Action(MoveStyleScreen.transform,"Movement styles garage","← GARAJ",.08f,.025f,.92f,.105f,false);
                MoveStyleScreen.SetActive(false);
            }
            Wire(GarageMoveStyleButton,OpenMoveStyles);Wire(MoveStyleBackButton,OpenGarage);
        }
        public void OpenMoveStyles()
        {
            if(!CanChooseMoveStyle)return;legacy=false;page=ProductPage.MoveStyle;dirty=true;
            moveStyleHeight=-1;MenuSound();Render();
        }
        public bool ChooseMoveStyle(string id)
        {
            if(!CanChooseMoveStyle||page!=ProductPage.MoveStyle||!MetroMoveStyleCatalog.Valid(id))return false;
            bool changed=ProgressionTransaction(()=>Profile.SelectMoveStyle(id),"Hareket stili kuşanıldı.");
            if(changed&&game&&game.presentation)game.presentation.SelectedMoveStyleId=Profile.SelectedMoveStyle;
            RenderMoveStyleUI();return changed;
        }
        void RenderMoveStyleUI()
        {
            if(!MoveStyleScreen||Profile==null)return;
            if(CanChooseMoveStyle&&game&&game.presentation)game.presentation.SelectedMoveStyleId=Profile.SelectedMoveStyle;
            if(GarageScreen&&!legacy&&page==ProductPage.Garage&&FlowMenuMeasure(GarageScreen,out _,out float garageHeight,out float garageScale))
            {
                float bottom=8/garageHeight,top=57/garageHeight;
                Move(GarageBackButton.transform,.08f,bottom,.34f,top);Move(GarageWardrobeButton.transform,.37f,bottom,.63f,top);
                Move(GarageMoveStyleButton.transform,.66f,bottom,.92f,top);
                GarageBackButton.GetComponentInChildren<Text>().text="← MENÜ";
                int footerSize=Mathf.CeilToInt(11/garageScale);
                GarageBackButton.GetComponentInChildren<Text>().fontSize=footerSize;
                GarageWardrobeButton.GetComponentInChildren<Text>().fontSize=footerSize;
                GarageMoveStyleButton.GetComponentInChildren<Text>().fontSize=footerSize;
            }
            bool visible=!legacy&&page==ProductPage.MoveStyle;
            MoveStyleScreen.SetActive(visible);
            if(!visible){if(moveStyleVisible&&MoveStylePreview)MoveStylePreview.Hide();moveStyleVisible=false;return;}
            bool first=!moveStyleVisible;moveStyleVisible=true;
            bool layoutChanged=false;
            if(FlowMenuMeasure(MoveStyleScreen,out float width,out float height,out float scale)&&
               (Mathf.Abs(height-moveStyleHeight)>.1f||Mathf.Abs(scale-moveStyleScale)>.0001f||Mathf.Abs(width-moveStyleWidth)>.1f))
            {
                layoutChanged=true;
                moveStyleHeight=height;moveStyleScale=scale;moveStyleWidth=width;
                bool wide=width>height*1.25f;
                if(wide)
                {
                    Move(MoveStylePreviewFrame,.08f,.19f,.45f,.82f);
                    Move(MoveStyleViewport,.50f,.19f,.92f,.82f);
                }
                else
                {
                    Move(MoveStylePreviewFrame,.08f,.49f,.92f,.82f);
                    Move(MoveStyleViewport,.08f,.15f,.92f,.47f);
                }
                MoveStyleContent.sizeDelta=new Vector2(0,4*58/scale);
                for(int i=0;i<4;i++)
                {
                    var rect=(RectTransform)MoveStyleButtons[i].transform;
                    rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);
                    rect.offsetMin=new Vector2(1,-(i*58+49)/scale);rect.offsetMax=new Vector2(-1,-i*58/scale);
                    MoveStyleButtons[i].GetComponentInChildren<Text>().fontSize=Mathf.CeilToInt(13/scale);
                }
                Move(MoveStyleBackButton.transform,.08f,8/height,.92f,57/height);
                MoveStyleBackButton.GetComponentInChildren<Text>().fontSize=Mathf.CeilToInt(13/scale);
                MoveStyleSelectedLabel.fontSize=Mathf.CeilToInt(12/scale);
            }
            if(!first&&!layoutChanged&&renderedMoveStyle==Profile.SelectedMoveStyle&&renderedMoveStyleProfile==Profile)return;
            for(int i=0;i<4;i++)
            {
                bool selected=Profile.SelectedMoveStyle==MetroMoveStyleCatalog.Id(i);
                MoveStyleButtons[i].GetComponentInChildren<Text>().text=(selected?"✓ ":"")+MetroMoveStyleCatalog.Title(i)+(selected?" · KUŞANILDI":"");
                MoveStyleButtons[i].interactable=!selected&&CanChooseMoveStyle;
            }
            int selectedIndex=0;for(int i=0;i<4;i++)if(Profile.SelectedMoveStyle==MetroMoveStyleCatalog.Id(i))selectedIndex=i;
            MoveStyleSelectedLabel.text="STİL / "+MetroMoveStyleCatalog.Title(selectedIndex);
            if(MoveStylePreview&&(first||renderedMoveStyle!=Profile.SelectedMoveStyle||renderedMoveStyleProfile!=Profile))
            {
                MoveStylePreview.Show(Profile,Profile.SelectedMoveStyle);MoveStyleImage.texture=MoveStylePreview.Texture;
                renderedMoveStyle=Profile.SelectedMoveStyle;renderedMoveStyleProfile=Profile;
            }
        }
    }
}
