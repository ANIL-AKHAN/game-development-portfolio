using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject WardrobeScreen;
        public Button GarageWardrobeButton,WardrobeBackButton;
        public Button[] WardrobeTabs=Array.Empty<Button>(),WardrobePreviewButtons=Array.Empty<Button>(),WardrobeEquipButtons=Array.Empty<Button>();
        public RawImage WardrobeImage;
        public Text WardrobeWallet;
        public MetroWardrobePreview WardrobePreview {get;private set;}
        MetroWardrobeSlot wardrobeSlot;
        string previewWardrobeId;
        bool wardrobeDirty=true,wardrobeVisible;
        readonly string[] visibleWardrobeIds=new string[3];
        public void BuildWardrobeUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(Application.isPlaying&&!WardrobePreview){WardrobePreview=game.GetComponent<MetroWardrobePreview>();if(!WardrobePreview)WardrobePreview=game.gameObject.AddComponent<MetroWardrobePreview>();WardrobePreview.Initialize(target.presentation);}
            if(!WardrobeScreen)
            {
                WardrobeScreen=Screen("Rider wardrobe");
                Label(WardrobeScreen.transform,"Wardrobe title","KAYKAYCI",30,.08f,.87f,.92f,.95f,Color.white,true,TextAnchor.MiddleLeft);
                WardrobeWallet=Label(WardrobeScreen.transform,"Wardrobe wallet","",13,.08f,.81f,.92f,.86f,Hex("ffe184"),true,TextAnchor.MiddleLeft);
                var frame=Rect("Actual 3D rider preview",WardrobeScreen.transform,.08f,.46f,.92f,.80f);
                var raw=Rect("Live wardrobe image",frame,0,0,1,1);WardrobeImage=raw.gameObject.AddComponent<RawImage>();WardrobeImage.raycastTarget=false;
                var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=MetroWardrobePreview.TextureWidth/(float)MetroWardrobePreview.TextureHeight;
                string[] names={"CEKET","AYAK","BAŞLIK","NEON"};WardrobeTabs=new Button[4];
                for(int i=0;i<4;i++){float x=.08f+i*.215f;WardrobeTabs[i]=Action(WardrobeScreen.transform,"Wardrobe slot "+i,names[i],x,.375f,x+.195f,.44f,false);WardrobeTabs[i].GetComponentInChildren<Text>().fontSize=11;}
                WardrobePreviewButtons=new Button[3];WardrobeEquipButtons=new Button[3];
                for(int i=0;i<3;i++){
                    float top=.355f-i*.083f;
                    WardrobePreviewButtons[i]=Action(WardrobeScreen.transform,"Preview clothing "+i,"",.08f,top-.073f,.66f,top,false);
                    WardrobeEquipButtons[i]=Action(WardrobeScreen.transform,"Equip clothing "+i,"",.68f,top-.073f,.92f,top,false);
                    WardrobePreviewButtons[i].GetComponentInChildren<Text>().fontSize=12;WardrobeEquipButtons[i].GetComponentInChildren<Text>().fontSize=12;
                }
                WardrobeBackButton=Action(WardrobeScreen.transform,"Wardrobe back","← GARAJ",.08f,.025f,.92f,.095f,false);
                Move(GarageBackButton.transform,.08f,.065f,.48f,.145f);
                GarageWardrobeButton=Action(GarageScreen.transform,"Rider wardrobe entry","GARDIROP →",.52f,.065f,.92f,.145f,false);
                GarageWardrobeButton.GetComponentInChildren<Text>().fontSize=13;WardrobeScreen.SetActive(false);
            }
            // Existing serialized screens also receive the compact caption at initialization.
            if(WardrobeTabs!=null&&WardrobeTabs.Length>1&&WardrobeTabs[1])
            {
                var shoeLabel=WardrobeTabs[1].GetComponentInChildren<Text>(true);
                if(shoeLabel)shoeLabel.text="AYAK";
            }
            Wire(GarageWardrobeButton,OpenWardrobe);Wire(WardrobeBackButton,OpenGarage);
            for(int i=0;i<4;i++){var slot=(MetroWardrobeSlot)i;Wire(WardrobeTabs[i],()=>SelectWardrobeSlot(slot));}
            for(int i=0;i<3;i++){int row=i;Wire(WardrobePreviewButtons[i],()=>PreviewWardrobe(visibleWardrobeIds[row]));Wire(WardrobeEquipButtons[i],()=>BuyOrEquipWardrobe(visibleWardrobeIds[row]));}
        }
        public void OpenWardrobe(){if(!BetweenRuns())return;legacy=false;page=ProductPage.Wardrobe;wardrobeDirty=dirty=true;wardrobePage=0;previewWardrobeId=null;MenuSound();Render();}
        public void SelectWardrobeSlot(MetroWardrobeSlot slot){wardrobeSlot=slot;wardrobePage=0;previewWardrobeId=null;wardrobeDirty=true;MenuSound();Render();}
        public void PreviewWardrobe(string id){if(!MetroWardrobeCatalog.TryGet(id,out _)||page!=ProductPage.Wardrobe)return;previewWardrobeId=id;wardrobeDirty=true;MenuSound();Render();}
        public bool BuyOrEquipWardrobe(string id)
        {
            if(!MetroWardrobeCatalog.TryGet(id,out _))return false;
            bool owned=Profile.OwnedWardrobe.Contains(id);
            bool changed=ProgressionTransaction(()=>owned?Profile.EquipWardrobe(id):Profile.BuyWardrobe(id)&&Profile.EquipWardrobe(id),"Görünüm kuşanıldı.");
            wardrobeDirty=true;previewWardrobeId=null;Render();return changed;
        }
        void RenderWardrobeUI()
        {
            if(!WardrobeScreen)return;bool visible=!legacy&&page==ProductPage.Wardrobe;WardrobeScreen.SetActive(visible);
            if(!visible){if(wardrobeVisible&&WardrobePreview)WardrobePreview.Hide();wardrobeVisible=false;return;}
            if(!wardrobeVisible)wardrobeDirty=true;wardrobeVisible=true;
            if(ApplyCityWardrobeLayout())wardrobeDirty=true;
            if(!wardrobeDirty)return;wardrobeDirty=false;
            WardrobeWallet.text="ÇİP CÜZDANI  "+Profile.Wallet;
            RenderCityWardrobePagingUI();
            for(int row=0;row<3;row++){
                string id=CityWardrobeVisibleId(row);
                var preview=WardrobePreviewButtons[row];var equip=WardrobeEquipButtons[row];
                if(id==null||!MetroWardrobeCatalog.TryGet(id,out var item))
                {visibleWardrobeIds[row]=null;preview.gameObject.SetActive(false);equip.gameObject.SetActive(false);continue;}
                visibleWardrobeIds[row]=item.Id;preview.gameObject.SetActive(true);equip.gameObject.SetActive(true);
                bool owned=Profile.OwnedWardrobe.Contains(item.Id),equipped=Profile.EquippedWardrobe(item.Slot)==item.Id;
                preview.GetComponentInChildren<Text>().text=(previewWardrobeId==item.Id?"✓ ":"")+item.Title;
                bool unlockOnly=MetroCityRewards.UnlockOnly(item.Id);
                equip.GetComponentInChildren<Text>().text=equipped?"KUŞANILDI":owned?"KUŞAN":unlockOnly?"USTALIKTA AÇ":item.Price+" ÇİP";
                equip.interactable=!equipped&&(owned||!unlockOnly&&Profile.Wallet>=item.Price);
            }
            for(int i=0;i<4;i++)WardrobeTabs[i].interactable=i!=(int)wardrobeSlot;
            if(WardrobePreview){WardrobePreview.Show(Profile,previewWardrobeId);WardrobeImage.texture=WardrobePreview.Texture;}
        }
    }
}
